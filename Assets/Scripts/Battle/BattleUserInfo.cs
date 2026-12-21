using System;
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
    /// <summary>每人出战两个角色</summary>
    public const int CharacterCount = 2;
    public const int MaxChakra = 4;
    public const int StartChakra = 2;
    [Tooltip("true = 左边玩家（playerIndex 0），false = 右边玩家（playerIndex 1）")]
    public bool isLeft;
    [Tooltip("出战的两个角色：0 = 首发，1 = 替补")]
    public CharacterData[] characters = new CharacterData[CharacterCount];
    [Tooltip("现在登场的是哪一个：0 = 第一个角色，1 = 第二个角色")]
    [Range(0, CharacterCount - 1)]
    public int currentIndex;
    private int chakra = StartChakra;
    public BattleUserInfo() { }
    public BattleUserInfo(bool isLeft)
    {
        this.isLeft = isLeft;
    }
    /// <summary>0 = 左，1 = 右，和 PlayerObject.playerIndex 保持一致</summary>
    public int PlayerIndex { get { return isLeft ? 0 : 1; } }
    // ==================== 查克拉豆 ====================
    public int Chakra
    {
        get { return chakra; }
        set { chakra = Mathf.Clamp(value, 0, MaxChakra); }
    }
    public bool IsFullChakra { get { return chakra >= MaxChakra; } }
    public void ResetChakra() { chakra = StartChakra; }
    public void AddChakra(int count = 1) { Chakra = chakra + count; }
    /// <summary>够就扣掉，返回有没有扣成功</summary>
    public bool SpendChakra(int count = 1)
    {
        if (count <= 0) return true;
        if (chakra < count) return false;
        Chakra = chakra - count;
        return true;
    }
    // ==================== 角色 ====================
    /// <summary>首发</summary>
    public CharacterData First { get { return Get(0); } }
    /// <summary>替补</summary>
    public CharacterData Second { get { return Get(1); } }
    /// <summary>现在场上那个（由 currentIndex 决定）</summary>
    public CharacterData Current { get { return Get(currentIndex); } }
    /// <summary>两个角色都在 CharacterDatas.json 里找到才算就绪</summary>
    public bool IsReady { get { return First != null && Second != null; } }
    public CharacterData Get(int index)
    {
        if (characters == null || index < 0 || index >= characters.Length) return null;
        return characters[index];
    }
    /// <summary>填一个出战位（index：0 = 首发，1 = 替补）</summary>
    public void Set(int index, CharacterData data)
    {
        if (characters == null || characters.Length != CharacterCount)
            characters = new CharacterData[CharacterCount];
        if (index < 0 || index >= CharacterCount) return;
        characters[index] = data;
    }
    /// <summary>开局填队伍：两个角色 + 回到首发 + 豆重置</summary>
    public void SetTeam(CharacterData first, CharacterData second)
    {
        characters = new CharacterData[CharacterCount];
        characters[0] = first;
        characters[1] = second;
        currentIndex = 0;
        ResetChakra();
    }
    /// <summary>换人：目标位置没人就不换，返回 false</summary>
    public bool SwitchTo(int index)
    {
        if (index < 0 || index >= CharacterCount) return false;
        if (Get(index) == null) return false;
        currentIndex = index;
        return true;
    }
    /// <summary>换成另一个角色（只有两个，够用）</summary>
    public bool SwitchNext() { return SwitchTo(currentIndex == 0 ? 1 : 0); }
    /// <summary>回大厅 / 重进战斗：清干净</summary>
    public void Clear()
    {
        characters = new CharacterData[CharacterCount];
        currentIndex = 0;
        ResetChakra();
    }
    public override string ToString()
    {
        return (isLeft ? "左边" : "右边") + "玩家 "
            + (First != null ? First.CharacterName : "空") + "/"
            + (Second != null ? Second.CharacterName : "空")
            + "，当前第 " + currentIndex + " 个（"
            + (Current != null ? Current.CharacterName : "空") + "）";
    }
}