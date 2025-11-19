using UnityEngine;

/// <summary>
/// アプリケーション全体の基本的な管理を行うマネージャークラス。
/// (シングルトン、シーン間での永続化)
/// - ターゲットFPSの固定
/// - ESCキーによるアプリケーション終了
/// </summary>
public class MainManager : MonoBehaviour
{
    #region Singleton Instance

    public static MainManager Instance { get; private set; }

    #endregion

    [Header("Application Settings")]
    [SerializeField, Tooltip("ターゲットFPSを設定します。0以下でプラットフォームのデフォルト（通常は無制限）になります。")]
    private int _targetFrameRate = 60;

    private void Awake()
    {
        // --- シングルトンパターンの実装 ---
        if (Instance == null)
        {
            Instance = this;
            // このオブジェクトをシーン遷移時に破棄しない
            //DontDestroyOnLoad(gameObject);
            
            // アプリケーションの初期設定を実行
            InitializeApplicationSettings();
        }
        else
        {
            // 既にインスタンスが存在する場合（例：シーンを再ロードした場合など）
            // この重複したインスタンスを破棄する
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // アプリケーション終了の入力を監視
        HandleApplicationQuitInput();
    }

    /// <summary>
    /// アプリケーションの初期設定を行います (FPSなど)。
    /// </summary>
    private void InitializeApplicationSettings()
    {
        // ターゲットFPSの設定
        Application.targetFrameRate = _targetFrameRate > 0 ? _targetFrameRate : -1;

        // ConfigLoaderがシーンに存在することを確認
        if (ConfigLoader.Instance == null)
        {
            Debug.LogError("ConfigLoaderがシーンに存在しません。");
            return;
        }

        // ConfigLoaderのロードコルーチンを開始する
        // (ConfigLoader自身がDontDestroyOnLoadなので、このコルーチンもシーンをまたいで完了できる)
        StartCoroutine(ConfigLoader.Instance.Load());
    }

    /// <summary>
    /// ESCキーによるアプリケーション終了処理をハンドリングします。
    /// </summary>
    private void HandleApplicationQuitInput()
    {
        // ESCキーが押されたかチェック
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            QuitApplication();
        }
    }

    /// <summary>
    /// アプリケーションを終了します。
    /// プラットフォーム（エディタ、スタンドアロン、モバイル）を考慮します。
    /// </summary>
    public void QuitApplication()
    {
#if UNITY_EDITOR
        // Unityエディタの場合: プレイモードを停止
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE
        // スタンドアロンビルドの場合: アプリケーションを終了
        Application.Quit();
#elif UNITY_ANDROID
        // Androidの場合: アプリケーションを終了
        Application.Quit();
#elif UNITY_IOS
        // iOSの場合: Application.Quit() は非推奨（Appleのガイドライン違反の可能性）
        // 通常、iOSアプリはユーザーがホームボタンで終了します。
        // 強制終了が必要な場合はネイティブコードを呼び出す必要がありますが、
        // ここではデバッグログのみとします。
        Debug.LogWarning("Application.Quit() is not supported on iOS.");
#else
        // その他のプラットフォーム (WebGLなど)
        Application.Quit(); // サポートされているプラットフォームなら動作
#endif
    }
}