using System.Collections;
using System.Collections.Generic;
using Microsoft.Unity.VisualStudio.Editor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;


public class LoadingPanel : BasePanel
{
    public TextMeshProUGUI user1NameText;
    public TextMeshProUGUI user2NameText;

    private bool isFrist;

    public override void Init()
    {
        
    }

    public override void ShowMe()
    {
        base.ShowMe();

        if(isFrist)
        {
            GameObject loadingCharacterPrefab = Resources.Load<GameObject>("UI/LoadingCharacter");
            GameObject character1Obj = Instantiate(loadingCharacterPrefab, this.transform);
            character1Obj.GetComponent<LoadingCharacter>().SetCharacter(BattleInfo.MyTeam[0].CharacterName);
            character1Obj.GetComponent<RectTransform>().anchoredPosition = new Vector2(-300, 0);

            GameObject character2Obj = Instantiate(loadingCharacterPrefab, this.transform);
            character2Obj.GetComponent<LoadingCharacter>().SetCharacter(BattleInfo.MyTeam[1].CharacterName);
            character2Obj.GetComponent<RectTransform>().anchoredPosition = new Vector2(-700, 0);

            GameObject character3Obj = Instantiate(loadingCharacterPrefab, this.transform);
            character3Obj.GetComponent<LoadingCharacter>().SetCharacter(BattleInfo.EnemyTeam[0].CharacterName);
            character3Obj.GetComponent<RectTransform>().anchoredPosition = new Vector2(300, 0);

            GameObject character4Obj = Instantiate(loadingCharacterPrefab, this.transform);
            character4Obj.GetComponent<LoadingCharacter>().SetCharacter(BattleInfo.EnemyTeam[1].CharacterName);
            character4Obj.GetComponent<RectTransform>().anchoredPosition = new Vector2(700, 0);

            
        }

        else
        {
            GameObject loadingCharacterPrefab = Resources.Load<GameObject>("UI/LoadingCharacter");
            GameObject character1Obj = Instantiate(loadingCharacterPrefab, this.transform);
            character1Obj.GetComponent<LoadingCharacter>().SetCharacter(BattleInfo.myCurrentCharacter.CharacterName);
            character1Obj.GetComponent<RectTransform>().anchoredPosition = new Vector2(-300, 0);

            GameObject character2Obj = Instantiate(loadingCharacterPrefab, this.transform);
            character2Obj.GetComponent<LoadingCharacter>().SetCharacter(BattleInfo.enemyCurrentCharacter.CharacterName);
            character2Obj.GetComponent<RectTransform>().anchoredPosition = new Vector2(300, 0);

        }
    }

   
    private IEnumerable LoadBattleScene()
    {
        SceneManager.LoadSceneAsync("BattleScene");
        yield return null;
    }
}
