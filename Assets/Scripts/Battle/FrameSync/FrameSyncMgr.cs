using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 帧驱动：按固定 1/30 秒推进 SimTime，并让场上所有角色 Tick 一次。
/// Stage A：本地驱动；Stage B 会改成"收到服务器帧包才推进"。
/// </summary>
public class FrameSyncMgr : MonoBehaviour
{
    private static FrameSyncMgr instance;
    public static FrameSyncMgr Instance => instance;

    public readonly List<RoleObject> Roles = new List<RoleObject>();

    private float accumulator;
    private bool running;

    public int Frame { get { return SimTime.Frame; } }
    public bool Running { get { return running; } }

    private void Awake()
    {
        instance = this;                 // ← 必须是 this，不是 new
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>
    /// LoadingPanel 加载完、角色装配好之后调。
    /// 只有"本场第一次"才重置帧号；换人重新加载时帧号必须连续，
    /// 否则 CD / 无敌时间这些绝对帧时间会全错。
    /// </summary>
    public void StartBattle()
    {
        Roles.Clear();
        Roles.AddRange(FindObjectsOfType<RoleObject>(true));

        if (!running)
        {
            SimTime.Reset();
            accumulator = 0f;
            running = true;
            Debug.Log("[FrameSync] 开始，场上角色 " + Roles.Count + " 个");
        }
        else
        {
            Debug.Log("[FrameSync] 换人重载，帧号继续 " + SimTime.Frame);
        }
    }

    public void StopBattle()
    {
        running = false;
    }

    private void Update()
    {
        if (!running) return;

        // 用真实时间攒够一帧就推进一帧；掉帧时最多补 5 帧，防卡死雪崩
        accumulator += Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.25f);

        int guard = 0;
        while (accumulator >= SimTime.Delta && guard++ < 5)
        {
            accumulator -= SimTime.Delta;
            Step();
        }
    }

    private void Step()
    {
        SimTime.Frame++;

        for (int i = 0; i < Roles.Count; i++)
        {
            if (Roles[i] != null) Roles[i].Tick();
        }

        // 本帧输入已经消费完，清掉"按下"的边沿，防止一帧出两刀
        PlayerInputSource.Consume();
    }
}