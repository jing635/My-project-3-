using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗 HUD（纯表现层）。
///
/// 只负责把 BattleDataMgr 推过来的数值画出来：
/// 头像 / 名字 / 血条 / 查克拉豆 / 倒计时 / 技能 CD。
/// 这里不做任何战斗判断：不判死亡、不算比分、不换人、不碰 BattleInfo。
///
/// 左右：side = 0 是 playerIndex 0，side = 1 是 playerIndex 1。
/// </summary>
public class BattlePanel : BasePanel
{
    [Header("决斗场倒计时")]
    public TextMeshProUGUI timeText;

    public Image leftImage;
    public Image leftImage2;
    public Image rightImage;
    public Image rightImage2;
    public TextMeshProUGUI leftName;
    public TextMeshProUGUI rightName;
    public Slider leftHp;
    public Slider rightHp;

    public Image Skill1CD_Mask;
    public Image Skill2CD_Mask;
    public Image Skill3CD_Mask;
    public Image SubstituteCD_Mask;

    [Header("查克拉豆")]
    public Slider leftChakraSlider;        // playerIndex 0 的豆
    public Slider rightChakraSlider;       // playerIndex 1 的豆

    private static readonly Color TimeNormal = Color.white;
    private static readonly Color TimeWarn = Color.red;

    public override void Init()
    {
        InitChakraSlider(leftChakraSlider);
        InitChakraSlider(rightChakraSlider);

        if (leftHp != null) { leftHp.minValue = 0; leftHp.wholeNumbers = true; }
        if (rightHp != null) { rightHp.minValue = 0; rightHp.wholeNumbers = true; }

        if (timeText != null) timeText.color = TimeNormal;
    }

    private static void InitChakraSlider(Slider s)
    {
        if (s == null) return;

        s.wholeNumbers = true;
        s.minValue = 0;
        s.maxValue = BattleInfo.MaxChakra;
        s.value = 0;
    }

    // ==================== 给逻辑层用的设置方法 ====================

    /// <summary>某一边的角色资料（头像 + 名字）</summary>
    public void SetPlayer(int side, CharacterData info, string playerName)
    {
        TextMeshProUGUI nameText = side == 0 ? leftName : rightName;
        if (nameText != null)
        {
            string charName = info != null ? info.CharacterName : "--";
            nameText.text = string.IsNullOrEmpty(playerName) ? charName : charName + "（" + playerName + "）";
        }
        Image icon = side == 0 ? leftImage : rightImage;
        if (icon == null || info == null) return;

        Sprite sprite = LoadSprite(info.CharacterImage);
        if (sprite != null) icon.sprite = sprite;
    }

    /// <summary>血条</summary>
    public void SetHp(int side, int hp, int maxHp)
    {
        Slider s = side == 0 ? leftHp : rightHp;
        if (s == null) return;

        s.maxValue = Mathf.Max(1, maxHp);
        s.value = Mathf.Clamp(hp, 0, maxHp);
    }

    /// <summary>查克拉豆（0 ~ MaxChakra）</summary>
    public void SetChakra(int side, int count)
    {
        Slider s = side == 0 ? leftChakraSlider : rightChakraSlider;
        if (s == null) return;

        s.value = Mathf.Clamp(count, 0, BattleInfo.MaxChakra);
    }

    /// <summary>本小局倒计时（秒）</summary>
    public void SetTimeLeft(float seconds)
    {
        if (timeText == null) return;

        float left = Mathf.Max(0f, seconds);

        timeText.text = Mathf.CeilToInt(left).ToString();
        timeText.color = left <= 10f ? TimeWarn : TimeNormal;
    }

    /// <summary>技能 CD 遮罩：1/2/3 = 技能，4 = 替身；ratio 1 = 刚进 CD，0 = 好了</summary>
    public void SetCd(int slot, float ratio)
    {
        Image mask;

        switch (slot)
        {
            case 1: mask = Skill1CD_Mask; break;
            case 2: mask = Skill2CD_Mask; break;
            case 3: mask = Skill3CD_Mask; break;
            case 4: mask = SubstituteCD_Mask; break;
            default: return;
        }

        if (mask != null) mask.fillAmount = Mathf.Clamp01(ratio);
    }

    // ==================== 小工具 ====================

    public static Sprite LoadSprite(string resName)
    {
        if (string.IsNullOrEmpty(resName)) return null;
        try { return ABMgr.Instance().LoadRes<Sprite>("character", resName); }
        catch { return null; }
    }
}