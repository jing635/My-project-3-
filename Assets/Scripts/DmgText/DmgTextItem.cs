using TMPro;
using UnityEngine;

/// <summary>
/// 一个飘字。挂在 Assets/Resources/UI/DamageText.prefab 的根节点上。
/// 由 DamageTextTool 从对象池取出、播完自动还回去。
/// </summary>
public class DmgTextItem : MonoBehaviour
{
    public TextMeshProUGUI text;

    [Header("表现")]
    public float life = 0.75f;            // 存活时间
    public float riseDistance = 90f;      // 往上飘的距离
    public float driftDistance = 25f;     // 左右偏移的距离
    public float popScale = 1.35f;        // 刚出现时的放大倍数

    private RectTransform rt;
    private Vector2 startPos;
    private Color startColor;
    private float age;
    private float driftDir;

    // 左右交替，避免一堆数字叠在一条竖线上
    // 不用 Random 是为了两边客户端的表现尽量一致（虽然飘字纯表现，不影响同步）
    private static int flip;

    private void Awake()
    {
        rt = transform as RectTransform;
        if (text == null) text = GetComponentInChildren<TextMeshProUGUI>();
        startColor = text != null ? text.color : Color.white;
    }

    /// <summary>由 DamageTextTool 调用</summary>
    public void Play(int damage)
    {
        age = 0f;
        flip++;
        driftDir = (flip % 2 == 0) ? 1f : -1f;

        if (text != null)
        {
            text.text = damage.ToString();
            text.color = startColor;
        }

        startPos = rt.anchoredPosition;
        rt.localScale = Vector3.one * popScale;
    }

    private void Update()
    {
        age += Time.deltaTime;                 // 纯表现，用 Time 没关系
        float t = age / life;

        if (t >= 1f)
        {
            DmgTextTool.Return(this);       // 播完还给池子
            return;
        }

        // 往上飘 + 左右轻微偏
        rt.anchoredPosition = startPos + new Vector2(driftDir * driftDistance * t, riseDistance * t);

        // 先弹一下再回落
        float s = t < 0.15f ? Mathf.Lerp(popScale, 1f, t / 0.15f) : 1f;
        rt.localScale = Vector3.one * s;

        // 后半程淡出
        if (text != null)
        {
            Color c = startColor;
            c.a = t < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
            text.color = c;
        }
    }
}
