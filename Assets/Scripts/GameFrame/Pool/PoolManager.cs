using System.Collections;
using System.Collections.Generic;
using System.Resources;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Title:缓存池管理器
/// Description:
/// </summary>
public class PoolManager : Singleton<PoolManager>
{
    private Dictionary<string, PoolObject> poolDic =
        new Dictionary<string, PoolObject>();
    private Dictionary<string, PoolDataBase> poolDataDic =
        new Dictionary<string, PoolDataBase>();
    private GameObject poolRootObj;
    /// <summary>
    /// 默认60秒会清除缓存池中的对象
    /// </summary>
    public float cleanUpTimeOut = 60f;
    public static bool needLayout = true;

    public static bool needLimit = false;
    private PoolManager() { }

    /// <summary>
    /// 获取对象
    /// </summary>
    /// <param name="path">对象存储路径(文件夹名)</param>
    /// <param name="name">缓存池的名字同时也是对象的名字</param>
    /// <returns>从缓冲池取出的对象</returns>
    public GameObject GetGameObject(string path, string name, E_LoadWay loadWay, bool isAsync = false, UnityAction<GameObject> callBack = null)
    {
        if (poolRootObj == null && needLayout)
            poolRootObj = new GameObject("Pool");
        GameObject go = null;

        if (!poolDic.ContainsKey(name) ||
            poolDic[name].Count == 0)
        {
            switch (loadWay)
            {
                case E_LoadWay.ResourcesLoad:
                    if (isAsync)
                    {
                        ResourcesMgr.Instance.LoadAsync<GameObject>(path + "/" + name + ".prefab", (obj) =>
                        {
                            SetGameObject(obj);
                        });
                    }
                    else
                    {
                        SetGameObject(ResourcesMgr.Instance.Load<GameObject>(path + "/" + name + ".prefab"));
                    }
                    break;
                case E_LoadWay.EditorResources:
                    if (isAsync)
                        Debug.LogError("该方式不能异步加载");
                    else
                    {
                        AssetBundleResMgr.Instance.isDebug = true;
                        AssetBundleResMgr.Instance.LoadAsset<GameObject>(path, name, ".prefab", (obj) =>
                        {
                            SetGameObject(obj);
                        }, isAsync);
                    }
                    break;
                case E_LoadWay.AssetBundle:
                    AssetBundleResMgr.Instance.isDebug = false;
                    AssetBundleResMgr.Instance.LoadAsset<GameObject>(path, name, null, (obj) =>
                    {
                        SetGameObject(obj);
                    }, isAsync);
                    break;
                default:
                    SetGameObject(Resources.Load<GameObject>(path));
                    break;
            }
        }
        else
        {
            go = poolDic[name].Pop();
        }
        return go;

        void SetGameObject(GameObject obj)
        {
            go = GameObject.Instantiate(obj);
            go.name = name;
            if (!poolDic.ContainsKey(name) || !needLimit)
                poolDic.Add(name, new PoolObject(name, poolRootObj, go));
            else if (!poolDic[name].isLimit)
                poolDic[name].PushUsedList(go);
            callBack?.Invoke(go);
        }
    }

    /// <summary>
    /// 往缓冲池中存放对象
    /// </summary>
    /// <param name="go">存放的对象</param>
    /// <param name="needAutoCleanUp">是否需要自动清除</param>
    public void PushGameObject(GameObject go, bool needAutoCleanUp = false)
    {
        string name = go.name;
        poolDic[name].Push(go, needAutoCleanUp);
    }

    /// <summary>
    /// 获取自定义的数据结构类
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public T GetPoolData<T>(string nameSpace = "") where T : class, IPoolData, new()
    {
        string name = nameSpace + "_" + typeof(T).Name;
        T t;
        PoolData<T> data;
        if (poolDataDic.ContainsKey(name))
        {
            data = poolDataDic[name] as PoolData<T>;
            t = data.Dequeue();
            return t;
        }
        else
        {
            t = new T();
            return t;
        }
    }

    public void PushPoolData<T>(T t, string nameSpace = "") where T : class, IPoolData, new()
    {
        if (t == null)
        {
            Debug.LogError("数据为空，请检查代码合理性!");
            return;
        }


        string name = nameSpace + "_" + typeof(T).Name;
        PoolData<T> data;
        if (poolDataDic.ContainsKey(name))
        {
            data = poolDataDic[name] as PoolData<T>;
        }
        else
        {
            data = new PoolData<T>();
            poolDataDic.Add(name, data);
        }
        data.Enqueue(t);
    }

    public void ClearAllPool()
    {
        poolDic.Clear();
        poolRootObj = null;
        poolDataDic.Clear();
    }

    public void ClearPool(string name)
    {
        if (poolDic.ContainsKey(name))
            poolDic[name].Clear();
    }

}

public abstract class PoolDataBase
{

}

public class PoolData<T> : PoolDataBase where T : class, IPoolData, new()
{
    public Queue<T> poolDatas = new Queue<T>();
    public float cleanUpTimeOut = 60f;
    public int Count { get { return poolDatas.Count; } }
    private Coroutine cleanUpCoroutine;

    public T Dequeue()
    {
        T t;
        if (Count > 0)
        {
            t = poolDatas.Dequeue();
        }
        else
        {
            t = new T();
        }
        if (t.needAutoCleanUp)
            StopCleanUp();
        return t;
    }

    public void Enqueue(T t)
    {
        t.ResetInfo();
        poolDatas.Enqueue(t);
        if (t.needAutoCleanUp)
            StartCleanUp();
    }

    public void StartCleanUp()
    {
        StopCleanUp();
        cleanUpCoroutine = MonoMgr.Instance.StartCoroutine(CleanUpTimer());
    }

    private IEnumerator CleanUpTimer()
    {
        while (poolDatas.Count > 0)
        {
            yield return new WaitForSeconds(cleanUpTimeOut);
            poolDatas.Dequeue();
        }
        cleanUpCoroutine = null;
    }

    public void StopCleanUp()
    {
        if (cleanUpCoroutine != null)
            MonoMgr.Instance.StopCoroutine(cleanUpCoroutine);
    }

}

public interface IPoolData
{
    bool needAutoCleanUp { get; }
    /// <summary>
    /// 重置数据的方法
    /// </summary>
    void ResetInfo();
}

/// <summary>
/// 缓存池对象
/// </summary>
public class PoolObject
{
    //记录没有被使用的对象
    private List<GameObject> dataList = new List<GameObject>();
    //记录正在使用中的对象
    private List<GameObject> usedDataList = new List<GameObject>();
    private GameObject rootObj;
    private int maxNum = 100;
    private Dictionary<GameObject, Coroutine> cleanUpCorountines =
        new Dictionary<GameObject, Coroutine>();

    public bool needAutoClearUp = false;
    public int Count { get { return dataList.Count; } }
    public int UsedCount { get { return usedDataList.Count; } }
    public bool isLimit { get { return UsedCount >= maxNum; } }


    public PoolObject(string name, GameObject go, GameObject usedObj = null)
    {
        if (PoolManager.needLayout)
        {
            rootObj = new GameObject(name);
            rootObj.transform.parent = go.transform;
        }
        PushUsedList(usedObj);
        PoolGameObject poolObject = usedObj.GetComponent<PoolGameObject>();
        if (poolObject == null)
        {
            Debug.LogError("需要挂载PoolGameObject脚本");
            return;
        }
        this.maxNum = poolObject.maxNum;
    }

    public GameObject Pop()
    {
        GameObject go;
        if (UsedCount > 0)
        {
            go = usedDataList[0];
            usedDataList.RemoveAt(0);
            usedDataList.Add(go);
        }
        else
        {
            go = dataList[0];
            dataList.RemoveAt(0);
            usedDataList.Add(go);
        }
        go.SetActive(true);
        if (PoolManager.needLayout)
            go.transform.parent = null;
        if (needAutoClearUp)
            StopCleanUpCoroutine(go);
        return go;
    }

    public void Push(GameObject go, bool needToCleanUp)
    {
        needAutoClearUp = needToCleanUp;
        go.SetActive(false);
        if (PoolManager.needLayout)
            go.transform.parent = rootObj.transform;
        dataList.Add(go);
        usedDataList.Remove(go);
        if (needAutoClearUp)
            StartCleanupCoroutine(go);
    }

    public void PushUsedList(GameObject go)
    {
        usedDataList.Add(go);
    }

    public void Clear()
    {
        foreach (Coroutine coroutine in cleanUpCorountines.Values)
        {
            if (coroutine != null)
                MonoMgr.Instance.StopCoroutine(coroutine);
        }
        cleanUpCorountines.Clear();
        foreach (GameObject go in dataList)
        {
            if (go != null)
                GameObject.Destroy(go);
        }
        dataList.Clear();
        usedDataList.Clear();
        if (rootObj != null)
            GameObject.Destroy(rootObj);
    }


    public void StartCleanupCoroutine(GameObject go)
    {
        // 如果已经存在该对象的协程，先停止
        StopCleanUpCoroutine(go);
        IEnumerator coroutine = CleanupTimer(go);
        cleanUpCorountines[go] = MonoMgr.Instance.StartCoroutine(coroutine);
    }

    private IEnumerator CleanupTimer(GameObject go)
    {
        yield return new WaitForSeconds(PoolManager.Instance.cleanUpTimeOut);
        // 超时后销毁对象
        if (go != null && dataList.Contains(go))
        {
            dataList.Remove(go);
            cleanUpCorountines.Remove(go);
            GameObject.Destroy(go);
        }
    }

    private void StopCleanUpCoroutine(GameObject go)
    {
        if (cleanUpCorountines.ContainsKey(go))
        {
            if (cleanUpCorountines[go] != null)
                MonoMgr.Instance.StopCoroutine(cleanUpCorountines[go]);
            cleanUpCorountines.Remove(go);
        }
    }

}

public enum E_LoadWay
{
    ResourcesLoad,
    EditorResources,
    AssetBundle,
}