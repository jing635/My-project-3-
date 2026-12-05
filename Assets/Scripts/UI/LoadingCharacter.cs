using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingCharacter : MonoBehaviour
{
    public Image characterImage;
    public TextMeshProUGUI characterName;

    public void SetCharacter(string characterName)
    {
        CharacterData characterData = GameData.characterDatas.characterdatas.Find(c => c.CharacterName == characterName);
        if (characterData != null)
        {
            this.characterImage.sprite = ABMgr.Instance().LoadRes<Sprite>("character", characterData.CharacterImage);
            this.characterName.text = characterData.CharacterName;
        }
        else
        {
            Debug.LogError($"CharacterData not found for characterName: {characterName}");
        }
    }

}
