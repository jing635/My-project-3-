using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 战斗镜头。挂在 Main Camera 上。
/// 1) 按 BattleInfo.IsLeftPlayer 自动绑定我方角色（左/右）
/// 2) 只跟 X，延迟 followDelay 秒再动
/// 3) 画面不会跑出 bg2，纵向刚好框住 bg2 的整个高度
/// 4) 顺便把「角色可到达范围」写给 BattleBounds，让角色出不去
/// </summary>
[RequireComponent(typeof(Camera))]
public class BattleCamera : MonoBehaviour
{
    [Header("角色（拖场景里的左右两个角色）")]
    public PlayerObject leftPlayer;      // playerIndex 0 控制的那个
    public PlayerObject rightPlayer;     // playerIndex 1 控制的那个

    [Header("背景（要挂 SpriteRenderer）")]
    public Transform bg2;

    [Header("角色可到达范围（世界坐标 min/max posX、posY）")]
    [Tooltip("角色能走到的最小 X / 最小 Y")]
    public Vector2 playerMin = new Vector2(-9f, 0f);
    [Tooltip("角色能走到的最大 X / 最大 Y")]
    public Vector2 playerMax = new Vector2(9f, 0f);

    [Header("跟随")]
    [Tooltip("镜头延迟多少秒才开始跟（秒）")]
    public float followDelay = 0.5f;
    [Tooltip("延迟之后再平滑一下，0 = 硬切")]
    public float smoothTime = 0.15f;

    [Header("纵向")]
    [Tooltip("1 = 刚好框住 bg2 高度；大于 1 上下各多露一点")]
    public float heightScale = 1f;

    // ---- 运行时 ----
    private Camera cam;
    private Transform target;

    private float bgMinX, bgMaxX, bgMinY, bgMaxY;
    private bool ready;

    private float camX;
    private float velocityX;

    private struct Sample { public float time; public float x; }
    private readonly List<Sample> samples = new List<Sample>(256);

    // ================== 生命周期 ==================

    private void Awake()
    {
        cam = GetComponent<Camera>();

        if (!cam.orthographic)
            Debug.LogWarning("[BattleCamera] 相机不是正交模式，orthographicSize 不会生效，请把 Projection 改成 Orthographic");

        if (bg2 == null)
        {
            Debug.LogError("[BattleCamera] bg2 没拖");
            return;
        }

        CalcBgBounds();

        // 先写边界，保证角色第一帧就被夹住
        BattleBounds.Set(playerMin, playerMax);

        // 纵向固定：画面上下正好是 bg2 的上下沿
        cam.orthographicSize = (bgMaxY - bgMinY) * 0.5f * heightScale;

        camX = (bgMinX + bgMaxX) * 0.5f;
        ready = true;
    }

    private void Start()
    {
        if (!ready) return;

        // 我是左边玩家就绑左边那个角色，反之绑右边
        PlayerObject me = BattleInfo.IsLeftPlayer ? leftPlayer : rightPlayer;

        // 兜底：Inspector 里只拖了一个
        if (me == null) me = leftPlayer != null ? leftPlayer : rightPlayer;

        if (me == null)
        {
            Debug.LogError("[BattleCamera] 左右角色都没拖");
            return;
        }

        target = me.transform;

        // 开局镜头直接对到角色身上，不要从背景中间"飞"过去
        camX = ClampCameraX(target.position.x);
        ApplyCamera(camX);

        samples.Clear();
        samples.Add(new Sample { time = Time.time, x = target.position.x });
    }

    private void LateUpdate()
    {
        if (!ready || target == null) return;

        float x = DelayedX(Time.time, target.position.x);
        float goal = ClampCameraX(x);

        if (smoothTime > 0f)
            camX = Mathf.SmoothDamp(camX, goal, ref velocityX, smoothTime);
        else
            camX = goal;

        ApplyCamera(camX);
    }

    // ================== 内部 ==================

    /// <summary>延迟队列：取 followDelay 秒之前那个 X</summary>
    private float DelayedX(float now, float playerX)
    {
        samples.Add(new Sample { time = now, x = playerX });

        // 只留够用的数据，避免列表无限增长
        while (samples.Count > 2 && samples[0].time < now - followDelay - 0.5f)
            samples.RemoveAt(0);

        // 延迟为 0 时直接返回最新值
        float want = now - followDelay;
        float result = samples[0].x;

        for (int i = samples.Count - 1; i >= 0; i--)
        {
            if (samples[i].time <= want) { result = samples[i].x; break; }
        }

        return result;
    }

    /// <summary>镜头中心 X 夹在「不跑出背景」的范围内</summary>
    private float ClampCameraX(float x)
    {
        float halfW = cam.orthographicSize * cam.aspect;

        float lo = bgMinX + halfW;
        float hi = bgMaxX - halfW;

        // 背景比镜头还窄 → 没得跟，直接居中
        if (lo >= hi) return (bgMinX + bgMaxX) * 0.5f;

        return Mathf.Clamp(x, lo, hi);
    }

    private void ApplyCamera(float x)
    {
        float centerY = (bgMinY + bgMaxY) * 0.5f;
        transform.position = new Vector3(x, centerY, transform.position.z);
    }

    /// <summary>取背景在世界里的范围（SpriteRenderer 优先，其次 RectTransform）</summary>
    private void CalcBgBounds()
    {
        SpriteRenderer sr = bg2.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Bounds b = sr.bounds;
            bgMinX = b.min.x; bgMaxX = b.max.x;
            bgMinY = b.min.y; bgMaxY = b.max.y;
            return;
        }

        RectTransform rt = bg2 as RectTransform;
        if (rt != null)
        {
            Vector3[] c = new Vector3[4];
            rt.GetWorldCorners(c);              // 0 左下 1 左上 2 右上 3 右下
            bgMinX = Mathf.Min(c[0].x, c[2].x);
            bgMaxX = Mathf.Max(c[0].x, c[2].x);
            bgMinY = Mathf.Min(c[0].y, c[2].y);
            bgMaxY = Mathf.Max(c[0].y, c[2].y);
            return;
        }

        Debug.LogError("[BattleCamera] bg2 上既没有 SpriteRenderer 也不是 RectTransform");
        bgMinX = -9f; bgMaxX = 9f; bgMinY = -5f; bgMaxY = 5f;
    }

#if UNITY_EDITOR
    // 在 Scene 视图里画出角色可到达的范围，方便调参数
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0.4f, 0.6f);
        Vector3 center = new Vector3((playerMin.x + playerMax.x) * 0.5f,
                                     (playerMin.y + playerMax.y) * 0.5f, 0f);
        Vector3 size = new Vector3(Mathf.Abs(playerMax.x - playerMin.x),
                                   Mathf.Abs(playerMax.y - playerMin.y), 0.1f);
        Gizmos.DrawWireCube(center, size);
    }
#endif
}