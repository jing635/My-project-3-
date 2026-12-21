using UnityEngine;

/// <summary>
/// 战斗区域（角色能到达的范围）。
/// 由 BattleCamera 在 Inspector 里配好并写进来，RoleObject 每帧用完做 clamp。
/// 必须两边客户端一致，所以这里只是纯数学，不含任何时间/随机。
/// </summary>
public static class BattleBounds
{
    public static bool Has { get; private set; }

    public static Vector2 Min;      // 最小 posX / posY
    public static Vector2 Max;      // 最大 posX / posY

    public static void Set(Vector2 min, Vector2 max)
    {
        // 防止 Inspector 里填反
        Min = Vector2.Min(min, max);
        Max = Vector2.Max(min, max);
        Has = true;
    }

    public static void Clear()
    {
        Has = false;
    }

    /// <summary>把位置夹进战斗区域（只改 x/y，z 不动）</summary>
    public static Vector3 Clamp(Vector3 pos)
    {
        if (!Has) return pos;

        pos.x = Mathf.Clamp(pos.x, Min.x, Max.x);
        pos.y = Mathf.Clamp(pos.y, Min.y, Max.y);
        return pos;
    }

        /// <summary>只夹 X。Y 交给重力和 groundY 管，夹 Y 会把击飞/击倒直接掐死</summary>
    public static Vector3 ClampX(Vector3 pos)
    {
        if (!Has) return pos;

        pos.x = Mathf.Clamp(pos.x, Min.x, Max.x);
        return pos;
    }

    public static void ClampTransform(Transform t)
    {
        if (!Has || t == null) return;
        t.position = Clamp(t.position);
    }
}