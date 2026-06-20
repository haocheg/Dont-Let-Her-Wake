using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;


/// <summary>
/// Title:
/// Description:
/// </summary>
public class UIManager : Singleton<UIManager>
{
    private abstract class BasePanelInfo
    {
        public bool needHide = false;
        public Coroutine IE_cleanUp;
    }

    private class PanelInfo<T> : BasePanelInfo where T : BasePanel
    {
        public T panel;
        public UnityAction<T> callBack;


        public PanelInfo(UnityAction<T> callBack)
        {
            this.callBack += callBack;
        }
    }

    private Camera uiCamera;
    private Canvas uiCanvas;
    private EventSystem uiEventSystem;

    private Transform bottomLayer;
    private Transform middleLayer;
    private Transform topLayer;
    private Transform systemLayer;
    public float cleanUpTimeOut = 60f;
    private Dictionary<string, BasePanelInfo> panelDic = new Dictionary<string, BasePanelInfo>();

    private UIManager()
    {
        uiCamera = GameObject.Instantiate(ResourcesMgr.Instance.Load<GameObject>("UI/UICamera")).GetComponent<Camera>();
        GameObject.DontDestroyOnLoad(uiCamera.gameObject);

        uiCanvas = GameObject.Instantiate(ResourcesMgr.Instance.Load<GameObject>("UI/Canvas")).GetComponent<Canvas>();
        uiCanvas.worldCamera = uiCamera;
        GameObject.DontDestroyOnLoad(uiCanvas.gameObject);

        bottomLayer = uiCanvas.transform.Find("Bottom");
        middleLayer = uiCanvas.transform.Find("Middle");
        topLayer = uiCanvas.transform.Find("Top");
        systemLayer = uiCanvas.transform.Find("System");

        uiEventSystem = GameObject.Instantiate(ResourcesMgr.Instance.Load<GameObject>("UI/EventSystem")).GetComponent<EventSystem>();
        GameObject.DontDestroyOnLoad(uiEventSystem.gameObject);
    }

    /// <summary>
    /// 获取指定层级的对象
    /// </summary>
    /// <param name="layer">层级枚举</param>
    /// <returns></returns>
    public Transform GetLayerTramsform(E_UILayer layer)
    {
        switch (layer)
        {
            case E_UILayer.Bottom:
                return bottomLayer;
            case E_UILayer.Middle:
                return middleLayer;
            case E_UILayer.Top:
                return topLayer;
            case E_UILayer.System:
                return systemLayer;
            default:
                return null;
        }
    }

    /// <summary>
    /// 显示面包
    /// </summary>
    /// <typeparam name="T">面板类型，注意：脚本名一定要和面板名是一致的</typeparam>
    /// <param name="layer">面板层级</param>
    /// <param name="callBack">显示后的回调</param>
    /// <param name="isAsync">是否异步加载</param>
    public void ShowPanel<T>(E_UILayer layer = E_UILayer.Middle, UnityAction<T> callBack = null,
        bool isAsync = false) where T : BasePanel
    {
        T t = null;
        string panelName = typeof(T).Name;
        PanelInfo<T> info = null;
        if (panelDic.TryGetValue(panelName, out BasePanelInfo baseInfo))
        {
            info = baseInfo as PanelInfo<T>;
            t = info.panel;
            if (t == null)
            {
                if (callBack != null)
                    info.callBack += callBack;
            }
            else
            {
                StopCleanUpCorotine<T>();
                t.gameObject.SetActive(true);
                t.ShowMe();
                callBack?.Invoke(t);
            }
            return;
        }
        info = new PanelInfo<T>(callBack);
        panelDic.Add(panelName, info);
        AssetBundleResMgr.Instance.isDebug = false;
        AssetBundleResMgr.Instance.LoadAsset<GameObject>("UI", panelName, null, (obj) =>
        {
            PanelInfo<T> info = panelDic[panelName] as PanelInfo<T>;
            if (info.needHide == true)
            {
                Debug.Log($"你在异步加载{panelName}时，又要求隐藏该面板，请检查代码合理性");
                panelDic.Remove(panelName);
                return;
            }
            Transform father = GetLayerTramsform(layer);
            if (father == null)
                father = middleLayer;
            GameObject panel = GameObject.Instantiate(obj, father, false);
            t = obj.GetComponent<T>();
            t.ShowMe();
            info.panel = t;
            info.callBack?.Invoke(t);
            info.callBack = null;
        }, isAsync);
    }

    /// <summary>
    /// 隐藏面板
    /// </summary>
    /// <typeparam name="T">面板类型</typeparam>
    public void HidePanel<T>(bool needDestory = false) where T : BasePanel
    {
        string panelName = typeof(T).Name;
        if (panelDic.ContainsKey(panelName))
        {
            PanelInfo<T> info = panelDic[panelName] as PanelInfo<T>;
            T panel = info.panel;
            if (panel == null)
            {
                info.needHide = true;
                info.callBack = null;
            }
            else
            {
                panel.HideMe();
                if (needDestory)
                {
                    GameObject.Destroy(panel.gameObject);
                    panelDic.Remove(panelName);
                }
                else
                {
                    panel.gameObject.SetActive(false);
                    StartCleanUpCorotine(info);
                }
            }
            return;
        }
        Debug.Log("不存在该面板");
    }

    private void StartCleanUpCorotine<T>(PanelInfo<T> info) where T : BasePanel
    {
        StopCleanUpCorotine<T>();
        info.IE_cleanUp = MonoMgr.Instance.StartCoroutine(CleanUp<T>());
    }

    private IEnumerator CleanUp<T>() where T : BasePanel
    {
        yield return new WaitForSeconds(cleanUpTimeOut);
        string panelName = typeof(T).Name;
        if (panelDic.ContainsKey(panelName))
        {
            PanelInfo<T> info = panelDic[panelName] as PanelInfo<T>;
            T panel = info.panel;
            if (panel != null)
            {
                panelDic.Remove(panelName);
                GameObject.Destroy(panel.gameObject);
            }
        }

    }

    private void StopCleanUpCorotine<T>() where T : BasePanel
    {
        string panelName = typeof(T).Name;
        if (panelDic.ContainsKey(panelName))
        {
            PanelInfo<T> info = panelDic[panelName] as PanelInfo<T>;
            if (info.panel != null)
            {
                if (info.IE_cleanUp != null)
                {
                    MonoMgr.Instance.StopCoroutine(info.IE_cleanUp);
                }
            }
        }
    }

    /// <summary>
    /// 获取指定面板
    /// </summary>
    /// <typeparam name="T">面板类型</typeparam>
    /// <returns></returns>
    public void GetPanel<T>(UnityAction<T> callBack) where T : BasePanel
    {
        string panelName = typeof(T).Name;
        if (panelDic.ContainsKey(panelName))
        {
            PanelInfo<T> info = panelDic[panelName] as PanelInfo<T>;
            if (info.needHide == true)
            {
                Debug.Log($"{panelName}需要隐藏，但又要获取？请检查代码合理性");
                return;
            }
            T panel = info.panel;
            if (panel == null)
            {
                info.callBack += callBack;
                return;
            }
            callBack?.Invoke(panel);
        }
    }

    /// <summary>
    /// 为控件添加自定义事件
    /// </summary>
    /// <param name="control">控件</param>
    /// <param name="triggerType">事件类型</param>
    /// <param name="callBack">触发回调</param>
    public static void AddCusEventListener(UIBehaviour control, EventTriggerType triggerType, UnityAction<BaseEventData> callBack)
    {
        EventTrigger trigger = control.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = control.AddComponent<EventTrigger>();
        }
        EventTrigger.Entry entry = new();
        entry.eventID = triggerType;
        entry.callback.AddListener(callBack);
        trigger.triggers.Add(entry);
    }

}


public enum E_UILayer
{
    Bottom,
    Middle,
    Top,
    System
}