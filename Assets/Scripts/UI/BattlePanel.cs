using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗 HUD。挂在 BattleScene 的 BattlrPanel 上，引用全拖。
/// 左边 = playerIndex 0，右边 = playerIndex 1（和 LoadingPanel 的左右一致）。
/// </summary>
public class BattlePanel : BasePanel
{
    // 场景里的两个 player：运行时找
    private PlayerObject leftPlayer;
    private PlayerObject rightPlayer;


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
    public Slider leftChakraSlider;        // 左边（playerIndex 0）的豆
    public Slider rightChakraSlider;       // 右边（playerIndex 1）的豆

    private int lastLeftChakra = -1;
    private int lastRightChakra = -1;


    
     // ---- 结束判定 ----
    private bool leftLost;                 // 本小局左边已经判过负
    private bool rightLost;                // 本小局右边已经判过负
    private int myLoss;                    // 我方已经倒下几个
    private int enemyLoss;                 // 对面已经倒下几个
    private bool battleOver;


    public override void Init()
    {
        BindPlayers();

        InitChakraSlider(leftChakraSlider);
        InitChakraSlider(rightChakraSlider);

        Refresh();
    }

    private void BindPlayers()
    {
        leftPlayer = null;
        rightPlayer = null;

        PlayerObject[] all = FindObjectsOfType<PlayerObject>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (all[i].playerIndex == 0) leftPlayer = all[i];
            else if (all[i].playerIndex == 1) rightPlayer = all[i];
        }
    }

    private void InitChakraSlider(Slider s)
    {
        if (s == null) return;

        s.wholeNumbers = true;                 // 只能整数
        s.minValue = 0;
        s.maxValue = BattleInfo.MaxChakra;     // 4
        s.value = 0;
    }

    /// <summary>按 playerIndex 判负</summary>
    /// <param name="loseIndex">输的那一方：0 = 左，1 = 右（两台机器传的值一定相同）</param>
    /// <param name="reason">只用于日志和表现，不参与逻辑</param>
    public void LoseRound(int loseIndex, string reason = null)
    {
        if (battleOver) return;
        if (loseIndex != 0 && loseIndex != 1) return;

        // 本小局同一边只算一次（血被打空、倒计时归零可能撞在一起）
        if (loseIndex == 0)
        {
            if (leftLost) return;
            leftLost = true;
        }
        else
        {
            if (rightLost) return;
            rightLost = true;
        }

        bool mine = (BattleInfo.PlayerIndex == loseIndex);
        if (mine) myLoss++;
        else enemyLoss++;

        Debug.Log("[BattlePanel] " + (mine ? "我方" : "对面") + "输掉本小局（"
            + (string.IsNullOrEmpty(reason) ? "血量归零" : reason)
            + "），比分 " + myLoss + " : " + enemyLoss);

        // ---- 整局结束 ----
        if (myLoss >= 2 || enemyLoss >= 2)
        {
            battleOver = true;
            StopInput();
            if (FrameSyncMgr.Instance != null) FrameSyncMgr.Instance.StopBattle();
            BattleDataMgr.EndBattle(myLoss < 2);      // 我只输了 0/1 个 = 我赢
            return;
        }

        // ---- 还有替补：换人 + 重新加载 ----
        if (mine) BattleInfo.SwitchMyCharacter(1);
        else BattleInfo.SwitchEnemyCharacter(1);

        // 本小局结束，立刻停帧：不要再收帧、也不要再上报输入
        if (FrameSyncMgr.Instance != null) FrameSyncMgr.Instance.StopBattle();

        LoadingPanel lp = UIManager.Instance.GetPanel<LoadingPanel>();
        if (lp != null) lp.ShowSwitch(mine);
        else Debug.LogError("[BattlePanel] 找不到 LoadingPanel");
    }

    /// <summary>按角色判负（知道是哪个 RoleObject 的时候用）</summary>
    public void LoseRound(PlayerObject loser, string reason = null)
    {
        if (loser == null) return;
        LoseRound(loser.playerIndex, reason);
    }

    private void Update()
    {
        // 血条每帧刷（原来只在 Refresh 时刷一次，掉血不会动）
        if (leftPlayer != null && leftHp != null) leftHp.value = leftPlayer.Hp;
        if (rightPlayer != null && rightHp != null) rightHp.value = rightPlayer.Hp;

        // 我在哪边，CD 就显示哪边的
        PlayerObject me = BattleInfo.IsLeftPlayer ? leftPlayer : rightPlayer;
        if (me == null) return;

        // 查克拉豆：左右各一根，变了才刷
        if (lastLeftChakra != BattleInfo.leftChakra)
        {
            lastLeftChakra = BattleInfo.leftChakra;
            SetChakra(true, lastLeftChakra);
        }

        if (lastRightChakra != BattleInfo.rightChakra)
        {
            lastRightChakra = BattleInfo.rightChakra;
            SetChakra(false, lastRightChakra);
        }

        SetCd(Skill1CD_Mask, me.GetCdRatio(me.skill1ActionId));
        SetCd(Skill2CD_Mask, me.GetCdRatio(me.skill2ActionId));
        SetCd(Skill3CD_Mask, me.GetCdRatio(me.skill3ActionId));
        SetCd(SubstituteCD_Mask, me.SubstituteCdRatio);

        // 死亡判定：谁血掉到 0，每人只处理一次
        if (battleOver) return;

        // 本小局剩余时间
        if (timeText != null && FrameSyncMgr.Instance != null)
        {
            float left = FrameSyncMgr.Instance.RoundTimeLeft;

            timeText.text = Mathf.CeilToInt(left).ToString();
            timeText.color = left <= 10f ? Color.red : Color.white;
        }

        // 血量打空 → 判负（去重和比分都在 LoseRound 里）
        if (!battleOver && leftPlayer != null && leftPlayer.Hp <= 0)
            LoseRound(0, "血量归零");

        if (!battleOver && rightPlayer != null && rightPlayer.Hp <= 0)
            LoseRound(1, "血量归零");
    }

    /// <summary>设置某一边的查克拉豆（left = true 是左边）</summary>
    public void SetChakra(bool left, int count)
    {
        Slider s = left ? leftChakraSlider : rightChakraSlider;
        if (s == null) return;

        s.value = Mathf.Clamp(count, 0, BattleInfo.MaxChakra);
    }

    /// <summary>设置"我这边"的（技能命中后要主动调就用这个）</summary>
    public void SetChakra(int count)
    {
        SetChakra(BattleInfo.IsLeftPlayer, count);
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
        BindPlayers();

        Fill(leftPlayer, leftImage, leftName, leftHp);
        Fill(rightPlayer, rightImage, rightName, rightHp);

        lastLeftChakra = BattleInfo.leftChakra;
        lastRightChakra = BattleInfo.rightChakra;

        SetChakra(true, lastLeftChakra);
        SetChakra(false, lastRightChakra);

        if (timeText != null) timeText.color = Color.white;

        // ★ 新一小局：允许再次判定死亡（比分 myLoss/enemyLoss 不要清！）
        leftLost = false;
        rightLost = false;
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