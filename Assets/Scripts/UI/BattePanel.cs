using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗 HUD + 角色装配。
/// 场景里 4 个位置是固定的：character1/character2 在左，character3/character4 在右。
/// 我控哪边由 BattleInfo.PlayerIndex 决定，跟位置本身无关。
/// </summary>
public class BattePanel : BasePanel
{
    [Header("场景里 4 个固定位置（1、2 在左；3、4 在右）")]
    public RoleObject character1;
    public RoleObject character2;

    [Header("HUD：character1Image = 我方出场，character2Image = 敌方出场")]
    public Image character1Image;
    public Image nextCharacter1Image;
    public Image character2Image;
    public Image nextCharacter2Image;
    public TextMeshProUGUI character1Name;
    public TextMeshProUGUI character2Name;
    public Slider character1HpSlider;
    public Slider character2HpSlider;

    private bool applied;

    public override void Init()
    {
        BindCharacters();
        ApplyBattleData();
    }

    /// <summary>LoadingPanel 加载完调这里</summary>
    public void Configure()
    {
        BindCharacters();
        ApplyBattleData();
    }

    // ---------------- 绑定场景里的 4 个位置 ----------------
    private void BindCharacters()
    {
        if (character1 == null) character1 = FindRole("character1");
        if (character2 == null) character2 = FindRole("character2");


        if (character1 == null || character2 == null)
            Debug.LogError("[BattePanel] 场景里没找齐 character1~character2，检查物体的名字");
    }

    private static RoleObject FindRole(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null)
        {
            RoleObject r = go.GetComponent<RoleObject>();
            if (r != null) return r;
        }

        // GameObject.Find 只找激活的物体，替补会被 SetActive(false)，这里再兜一遍
        RoleObject[] all = Object.FindObjectsOfType<RoleObject>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i].name == name) return all[i];

        return null;
    }

    public RoleObject GetRole(int slot)
    {
        switch (slot)
        {
            case 1: return character1;
            case 2: return character2;
        }
        return null;
    }

    // ---------------- 把数据配到 4 个位置上 ----------------
    private void ApplyBattleData()
    {
        if (applied) return;
        if (!BattleInfo.IsReady) return;

        // 4 个位置的数据必须都到齐
        for (int slot = 1; slot <= BattleInfo.SlotCount; slot++)
            if (BattleInfo.SlotBattleData[slot] == null) return;

        for (int slot = 1; slot <= BattleInfo.SlotCount; slot++)
        {
            RoleObject role = GetRole(slot);
            if (role == null)
            {
                Debug.LogError("[BattePanel] 缺少 character" + slot);
                return;
            }

            role.ApplyCharacter(BattleInfo.Slots[slot], BattleInfo.SlotBattleData[slot]);

            // 朝向由位置决定，不由「敌我」决定
            role.SetFacing(BattleInfo.SlotFacing(slot));

            // 对位：1↔3、2↔4
            role.Enemy = GetRole(BattleInfo.OpponentSlot(slot));
        }

        applied = true;

        SetupInput();
        SetupActive();
        RefreshHud();

        Debug.Log(string.Format("[BattePanel] 装配完成：我控制{0}（character{1}/character{2}），出场 character{3}",
            BattleInfo.IsLeftPlayer ? "左侧" : "右侧",
            BattleInfo.MyFirstSlot, BattleInfo.MySecondSlot, BattleInfo.myCurrentSlot));
    }

    // ---------------- 输入源 ----------------
    private void SetupInput()
    {
        // 先全清掉，避免替补还在吃键盘
        for (int slot = 1; slot <= BattleInfo.SlotCount; slot++)
        {
            RoleObject role = GetRole(slot);
            if (role != null) role.InputSource = null;
        }

        RoleObject mine = GetRole(BattleInfo.myCurrentSlot);
        if (mine != null) mine.InputSource = new PlayerInputSource();

        RoleObject enemy = GetRole(BattleInfo.enemyCurrentSlot);
        if (enemy != null) enemy.InputSource = new AIInputSource();   // 帧同步接上后换 RemoteInputSource
    }

    // ---------------- 出场 / 替补 ----------------
    private void SetupActive()
    {
        for (int slot = 1; slot <= BattleInfo.SlotCount; slot++)
        {
            RoleObject role = GetRole(slot);
            if (role == null) continue;

            bool active = slot == BattleInfo.myCurrentSlot || slot == BattleInfo.enemyCurrentSlot;
            role.gameObject.SetActive(active);
        }
    }

    /// <summary>换人：teamIndex 0 = 首发，1 = 替补（换人玩法直接调这个）</summary>
    public void SwitchMyCharacter(int teamIndex)
    {
        if (!BattleInfo.SwitchMyCharacter(teamIndex)) return;

        SetupInput();
        SetupActive();
        RefreshHud();
    }

    // ---------------- HUD ----------------
    private void RefreshHud()
    {
        FillHud(true, BattleInfo.myCurrentSlot, character1Image, character1Name, character1HpSlider);
        FillHud(false, BattleInfo.enemyCurrentSlot, character2Image, character2Name, character2HpSlider);
    }

    private void FillHud(bool mine, int slot, Image icon, TextMeshProUGUI nameText, Slider hp)
    {
        CharacterData info = BattleInfo.Slots[slot];
        RoleObject role = GetRole(slot);

        if (nameText != null)
            nameText.text = (mine ? "我：" : "敌：") + (info != null ? info.CharacterName : "--");

        if (icon != null && info != null)
        {
            Sprite sprite = LoadSprite(info.CharacterImage);
            if (sprite != null) icon.sprite = sprite;
        }

        if (hp != null && role != null)
        {
            hp.maxValue = Mathf.Max(1, role.maxHp);
            hp.value = role.Hp;
        }
    }

    public void RefreshHp()
    {
        RoleObject mine = GetRole(BattleInfo.myCurrentSlot);
        RoleObject enemy = GetRole(BattleInfo.enemyCurrentSlot);

        if (mine != null && character1HpSlider != null) character1HpSlider.value = mine.Hp;
        if (enemy != null && character2HpSlider != null) character2HpSlider.value = enemy.Hp;
    }

    private static Sprite LoadSprite(CharacterData data)
    {
        if (data == null || string.IsNullOrEmpty(data.CharacterImage)) return null;
        try { return ABMgr.Instance().LoadRes<Sprite>("character", data.CharacterImage); }
        catch { return null; }
    }

    
}