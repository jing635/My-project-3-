using System;
using UnityEngine;

public class NetMgr : MonoBehaviour
{
    public static NetMgr Instance;

    // 大厅服：登录、设置、角色、匹配
    public NetConnection Lobby { get; private set; }

    // 战斗服：帧同步
    public NetConnection Battle { get; private set; }

    private void Awake()
    {
        Instance = this;
        Lobby = new NetConnection("大厅服");
        Battle = new NetConnection("战斗服");
        DontDestroyOnLoad(gameObject);

          // 开局数据只有一个入口：收到就交给 BattleDataMgr（落 BattleInfo → 弹加载界面）
        // 必须在发请求之前订阅，否则服务器的回包会被 NetConnection 直接丢掉（日志：没注册处理函数的消息号 306）
        Battle.On<ChooseCharacterRes>(BattleDataMgr.OnChooseCharacterRes);

        // 302 顺手处理一下，免得出“未知消息号”的警告
        Battle.On<JoinBattleRes>(res => Debug.Log("[战斗服] " + res.message + "（code=" + res.code + "）"));
        Lobby.On<BattleResultRes>(res =>
        {
            Debug.Log("[战绩] " + res.message + "（code=" + res.code + "），共 " + res.records.Count + " 条");

            // 服务器是权威数据，直接替换
            if (res.records != null && res.records.Count > 0)
                GameData.BattleRecords = res.records;
        });
        Battle.On<FrameDataNotify>(FrameSyncMgr.OnFrameData);
        Battle.On<RoundStartNotify>(FrameSyncMgr.OnRoundStart);
        Battle.On<LoadingProgressRes>(BattleDataMgr.OnProgressNotify);
        Battle.On<EnemyLeftNotify>(res => BattleDataMgr.OnEnemyLeft(res.reason));
    }

    private void Update()
    {
        Lobby.Update();
        Battle.Update();

        // 战斗逻辑只有一个驱动点：推 HUD 数值 + 判死亡
        BattleDataMgr.Tick();
    }

    private void OnDestroy()
    {
        Lobby.Close();
        Battle.Close();
    }

    // ===== 下面是给旧代码用的快捷入口，默认都走大厅服 =====
    public bool IsConnected { get { return Lobby.IsConnected; } }
    public bool Connect(string ip, int port) { return Lobby.Connect(ip, port); }
    public void Send(BaseMsg msg) { Lobby.Send(msg); }
    public void On<T>(Action<T> callback) where T : BaseMsg, new() { Lobby.On(callback); }
    public void Off<T>() where T : BaseMsg, new() { Lobby.Off<T>(); }
    public void Close() { Lobby.Close(); }
}