public class BattleUserInfo
{
    public string userName;
    public bool isleft;
    public CharacterData[] characters;
    
    public void Apply(string name, int index, string character1Name, string character2Name)
    {
        userName = name;
        isleft = index == 0;
        characters[0] = FindCharacterData(character1Name);
        characters[1] = FindCharacterData(character2Name);
    }

    private CharacterData FindCharacterData(string charactername)
    {
        CharacterData data = new CharacterData();

        for(int i = 0; i < GameData.characterDatas.characterdatas.Count; i++)
        {
            if(GameData.characterDatas.characterdatas[i].CharacterName == charactername)
            {
                data = GameData.characterDatas.characterdatas[i];
                return data;
            }  
        }

        return null;
    }
}