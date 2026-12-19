
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class GameLobbyPanel : BasePanel
{
    public Button btnSetting;
    public Button btnCharacter;
    public Button btnDuelArenaReal;
    public Coroutine TickCorotine;
    public Button btnBattleRecord;
    

    public override void Init()
    {
        NetMgr.Instance.On<MatchRes>(OnMatchRes);

        btnSetting.onClick.AddListener(OnClickSetting);
        btnCharacter.onClick.AddListener(OnClickCharacter);
        btnDuelArenaReal.onClick.AddListener(() =>
        {
            AudioManager.Instance.PlayMusic("click");
            //向服务器发起联机
            NetMgr.Instance.Send(new MatchReq());
        });
        
        btnBattleRecord.onClick.AddListener(()=>
        {
            AudioManager.Instance.PlayMusic("click");
            UIManager.Instance.ShowPanel<BattleRecordPanel>();
        });
    }

    private void OnClickSetting()
    {
        AudioManager.Instance.PlayMusic("click");
        UIManager.Instance.HidePanel<GameLobbyPanel>();
        UIManager.Instance.ShowPanel<SettingPanel>();
    }

    private void OnClickCharacter()
    {
        AudioManager.Instance.PlayMusic("click");
        UIManager.Instance.HidePanel<GameLobbyPanel>();
        UIManager.Instance.ShowPanel<CharacterPanel>();
    }

    private void OnMatchRes(MatchRes res)
    {
        MatchPanel panel = UIManager.Instance.ShowPanel<MatchPanel>();
        panel.btnCancel.interactable = false;
        if (res.code == 0)
        {
            int seconds = 0;
            TickCorotine = StartCoroutine(TickRoutine(res.message,seconds));
        }
        else if (res.code == 1)
        {
            if (TickCorotine != null) { StopCoroutine(TickCorotine); TickCorotine = null; }

            //更新面板信息 连入战斗服 显示choosecharacterpanel
            panel.ChangeInfo(res.message);
            
            panel.btnCancel.interactable = false;

            GameData.Roomid = res.roomId; 
            GameData.EnemyName = res.enemyName; 
            if (!NetMgr.Instance.Battle.Connect(res.ip, res.port))
            {
                UIManager.Instance.HidePanel<MatchPanel>();       // ← 补这句
                UIManager.Instance.ShowPanel<TipPanel>().Show("战斗服连接失败，请确认已启动");
                return;                                            // ShowPanel<GameLobbyPanel>() 可以删，大厅一直在
            }
            UIManager.Instance.ShowPanel<ChooseCharacterPanel>();

        }
        
    }
    IEnumerator TickRoutine(string str, int seconds)
    {
        MatchPanel panel = UIManager.Instance.GetPanel<MatchPanel>();

        while (panel != null)
        {
            panel.ChangeInfo(str + "(" + seconds + ")");
            if (seconds == 3) panel.btnCancel.interactable = true;

            yield return new WaitForSeconds(1f);
            seconds++;

            panel = UIManager.Instance.GetPanel<MatchPanel>();   // 被销毁就退出
        }

        TickCorotine = null;
    }
    public void StopTick()
    {
        StopCoroutine(TickCorotine);
        UIManager.Instance.HidePanel<MatchPanel>();
    }
}

