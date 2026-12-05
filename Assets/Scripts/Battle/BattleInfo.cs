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
    public static CharacterBattleData[] SlotBattleData = new CharacterBattleData[SlotCount + 1];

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

    public static event Action OnReady;

    public static void Apply(ChooseCharacterRes res)
    {
        if (res == null)
        {
            Debug.LogError("[BattleInfo] ChooseCharacterRes 为 null");
            return;
        }

        RoomId = res.roomId;
        PlayerIndex = res.playerIndex;
        RandomSeed = res.randomSeed;

        // 服务器下发的 1..4 直接对号入座，不做「我方/敌方」重排
        Slots[1] = Find(res.CharacterName1);
        Slots[2] = Find(res.CharacterName2);
        Slots[3] = Find(res.CharacterName3);
        Slots[4] = Find(res.CharacterName4);

        for (int i = 1; i <= SlotCount; i++) SlotBattleData[i] = null;

        IsReady = Slots[1] != null && Slots[2] != null && Slots[3] != null && Slots[4] != null;

        // 我在场上控谁：右边玩家拿 3/4，左边玩家拿 1/2
        MyTeam[0] = Slots[MyFirstSlot];
        MyTeam[1] = Slots[MySecondSlot];
        EnemyTeam[0] = Slots[EnemyFirstSlot];
        EnemyTeam[1] = Slots[EnemySecondSlot];

        myCurrentSlot = MyFirstSlot;
        enemyCurrentSlot = EnemyFirstSlot;
        myCurrentCharacter = Slots[myCurrentSlot];
        enemyCurrentCharacter = Slots[enemyCurrentSlot];

        if (!IsReady)
        {
            Debug.LogError("[BattleInfo] 有角色名在 CharacterDatas.json 里找不到："
                + res.CharacterName1 + " / " + res.CharacterName2 + " / "
                + res.CharacterName3 + " / " + res.CharacterName4);
            return;
        }

        Debug.Log(string.Format(
            "[BattleInfo] 房间 {0} playerIndex={1}（{2}） seed={3}  左={4},{5}  右={6},{7}",
            RoomId, PlayerIndex, IsLeftPlayer ? "控制左侧" : "控制右侧", RandomSeed,
            Slots[1].CharacterName, Slots[2].CharacterName,
            Slots[3].CharacterName, Slots[4].CharacterName));

        Action cb = OnReady;
        if (cb != null) cb();
    }

    public static CharacterData GetSlot(int slot)
    {
        if (slot < 1 || slot > SlotCount) return null;
        return Slots[slot];
    }

    /// <summary>这个位置是不是我在控</summary>
    public static bool IsMySlot(int slot)
    {
        return slot == MyFirstSlot || slot == MySecondSlot;
    }

    /// <summary>位置决定朝向：左半边朝右，右半边朝左</summary>
    public static float SlotFacing(int slot)
    {
        return slot <= 2 ? 1f : -1f;
    }

    /// <summary>固定位置的对位：1↔3、2↔4</summary>
    public static int OpponentSlot(int slot)
    {
        switch (slot)
        {
            case 1: return 3;
            case 2: return 4;
            case 3: return 1;
            case 4: return 2;
        }
        return 0;
    }

    /// <summary>换人：teamIndex 0 = 首发，1 = 替补</summary>
    public static bool SwitchMyCharacter(int teamIndex)
    {
        int slot = teamIndex == 0 ? MyFirstSlot : MySecondSlot;
        if (Slots[slot] == null) return false;

        myCurrentSlot = slot;
        myCurrentCharacter = Slots[slot];
        return true;
    }

    public static bool SwitchEnemyCharacter(int teamIndex)
    {
        int slot = teamIndex == 0 ? EnemyFirstSlot : EnemySecondSlot;
        if (Slots[slot] == null) return false;

        enemyCurrentSlot = slot;
        enemyCurrentCharacter = Slots[slot];
        return true;
    }

    public static void Clear()
    {
        IsReady = false;
        RoomId = 0;
        PlayerIndex = 0;
        RandomSeed = 0;

        for (int i = 1; i <= SlotCount; i++)
        {
            Slots[i] = null;
            SlotBattleData[i] = null;
        }

        myCurrentSlot = 0;
        enemyCurrentSlot = 0;
        myCurrentCharacter = null;
        enemyCurrentCharacter = null;

        MyTeam[0] = MyTeam[1] = null;
        EnemyTeam[0] = EnemyTeam[1] = null;
    }

    private static CharacterData Find(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (GameData.characterDatas == null || GameData.characterDatas.characterdatas == null) return null;
        return GameData.characterDatas.characterdatas.Find(c => c != null && c.CharacterName == name);
    }

    /// <summary>表名前缀："shouju_0 1" → "shouju1"</summary>
    public static string ResolveDataKey(CharacterData data)
    {
        if (data == null) return null;

        string key = data.CharacterImage;
        if (!string.IsNullOrEmpty(key) && key.Contains("_0 "))
            key = key.Replace("_0 ", "");

        if (string.IsNullOrEmpty(key)) key = data.CharacterName;
        return key;
    }
}
