using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 飘字工具。用法：
///   DamageTextTool.Show(123, target.transform.position + Vector3.up * 1.6f);
/// 创建一个 Text 是 expensive 的，所以这里用对象池复用，池子里不够才 Instantiate。
/// 预制体：Assets/Resources/UI/DamageText.prefab（根节点挂 DamageTextItem）
/// </summary>
public static class DmgTextTool
{
    private const string PrefabPath = "UI/DamageText";
    private const int PoolMax = 40;              // 池子上限，超了直接销毁

    private static DmgTextItem prefab;
    private static Transform root;                // 所有飘字的父节点
    private static Canvas canvas;
    private static RectTransform canvasRect;

    private static readonly Stack<DmgTextItem> pool = new Stack<DmgTextItem>();

    // ==================== 对外 ====================

    /// <summary>在世界坐标 worldPos 处飘一个伤害数字</summary>
    public static void Show(int damage, Vector2 worldPos)
    {
        if (damage <= 0) return;
        if (!Ready()) return;

        DmgTextItem item = Get();
        if (item == null) return;

        RectTransform rt = item.transform as RectTransform;
        rt.SetParent(root, false);
        rt.anchoredPosition = WorldToCanvas(worldPos);
        rt.localScale = Vector3.one;

        item.gameObject.SetActive(true);
        item.Play(damage);
    }

    /// <summary>播完还回池子（DamageTextItem 自己调）</summary>
    public static void Return(DmgTextItem item)
    {
        if (item == null) return;

        item.gameObject.SetActive(false);

        if (pool.Count >= PoolMax)
        {
            Object.Destroy(item.gameObject);
            return;
        }
        if(root != null)
        item.transform.SetParent(root, false);

        pool.Push(item);
    }

    // ==================== 内部 ====================

    private static DmgTextItem Get()
    {
        while (pool.Count > 0)
        {
            DmgTextItem old = pool.Pop();
            if (old != null) return old;          // 场景切换会把池里的 object 销毁，跳过空引用
        }
        return Object.Instantiate(prefab, root);
    }

    private static bool Ready()
    {
        if (prefab == null)
        {
            prefab = Resources.Load<DmgTextItem>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[DmgTextTool] 找不到预制体：Assets/Resources/" + PrefabPath + ".prefab");
                return false;
            }
        }

        if (root == null) BuildRoot();             // 换场景后 canvas 被销毁，这里会重建
        return root != null;
    }

    private static void BuildRoot()
    {
        // 用 BattlePanel 定位"战斗场景自己的那个 Canvas"，
        // 避免 FindObjectOfType<Canvas> 抓到大厅那个 DontDestroyOnLoad 的
        BattlePanel panel = Object.FindObjectOfType<BattlePanel>();
        if (panel == null) return;

        canvas = panel.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        canvasRect = canvas.GetComponent<RectTransform>();

        GameObject go = new GameObject("DmgTextRoot", typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(canvasRect, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.SetAsLastSibling();                     // 盖在血条上面

        root = go.transform;
    }

    /// <summary>世界坐标 → Canvas 内的 anchoredPosition</summary>
    private static Vector2 WorldToCanvas(Vector2 worldPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return Vector2.zero;

        Vector3 screen = cam.WorldToScreenPoint(worldPos);
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCam, out local);
        return local;
    }
}