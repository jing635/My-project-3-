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

    public override void Init()
    {
        
    }
}