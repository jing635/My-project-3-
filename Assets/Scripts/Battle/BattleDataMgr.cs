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
    public static void OnChooseCharacterRes(ChooseCharacterRes res)
    {
        Debug.Log("[BattleDataMgr] 收到开局数据：房间 " + res.roomId + " playerIndex=" + res.playerIndex);

        battleEnded = false;                 // 新一局，清掉上一局的标志

        // 1. 初始化 BattleInfo
        BattleInfo.Apply(res);

        // 2. 关掉选人 / 匹配界面（它们在大厅 Canvas 上，DontDestroyOnLoad）
        UIManager.Instance.HidePanel<ChooseCharacterPanel>();


        if (!BattleInfo.IsReady)
        {
            Debug.LogError("[BattleDataMgr] 初始化失败：下发的角色名在 CharacterDatas.json 里找不到");
            TipPanel tip = UIManager.Instance.ShowPanel<TipPanel>();
            if (tip != null) tip.Show("角色数据缺失，请返回大厅重试");
            return;
        }

        // 3. 进战斗场景；LoadingPanel 是场景里的物体，进来就自己开始第一次加载
        SceneManager.LoadScene("BattleScene");
        BinaryDataMgr.Instance.LoadTable<CharacterActionContainer, CharacterAction>();  
        BinaryDataMgr.Instance.LoadTable<CharacterDmgContainer, CharacterDmg>();

        BattleInfo.actionTable = BinaryDataMgr.Instance.GetTable<CharacterActionContainer>();
        BattleInfo.dmgTable = BinaryDataMgr.Instance.GetTable<CharacterDmgContainer>();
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

        string myChars = Name(BattleInfo.MyTeam[0]) + "," + Name(BattleInfo.MyTeam[1]);
        string enemyChars = Name(BattleInfo.EnemyTeam[0]) + "," + Name(BattleInfo.EnemyTeam[1]);

        BattleResultReq req = new BattleResultReq
        {
            battleId = BattleInfo.RoomId + "_" + BattleInfo.RandomSeed,
            myName = GameData.UserName,
            myCharacter1 = Name(BattleInfo.MyTeam[0]),
            myCharacter2 = Name(BattleInfo.MyTeam[1]),
            enemyName = GameData.EnemyName,
            enemyCharacter1 = Name(BattleInfo.EnemyTeam[0]),
            enemyCharacter2 = Name(BattleInfo.EnemyTeam[1]),
            win = iWin ? 1 : 0
        };

        Debug.Log("[BattleDataMgr] 战斗结束：" + (iWin ? "胜利" : "失败")
            + "｜" + req.myName + "(" + myChars + ") vs " + req.enemyName + "(" + enemyChars + ")");

        NetMgr.Instance.Lobby.Send(req);          // 发给大厅服，不直连数据库
        NetMgr.Instance.StartCoroutine(BackToLogin(3f));
    }

    private static IEnumerator BackToLogin(float wait)
    {
        yield return new WaitForSecondsRealtime(wait);

        if (NetMgr.Instance != null)
            NetMgr.Instance.Battle.Close();        // 战斗服那条连接用完就断

        BattleInfo.Clear();
        battleEnded = false;

        SceneManager.LoadScene("LoginScene");
    }

    private static string Name(CharacterData d)
    {
        return d != null ? d.CharacterName : "";
    }
}