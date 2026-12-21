using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗加载界面（纯表现层）。
///
/// 只干两件事：把角色头像/名字摆进 4 个格子、把进度条画出来。
/// 判断全在 BattleDataMgr：什么时候进、加载谁、什么时候换人，都由它决定。
///
/// 对外只有两个方法：
///   ShowFirstTime(chars, 进度) 第一次进战斗：双方各 2 个，4 个格子全亮
///   ShowSwitch(chars, 进度)    有人死换人：只亮双方当前上场的 2 个，另外 2 个格子失活
/// 两个方法的 chars 顺序都是「我方在前、敌方在后」，进度是 0~1。
/// </summary>
public class LoadingPanel : BasePanel
{
    public TextMeshProUGUI User1NameText;      // 我方名字
    public TextMeshProUGUI User2NameText;      // 对手名字

    [Header("4 个头像位：0/1 我方，2/3 敌方（拖场景里的物体）")]
    public GameObject[] slots = new GameObject[4];
    public Image[] portraits = new Image[4];
    public TextMeshProUGUI[] names = new TextMeshProUGUI[4];

    [Header("进度（拖）")]
    public Slider progress;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI tipText;

    // 上一次摆过的角色，避免每帧重复加载头像
    private readonly CharacterData[] shown = new CharacterData[4];

    public override void Init()
    {
    }

    /// <summary>第一次进战斗：chars = { 我方首发, 我方替补, 敌方首发, 敌方替补 }</summary>
    public void ShowFirstTime(CharacterData[] chars, float value)
    {
        SetSlot(0, At(chars, 0));
        SetSlot(1, At(chars, 1));
        SetSlot(2, At(chars, 2));
        SetSlot(3, At(chars, 3));

        Show(value);
    }

    /// <summary>换人：chars = { 我方当前, 敌方当前 }，另外两个格子失活</summary>
    public void ShowSwitch(CharacterData[] chars, float value)
    {
        SetSlot(0, At(chars, 0));
        SetSlot(1, null);
        SetSlot(2, At(chars, 1));
        SetSlot(3, null);

        Show(value);
    }

    // ==================== 内部 ====================

    private void Show(float value)
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        BindUserNames();
        SetProgress(value);
    }

    private static CharacterData At(CharacterData[] chars, int i)
    {
        if (chars == null || i < 0 || i >= chars.Length) return null;
        return chars[i];
    }

    private void SetSlot(int i, CharacterData data)
    {
        if (i < 0 || i >= shown.Length) return;

        bool active = data != null;

        if (slots != null && i < slots.Length && slots[i] != null)
            slots[i].SetActive(active);

        if (!active)
        {
            shown[i] = null;
            return;
        }

        if (shown[i] == data) return;      // 同一个角色，不重复刷
        shown[i] = data;

        if (portraits != null && i < portraits.Length && portraits[i] != null)
        {
            Sprite sprite = LoadSprite(data.CharacterImage);
            if (sprite != null) portraits[i].sprite = sprite;
        }

        if (names != null && i < names.Length && names[i] != null)
            names[i].text = data.CharacterName;
    }

    /// <summary>加载界面左右两边的用户名：左边是我，右边是对手</summary>
    private void BindUserNames()
    {
        if (User1NameText != null)
            User1NameText.text = string.IsNullOrEmpty(GameData.UserName) ? "我" : GameData.UserName;

        if (User2NameText != null)
            User2NameText.text = string.IsNullOrEmpty(GameData.EnemyName) ? "对手" : GameData.EnemyName;
    }

    private void SetProgress(float value)
    {
        value = Mathf.Clamp01(value);

        if (progress != null) progress.value = value;
        if (progressText != null) progressText.text = Mathf.RoundToInt(value * 100f) + "%";

        if (tipText != null)
            tipText.text = value >= 1f ? "进入战斗" : (value >= 0.9f ? "等待对手加载…" : "加载中…");
    }

    private static Sprite LoadSprite(string resName)
    {
        if (string.IsNullOrEmpty(resName)) return null;
        try { return ABMgr.Instance().LoadRes<Sprite>("character", resName); }
        catch { return null; }
    }
}