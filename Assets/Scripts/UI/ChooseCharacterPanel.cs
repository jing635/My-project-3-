using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChooseCharacterPanel : BasePanel
{
    public ScrollRect svChooseCharacter;
    public Button btnLast;
    public Button btnNext;
    public Button btnSure;

    private int currentPageIndex;

    // 两个出战位（预制体里的 FristCharacter / SecondCharacter）
    private ChooseCharacterButton firstBtn;
    private ChooseCharacterButton secondBtn;

    private Image firstImage;
    private TextMeshProUGUI firstNameText;
    private Image secondImage;
    private TextMeshProUGUI secondNameText;

    public override void Init()
    {
        // 出战位的子节点叫 Image / CharacterNameText (TMP)
        Transform fir = transform.Find("FristCharacter");
        if (fir != null)
        {
            firstImage = fir.Find("Image").GetComponent<Image>();
            firstNameText = fir.Find("CharacterNameText (TMP)").GetComponent<TextMeshProUGUI>();
        }

        Transform sec = transform.Find("SecondCharacter");
        if (sec != null)
        {
            secondImage = sec.Find("Image").GetComponent<Image>();
            secondNameText = sec.Find("CharacterNameText (TMP)").GetComponent<TextMeshProUGUI>();
        }

        // 一开始两个位都是空的
        ClearSlot(firstImage, firstNameText);
        ClearSlot(secondImage, secondNameText);

        // ★ 只加载自己拥有的角色
        LoadUser_Character(GetOwnedCharacters());

        btnLast.onClick.AddListener(() =>
        {
            currentPageIndex = PageTool.OnClickPrevPage(svChooseCharacter, currentPageIndex);
        });

        btnNext.onClick.AddListener(() =>
        {
            currentPageIndex = PageTool.OnClickNextPage(svChooseCharacter, currentPageIndex);
        });

        btnSure.onClick.AddListener(OnClickSure);

        RefreshSureButton();
    }

    // ==================== 只取玩家拥有的角色 ====================
    private List<CharacterData> GetOwnedCharacters()
    {
        List<CharacterData> result = new List<CharacterData>();

        if (GameData.characterDatas == null || GameData.characterDatas.characterdatas == null) return result;
        if (GameData.user_CharacterDatas == null) return result;

        foreach (CharacterData c in GameData.characterDatas.characterdatas)
        {
            // 按名字对上才算拥有（服务器查 user_character 表用的也是这个字段）
            if (GameData.user_CharacterDatas.Any(u => u.CharacterName == c.CharacterName))
                result.Add(c);
        }

        result.Sort((a, b) => a.CharacterId.CompareTo(b.CharacterId));
        return result;
    }

    private void LoadUser_Character(List<CharacterData> datas)
    {
        Transform tf = svChooseCharacter.content.transform;

        foreach (Transform child in tf)
        {
            Destroy(child.gameObject);
        }

        if (datas.Count == 0)
        {
            Tip("你还没有任何角色");
            return;
        }

        GameObject buttonPrefab = Resources.Load<GameObject>("UI/ChooseCharacterButton");
        GameObject pagePrefab = Resources.Load<GameObject>("UI/ChooseCharacterPage");

        int totalPages = (datas.Count + 14) / 15;

        for (int i = 0; i < totalPages; i++)
        {
            GameObject page = Instantiate(pagePrefab);
            page.transform.SetParent(tf, false);

            for (int j = 0; j < 15; j++)
            {
                int index = i * 15 + j;
                if (index >= datas.Count) break;

                GameObject btnObj = Instantiate(buttonPrefab);
                btnObj.transform.SetParent(page.transform, false);

                ChooseCharacterButton btn = btnObj.GetComponent<ChooseCharacterButton>();
                if (btn != null) btn.InitInfo(datas[index], this);
            }
        }

        Canvas.ForceUpdateCanvases();
        currentPageIndex = PageTool.JumpToPage(svChooseCharacter, 0);
    }

    // ==================== 点角色按钮：已选中就取消，没选就选上 ====================
    public void OnClickCharacter(ChooseCharacterButton btn)
    {
        if (btn == null) return;

        // ---- 已经选了 → 取消选中 ----
        if (btn.isSelected)
        {
            if (firstBtn == btn)
            {
                firstBtn = null;
                ClearSlot(firstImage, firstNameText);
            }
            else if (secondBtn == btn)
            {
                secondBtn = null;
                ClearSlot(secondImage, secondNameText);
            }

            btn.SetSelected(false);
            RefreshSureButton();
            return;
        }

        // ---- 没选 → 选上 ----
        if (firstBtn == null)
        {
            firstBtn = btn;
            ShowInSlot(firstImage, firstNameText, btn);
            btn.SetSelected(true);
            RefreshSureButton();
        }
        else if (secondBtn == null)
        {
            secondBtn = btn;
            ShowInSlot(secondImage, secondNameText, btn);
            btn.SetSelected(true);
            RefreshSureButton();
        }
        else
        {
            Tip("只能选择两个出战角色");
            return;
        }
    }

    private void ShowInSlot(Image img, TextMeshProUGUI txt, ChooseCharacterButton btn)
    {
        CharacterData c = btn.Data;

        Sprite sp = ABMgr.Instance().LoadRes<Sprite>("character", c.CharacterImage);

        if (img != null)
        {
            img.sprite = sp;
            img.enabled = sp != null;
        }
        if (txt != null) txt.text = c.CharacterName;
    }

    private void ClearSlot(Image img, TextMeshProUGUI txt)
    {
        if (img != null)
        {
            img.sprite = null;
            img.enabled = false;
        }
        if (txt != null) txt.text = "";
    }

    //两个位置都有人，按钮才可点
    private void RefreshSureButton()
    {
        if (btnSure != null) btnSure.interactable = (firstBtn != null && secondBtn != null);
    }

    private void OnClickSure()
    {
        NetMgr.Instance.Battle.Send(new ChooseCharacterReq
        {
            userId = GameData.UserId,
            roomId = GameData.Roomid,
            playerIndex = BattleInfo.PlayerIndex,  
            CharacterName1 = firstBtn.Data.CharacterName,
            CharacterName2 = secondBtn.Data.CharacterName
        });
    }

    private void Tip(string text)
    {
        UIManager.Instance.ShowPanel<TipPanel>().Show(text);
    }
}