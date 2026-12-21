using System;
using System.Runtime.CompilerServices;
using UnityEngine;
/// <summary>
/// 一个玩家在战斗里的全部信息：站哪一边、带了哪两个角色、现在登场的是第几个。
///
/// 约定：左边 = playerIndex 0，右边 = playerIndex 1。
/// 「我方 / 对面」不再是两套字段，而是同一份数据取不同的实例
/// （BattleInfo.MyUser / BattleInfo.EnemyUser），所以战斗逻辑里
/// 不用再「我方写一遍、对面再写一遍」。
/// </summary>
[Serializable]
public class BattleUserInfo
{
    public string userName;
    public bool isleft;
    public CharacterData[] characters;
    
    public void Apply(string name, int index, string character1Name, string character2Name)
    {
        userName = name;
        isleft = index == 0;
        characters[0] = FindCharacterData(character1Name);
        characters[1] = FindCharacterData(character2Name);
    }

    private CharacterData FindCharacterData(string charactername)
    {
        CharacterData data = GameData.characterDatas.characterdatas.Find
        return data;
    }
}