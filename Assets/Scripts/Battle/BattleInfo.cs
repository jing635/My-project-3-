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
    public static BattleUserInfo leftUser;
    public static BattleUserInfo rightUser;
    
    public static void Apply(ChooseCharacterRes res)
    {
        
    }
}