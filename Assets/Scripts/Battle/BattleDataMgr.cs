using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 战斗服消息的唯一入口（NetMgr.Awake 里订阅）。
/// 收到开局数据 → 初始化 BattleInfo → 直接进战斗场景。
/// 后面的「加载状态机 / 表」交给场景里的 LoadingPanel 做（它的引用都是拖的）。
/// </summary>
public  class BattleDataMgr
{
    private static BattleDataMgr instance = new BattleDataMgr();
    public static BattleDataMgr Instance => instance;
    private BattleDataMgr() { }
    private static bool battleEnded;
    private static bool exiting;

    public static void OnChooseCharacterRes(ChooseCharacterRes res)
    {
        battleEnded = false;                 // 新一局，清掉上一局的标志

        BattleInfo.Apply(res);

        UIManager.Instance.HidePanel<ChooseCharacterPanel>();

        if (!BattleInfo.IsReady)
        {
            Debug.LogError("[BattleDataMgr] 初始化失败：下发的角色名在 CharacterDatas.json 里找不到");
            TipPanel tip = UIManager.Instance.ShowPanel<TipPanel>();
            if (tip != null) tip.Show("角色数据缺失，请返回大厅重试");
            return;
        }

        if (BinaryDataMgr.Instance.GetTable<CharacterActionContainer>() == null)
            BinaryDataMgr.Instance.LoadTable<CharacterActionContainer, CharacterAction>();
            
        if (BinaryDataMgr.Instance.GetTable<CharacterDmgContainer>() == null)
            BinaryDataMgr.Instance.LoadTable<CharacterDmgContainer, CharacterDmg>();

        BattleInfo.actionTable = BinaryDataMgr.Instance.GetTable<CharacterActionContainer>();
        BattleInfo.dmgTable = BinaryDataMgr.Instance.GetTable<CharacterDmgContainer>();

        UIManager.Instance.LoadScene("BattleScene");
        LoadingPanel lp = UIManager.Instance.ShowPanel<LoadingPanel>();
        if (lp != null) lp.ShowFirstTime();
    }

     /// <summary>
    /// 对手掉线：加载阶段和战斗阶段都走这里。
    /// 服务端 LeaveRoom 里发的 EnemyLeftNotify 会调过来。
    /// </summary>
    public static void OnEnemyLeft(string reason)
    {
        if (exiting) return;

        // 正常打完那局、已经回大厅了，就别再弹一次
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "BattleScene") return;
        if (battleEnded) return;

        exiting = true;
        battleEnded = true;              // 防止死亡判定再发一次结算

        Debug.LogWarning("[BattleDataMgr] 对手掉线：" + reason);

        // 1) 停帧
        if (FrameSyncMgr.Instance != null) FrameSyncMgr.Instance.StopBattle();

        // 2) 叫醒正在等对手的加载界面（不然它会一直卡在等 100%）
        LoadingPanel.NotifyEnemyLeft();

        // 3) 提示，等玩家点确定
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

        BattleUserInfo me = BattleInfo.MyUser;
        BattleUserInfo enemy = BattleInfo.EnemyUser;

        // 上报的是"这一局带的两个角色"，不是"现在场上那个"
        string myChars = Name(me.First) + "," + Name(me.Second);
        string enemyChars = Name(enemy.First) + "," + Name(enemy.Second);

        BattleResultReq req = new BattleResultReq
        {
            battleId = BattleInfo.RoomId + "_" + BattleInfo.RandomSeed,
            myName = GameData.UserName,
            myCharacter1 = Name(me.First),
            myCharacter2 = Name(me.Second),

            enemyName = GameData.EnemyName,
            enemyCharacter1 = Name(enemy.First),
            enemyCharacter2 = Name(enemy.Second),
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
}