using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TipPanel : BasePanel
{
    public Button btnsure;
    public TextMeshProUGUI tip;

    private Action onSure;          // 点确定之后额外做的事（只执行一次）

    public override void Init()
    {
        btnsure.onClick.AddListener(OnClickSure);
    }

    private void OnClickSure()
    {
        UIManager.Instance.HidePanel<TipPanel>();

        Action cb = onSure;
        onSure = null;              // 清掉，避免下次误触发
        if (cb != null) cb();
    }

    /// <summary>普通提示：点了就关</summary>
    public void Show(string info)
    {
        tip.text = info;
        onSure = null;
    }

    /// <summary>需要玩家点确定后再做别的事，用这个</summary>
    public void Show(string info, Action onConfirm)
    {
        tip.text = info;
        onSure = onConfirm;
    }
}