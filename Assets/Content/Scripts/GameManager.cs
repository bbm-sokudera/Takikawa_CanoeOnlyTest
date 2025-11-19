using UnityEngine;
using System; // Action イベントのために必要
using UnityEngine.SceneManagement;
using System.Collections; // コルーチンのために追加

/// <summary>
/// ゲーム全体の流れ（状態）を管理するシングルトンクラス。
/// フロー: Top > Quiz > Howto > Start > InGame > Finish > Result > ThankYou
/// </summary>
public class GameManager : MonoBehaviour
{
    // --- シングルトンインスタンス ---
    public static GameManager Instance { get; private set; }

    /// <summary>
    /// ゲームの現在の状態
    /// </summary>
    public enum GameState
    {
        None,       // 無効な状態
        Top,        // トップ画面
        Caption,    // キャプション画面 (未実装)
        Quiz,       // クイズ画面
        Howto,      // 遊び方画面
        Start,      // スタート (カウントダウン)
        InGame,     // プレイ中 (カヌー操作・計測中)
        Finish,     // ゴール処理 (計測停止・データ取得)
        Result,     // リザルト表示
        ThankYou,   // サンキュー画面
        Paused      // ポーズ中 (InGame時にのみ発生)
    }

    [Header("Game State")]
    [Tooltip("現在のゲーム状態（読み取り専用）")]
    [SerializeField]
    private GameState currentState = GameState.Top;
    
    public GameState CurrentState => currentState;

    public event Action<GameState> OnStateChanged;

    private GameState stateBeforePause;

    // ===================================================================
    // Unityライフサイクル
    // ===================================================================

    void Awake()
    {
        // シングルトン設定
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject); // 既に存在する場合は破棄
        }
    }

    void Start()
    {
        // CanoeMetricsCalculator のインスタンスの存在確認
        if (CanoeMetricsCalculator.Instance == null)
        {
            Debug.LogError("CanoeMetricsCalculator がシーンに存在しません。");
            this.enabled = false;
            return;
        }

        // 初期化
        Init();
    }

    public void Init()
    {
        // 起動時は必ずTopから開始する
        SetState(GameState.Top);
    }

    // ===================================================================
    // 状態遷移 (Public API)
    // ===================================================================

    /// <summary>
    /// ゲームステートを変更します。
    /// 外部（UIマネージャーのイベントハンドラ）から呼び出します。
    /// </summary>
    /// <param name="newState">新しい状態</param>
    public void SetState(GameState newState)
    {
        // Topはリスタートなどで再設定される場合があるため、チェックから除外
        if (currentState == newState && currentState != GameState.Top) return; 

        currentState = newState;
        Debug.Log("[GameManager] State changed to: " + newState);

        // 状態に応じた「計測制御」と「時間制御」と「UIへの命令」を行う
        switch (currentState)
        {
            case GameState.None:
                break;
            case GameState.Top:
                Time.timeScale = 1;
                CanoeController.Instance.SetOperable(false);
                CanoeMetricsCalculator.Instance.ResetMetrics(); 
                UIManager.Instance.SetState(UIType.Top);
                break;

            case GameState.Caption:
                Time.timeScale = 1;
                // UIManager.Instance.SetState(UIType.Caption);
                break;

            case GameState.Quiz:
                Time.timeScale = 1;
                UIManager.Instance.SetState(UIType.Quiz);
                break;
            
            case GameState.Howto: 
                Time.timeScale = 1;
                UIManager.Instance.SetState(UIType.Howto);
                break;

            case GameState.Start:
                Time.timeScale = 1;
                UIManager.Instance.SetState(UIType.StartCountDown);
                break;

            case GameState.InGame:
                Time.timeScale = 1;
                CanoeMetricsCalculator.Instance.StartMeasuring();
                CanoeController.Instance.SetOperable(true); 
                UIManager.Instance.SetState(UIType.InGame);
                break;

            case GameState.Finish:
                Time.timeScale = 1;
                CanoeMetricsCalculator.Instance.StopMeasuring();
                CanoeController.Instance.SetOperable(false); 
                
                // すぐにResultステートに移行
                SetState(GameState.Result);
                break;

            case GameState.Result:
                Time.timeScale = 1;
                UIManager.Instance.SetState(UIType.Result);
                break;

            case GameState.ThankYou:
                Time.timeScale = 1;
                UIManager.Instance.SetState(UIType.None); 
                StartCoroutine(ThankYouSequence()); 
                break;

            case GameState.Paused:
                Time.timeScale = 0; 
                CanoeMetricsCalculator.Instance.StopMeasuring();
                break;
        }

        // 状態が変更されたことを外部に通知
        OnStateChanged?.Invoke(currentState);
    }

    /// <summary>
    /// ThankYou画面（UI非表示）を一定時間表示し、Topに戻る
    /// </summary>
    private IEnumerator ThankYouSequence()
    {
        // 3秒待機（時間は適宜調整してください）
        yield return new WaitForSeconds(3.0f);
        
        // Topに戻る
        SetState(GameState.Top);
    }


    /// <summary>
    /// ゴール処理に移行します（ゴール判定スクリプトなどから呼び出す用）
    /// </summary>
    public void GoToFinish()
    {
        if (currentState != GameState.InGame) return;
        
        SetState(GameState.Finish);
    }

    /// <summary>
    /// ポーズ状態を切り替えます（ポーズボタンなどから呼び出す用）
    /// </summary>
    public void TogglePause()
    {
        if (currentState == GameState.Paused)
        {
            // ポーズ解除 -> ポーズ前の状態に戻る
            SetState(stateBeforePause);
        }
        else if (currentState == GameState.InGame) // InGame中のみポーズ可能とする
        {
            // ポーズ実行
            stateBeforePause = currentState; // ポーズ前の状態(InGame)を記憶
            SetState(GameState.Paused);
        }
    }

    /// <summary>
    /// (デバッグ用) ビルドインデックスで次のシーンに遷移します。
    /// </summary>
    public void LoadNextScene()
    {
        // 現在のシーン情報を取得
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
    
        // 次のシーンのインデックスを計算
        int nextSceneIndex = currentSceneIndex + 1;

        // ビルド設定のシーン数内であれば、次のシーンをロード
        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            Debug.Log($"Loading next scene (Index: {nextSceneIndex})...");
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            // 最後のシーンだった場合
            Debug.LogWarning("Already at the last scene. Cannot load next scene.");
        }
    }
}