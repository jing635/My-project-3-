using System;
using UnityEngine;

/// <summary>
/// 战斗入场数据。位置是固定的：
///   Slots[1]、Slots[2] 永远在左边（playerIndex 0 的人控制）
///   Slots[3]、Slots[4] 永远在右边（playerIndex 1 的人控制）
/// 谁控制哪边由 PlayerIndex 决定，不改变位置本身。
/// </summary>
public static class BattleInfo
{
    public const int SlotCount = 4;

    public static bool IsReady { get; private set; }
    public static int RoomId { get; private set; }

    /// <summary>0 = 先进房间（左），1 = 后进房间（右）</summary>
    public static int PlayerIndex { get; private set; }

    public static int RandomSeed { get; private set; }

    /// <summary>下标 1..4，就是场景里 character1..character4</summary>
    public static CharacterData[] Slots = new CharacterData[SlotCount + 1];

    /// <summary>每个位置加载好的战斗数据（LoadingPanel 填，BattePanel 用）</summary>

    public static bool IsLeftPlayer { get { return PlayerIndex == 0; } }

    // 我控的两个位置
    public static int MyFirstSlot { get { return IsLeftPlayer ? 1 : 3; } }
    public static int MySecondSlot { get { return IsLeftPlayer ? 2 : 4; } }
    // 对面的两个位置
    public static int EnemyFirstSlot { get { return IsLeftPlayer ? 3 : 1; } }
    public static int EnemySecondSlot { get { return IsLeftPlayer ? 4 : 2; } }

    /// <summary>当前出场的位置（换人改这两个）</summary>
    public static int myCurrentSlot;
    public static int enemyCurrentSlot;

    public static CharacterData myCurrentCharacter;
    public static CharacterData enemyCurrentCharacter;

    /// <summary>兼容旧字段名：0 = 首发，1 = 替补</summary>
    public static CharacterData[] MyTeam = new CharacterData[2];
    public static CharacterData[] EnemyTeam = new CharacterData[2];



}
