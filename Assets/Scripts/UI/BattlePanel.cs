using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗 HUD。挂在 BattleScene 的 BattlrPanel 上，引用全拖。
/// 左边 = playerIndex 0，右边 = playerIndex 1（和 LoadingPanel 的左右一致）。
/// </summary>
public class BattlePanel : BasePanel
{
    public PlayerObject leftPlayer;
    public PlayerObject rightPlayer;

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
    public Slider chakraSlider;

    private int lastChakra = -1;


    [Header("有人死了要重新加载时用（拖场景里的 LoadingPanel）")]
    public LoadingPanel loadingPanel;

     // ---- 结束判定 ----
    private bool leftDeadHandled;
    private bool rightDeadHandled;
    private int myLoss;                    // 我方已经倒下几个
    private int enemyLoss;                 // 对面已经倒下几个
    private bool battleOver;


    public override void Init()
    {
        if (chakraSlider != null)
        {
            chakraSlider.wholeNumbers = true;          // 只能整数
            chakraSlider.minValue = 0;
            chakraSlider.maxValue = BattleInfo.MaxChakra;
            chakraSlider.value = 0;
        }

        Refresh();
    }

    private void Update()
    {
        // 血条每帧刷（原来只在 Refresh 时刷一次，掉血不会动）
        if (leftPlayer != null && leftHp != null) leftHp.value = leftPlayer.Hp;
        if (rightPlayer != null && rightHp != null) rightHp.value = rightPlayer.Hp;

        // 我在哪边，CD 就显示哪边的
        PlayerObject me = BattleInfo.IsLeftPlayer ? leftPlayer : rightPlayer;
        if (me == null) return;

        // 查克拉豆：直接读 BattleInfo，只显示自己这边的
        int myChakra = BattleInfo.IsLeftPlayer ? BattleInfo.leftChakra : BattleInfo.rightChakra;
        if (lastChakra != myChakra)
        {
            lastChakra = myChakra;
            SetChakra(myChakra);
        }

        SetCd(Skill1CD_Mask, me.GetCdRatio(me.skill1ActionId));
        SetCd(Skill2CD_Mask, me.GetCdRatio(me.skill2ActionId));
        SetCd(Skill3CD_Mask, me.GetCdRatio(me.skill3ActionId));
        SetCd(SubstituteCD_Mask, me.SubstituteCdRatio);

        // 死亡判定：谁血掉到 0，每人只处理一次
        if (battleOver) return;

        if (leftPlayer != null && leftPlayer.Hp <= 0 && !leftDeadHandled)
        {
            leftDeadHandled = true;
            HandleDead(leftPlayer);
        }

        if (rightPlayer != null && rightPlayer.Hp <= 0 && !rightDeadHandled)
        {
            rightDeadHandled = true;
            HandleDead(rightPlayer);
        }
    }

    public void SetChakra(int count)
    {
        if (chakraSlider == null) return;
        chakraSlider.value = Mathf.Clamp(count, 0, BattleInfo.MaxChakra);
    }

     private void HandleDead(PlayerObject p)
    {
        if (battleOver) return;

        bool mine = p.isLocal;
        if (mine) myLoss++; else enemyLoss++;

        Debug.Log("[BattlePanel] " + (mine ? "我方" : "对面") + "倒下一个，比分 " + myLoss + " : " + enemyLoss);

        if (myLoss >= 2 || enemyLoss >= 2)
        {
            battleOver = true;
            StopInput();
            BattleDataMgr.EndBattle(myLoss < 2);      // 我只死了 0/1 个 = 我赢
            return;
        }

        OnCharacterDead(mine);
    }

    private void StopInput()
    {
        if (leftPlayer != null) leftPlayer.inputSource = null;
        if (rightPlayer != null) rightPlayer.inputSource = null;
    }

    /// <summary>1 = 刚放完，0 = 可以再用</summary>
    private static void SetCd(Image a, float ratio)
    {
        if (a == null) return;
        a.fillAmount = ratio;
    }

    /// <summary>LoadingPanel 加载完会调这个</summary>
    public void Refresh()
    {
        Fill(leftPlayer, leftImage, leftName, leftHp);
        Fill(rightPlayer, rightImage, rightName, rightHp);

        int myChakra = BattleInfo.IsLeftPlayer ? BattleInfo.leftChakra : BattleInfo.rightChakra;
        lastChakra = myChakra;
        SetChakra(myChakra);
    }

    /// <summary>
    /// 某方角色死亡时调这里：换替补 → 重新走一次 LoadingPanel（只显示 2 个）。
    /// 你处理死亡的地方调 OnCharacterDead(true/false) 就行。
    /// </summary>
    public void OnCharacterDead(bool mine)
    {
        if (mine) BattleInfo.SwitchMyCharacter(1);
        else BattleInfo.SwitchEnemyCharacter(1);

        if (loadingPanel != null) loadingPanel.ShowSwitch(mine);
        else Debug.LogError("[BattePanel] loadingPanel 没拖");
    }

    private void Fill(PlayerObject p, Image icon, TextMeshProUGUI nameText, Slider hp)
    {
        if (p == null) return;

        if (nameText != null)
            nameText.text = (p.Info != null ? p.Info.CharacterName : "--") + (p.isLocal ? "（我）" : "");

        if (icon != null && p.Info != null)
        {
            Sprite sprite = LoadSprite(p.Info.CharacterImage);
            if (sprite != null) icon.sprite = sprite;
        }

        if (hp != null)
        {
            hp.maxValue = Mathf.Max(1, p.maxHp);
            hp.value = p.Hp;
        }
    }

    public static Sprite LoadSprite(string resName)
    {
        if (string.IsNullOrEmpty(resName)) return null;
        try { return ABMgr.Instance().LoadRes<Sprite>("character", resName); }
        catch { return null; }
    }
}