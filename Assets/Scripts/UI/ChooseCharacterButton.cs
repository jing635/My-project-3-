using UnityEngine;
using UnityEngine.UI;

public class ChooseCharacterButton : MonoBehaviour
{
    public Button selfButton;

    public bool isSelected;         // ★ 是否被选中

    private CharacterData data;
    private ChooseCharacterPanel owner;
    private Image icon;

    public CharacterData Data { get { return data; } }

    public void InitInfo(CharacterData character, ChooseCharacterPanel panel)
    {
        data = character;
        owner = panel;

        icon = selfButton.GetComponent<Image>();
        if (icon != null)
            icon.sprite = ABMgr.Instance().LoadRes<Sprite>("character", character.CharacterImage);

        SetSelected(false);

        selfButton.onClick.AddListener(() =>
        {
            if (owner != null) owner.OnClickCharacter(this);
        });
    }

    /// <summary>设置选中状态：选中变浅灰，取消恢复原色</summary>
    public void SetSelected(bool value)
    {
        isSelected = value;

        if (icon != null)
            icon.color = value ? new Color(0.7f, 0.7f, 0.7f, 1f) : Color.white;
    }
}