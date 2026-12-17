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
    public static CharacterActionContainer actionTable;
    public static CharacterDmgContainer dmgTable;
    public const int SlotCount = 4;

     // ==================== 查克拉豆（左 / 右各一份） ====================

    public const int MaxChakra = 4;
    public const int StartChakra = 2;

    public static int leftChakra = StartChakra;      // 左边（playerIndex 0）
    public static int rightChakra = StartChakra;     // 右边（playerIndex 1）

    public static int GetChakra(bool left)
    {
        return left ? leftChakra : rightChakra;
    }

    public static void SetChakra(bool left, int count)
    {
        count = Mathf.Clamp(count, 0, MaxChakra);

        if (left) leftChakra = count;
        else rightChakra = count;
    }

    /// <summary>开新局：两边都回 2 颗</summary>
    public static void ResetChakra()
    {
        leftChakra = StartChakra;
        rightChakra = StartChakra;
    }



    public static bool IsReady { get; private set; }
    public static int RoomId { get; private set; }

    /// <summary>0 = 先进房间（左），1 = 后进房间（右）</summary>
    public static int PlayerIndex { get; private set; }

    public static int RandomSeed { get; private set; }

    /// <summary>下标 1..4，就是场景里 character1..character4</summary>
    public static CharacterData[] Slots = new CharacterData[SlotCount + 1];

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

    /// <summary>0 = 首发，1 = 替补</summary>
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
        ResetChakra();

        // 服务器下发的 1..4 直接对号入座，不做「我方/敌方」重排
        Slots[1] = Find(res.CharacterName1);
        Slots[2] = Find(res.CharacterName2);
        Slots[3] = Find(res.CharacterName3);
        Slots[4] = Find(res.CharacterName4);

        IsReady = Slots[1] != null && Slots[2] != null && Slots[3] != null && Slots[4] != null;

        // 我在场上控谁：左边玩家拿 1/2，右边玩家拿 3/4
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
        ResetChakra();

        for (int i = 1; i <= SlotCount; i++)
            Slots[i] = null;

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

}