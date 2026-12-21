using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 战斗加载界面。挂在 BattleScene 的 Canvas 下，所有引用在 Inspector 里拖。
///
/// 两种模式：
///   第一次（进场景）：显示我方 2 个 + 敌方 2 个，共 4 个；
///   换人后（有人死）：只显示「双方上场」2 个。
/// 两种模式都只加载 2 个角色（双方上场那两个）的状态机 + 动画表 + 伤害表。
/// </summary>
public class LoadingPanel : BasePanel
{
    public TextMeshProUGUI User1NameText;
    public TextMeshProUGUI User2NameText;
    [Header("4 个头像位：0/1 我方，2/3 敌方（拖场景里的物体）")]
    public GameObject[] slots = new GameObject[4];
    public Image[] portraits = new Image[4];
    public TextMeshProUGUI[] names = new TextMeshProUGUI[4];

    [Header("进度（拖）")]
    public Slider progress;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI tipText;

    [Header("体验")]
    [Tooltip("加载界面最少停留多少秒（资源早就好了也不许提前走）")]
    public float minLoadTime = 3f;

    // 场景里的两个 player：运行时找，不再在 Inspector 拖
    private PlayerObject leftPlayer;
    private PlayerObject rightPlayer;

    private bool switchMine; 


    // ---- 进度同步 ----
    private bool localLoaded;          // 我这边的资源装完了
    private bool enemyLoaded;          // 对手装完了
    private int enemyProgress;         // 对手的进度 0~100
    private int lastSentProgress = -1;


    private bool BindPlayers()
    {
        PlayerObject[] all = FindObjectsOfType<PlayerObject>(true);

        if (all.Length < 2) return false;

        System.Array.Sort(all, (a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        leftPlayer = all[0];
        rightPlayer = all[1];
        return true;
    }

    /// <summary>NetMgr 收到 314 时调这里</summary>
    public static void OnProgressNotify(LoadingProgressRes res)
    {
        if (res == null) return;

        LoadingPanel p = UIManager.Instance.GetPanel<LoadingPanel>();
        if (p == null) return;

        p.ApplyEnemyProgress(res);
    }

    private void ApplyEnemyProgress(LoadingProgressRes res)
    {
        enemyProgress = BattleInfo.IsLeftPlayer ? res.rightProgress : res.leftProgress;
        enemyLoaded = enemyProgress >= 100;

        if (localLoaded && !enemyLoaded && tipText != null)
            tipText.text = "等待对手加载… " + enemyProgress + "%";
    }

    public override void Init()
    {
    }

    // ==================== 两种显示模式 ====================
    public void ShowFirstTime()
    {
        gameObject.SetActive(true);

        transform.SetAsLastSibling(); 

        BattleUserInfo me = BattleInfo.MyUser;
        BattleUserInfo enemy = BattleInfo.EnemyUser;

        SetSlot(0, me.First, true);
        SetSlot(1, me.Second, true);
        SetSlot(2, enemy.First, false);
        SetSlot(3, enemy.Second, false);


        BindUserNames();

        Restart(true);
    }

    /// <summary>加载界面左右两边的用户名：左边是我，右边是对手</summary>
    private void BindUserNames()
    {
        if (User1NameText != null)
            User1NameText.text = string.IsNullOrEmpty(GameData.UserName) ? "我" : GameData.UserName;

        if (User2NameText != null)
            User2NameText.text = string.IsNullOrEmpty(GameData.EnemyName) ? "对手" : GameData.EnemyName;
    }

     public void ShowSwitch(bool mine)   // ← 参数加进来
    {
        switchMine = mine;
        gameObject.SetActive(true);

        transform.SetAsLastSibling(); 

        SetSlot(0, null, true);
        SetSlot(1, MineCurrent, true);
        SetSlot(2, EnemyCurrent, false);
        SetSlot(3, null, false);

        BindUserNames();   

        Restart(false);
    }

    private static CharacterData MineCurrent
    {
        get
        {
            BattleUserInfo me = BattleInfo.MyUser;
            return me.Current != null ? me.Current : me.First;
        }
    }

    private static CharacterData EnemyCurrent
    {
        get
        {
            BattleUserInfo enemy = BattleInfo.EnemyUser;
            return enemy.Current != null ? enemy.Current : enemy.First;
        }
    }

    private void Restart(bool firstTime)
    {
        StopAllCoroutines();

        localLoaded = false;
        enemyLoaded = false;
        enemyProgress = 0;
        lastSentProgress = -1;
        aborted = false;  

        StartCoroutine(LoadRoutine(firstTime));

        // 主动报一次 0：顺便让服务器把"对手当前的进度"回推给我，
        // 避免对手早就加载完(100)但我这边重启后收不到它的通知
        ReportProgress(0);

        FrameSyncMgr.ClearPendingRoundStart();   // 防止上一轮的 notify 残留
    }

    private bool aborted;        // 对手掉线，别进战斗了

    /// <summary>对手掉线时由 BattleDataMgr 调，打断等待</summary>
    /// <summary>对手掉线时由 BattleDataMgr 调，打断等待</summary>
    public static void NotifyEnemyLeft()
    {
        LoadingPanel p = UIManager.Instance.GetPanel<LoadingPanel>();
        if (p == null) return;

        p.aborted = true;
        p.enemyLoaded = true;      // 让 while 循环立刻退出
    }


    // ==================== 协程：只加载双方上场两个 ====================
    private IEnumerator LoadRoutine(bool firstTime)
    {
            // ① 等场景真正激活再把两个 PlayerObject 绑上（最多等 30 帧）
        int tries = 0;
        while ((leftPlayer == null || rightPlayer == null) && tries < 30)
        {
            if (BindPlayers()) break;
            tries++;
            yield return null;
        }

        // ② 还是找不到：打清楚日志，然后停在这，不要往下走
        if (leftPlayer == null || rightPlayer == null)
        {
            UnityEngine.SceneManagement.Scene sc =
                UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            string roots = "";
            foreach (GameObject go in sc.GetRootGameObjects())
                roots += go.name + "(active=" + go.activeSelf + ") ";

            Debug.LogError("[LoadingPanel] 等了 " + tries + " 帧还是找不到两个 PlayerObject。"
                + "当前场景=" + sc.name + " 根对象=" + roots);

            if (tipText != null) tipText.text = "战斗场景加载失败";
            if (progressText != null) progressText.text = "";
            yield break;                       // ← 关键：别继续，否则下面必然空引用
        }

        float startTime = Time.unscaledTime;

        CharacterData mine = firstTime ? BattleInfo.MyUser.First : MineCurrent;
        CharacterData theirs = firstTime ? BattleInfo.EnemyUser.First : EnemyCurrent;

        // 画面两边一致：playerIndex 0 的人在左边，1 的人在右边
        CharacterData leftInfo = BattleInfo.IsLeftPlayer ? mine : theirs;
        CharacterData rightInfo = BattleInfo.IsLeftPlayer ? theirs : mine;

        
        RuntimeAnimatorController leftCtrl = null, rightCtrl = null;

        SetProgress(0.05f, "加载 " + leftInfo.CharacterName + " …");
        yield return LoadChara(leftInfo,
            c => leftCtrl = c,
            p => SetProgress(Mathf.Lerp(0.05f, 0.5f, p), "加载 " + leftInfo.CharacterName + " 的动画/伤害表…"));

        SetProgress(0.5f, "加载 " + rightInfo.CharacterName + " …");
        yield return LoadChara(rightInfo,
            c => rightCtrl = c,
            p => SetProgress(Mathf.Lerp(0.5f, 0.95f, p), "加载 " + rightInfo.CharacterName + " 的动画/伤害表…"));

        // 贴到两个 player 上（左边永远是 playerIndex 0）
        if (firstTime)
        {
            leftPlayer.Apply(leftInfo, 0, leftCtrl);
            rightPlayer.Apply(rightInfo, 1, rightCtrl);
        }
        else
        {
            // 只重装"换人"的那一边：另一边重新 Apply 会把血和 CD 全刷满
            bool leftChanged = (switchMine && BattleInfo.IsLeftPlayer) || (!switchMine && !BattleInfo.IsLeftPlayer);

            if (leftChanged) leftPlayer.Apply(leftInfo, 0, leftCtrl);
            else rightPlayer.Apply(rightInfo, 1, rightCtrl);
        }

        leftPlayer.Enemy = rightPlayer;      
        rightPlayer.Enemy = leftPlayer;


        Debug.Log("[LoadingPanel] 装配完成：我在" + (BattleInfo.IsLeftPlayer ? "左边" : "右边")
            + "（两个客户端看到的是同一幅画面，不镜像）");

        localLoaded = true;
        SetProgress(1f, "等待对手加载…");
        ReportProgress(100);

        // 告诉服务端"我这边好了"，由它决定本轮从哪一帧开始
        if (NetMgr.Instance != null && NetMgr.Instance.Battle != null)
            NetMgr.Instance.Battle.Send(new RoundStartReq());

        float waited = 0f;
        while (!FrameSyncMgr.RoundStartReceived)
        {
            if (aborted) yield break;

            waited += Time.unscaledDeltaTime;
            if (tipText != null) tipText.text = "等待对手加载… " + enemyProgress + "%";

            if (waited > 30f)
            {
                Debug.LogWarning("[LoadingPanel] 等开始帧超过 30 秒，按掉线处理");
                BattleDataMgr.OnEnemyLeft("对手长时间没有响应");
                yield break;
            }
            yield return null;
        }

        if (aborted) yield break;
        // ===== 最少停留 minLoadTime 秒，避免一闪而过 =====
        float remain = minLoadTime - (Time.unscaledTime - startTime);
        if (remain > 0f)
            yield return new WaitForSecondsRealtime(remain);

        SetProgress(1f, "进入战斗");

        yield return new WaitForSecondsRealtime(0.15f);

        if (FrameSyncMgr.Instance == null)
        {
            Debug.LogError("[LoadingPanel] FrameSyncMgr 不存在，BattleScene 没加载起来？");
            yield break;
        }
        FrameSyncMgr.Instance.StartBattle();

        // 第一次进战斗才创建（换人时 ShowPanel 直接返回已有的那个）
        BattlePanel bp = UIManager.Instance.ShowPanel<BattlePanel>();
        if (bp != null) bp.Refresh();

        // 加载界面只失活，不销毁，下次换人还要用
        gameObject.SetActive(false);
    }

    /// <summary>加载一个角色：状态机 + 动画表 + 伤害表（一次只处理一个角色）</summary>
    private IEnumerator LoadChara(CharacterData info,
                                 System.Action<RuntimeAnimatorController> onCtrl,
                                 System.Action<float> onProgress)
    {
        if (info == null)
        {
            if (onProgress != null) onProgress(1f);
            yield break;
        }

        // ---- 状态机 ----
        RuntimeAnimatorController ctrl = LoadControllerByKey(info.CharacterName);
        if (ctrl == null && info.CharacterName != "shouju1")
        {
            Debug.LogWarning("[LoadingPanel] 没有 " + info.CharacterName + " 的状态机，先共用 shouju1");
            ctrl = LoadControllerByKey("shouju1");
        }
        if (onCtrl != null) onCtrl(ctrl);
        if (onProgress != null) onProgress(0.3f);
        yield return null;
   
    }

    // ==================== 资源 / 表 ====================
    private static RuntimeAnimatorController LoadControllerByKey(string key)
    {
        // 走 AB 包：Assets/ABRes/animator/{key}.controller
        var c = ABMgr.Instance().LoadRes<RuntimeAnimatorController>("animator", key);
        if (c == null) Debug.LogWarning("[LoadingPanel] animator 包里没有 " + key);
        return c;
    }


    // ==================== 小工具 ====================
    private void SetSlot(int i, CharacterData data, bool mine)
    {
        if (i < 0 || i >= slots.Length) return;

        if (slots[i] != null) slots[i].SetActive(data != null);
        if (data == null) return;

        if (portraits != null && i < portraits.Length && portraits[i] != null)
        {
            Sprite sprite = LoadSprite(data.CharacterImage);
            if (sprite != null) portraits[i].sprite = sprite;
        }

        if (names != null && i < names.Length && names[i] != null)
            names[i].text = data.CharacterName;
    }

    private void SetProgress(float value, string tip)
    {
        value = Mathf.Clamp01(value);
        if (progress != null) progress.value = value;
        if (progressText != null) progressText.text = Mathf.RoundToInt(value * 100f) + "%";
        if (tipText != null) tipText.text = tip;

        ReportProgress(Mathf.RoundToInt(value * 100f));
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

    private static Sprite LoadSprite(string resName)
    {
        if (string.IsNullOrEmpty(resName)) return null;
        try { return ABMgr.Instance().LoadRes<Sprite>("character", resName); }
        catch { return null; }
    }
}