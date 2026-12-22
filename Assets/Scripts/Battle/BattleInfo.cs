using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 这一场战斗的入场数据。
///
/// 画面不镜像：左边永远 = playerIndex 0，右边永远 = playerIndex 1，
/// 两个客户端看到的是同一幅画面；「我」在哪边只看 PlayerIndex（大厅 MatchRes 下发）。
///
/// 四个角色按固定顺序存在 BattleCharacterDatas 里：
///   [0] 左首发   [1] 左替补   [2] 右首发   [3] 右替补
/// 每边「现在用第几个」存在 currentSlot 里，换人就是把它 +1。
/// </summary>
public static class BattleInfo
{
    public const int TeamSize = 2;
    public const int MaxChakra = 4;
    /// <summary>开局每人几颗豆</summary>
    public const int StartChakra = 2;
    public static CharacterActionContainer actionTable;
    public static CharacterDmgContainer dmgTable;
    /// <summary>我在哪一边：0 = 左，1 = 右（MatchRes 下发，整局不变）</summary>
    public static int PlayerIndex;
    public static int RoomId;
    public static int RandomSeed;
    /// <summary>双方四个角色：0/1 = 左边首发/替补，2/3 = 右边首发/替补</summary>
    public static readonly CharacterData[] BattleCharacterDatas = new CharacterData[4];
    // 每边现在用第几个角色
    private static readonly int[] currentSlot = new int[2];
    /// <summary>四个角色都找到了才能开打</summary>
    public static bool IsReady { get; private set; }
    public static bool IsLeftPlayer { get { return PlayerIndex == 0; } }
    // ==================== 入场 / 清空 ====================
    public static void Apply(ChooseCharacterRes res)
    {
        if (res == null) { IsReady = false; return; }
        RoomId = res.roomId;
        RandomSeed = res.randomSeed;
        // 顺序是服务器定的：1/2 左边，3/4 右边。双方收到的完全一样
        BattleCharacterDatas[0] = Find(res.CharacterName1);
        BattleCharacterDatas[1] = Find(res.CharacterName2);
        BattleCharacterDatas[2] = Find(res.CharacterName3);
        BattleCharacterDatas[3] = Find(res.CharacterName4);
        currentSlot[0] = 0;
        currentSlot[1] = 0;
        IsReady = BattleCharacterDatas[0] != null && BattleCharacterDatas[1] != null
               && BattleCharacterDatas[2] != null && BattleCharacterDatas[3] != null;
    }
    public static void Clear()
    {
        for (int i = 0; i < BattleCharacterDatas.Length; i++) BattleCharacterDatas[i] = null;
        currentSlot[0] = 0;
        currentSlot[1] = 0;
        IsReady = false;
        RoomId = 0;
        RandomSeed = 0;
    }
    // ==================== 取角色 ====================
    /// <param name="side">0 = 左，1 = 右</param>
    /// <param name="slot">0 = 首发，1 = 替补</param>
    public static CharacterData Get(int side, int slot)
    {
        int i = side * TeamSize + slot;
        if (i < 0 || i >= BattleCharacterDatas.Length) return null;
        return BattleCharacterDatas[i];
    }
    public static CharacterData First(int side) { return Get(side, 0); }
    public static CharacterData Second(int side) { return Get(side, 1); }
    /// <summary>这一边现在场上的是哪个角色</summary>
    public static CharacterData Current(int side)
    {
        CharacterData d = Get(side, CurrentSlot(side));
        return d != null ? d : First(side);
    }
    public static int CurrentSlot(int side) { return side == 0 ? currentSlot[0] : currentSlot[1]; }
    /// <summary>换人：把这一边切到 slot，成功返回 true</summary>
    public static bool SwitchTo(int side, int slot)
    {
        if (Get(side, slot) == null) return false;
        if (side == 0) currentSlot[0] = slot;
        else currentSlot[1] = slot;
        return true;
    }
    /// <summary>这一边玩家的名字（显示用）</summary>
    public static string NameOf(int side)
    {
        return side == PlayerIndex ? GameData.UserName : GameData.EnemyName;
    }
    private static CharacterData Find(string characterName)
    {
        if (string.IsNullOrEmpty(characterName)) return null;
        List<CharacterData> all = GameData.characterDatas.characterdatas;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].CharacterName == characterName) return all[i];
        }
        return null;
    }
}