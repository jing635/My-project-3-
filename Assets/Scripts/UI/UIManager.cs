using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class UIManager 
{
    private static UIManager instance = new UIManager();

    public static UIManager Instance => instance;

    private Dictionary<string, BasePanel> panelDic = new Dictionary<string, BasePanel>();

    private Transform canvasTrans;

    private UIManager()
    {
        canvasTrans = GameObject.Find("Canvas").transform;

        GameObject.DontDestroyOnLoad(canvasTrans.gameObject);

        EnsureEventSystem();
    }

    /// <summary>
    /// 保证全场只有一个 EventSystem，并且它跟着常驻 Canvas 活到游戏结束。
    /// 场景里不要再放 EventSystem，否则每次 LoadScene 都会多一个。
    /// </summary>
    private static void EnsureEventSystem()
    {
        EventSystem[] all = Object.FindObjectsOfType<EventSystem>(true);

        // 已经有一个常驻的就留着
        EventSystem keep = null;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].gameObject.scene.name == "DontDestroyOnLoad")
            {
                keep = all[i];
                break;
            }
        }

        // 没有就造一个（本项目 Active Input Handling = Input Manager (Old)，用 StandaloneInputModule）
        if (keep == null)
        {
            GameObject go = new GameObject("EventSystem");
            keep = go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
            GameObject.DontDestroyOnLoad(go);
        }

        // 多出来的全删掉
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != keep)
                GameObject.Destroy(all[i].gameObject);
        }
    }

    public T ShowPanel<T>() where T : BasePanel
    {
        string panelName = typeof(T).Name;

        if (panelDic.ContainsKey(panelName))
        {
            return panelDic[panelName] as T;
        }

        GameObject prefab = Resources.Load<GameObject>("UI/" + panelName);

        if (prefab == null)
        {
            Debug.LogError($"找不到界面预制体：Assets/Resources/UI/{panelName}.prefab");
            return null;
        }

        GameObject panelObject = GameObject.Instantiate(prefab);

        panelObject.transform.SetParent(canvasTrans, false);

        T panel = panelObject.GetComponent<T>();

        panelDic.Add(panelName, panel);

        panel.ShowMe();

        return panel;

    }

    public void HidePanel<T>() where T : BasePanel
    {
        string panelName = typeof(T).Name;

        if (panelDic.ContainsKey(panelName))
        {
            GameObject.Destroy(panelDic[panelName].gameObject);

            panelDic.Remove(panelName);
        }
    }

    public T GetPanel<T>() where T : BasePanel
    {
        string panelName = typeof(T).Name;

        if (panelDic.ContainsKey(panelName))
        {
            return panelDic[panelName] as T;
        }

        return null;
    }

    //切换场景，同时清除场上所有的panel
    public void LoadScene(string scenename)
    {
        foreach (BasePanel panel in panelDic.Values)
        {
            if (panel != null)
            {
                GameObject.Destroy(panel.gameObject);
            }
        }
        panelDic.Clear();
        SceneManager.LoadScene(scenename);
    }
}
