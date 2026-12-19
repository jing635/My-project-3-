using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 帧驱动（Stage B）：帧号完全由服务器发来的 FrameDataNotify 决定。
/// 客户端只负责"上报下一帧想怎么按"，不再自己攒时间。
/// </summary>
public class FrameSyncMgr : MonoBehaviour
{
    private static FrameSyncMgr instance;
    public static FrameSyncMgr Instance => instance;

    public readonly List<RoleObject> Roles = new List<RoleObject>();

    private bool running;
    private int lastSentFrame;
    private readonly Dictionary<int, FrameDataNotify> received = new Dictionary<int, FrameDataNotify>();

    // 服务端下发的本轮起始帧；-1 = 还没收到
    private static int pendingStartFrame = -1;

    public static bool RoundStartReceived { get { return pendingStartFrame > 0; } }
    public static void ClearPendingRoundStart() { pendingStartFrame = -1; }

    /// <summary>NetMgr 收到 316 时调（必须是 static，NetMgr 常驻）</summary>
    public static void OnRoundStart(RoundStartNotify msg)
    {
        if (msg == null || msg.frame <= 0) return;
        pendingStartFrame = msg.frame;
        Debug.Log("[FrameSync] 收到本轮起始帧 " + msg.frame);
    }   

    [Header("决斗场")]
    public float roundTime = 60f;              // 每一小局多少秒

    public int RoundStartFrame { get; private set; }
    public bool RoundOver { get; private set; }

    /// <summary>本小局还剩几秒（帧号算，两边一致）</summary>
    public float RoundTimeLeft
    {
        get
        {
            float used = (SimTime.Frame - RoundStartFrame) / (float)SimTime.FPS;
            return Mathf.Clamp(roundTime - used, 0f, roundTime);
        }
    }

    [Header("召唤物模板（场景里放 inactive 的，按名字取）")]
    public List<SpawnObject> spawnTemplates = new List<SpawnObject>();

    public readonly List<SpawnObject> Spawns = new List<SpawnObject>();

     public SpawnObject GetSpawnTemplate(string name)
    {
        for (int i = 0; i < spawnTemplates.Count; i++)
            if (spawnTemplates[i] != null && spawnTemplates[i].name == name) return spawnTemplates[i];
        return null;
    }

    public void Register(SpawnObject obj) { if (obj != null && !Spawns.Contains(obj)) Spawns.Add(obj); }


    private void Awake() { instance = this; }
    private void OnDestroy() { if (instance == this) instance = null; }

    public void StartBattle()
    {
        if (!RoundStartReceived)
        {
            Debug.LogError("[FrameSync] 还没收到服务端起始帧，拒绝开局");
            return;
        }

        int startFrame = pendingStartFrame;
        pendingStartFrame = -1;            // 消费掉，下一轮重新等

        ClearSpawns();

        Roles.Clear();
        Roles.AddRange(FindObjectsOfType<RoleObject>(true));

        running = true;

        // ★ 关键：帧号对齐服务端，不从 0 开始，也不沿用加载期间跑过的帧
        SimTime.Frame = startFrame - 1;
        lastSentFrame = startFrame - 1;

        lock (received) received.Clear();

        RoundStartFrame = startFrame;
        RoundOver = false;

        Debug.Log("[FrameSync] 本轮从第 " + startFrame + " 帧开始，场上 " + Roles.Count + " 个角色");
    }

    public void StopBattle()
    {
        running = false;
        PlayerInputSource.Clear();  
    }

    /// <summary>NetMgr 收到帧包后调</summary>
    public static void OnFrameData(FrameDataNotify msg)
    {
        if (instance == null || msg == null) return;

        lock (instance.received)
        {
            instance.received[msg.frame] = msg;
        }
    }

    private void Update()
    {
        if (!running) return;

        // 1) 采样键鼠（每 Unity 帧一次，按下的事件会攒着）
        PlayerInputSource.Poll();

        // 2) 把"下一帧"的输入发出去（一帧只发一次）
        int need = SimTime.Frame + 1;
        if (need > lastSentFrame)
        {
            lastSentFrame = need;
            NetMgr.Instance.Battle.Send(new FrameInputReq
            {
                frame = need,
                input = BuildLocalInput()
            });
        }

        // 3) 收到就执行；连到几帧就一次放几帧
        int guard = 0;
        while (guard++ < 10)
        {
            if (!running) break;
            FrameDataNotify msg;
            lock (received)
            {
                if (!received.TryGetValue(SimTime.Frame + 1, out msg)) break;
                received.Remove(SimTime.Frame + 1);
            }
            ApplyFrame(msg);
        }
    }

    private static FrameInput BuildLocalInput()
    {
        RoleInput i = PlayerInputSource.Take();

        FrameInput f = new FrameInput();
        f.playerIndex = BattleInfo.PlayerIndex;
        f.horizontal = i.horizontal > 0.01f ? 1 : (i.horizontal < -0.01f ? -1 : 0);
        f.vertical = i.vertical > 0.01f ? 1 : (i.vertical < -0.01f ? -1 : 0);

        if (i.attack) f.buttons |= FrameInput.BtnAttack;
        if (i.skill1) f.buttons |= FrameInput.BtnSkill1;
        if (i.skill2) f.buttons |= FrameInput.BtnSkill2;
        if (i.skill3) f.buttons |= FrameInput.BtnSkill3;
        if (i.substitute) f.buttons |= FrameInput.BtnSubstitute;

        return f;
    }

    private static RoleInput ToRoleInput(FrameInput f)
    {
        RoleInput i = default(RoleInput);
        i.horizontal = f.horizontal;
        i.vertical = f.vertical;
        i.attack = (f.buttons & FrameInput.BtnAttack) != 0;
        i.skill1 = (f.buttons & FrameInput.BtnSkill1) != 0;
        i.skill2 = (f.buttons & FrameInput.BtnSkill2) != 0;
        i.skill3 = (f.buttons & FrameInput.BtnSkill3) != 0;
        i.substitute = (f.buttons & FrameInput.BtnSubstitute) != 0;
        return i;
    }

    private void ApplyFrame(FrameDataNotify msg)
    {
        SimTime.Frame = msg.frame;          // 对齐帧号（SimTime.Time 是算出来的，自动跟着走）

        for (int i = 0; i < Roles.Count; i++)
        {
            PlayerObject p = Roles[i] as PlayerObject;
            if (p == null) continue;

            RoleInput input = default(RoleInput);
            for (int k = 0; k < msg.inputs.Count; k++)
            {
                if (msg.inputs[k].playerIndex == p.playerIndex)
                {
                    input = ToRoleInput(msg.inputs[k]);
                    break;
                }
            }

            p.Tick(input);
        }

        for (int i = Spawns.Count - 1; i >= 0; i--)
        {
            SpawnObject s = Spawns[i];

            if (s == null)                      // 被别的地方销毁了
            {
                Spawns.RemoveAt(i);
                continue;
            }

            if (!s.Tick())                      // 寿命到了
            {
                Spawns.RemoveAt(i);
                Destroy(s.gameObject);
            }
        }

        // 本小局时间到 → 血少的判负（按死亡处理）
        if (!RoundOver && RoundTimeLeft <= 0f)
        {
            RoundOver = true;
            OnRoundTimeUp();
        }
        
    }

    /// <summary>本小局时间到：血少的那个角色判负（= 阵亡），后续交给死亡流程</summary>
    /// <summary>本小局时间到：血少的判负（不扣血，直接换人 / 结束）</summary>
    private void OnRoundTimeUp()
    {
        PlayerObject left = null;
        PlayerObject right = null;

        for (int i = 0; i < Roles.Count; i++)
        {
            PlayerObject p = Roles[i] as PlayerObject;
            if (p == null) continue;

            if (p.playerIndex == 0) left = p;
            else if (p.playerIndex == 1) right = p;
        }

        if (left == null || right == null)
        {
            Debug.LogError("[FrameSyncMgr] 时间到，但场上找不到左右两个角色");
            return;
        }

        // 血少者输；一样多判左边输（保证两边算出来是同一个结果）
        int loseIndex = left.Hp <= right.Hp ? 0 : 1;

         BattlePanel panel = UIManager.Instance.GetPanel<BattlePanel>();
        if (panel != null) panel.LoseRound(loseIndex, "倒计时归零");
        else Debug.LogError("[FrameSyncMgr] 找不到 BattlePanel，超时判负没生效");
    }

    /// <summary>清掉场上所有召唤物（换人 / 重开时调）</summary>
    public void ClearSpawns()
    {
        for (int i = Spawns.Count - 1; i >= 0; i--)
        {
            SpawnObject s = Spawns[i];
            if (s != null) Destroy(s.gameObject);
        }
        Spawns.Clear();
    }
}