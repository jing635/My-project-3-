using UnityEngine;

/// <summary>
/// 模拟时钟：战斗逻辑唯一的时间来源。
/// 别在战斗逻辑里直接用 Time.time / Time.deltaTime，否则两边会漂。
/// </summary>
public static class SimTime
{
    public const int FPS = 30;
    public const float Delta = 1f / FPS;

    public static int Frame;                              // 当前帧号，从 0 开始
    public static float Time { get { return Frame * Delta; } }   // 模拟时间（秒）

    public static void Reset() { Frame = 0; }

    /// <summary>秒 → 帧数（CD、无敌时间都用帧存，别用浮点秒）</summary>
    public static int Frames(float seconds) { return Mathf.CeilToInt(seconds * FPS); }
}
