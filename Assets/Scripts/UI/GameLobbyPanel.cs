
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
        // ---- 排队中：弹面板 + 起倒计时 ----
        if (res.code == MatchCode.Queued)
        {
            MatchPanel panel = UIManager.Instance.ShowPanel<MatchPanel>();
            panel.btnCancel.interactable = false;

            if (TickCorotine != null) { StopCoroutine(TickCorotine); TickCorotine = null; }
            TickCorotine = StartCoroutine(TickRoutine(res.message, 0));
            return;
        }

        // ---- 配对成功：停倒计时、连战斗服 ----
        if (res.code == MatchCode.Succeed)
        {
            if (TickCorotine != null) { StopCoroutine(TickCorotine); TickCorotine = null; }

            GameData.Roomid = res.roomId;
            GameData.EnemyName = res.enemyName;
            BattleInfo.PlayerIndex = res.playerIndex; 

            if (!NetMgr.Instance.Battle.Connect(res.ip, res.port))
            {
                UIManager.Instance.HidePanel<MatchPanel>();
                UIManager.Instance.ShowPanel<TipPanel>().Show("战斗服连接失败，请确认已启动");
                return;
            }

            UIManager.Instance.HidePanel<MatchPanel>();
            UIManager.Instance.ShowPanel<ChooseCharacterPanel>();
            return;
        }

        // ---- 已取消 / 取消失败：面板在点按钮时已经关了，这里只收拾残留 ----
        if (TickCorotine != null) { StopCoroutine(TickCorotine); TickCorotine = null; }
        UIManager.Instance.HidePanel<MatchPanel>();          // 不存在时是空操作，安全

        if (res.code == MatchCode.Fail)
            UIManager.Instance.ShowPanel<TipPanel>().Show(res.message);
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
    }
}

