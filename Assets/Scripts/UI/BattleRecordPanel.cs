using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战绩面板：读 GameData.BattleRecords，一条记录生成一个 BattleHistory。
/// 预制体：Assets/Resources/UI/BattleHistory.prefab
/// </summary>
public class BattleRecordPanel : BasePanel
{
    [Header("列表容器（ScrollView/Viewport/Content）")]
    public Transform content;

    [Header("按钮")]
    public Button btnClose;

    private const string ItemPath = "UI/BattleHistory";

    private BattleHistory itemPrefab;
    private readonly List<BattleHistory> items = new List<BattleHistory>();

    public override void Init()
    {
        if (btnClose != null) btnClose.onClick.AddListener(OnClickClose);

        itemPrefab = Resources.Load<BattleHistory>(ItemPath);
        if (itemPrefab == null)
            Debug.LogError("[BattleRecordPanel] 找不到预制体：Assets/Resources/" + ItemPath + ".prefab");

        Refresh();
    }

    private void OnClickClose()
    {
        AudioManager.Instance.PlayMusic("click");
        UIManager.Instance.HidePanel<BattleRecordPanel>();
    }

    /// <summary>按 GameData.BattleRecords 重新生成列表</summary>
    public void Refresh()
    {
        ClearItems();

        if (itemPrefab == null) return;
        if (content == null) { Debug.LogError("[BattleRecordPanel] content 没拖"); return; }

        List<BattleRecord> list = GameData.BattleRecords;
        if (list == null) return;

        for (int i = 0; i < list.Count; i++)
        {
            BattleHistory item = Instantiate(itemPrefab, content);
            item.gameObject.SetActive(true);
            item.transform.localScale = Vector3.one;
            item.Init(list[i]);
            items.Add(item);
        }

        Debug.Log("[BattleRecordPanel] 生成战绩 " + list.Count + " 条");
    }

    private void ClearItems()
    {
        for (int i = 0; i < items.Count; i++)
            if (items[i] != null) Destroy(items[i].gameObject);

        items.Clear();
    }
}