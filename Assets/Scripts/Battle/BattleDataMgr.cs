using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

public enum BattleSide
{
    Left,   // character1 / character2
    Right   // character3 / character4
}

public static class BattleDataMgr
{
    private const string AbName = "json";

    private static readonly Dictionary<string, CharacterBattleData> cache =
        new Dictionary<string, CharacterBattleData>();

    /// <summary>本地玩家控制哪边。唯一判据就是 playerIndex（0 = 左）</summary>
    public static BattleSide LocalSide
    {
        get { return BattleInfo.IsLeftPlayer ? BattleSide.Left : BattleSide.Right; }
    }

    public static bool IsMineSlot(int slot)
    {
        return BattleInfo.IsMySlot(slot);
    }

    public static CharacterBattleData GetBySlot(int slot)
    {
        if (slot < 1 || slot > BattleInfo.SlotCount) return null;
        return BattleInfo.SlotBattleData[slot];
    }

    /// <summary>
    /// 按位置加载 4 个角色（不是 2 个）。
    /// 场上 4 个位置都可能被换上场，所以 4 份数据都要有。
    /// </summary>
    public static IEnumerator LoadAllAsync(Action onDone = null, Action<float> onProgress = null)
    {
        if (!BattleInfo.IsReady)
        {
            Debug.LogError("[BattleDataMgr] BattleInfo 还没就绪，没法加载战斗数据");
            if (onDone != null) onDone();
            yield break;
        }

        Debug.Log(string.Format(
            "[BattleDataMgr] playerIndex={0} → 我控制{1}：character{2}/character{3}；对面：character{4}/character{5}",
            BattleInfo.PlayerIndex,
            LocalSide == BattleSide.Left ? "左侧" : "右侧",
            BattleInfo.MyFirstSlot, BattleInfo.MySecondSlot,
            BattleInfo.EnemyFirstSlot, BattleInfo.EnemySecondSlot));

        for (int slot = 1; slot <= BattleInfo.SlotCount; slot++)
        {
            int s = slot;
            CharacterData info = BattleInfo.Slots[s];
            if (info == null) continue;

            CharacterBattleData data = null;
            float baseProgress = (s - 1) / (float)BattleInfo.SlotCount;

            yield return LoadAsync(info, d => data = d,
                p => { if (onProgress != null) onProgress(baseProgress + p / BattleInfo.SlotCount); });

            BattleInfo.SlotBattleData[s] = data;

            Debug.Log(string.Format("[BattleDataMgr] character{0} = {1}（{2}）{3}",
                s, info.CharacterName, BattleInfo.IsMySlot(s) ? "我方" : "敌方", data));
        }

        if (onProgress != null) onProgress(1f);
        if (onDone != null) onDone();
    }

    // 下面 LoadAsync / LoadTableAsync / Get / Clear 保持原样，不改
}
