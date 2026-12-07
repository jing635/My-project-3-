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

    public static void OnChooseCharacterRes(ChooseCharacterRes res)
    {
        Debug.Log("[BattleDataMgr] 收到开局数据：房间 " + res.roomId + " playerIndex=" + res.playerIndex);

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
}