using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 一条战绩。挂在列表项上，由 BattleRecordPanel 实例化后调 Init。
/// </summary>
public class BattleHistory : MonoBehaviour
{
    [Header("名字")]
    public TextMeshProUGUI myName;
    public TextMeshProUGUI enemyName;

    [Header("角色头像")]
    public Image myCharacter1Image;
    public Image myCharacter2Image;
    public Image enemyCharacter1Image;
    public Image enemyCharacter2Image;

    [Header("胜负")]
    public TextMeshProUGUI isWin;


    [Header("颜色")]
    public Color winColor = new Color(1f, 0.83f, 0.25f);
    public Color loseColor = new Color(0.55f, 0.55f, 0.58f);

    /// <summary>用一条战绩初始化这一行</summary>
    public void Init(BattleRecord record)
    {
        if (record == null) return;

        bool win = record.win == 1;

        // 我的名字 = 当前登录的账号（记录里只存了对手名）
        if (myName != null) myName.text = GameData.UserName;

        if (enemyName != null)
            enemyName.text = string.IsNullOrEmpty(record.enemyName) ? "未知对手" : record.enemyName;

        if (isWin != null)
        {
            isWin.text = win ? "胜利" : "失败";
            isWin.color = win ? winColor : loseColor;
        }

        string[] mine = Split(record.myCharacters);
        string[] enemy = Split(record.enemyCharacters);

        SetImage(myCharacter1Image, mine, 0);
        SetImage(myCharacter2Image, mine, 1);
        SetImage(enemyCharacter1Image, enemy, 0);
        SetImage(enemyCharacter2Image, enemy, 1);
    }

    // ================== 内部 ==================

    private static string[] Split(string s)
    {
        if (string.IsNullOrEmpty(s)) return new string[0];
        return s.Split(',');
    }

    private static void SetImage(Image img, string[] names, int index)
    {
        if (img == null) return;

        if (index >= names.Length)
        {
            img.enabled = false;
            return;
        }

        string characterName = names[index].Trim();
        CharacterData data = Find(characterName);

        Sprite sprite = null;
        if (data != null && !string.IsNullOrEmpty(data.CharacterImage))
        {
            try { sprite = ABMgr.Instance().LoadRes<Sprite>("character", data.CharacterImage); }
            catch { sprite = null; }
        }

        img.enabled = sprite != null;
        if (sprite != null) img.sprite = sprite;
    }

    private static CharacterData Find(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (GameData.characterDatas == null || GameData.characterDatas.characterdatas == null) return null;

        return GameData.characterDatas.characterdatas.Find(c => c != null && c.CharacterName == name);
    }
}
