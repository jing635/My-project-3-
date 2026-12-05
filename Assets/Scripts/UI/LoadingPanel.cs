using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 战斗加载界面。挂在 BattleScene 的 Canvas 下，所有引用在 Inspector 里拖。
///
/// 两种模式：
///   第一次（进场景）：显示我方 2 个 + 敌方 2 个，共 4 个；
///   换人后（有人死）：只显示「双方上场」2 个。
/// 两种模式都只加载 2 个角色（双方上场那两个）的状态机 + 动画表 + 伤害表。
/// </summary>
public class LoadingPanel : BasePanel
{
    public TextMeshProUGUI User1NameText;
    public TextMeshProUGUI User2NameText;
    [Header("4 个头像位：0/1 我方，2/3 敌方（拖场景里的物体）")]
    public GameObject[] slots = new GameObject[4];
    public Image[] portraits = new Image[4];
    public TextMeshProUGUI[] names = new TextMeshProUGUI[4];

    [Header("进度（拖）")]
    public Slider progress;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI tipText;

    [Header("场景里的两个 player（拖）")]
    public PlayerObject leftPlayer;    // playerIndex 0，场景左边
    public PlayerObject rightPlayer;   // playerIndex 1，场景右边

    [Header("战斗 HUD（拖，加载完刷一下）")]
    public BattlePanel battePanel;

    public override void Init()
    {
        // 场景一进来就是第一次加载
        ShowFirstTime();
    }

    // ==================== 两种显示模式 ====================
    public void ShowFirstTime()
    {
        gameObject.SetActive(true);

        SetSlot(0, BattleInfo.MyTeam[0], true);
        SetSlot(1, BattleInfo.MyTeam[1], true);
        SetSlot(2, BattleInfo.EnemyTeam[0], false);
        SetSlot(3, BattleInfo.EnemyTeam[1], false);

        Restart(true);
    }

    public void ShowSwitch()
    {
        gameObject.SetActive(true);

        // 只显示双方上场两个。用中间两个位置（1、2），看着对称；
        // 想换成别的两个位置，改这里和 Hide 的那些下标就行。
        SetSlot(0, null, true);
        SetSlot(1, MineCurrent, true);
        SetSlot(2, EnemyCurrent, false);
        SetSlot(3, null, false);

        Restart(false);
    }

    private static CharacterData MineCurrent
    {
        get { return BattleInfo.myCurrentCharacter != null ? BattleInfo.myCurrentCharacter : BattleInfo.MyTeam[0]; }
    }

    private static CharacterData EnemyCurrent
    {
        get { return BattleInfo.enemyCurrentCharacter != null ? BattleInfo.enemyCurrentCharacter : BattleInfo.EnemyTeam[0]; }
    }

    private void Restart(bool firstTime)
    {
        StopAllCoroutines();
        StartCoroutine(LoadRoutine(firstTime));
    }

    // ==================== 协程：只加载双方上场两个 ====================
    private IEnumerator LoadRoutine(bool firstTime)
    {
        CharacterData mine = firstTime ? BattleInfo.MyTeam[0] : MineCurrent;
        CharacterData theirs = firstTime ? BattleInfo.EnemyTeam[0] : EnemyCurrent;

        // 画面两边一致：playerIndex 0 的人在左边，1 的人在右边
        CharacterData leftInfo = BattleInfo.IsLeftPlayer ? mine : theirs;
        CharacterData rightInfo = BattleInfo.IsLeftPlayer ? theirs : mine;

        Container leftActions = null, rightActions = null;
        Container leftDmgs = null, rightDmgs = null;
        RuntimeAnimatorController leftCtrl = null, rightCtrl = null;

        SetProgress(0.05f, "加载 " + leftInfo.CharacterName + " …");
        yield return LoadChara(leftInfo,
            a => leftActions = a, d => leftDmgs = d, c => leftCtrl = c,
            p => SetProgress(Mathf.Lerp(0.05f, 0.5f, p), "加载 " + leftInfo.CharacterName + " 的动画/伤害表…"));

        SetProgress(0.5f, "加载 " + rightInfo.CharacterName + " …");
        yield return LoadChara(rightInfo,
            a => rightActions = a, d => rightDmgs = d, c => rightCtrl = c,
            p => SetProgress(Mathf.Lerp(0.5f, 0.95f, p), "加载 " + rightInfo.CharacterName + " 的动画/伤害表…"));

        // 贴到两个 player 上（左边永远是 playerIndex 0）
        leftPlayer.Apply(leftInfo, 0, leftCtrl, leftActions, leftDmgs);
        rightPlayer.Apply(rightInfo, 1, rightCtrl, rightActions, rightDmgs);

        leftPlayer.Enemy = rightPlayer;
        rightPlayer.Enemy = leftPlayer;

        if (battePanel != null) battePanel.Refresh();

        Debug.Log("[LoadingPanel] 装配完成：我在" + (BattleInfo.IsLeftPlayer ? "左边" : "右边")
            + "（两个客户端看到的是同一幅画面，不镜像）");

        SetProgress(1f, "进入战斗");
        yield return new WaitForSecondsRealtime(0.15f);

        gameObject.SetActive(false);
    }

    /// <summary>加载一个角色：状态机 + 动画表 + 伤害表（一次只处理一个角色）</summary>
    private IEnumerator LoadChara(CharacterData info,
                                 System.Action<Container> onActions,
                                 System.Action<Container> onDmgs,
                                 System.Action<RuntimeAnimatorController> onCtrl,
                                 System.Action<float> onProgress)
    {
        if (info == null)
        {
            if (onProgress != null) onProgress(1f);
            yield break;
        }

        // ---- 状态机 ----
        RuntimeAnimatorController ctrl = LoadControllerByKey(info.CharacterName);
        if (ctrl == null && info.CharacterName != "shouju1")
        {
            Debug.LogWarning("[LoadingPanel] 没有 " + info.CharacterName + " 的状态机，先共用 shouju1");
            ctrl = LoadControllerByKey("shouju1");
        }
        if (onCtrl != null) onCtrl(ctrl);
        if (onProgress != null) onProgress(0.3f);
        yield return null;

        // ---- 动画表 ----
        if (onActions != null) onActions(LoadActionTable(info.CharacterName));
        if (onProgress != null) onProgress(0.7f);
        yield return null;

        // ---- 伤害表 ----
        if (onDmgs != null) onDmgs(LoadDmgTable(info.CharacterName));
        if (onProgress != null) onProgress(1f);
    }

    // ==================== 资源 / 表 ====================
    private static RuntimeAnimatorController LoadControllerByKey(string key)
    {
        // 正式走 Resources：Assets/Resources/Animator/{key}.controller
        RuntimeAnimatorController c = Resources.Load<RuntimeAnimatorController>("Animator/" + key);
        if (c != null) return c;

#if UNITY_EDITOR
        // Editor 下直接按路径拿，省得先搬资源
        c = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/animator/" + key + ".controller");
#endif
        return c;
    }

    private static Container LoadActionTable(string key)
    {
        try
        {
            Container table = BinaryDataMgr.Instance.GetTable(key + "ActionContainer");
            if (table != null) return table;

            BinaryDataMgr.Instance.LoadTable<shouju1ActionContainer, shouju1Action>();
            return BinaryDataMgr.Instance.GetTable(key + "ActionContainer");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[LoadingPanel] 动画表加载失败：" + e.Message);
            return null;
        }
    }

    private static Container LoadDmgTable(string key)
    {
        try
        {
            Container table = BinaryDataMgr.Instance.GetTable(key + "DmgContainer");
            if (table != null) return table;

            BinaryDataMgr.Instance.LoadTable<shouju1DmgContainer, shouju1Dmg>();
            return BinaryDataMgr.Instance.GetTable(key + "DmgContainer");
        }
        catch (System.Exception e)
        {
            // shouju1Dmg.t 现在是旧版（少 f_Check_Range），这里会报，重新导一次表
            Debug.LogError("[LoadingPanel] 伤害表加载失败：" + e.Message);
            return null;
        }
    }

    // ==================== 小工具 ====================
    private void SetSlot(int i, CharacterData data, bool mine)
    {
        if (i < 0 || i >= slots.Length) return;

        if (slots[i] != null) slots[i].SetActive(data != null);
        if (data == null) return;

        if (portraits != null && i < portraits.Length && portraits[i] != null)
        {
            Sprite sprite = LoadSprite(data.CharacterImage);
            if (sprite != null) portraits[i].sprite = sprite;
        }

        if (names != null && i < names.Length && names[i] != null)
            names[i].text = data.CharacterName;
    }

    private void SetProgress(float value, string tip)
    {
        value = Mathf.Clamp01(value);
        if (progress != null) progress.value = value;
        if (progressText != null) progressText.text = Mathf.RoundToInt(value * 100f) + "%";
        if (tipText != null) tipText.text = tip;
    }

    private static Sprite LoadSprite(string resName)
    {
        if (string.IsNullOrEmpty(resName)) return null;
        try { return ABMgr.Instance().LoadRes<Sprite>("character", resName); }
        catch { return null; }
    }
}