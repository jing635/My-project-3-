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
    private FrameSyncMgr(){}

    public readonly List<RoleObject> Roles = new List<RoleObject>();

    private float accumulator;
    private bool running;

    public int Frame { get { return SimTime.Frame; } }

    public void Awake()
    {
        instance = new FrameSyncMgr();
    }
    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>LoadingPanel 加载完、双方角色装配好之后调</summary>
    public void StartBattle()
    {
        Roles.Clear();
        Roles.AddRange(FindObjectsOfType<RoleObject>(true));

        SimTime.Reset();
        accumulator = 0f;
        running = true;

        Debug.Log("[FrameSync] 开始，场上角色 " + Roles.Count + " 个");
    }

    public void StopBattle()
    {
        running = false;
    }

    private void Update()
    {
        if (!running) return;

        // 用真实时间攒够一帧就推进一帧；掉帧时最多补 5 帧，防止卡死雪崩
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
    }
}