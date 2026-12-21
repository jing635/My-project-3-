using System;
using UnityEngine;
/// <summary>
/// 战斗入场数据 + 双方玩家的战斗信息。
///
/// 位置永远固定：左边 = playerIndex 0，右边 = playerIndex 1，
/// 谁是我由 PlayerIndex 决定，画面不镜像。
/// 每个玩家自己的东西（两个角色 / 现在第几个 / 查克拉豆）都在 BattleUserInfo 里，
/// 这里只负责「左边是谁、右边是谁、我是哪边」。
/// </summary>
public static class BattleInfo
{
    public static CharacterActionContainer actionTable;
    public static CharacterDmgContainer dmgTable;
    /// <summary>左边玩家（playerIndex 0）</summary>
    public static readonly BattleUserInfo LeftUser = new BattleUserInfo(true);
    /// <summary>右边玩家（playerIndex 1）</summary>
    public static readonly BattleUserInfo RightUser = new BattleUserInfo(false);
    public static bool IsReady { get; private set; }
    public static int RoomId { get; private set; }
    /// <summary>0 = 先进房间（左），1 = 后进房间（右）</summary>
    public static int PlayerIndex { get; private set; }
    public static int RandomSeed { get; private set; }
    public static bool IsLeftPlayer { get { return PlayerIndex == 0; } }
    /// <summary>我（左边玩家就是 LeftUser，右边玩家就是 RightUser）</summary>
    public static BattleUserInfo MyUser { get { return GetUserByIndex(PlayerIndex); } }
    /// <summary>对面</summary>
    public static BattleUserInfo EnemyUser { get { return GetUserByIndex(1 - PlayerIndex); } }
    /// <summary>playerIndex：0 → 左边，1 → 右边</summary>
    public static BattleUserInfo GetUserByIndex(int playerIndex)
    {
        return playerIndex == 0 ? LeftUser : RightUser;
    }
    public static event Action OnReady;
    /// <summary>
    /// 服务器下发 306：CharacterName1/2 是左边玩家的两个角色，3/4 是右边玩家的两个角色。
    /// 直接对号入座，不做「我方/敌方」重排。
    /// </summary>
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
        LeftUser.SetTeam(Find(res.CharacterName1), Find(res.CharacterName2));
        RightUser.SetTeam(Find(res.CharacterName3), Find(res.CharacterName4));
        IsReady = LeftUser.IsReady && RightUser.IsReady;
        Debug.Log("[BattleInfo] " + LeftUser);
        Debug.Log("[BattleInfo] " + RightUser);
        Debug.Log("[BattleInfo] 我是" + (IsLeftPlayer ? "左边" : "右边") + "玩家，房间 " + RoomId);
        if (!IsReady)
        {
            Debug.LogError("[BattleInfo] 有角色名在 CharacterDatas.json 里找不到："
                + res.CharacterName1 + " / " + res.CharacterName2 + " / "
                + res.CharacterName3 + " / " + res.CharacterName4);
            return;
        }
        if (OnReady != null) OnReady();
    }
    public static void Clear()
    {
        IsReady = false;
        RoomId = 0;
        PlayerIndex = 0;
        RandomSeed = 0;
        LeftUser.Clear();
        RightUser.Clear();
    }
    private static CharacterData Find(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (GameData.characterDatas == null || GameData.characterDatas.characterdatas == null) return null;
        return GameData.characterDatas.characterdatas.Find(c => c != null && c.CharacterName == name);
    }
}