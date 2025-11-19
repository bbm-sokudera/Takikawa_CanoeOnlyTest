using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System;

public class ConfigLoader : MonoBehaviour
{
    // --- イベント定義 ---
    /// <summary>
    /// Configのロードが正常に完了したときに発行される
    /// </summary>
    public static event Action OnConfigLoaded;
    
    /// <summary>
    /// Configのロードが失敗したときに発行される
    /// </summary>
    public static event Action OnConfigLoadFailed;
    // ---------------
    public Config config { get; private set; } // Configデータを外部から取得可能に
    [SerializeField] private string _pathName;
    // 状態管理を明確化
    [Tooltip("ロード処理が正常に完了したか")]
    public bool IsLoaded { get; private set; } = false;
    
    [Tooltip("現在ロード処理を実行中か")]
    public bool IsBusy { get; private set; } = false;

    // シングルトン
    public static ConfigLoader Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            //DontDestroyOnLoad(gameObject); // 必要に応じて有効化
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Configデータをロード (外部からの呼び出し口)
    /// </summary>
    public IEnumerator Load()
    {
        if (IsBusy) yield break; // すでにロード中

        IsBusy = true;
        IsLoaded = false;

        // streamingAssetsPath を使うことを強く推奨
        string path = System.IO.Path.Combine(Application.dataPath, _pathName);
        #if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            // そのまま
        #else
            path = "file://" + path;
        #endif

        yield return StartCoroutine(GetData(path, 0));

        IsBusy = false;
    }

    /// <summary>
    /// JSONデータを取得
    /// </summary>
    private IEnumerator GetData(string path, float waitTime = 0)
    {
        Debug.Log("Start loading config data...");
        
        if (waitTime > 0)
        {
            yield return WaitForSecondsCache.Get(waitTime);
        }

        Debug.Log($"Loading config from: {path}");

        using (UnityWebRequest www = UnityWebRequest.Get(path))
        {
            AsyncOperation op = www.SendWebRequest();
            float timeout = 0f;

            while (!op.isDone)
            {
                yield return null;
                timeout += Time.deltaTime;

                if (timeout >= 5.0f)
                {
                    Debug.LogError("Config loading timed out.");
                    www.Abort();
                    OnError();
                    yield break;
                }
            }

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Error loading config: {www.error} (Path: {path})");
                OnError();
            }
            else
            {
                Debug.Log("Config loaded successfully.");
                OnGetData(www.downloadHandler.text);
            }
        }
    }

    private void OnError()
    {
        Debug.LogError("Failed to load config data.");
        IsLoaded = false;
        
        // 失敗イベントを発行
        OnConfigLoadFailed?.Invoke();
    }

    private void OnGetData(string data)
    {
        try
        {
            config = JsonUtility.FromJson<Config>(data);
            IsLoaded = true;
            Debug.Log("Config data parsed successfully.");
            
            // 成功イベントを発行
            OnConfigLoaded?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to parse JSON: {ex.Message}");
            OnError(); // パース失敗もエラーとして扱う
        }
    }
}

[System.Serializable]
public class Config
{
    public string IP_CONTENT;
    public string IP_SENSOR;
    public int PORT_CONTENT;
    public int PORT_SENSOR;
    // public int NORMAL_POINT;
    // public int BONUS_POINT;
    // public int MISS_POINT;
    // public int LOTTALY_POINT;
    // public int TUTORIAL_TIME_LIMIT;
    // public int GAME_TIME_LIMIT;
}