using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
/// <summary>
/// 战斗逻辑层：这一局所有「数值 + 流程」都在这里，表现层不做任何判断。
///
/// 表现层只有两组纯设置方法：
///   LoadingPanel.ShowFirstTime(chars, 进度) / ShowSwitch(chars, 进度)
///   BattlePanel.SetPlayer / SetHp / SetChakra / SetTimeLeft / SetCd
///
/// 流程：
///   收到 ChooseCharacterRes → 落 BattleInfo → 进 BattleScene
///   → 弹加载界面 → 加载双方状态机 → 装配角色 → 双方复位 → 上报进度
///   → 等服务器下发起始帧 → 开打（Tick 里推血/豆/CD/倒计时，并判死亡）
///   → 有人死：记比分 → 换人 → 回加载界面 → 下一小局
///   → 某一方输满 2 个：上报战绩 → 回大厅
/// </summary>
public class BattleDataMgr
{
    private static readonly BattleDataMgr instance = new BattleDataMgr();
    public static BattleDataMgr Instance { get { return instance; } }
    private BattleDataMgr() { }
    // ==================== 可调参数 ====================
    /// <summary>加载界面最少停留几秒（资源早就好了也不许提前走）</summary>
    public static float MinLoadTime = 3f;
    /// <summary>等对手加载超过这么久，按掉线处理</summary>
    public static float WaitEnemyTimeout = 30f;
    /// <summary>左右出生点离中线多远（改这个就能调调试）；&lt;= 0 表示用场景里摆的位置</summary>
    public static float SpawnDistance = 6f;
    private const int BindTries = 30;          // 最多等几帧去绑场景里的 PlayerObject
    private const float LocalEnd = 0.9f;       // 进度条：本地加载占 0~0.9，等对手占 0.9~1
    // ==================== 静态标志 ====================
    private static bool battleEnded;
    private static bool exiting;
    // ==================== 运行时状态 ====================
    private PlayerObject leftPlayer;           // playerIndex 0
    private PlayerObject rightPlayer;          // playerIndex 1
    private Coroutine routine;
    private bool fighting;                     // 帧在跑，Tick 才推数据
    private bool aborted;                      // 对手掉线
    private int myLoss;                        // 整局比分（换人不清楚）
    private int enemyLoss;
    private bool leftLost;                     // 本小局这一边判过负没有
    private bool rightLost;
    private bool battleOver;
    private float localProgress;               // 本地加载 0~1
    private int enemyProgress;                 // 对手 0~100
    private int lastSentProgress = -1;
    // 上一次推给 UI 的值，变了才推
    private int lastLeftHp = -1, lastRightHp = -1;
    private int lastLeftChakra = -1, lastRightChakra = -1;
    // 复用数组，避免每帧 new
    private readonly CharacterData[] firstChars = new CharacterData[4];
    private readonly CharacterData[] switchChars = new CharacterData[2];
    // ==================== 入口（NetMgr / FrameSyncMgr 调） ====================
    public static void OnChooseCharacterRes(ChooseCharacterRes res) { instance.Enter(res); }
    public static void OnProgressNotify(LoadingProgressRes res) { instance.SetEnemyProgress(res); }
    public static void OnEnemyLeft(string reason) { instance.EnemyLeft(reason); }
    public static void Tick() { instance.TickImpl(); }
    public static void LoseRound(int loseIndex, string reason = null) { instance.Lose(loseIndex, reason); }

    // ==================== 开局 ====================
    private void Enter(ChooseCharacterRes res)
    {
        ResetAll();
        battleEnded = false;
        BattleInfo.Apply(res);
        UIManager.Instance.HidePanel<ChooseCharacterPanel>();
        if (!BattleInfo.IsReady)
        {
            Debug.LogError("[BattleDataMgr] 初始化失败：下发的角色名在 CharacterDatas.json 里找不到");
            TipPanel tip = UIManager.Instance.ShowPanel<TipPanel>();
            if (tip != null) tip.Show("角色数据缺失，请返回大厅重试");
            return;
        }
        LoadTables();
        UIManager.Instance.LoadScene("BattleScene");
        LoadingPanel lp = UIManager.Instance.ShowPanel<LoadingPanel>();
        PushDisplay(lp, true, 0f);
        StartRoutine(LoadRoutine(true, -1));
    }

    private static void LoadTables()
    {
        if (BinaryDataMgr.Instance.GetTable<CharacterActionContainer>() == null)
            BinaryDataMgr.Instance.LoadTable<CharacterActionContainer, CharacterAction>();
        if (BinaryDataMgr.Instance.GetTable<CharacterDmgContainer>() == null)
            BinaryDataMgr.Instance.LoadTable<CharacterDmgContainer, CharacterDmg>();
        BattleInfo.actionTable = BinaryDataMgr.Instance.GetTable<CharacterActionContainer>();
        BattleInfo.dmgTable = BinaryDataMgr.Instance.GetTable<CharacterDmgContainer>();
    }

    // ==================== 加载协程 ====================
    /// <param name="firstTime">true = 第一次进战斗（双方都要装）；false = 换人</param>
    /// <param name="switchedSide">换人的是哪一边：0 = 左，1 = 右，-1 = 第一次</param>
    private IEnumerator LoadRoutine(bool firstTime, int switchedSide)
    {
        LoadingPanel lp = UIManager.Instance.GetPanel<LoadingPanel>();
        if (lp == null) lp = UIManager.Instance.ShowPanel<LoadingPanel>();
        aborted = false;
        localProgress = 0f;
        enemyProgress = 0;
        lastSentProgress = -1;
        FrameSyncMgr.ClearPendingRoundStart();
        // ① 等场景真正激活，把两个 PlayerObject 绑上
        int tries = 0;
        while (!BindPlayers())
        {
            if (++tries > BindTries) { LogBindFailed(); yield break; }
            yield return null;
        }
        float startTime = Time.unscaledTime;
        bool loadLeft = firstTime || switchedSide == 0;
        bool loadRight = firstTime || switchedSide == 1;
        CharacterData leftInfo = BattleInfo.Current(0);
        CharacterData rightInfo = BattleInfo.Current(1);
        RuntimeAnimatorController leftCtrl = null, rightCtrl = null;
        // ② 状态机（和动画表/伤害表）——一次只处理一个角色
        if (loadLeft)
        {
            float to = loadRight ? 0.5f : 1f;
            yield return LoadStage(lp, firstTime, leftInfo, 0f, to, c => leftCtrl = c);
        }
        if (loadRight)
        {
            float from = loadLeft ? 0.5f : 0f;
            yield return LoadStage(lp, firstTime, rightInfo, from, 1f, c => rightCtrl = c);
        }
        if (aborted) yield break;
        // ③ 装配（左边永远是 playerIndex 0）
        if (loadLeft) leftPlayer.Apply(leftInfo, 0, leftCtrl);
        if (loadRight) rightPlayer.Apply(rightInfo, 1, rightCtrl);
        leftPlayer.Enemy = rightPlayer;
        rightPlayer.Enemy = leftPlayer;
        Debug.Log("[BattleDataMgr] 装配完成：我在" + (BattleInfo.IsLeftPlayer ? "左边" : "右边")
            + "（两个客户端看到的是同一幅画面，不镜像）");
        // ④ 血量 / 位置 / CD / 召唤物：按这一局的情况复位
        ResetRound(switchedSide);
        PushDisplay(lp, firstTime, LocalEnd);
        ReportProgress(100);
        // ⑤ 告诉服务端"我这边好了"，由它决定本轮从哪一帧开始
        if (NetMgr.Instance != null && NetMgr.Instance.Battle != null)
            NetMgr.Instance.Battle.Send(new RoundStartReq());
        float waited = 0f;
        while (!FrameSyncMgr.RoundStartReceived)
        {
            if (aborted) yield break;
            waited += Time.unscaledDeltaTime;
            PushDisplay(lp, firstTime, Mathf.Lerp(LocalEnd, 1f, enemyProgress / 100f));
            if (waited > WaitEnemyTimeout)
            {
                EnemyLeft("对手长时间没有响应");
                yield break;
            }
            yield return null;
        }
        if (aborted) yield break;
        // ⑥ 最少停留，避免一闪而过
        float remain = MinLoadTime - (Time.unscaledTime - startTime);
        if (remain > 0f) yield return new WaitForSecondsRealtime(remain);
        PushDisplay(lp, firstTime, 1f);
        yield return new WaitForSecondsRealtime(0.15f);
        if (aborted) yield break;
        if (FrameSyncMgr.Instance == null)
        {
            Debug.LogError("[BattleDataMgr] FrameSyncMgr 不存在，BattleScene 没加载起来？");
            yield break;
        }
        // ⑦ 开打
        FrameSyncMgr.Instance.StartBattle();
        BattlePanel bp = UIManager.Instance.ShowPanel<BattlePanel>();
        yield return null;                     // 等 BattlePanel.Start → Init 跑完再推数据
        if (bp != null)
        {
            SetHudPlayers(bp);
            lastLeftHp = lastRightHp = -1;
            lastLeftChakra = lastRightChakra = -1;
            PushHud(bp);
        }
        fighting = true;
        if (lp != null) lp.gameObject.SetActive(false);
        routine = null;
    }

    /// <summary>加载一个角色，把阶段进度换算成全局进度再推给界面</summary>
    private IEnumerator LoadStage(LoadingPanel lp, bool firstTime, CharacterData info,
                                  float from, float to,
                                  Action<RuntimeAnimatorController> onCtrl)
    {
        return LoadCharacter(info, onCtrl, p =>
        {
            localProgress = Mathf.Lerp(from, to, p);
            PushDisplay(lp, firstTime, localProgress * LocalEnd);
            ReportProgress(Mathf.RoundToInt(localProgress * 100f));
        });
    }

    /// <summary>状态机 + （表是整表加载，这里只给进度条一个节奏）</summary>
    private static IEnumerator LoadCharacter(CharacterData info,
                                             Action<RuntimeAnimatorController> onCtrl,
                                             Action<float> onProgress)
    {
        if (info == null)
        {
            if (onProgress != null) onProgress(1f);
            yield break;
        }
        RuntimeAnimatorController ctrl = LoadController(info.CharacterName);
        if (ctrl == null && info.CharacterName != "shouju1")
        {
            Debug.LogWarning("[BattleDataMgr] 没有 " + info.CharacterName + " 的状态机，先共用 shouju1");
            ctrl = LoadController("shouju1");
        }
        if (onCtrl != null) onCtrl(ctrl);
        if (onProgress != null) onProgress(0.3f);
        yield return null;
        if (onProgress != null) onProgress(1f);
    }

    private static RuntimeAnimatorController LoadController(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        RuntimeAnimatorController c = ABMgr.Instance().LoadRes<RuntimeAnimatorController>("animator", key);
        if (c == null) Debug.LogWarning("[BattleDataMgr] animator 包里没有 " + key);
        return c;
    }

    // ==================== 每帧：推数据 + 判死亡 ====================
    private void TickImpl()
    {
        if (!fighting || battleOver) return;
        if (leftPlayer == null || rightPlayer == null) return;
        if (FrameSyncMgr.Instance == null) return;
        BattlePanel bp = UIManager.Instance.GetPanel<BattlePanel>();
        if (bp == null) return;
        PushHud(bp);
        // 血量打空 → 判负（同一小局同一边只算一次，去重在 Lose 里）
        if (leftPlayer.Hp <= 0)
        {
            Lose(0, "血量归零");
            if (!fighting) return;
        }
        if (rightPlayer.Hp <= 0)
            Lose(1, "血量归零");
    }

    private void PushHud(BattlePanel bp)
    {
        if (leftPlayer != null && leftPlayer.Hp != lastLeftHp)
        {
            lastLeftHp = leftPlayer.Hp;
            bp.SetHp(0, lastLeftHp, leftPlayer.maxHp);
        }
        if (rightPlayer != null && rightPlayer.Hp != lastRightHp)
        {
            lastRightHp = rightPlayer.Hp;
            bp.SetHp(1, lastRightHp, rightPlayer.maxHp);
        }
        int lc = leftPlayer != null ? leftPlayer.chakraBeans : 0;
        if (lc != lastLeftChakra) { lastLeftChakra = lc; bp.SetChakra(0, lc); }
        int rc = rightPlayer != null ? rightPlayer.chakraBeans : 0;
        if (rc != lastRightChakra) { lastRightChakra = rc; bp.SetChakra(1, rc); }
        bp.SetTimeLeft(FrameSyncMgr.Instance != null ? FrameSyncMgr.Instance.RoundTimeLeft : 0f);
        // CD 只显示"我这边"的技能
        PlayerObject me = BattleInfo.IsLeftPlayer ? leftPlayer : rightPlayer;
        if (me == null) return;
        bp.SetCd(1, me.GetCdRatio(me.skill1ActionId));
        bp.SetCd(2, me.GetCdRatio(me.skill2ActionId));
        bp.SetCd(3, me.GetCdRatio(me.skill3ActionId));
        bp.SetCd(4, me.SubstituteCdRatio);
    }

    private void SetHudPlayers(BattlePanel bp)
    {
        bp.SetPlayer(0,
            leftPlayer != null ? leftPlayer.Info : null,
            BattleInfo.NameOf(0));
        bp.SetPlayer(1,
            rightPlayer != null ? rightPlayer.Info : null,
            BattleInfo.NameOf(1));
    }

    // ==================== 判负 / 换人 / 小局 ====================
    private void Lose(int loseIndex, string reason)
    {
        if (battleOver || battleEnded) return;
        if (loseIndex == 0)
        {
            if (leftLost) return;
            leftLost = true;
        }
        else if (loseIndex == 1)
        {
            if (rightLost) return;
            rightLost = true;
        }
        else return;
        bool mine = (BattleInfo.PlayerIndex == loseIndex);
        if (mine) myLoss++;
        else enemyLoss++;
        Debug.Log("[BattleDataMgr] " + (mine ? "我方" : "对面") + "输掉本小局（"
            + (string.IsNullOrEmpty(reason) ? "血量归零" : reason) + "），比分 " + myLoss + " : " + enemyLoss);
        // 输满 2 个 = 整局结束
        if (myLoss >= 2 || enemyLoss >= 2)
        {
            FinishBattle();
            return;
        }
        // 换人 → 停帧 → 重新加载（复位在 LoadRoutine 里统一做）
        if (!BattleInfo.SwitchTo(loseIndex, 1))
            Debug.LogWarning("[BattleDataMgr] 换人失败：这一边已经没有替补了");
        fighting = false;
        if (FrameSyncMgr.Instance != null) FrameSyncMgr.Instance.StopBattle();
        StartRoutine(LoadRoutine(false, loseIndex));
    }

    // ==================== 小局复位 ====================
    /// <summary>
    /// 每一小局开始前调一次：
    ///   血量   —— 只有「换上场」的那一边回满，赢的一边保留残血
    ///   位置   —— 双方都回出生点
    ///   CD     —— 双方都清空（ResetBothCd）
    ///   查克拉 —— 故意不动：整局保留，不管输赢
    /// </summary>
    /// <param name="switchedSide">换人的是哪一边：0 = 左，1 = 右，-1 = 第一次进战斗（双方都是满血）</param>
    private void ResetRound(int switchedSide)
    {
        // ① 血量：第一次双方都满血；换人只回满换上场的那一边
        if (switchedSide < 0 || switchedSide == 0) ResetHp(leftPlayer);
        if (switchedSide < 0 || switchedSide == 1) ResetHp(rightPlayer);
        // ② 位置 / 朝向 / 状态：双方复位
        if (leftPlayer != null) { leftPlayer.ResetPosition(); leftPlayer.ResetToIdle(); }
        if (rightPlayer != null) { rightPlayer.ResetPosition(); rightPlayer.ResetToIdle(); }
        if (SpawnDistance > 0f)
        {
            SetSpawn(leftPlayer, -SpawnDistance, 1f);
            SetSpawn(rightPlayer, SpawnDistance, -1f);
        }
        // ③ CD：双方每小局清一次（技能 + 替身）
        ResetBothCdImpl();
        // ④ 召唤物清场
        if (FrameSyncMgr.Instance != null) FrameSyncMgr.Instance.ClearSpawns();

        // ⑤ 查克拉豆：整局保留，输赢都不重置；只有第一次进战斗才发初始豆
        if (switchedSide < 0)
        {
            if (leftPlayer != null) leftPlayer.chakraBeans = BattleInfo.StartChakra;
            if (rightPlayer != null) rightPlayer.chakraBeans = BattleInfo.StartChakra;
        }

        leftLost = false;
        rightLost = false;
        lastLeftHp = lastRightHp = -1;
        lastLeftChakra = lastRightChakra = -1;
    }

    /// <summary>双方技能 CD（含替身 CD）全部清空 —— 每一小局开始前调一次</summary>
    public static void ResetBothCd() { instance.ResetBothCdImpl(); }

    private void ResetBothCdImpl()
    {
        if (leftPlayer != null) leftPlayer.ResetAllCd();
        if (rightPlayer != null) rightPlayer.ResetAllCd();
    }

    private static void ResetHp(PlayerObject p)
    {
        if (p == null) return;
        p.ResetHp();          // 回满血 + 回 Idle（ResetHp 里已经 ResetToIdle 了）
    }

    private static void SetSpawn(PlayerObject p, float x, float facing)
    {
        if (p == null) return;
        p.transform.position = new Vector3(x, p.groundY, p.transform.position.z);
        p.SetFacing(facing);
    }

    private void FinishBattle()
    {
        battleOver = true;
        fighting = false;
        if (FrameSyncMgr.Instance != null) FrameSyncMgr.Instance.StopBattle();
        if (leftPlayer != null) leftPlayer.inputSource = null;
        if (rightPlayer != null) rightPlayer.inputSource = null;
        EndBattle(myLoss < 2);          // 我只输了 0/1 个 = 我赢
    }

    // ==================== 加载进度 ====================
    private void SetEnemyProgress(LoadingProgressRes res)
    {
        if (res == null) return;
        enemyProgress = BattleInfo.IsLeftPlayer ? res.rightProgress : res.leftProgress;
    }

    /// <summary>每 5% 发一次，避免刷包</summary>
    private void ReportProgress(int percent)
    {
        if (percent == lastSentProgress) return;
        if (percent < 100 && lastSentProgress >= 0 && percent - lastSentProgress < 5) return;
        lastSentProgress = percent;
        if (NetMgr.Instance == null || NetMgr.Instance.Battle == null) return;
        NetMgr.Instance.Battle.Send(new LoadingProgressReq { progress = percent });
    }

    /// <summary>把要显示的角色和进度推给加载界面（逻辑层决定显示谁，界面只管画）</summary>
    private void PushDisplay(LoadingPanel lp, bool firstTime, float value)
    {
        if (lp == null) return;
        value = Mathf.Clamp01(value);
        if (firstTime)
        {
           // 固定顺序：左首发、左替补、右首发、右替补 —— 两边客户端完全一样
            firstChars[0] = BattleInfo.First(0);
            firstChars[1] = BattleInfo.Second(0);
            firstChars[2] = BattleInfo.First(1);
            firstChars[3] = BattleInfo.Second(1);
            lp.ShowFirstTime(firstChars, value);
        }
        else
        {
            // 换人：只显示左右现在场上的两个
            switchChars[0] = BattleInfo.Current(0);
            switchChars[1] = BattleInfo.Current(1);
            lp.ShowSwitch(switchChars, value);
        }
    }


    // ==================== 对手掉线 / 回大厅 ====================
    private void EnemyLeft(string reason)
    {
        if (exiting) return;
        // 正常打完那局、已经回大厅了，就别再弹一次
        if (SceneManager.GetActiveScene().name != "BattleScene") return;
        if (battleEnded) return;
        exiting = true;
        battleEnded = true;              // 防止死亡判定再发一次结算
        aborted = true;
        fighting = false;
        Debug.LogWarning("[BattleDataMgr] 对手掉线：" + reason);
        StopRoutine();
        if (FrameSyncMgr.Instance != null) FrameSyncMgr.Instance.StopBattle();
        TipPanel tip = UIManager.Instance.ShowPanel<TipPanel>();
        if (tip != null)
        {
            tip.Show("对手已掉线，战斗结束",
                () =>
                {
                    if (NetMgr.Instance != null)
                        NetMgr.Instance.StartCoroutine(BackToLogin(0f));
                });
        }
        else
        {
            // 极端情况：提示面板都没起来，别把玩家永远卡在战斗场景里
            Debug.LogError("[BattleDataMgr] TipPanel 没创建成功，直接回大厅");
            if (NetMgr.Instance != null)
                NetMgr.Instance.StartCoroutine(BackToLogin(0f));
        }
    }

    /// <summary>回游戏大厅（点“确定”之后调）</summary>
    private static IEnumerator BackToLogin(float wait)
    {
        yield return new WaitForSecondsRealtime(wait);
        UIManager.Instance.HidePanel<BattlePanel>();
        UIManager.Instance.HidePanel<LoadingPanel>();
        if (NetMgr.Instance != null) NetMgr.Instance.Battle.Close();
        BattleInfo.Clear();
        instance.ResetAll();
        battleEnded = false;
        exiting = false;
        SceneManager.LoadScene("LoginScene");
        yield return null;
        UIManager.Instance.ShowPanel<GameLobbyPanel>();
    }

    // ==================== 战斗结束 ====================
    /// <summary>
    /// 某一方最后一个角色死了 → 这里收尾：
    /// 1) 把双方用户名 / 角色 / 输赢发给大厅服（只有服务器碰数据库）
    /// 2) 等 3 秒回 LoginScene
    /// </summary>
    public static void EndBattle(bool iWin)
    {
        if (battleEnded) return;
        battleEnded = true;
        if (exiting) return;
         int me = BattleInfo.PlayerIndex;
        int enemy = 1 - me;

        // 上报的是"这一局带的两个角色"，不是"现在场上那个"
        string myChars = Name(BattleInfo.First(me)) + "," + Name(BattleInfo.Second(me));
        string enemyChars = Name(BattleInfo.First(enemy)) + "," + Name(BattleInfo.Second(enemy));
        BattleResultReq req = new BattleResultReq
        {
            battleId = BattleInfo.RoomId + "_" + BattleInfo.RandomSeed,
            myName = GameData.UserName,
            myCharacter1 = Name(BattleInfo.First(me)),
            myCharacter2 = Name(BattleInfo.Second(me)),
            enemyName = GameData.EnemyName,
            enemyCharacter1 = Name(BattleInfo.First(enemy)),
            enemyCharacter2 = Name(BattleInfo.Second(enemy)),
            win = iWin ? 1 : 0
        };
        Debug.Log("[BattleDataMgr] 战斗结束：" + (iWin ? "胜利" : "失败")
            + "｜" + req.myName + "(" + myChars + ") vs " + req.enemyName + "(" + enemyChars + ")");
        NetMgr.Instance.Lobby.Send(req);          // 发给大厅服，不直连数据库
        NetMgr.Instance.StartCoroutine(BackToLogin(3f));
    }

    private static string Name(CharacterData d)
    {
        return d != null ? d.CharacterName : "";
    }

    // ==================== 小工具 ====================
    private bool BindPlayers()
    {
        // 场景里的 BattleCamera 拖了左右两个角色，优先用它，最不容易搞错
        BattleCamera cam = UnityEngine.Object.FindObjectOfType<BattleCamera>(true);
        if (cam != null && cam.leftPlayer != null && cam.rightPlayer != null)
        {
            leftPlayer = cam.leftPlayer;
            rightPlayer = cam.rightPlayer;
            return true;
        }
        // 兜底：按 X 排，X 一样再按名字（Player1 在左）
        PlayerObject[] all = UnityEngine.Object.FindObjectsOfType<PlayerObject>(true);
        if (all.Length < 2) return false;
        Array.Sort(all, (a, b) =>
        {
            int c = a.transform.position.x.CompareTo(b.transform.position.x);
            return c != 0 ? c : string.CompareOrdinal(a.name, b.name);
        });
        if (all[0] == null || all[1] == null) return false;
        leftPlayer = all[0];
        rightPlayer = all[1];
        return true;
    }

    private void LogBindFailed()
    {
        Scene sc = SceneManager.GetActiveScene();
        string roots = "";
        foreach (GameObject go in sc.GetRootGameObjects())
            roots += go.name + "(active=" + go.activeSelf + ") ";
        Debug.LogError("[BattleDataMgr] 等了 " + BindTries + " 帧还是找不到两个 PlayerObject。"
            + "当前场景=" + sc.name + " 根对象=" + roots);
    }

    private void StartRoutine(IEnumerator e)
    {
        StopRoutine();
        if (NetMgr.Instance == null)
        {
            Debug.LogError("[BattleDataMgr] NetMgr 不存在，协程起不来");
            return;
        }
        routine = NetMgr.Instance.StartCoroutine(e);
    }

    private void StopRoutine()
    {
        if (routine == null) return;
        if (NetMgr.Instance != null) NetMgr.Instance.StopCoroutine(routine);
        routine = null;
    }

    private void ResetAll()
    {
        StopRoutine();
        fighting = false;
        aborted = false;
        battleOver = false;
        leftPlayer = null;
        rightPlayer = null;
        myLoss = 0;
        enemyLoss = 0;
        leftLost = false;
        rightLost = false;
        localProgress = 0f;
        enemyProgress = 0;
        lastSentProgress = -1;
        lastLeftHp = lastRightHp = -1;
        lastLeftChakra = lastRightChakra = -1;
    }
}