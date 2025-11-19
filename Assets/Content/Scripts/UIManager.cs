using UnityEngine;
using System.Collections.Generic; // Dictionaryを使用するため
using DG.Tweening; // DOTweenを使用するために必要
using UnityEngine.Events; // UnityEventを使用するために必要

/// <summary>
/// UIManagerが管理するUIの種別
/// </summary>
public enum UIType
{
    None,
    Top,
    Quiz,
    Howto,
    StartCountDown,
    InGame,
    Result
}

/// <summary>
/// アプリ全体のUI表示/非表示を一元管理する (シングルトン)
/// InputManagerからの呼び出しに応じてUI処理を行う
/// </summary>
public class UIManager : MonoBehaviour
{
    // --- シングルトンインスタンス ---
    public static UIManager Instance { get; private set; }
    // ----------------------------

    // --- 各UIマネージャーへの参照 (Inspectorで設定) ---
    [Header("UI Managers")]
    [SerializeField] private TopUIManager topUIManager;
    //[SerializeField] private QuizUIManager quizUIManager;
    [SerializeField] private HowtoUIManager howtoUIManager;
    [SerializeField] private StartCountDownUIManager startCountDownUIManager;
    [SerializeField] private InGameUIManager inGameUIManager;
    [SerializeField] private ResultUIManager resultUIManager;

    // UI種別とGameObjectを紐付ける辞書
    private Dictionary<UIType, GameObject> uiPanels;

    // 現在表示中のUI
    [Header("State")]
    [SerializeField]
    private UIType currentActiveUI = UIType.None;

    // ★追加: 現在のステートを外部 (InputManager) から参照できるようにする
    public UIType CurrentState => currentActiveUI;

    // --- 各UIマネージャーへの公開プロパティ ---
    public TopUIManager TopUI => topUIManager;
    //public QuizUIManager QuizUI => quizUIManager;
    public HowtoUIManager HowtoUI => howtoUIManager;
    public StartCountDownUIManager StartCountDownUI => startCountDownUIManager;
    public InGameUIManager InGameUI => inGameUIManager;
    public ResultUIManager ResultUI => resultUIManager;


    private void Awake()
    {
        // --- シングルトン初期化 ---
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); // UIマネージャーがシーンをまたぐ場合
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // --- UI辞書の初期化 ---
        InitializeUIPanels();
        // --- 各UIフローの終了イベントを購読 ---
        SubscribeToUIEvents();
    }

    private void Start()
    {
        // 初期化
        Init();
    }

    private void OnDestroy()
    {
        //イベント購読を解除
        UnsubscribeFromUIEvents();
    }
    

    public void Init()
    {
        // 必要に応じて各UIマネージャーの初期化を呼び出す
        topUIManager?.Init();
        topUIManager?.SetState(TopUIManager.TopUIState.None);
        //quizUIManager?.Init();
        //quizUIManager?.SetState(QuizUIManager.QuizUIState.None);
        howtoUIManager?.Init();
        howtoUIManager?.SetState(HowtoUIManager.HowtoUIState.None);
        startCountDownUIManager?.Init();
        startCountDownUIManager?.SetState(StartCountDownUIManager.StartCountDownState.None);
        inGameUIManager?.Init();
        inGameUIManager?.SetState(InGameUIManager.InGameUIState.None);
        resultUIManager?.Init();
        resultUIManager?.SetState(ResultUIManager.ResultUIState.None);

        // SetState(UIType.Top); // ★削除: GameManager.SetState(Top) が担当
        HideAll(); // ★修正: まず全部隠す
    }

    /// <summary>
    /// UIの辞書を初期化する
    /// </summary>
    private void InitializeUIPanels()
    {
        uiPanels = new Dictionary<UIType, GameObject>();

        // 各UIマネージャーがアタッチされているGameObjectを辞書に登録
        if (topUIManager != null) uiPanels.Add(UIType.Top, topUIManager.gameObject);
        //if (quizUIManager != null) uiPanels.Add(UIType.Quiz, quizUIManager.gameObject);
        if (howtoUIManager != null) uiPanels.Add(UIType.Howto, howtoUIManager.gameObject);
        if (startCountDownUIManager != null) uiPanels.Add(UIType.StartCountDown, startCountDownUIManager.gameObject);
        if (inGameUIManager != null) uiPanels.Add(UIType.InGame, inGameUIManager.gameObject);
        if (resultUIManager != null) uiPanels.Add(UIType.Result, resultUIManager.gameObject);
    }

    /// <summary>
    /// UIManagerのステートを設定し、対応するUIを表示する
    /// (GameManagerから呼び出される)
    /// </summary>
    public void SetState(UIType state)
    {
        // 既にそのステートの場合は何もしない
        if (currentActiveUI == state)
        {
            return;
        }
        
        // 1. すべてのUIを非表示にする
        HideAll();
        
        // 2. 指定されたUIの表示と、ステートごとの処理
        if (state != UIType.None && uiPanels.ContainsKey(state))
        {
            // UIをアクティブにする
            uiPanels[state].SetActive(true);
            currentActiveUI = state;
            // ステートが有効化された際の処理を呼び出す
            OnStateEnter(state);
        }
        else
        {
            // state が None の場合
            currentActiveUI = UIType.None;
        }
    }

    /// <summary>
    /// ステートが有効化 (Enter) されたときに呼び出される処理
    /// </summary>
    private void OnStateEnter(UIType newState)
    {
        // newState に応じて、各UIマネージャーの固有処理を呼び出す
        switch (newState)
        {
            case UIType.Top:
                topUIManager?.SetState(TopUIManager.TopUIState.Title);
                break;

            case UIType.Quiz:
               // quizUIManager?.SetState(//QuizUIManager.QuizUIState.OperationCaption);
                break;

            case UIType.Howto:
                howtoUIManager?.SetState(HowtoUIManager.HowtoUIState.Howto1);
                break;

            case UIType.StartCountDown:
                startCountDownUIManager?.SetState(StartCountDownUIManager.StartCountDownState.Caption);
                break;

            case UIType.InGame:
                inGameUIManager?.SetState(InGameUIManager.InGameUIState.InGame);
                break;

            case UIType.Result:
                resultUIManager?.SetState(ResultUIManager.ResultUIState.Result);
                break;
        }
    }

    /// <summary>
    /// 管理している全てのUIを非表示にする
    /// </summary>
    public void HideAll()
    {
        foreach (var panel in uiPanels.Values)
        {
            panel.SetActive(false);
        }
    }


    // ----------------------------------------------------------------
    // ★★★ InputManagerから呼び出されるメソッド群 ★★★
    // ----------------------------------------------------------------

    /// <summary>
    /// 決定 (Confirm) アクションを現在のUIステートに応じて処理する
    /// (このメソッドは、ご提示いただいたTopUIManagerのNextState()と連携します)
    /// </summary>
    public void HandleConfirmAction()
    {
        switch (currentActiveUI)
        {
            case UIType.None:
                break;
            case UIType.Top:
                topUIManager?.NextState(); // Title -> GameCaption -> StageCaption -> Finish(OnFlowFinished発行)
                break;

            case UIType.Quiz:
                //quizUIManager?.NextState();
                break;

            case UIType.Howto:
                howtoUIManager?.NextState();
                break;
            
            case UIType.StartCountDown:
                startCountDownUIManager?.NextState();
                break;

            case UIType.InGame:
                inGameUIManager?.NextState();
                break;

            case UIType.Result:
                resultUIManager?.NextState();
                break;
        }
    }

    // ----------------------------------------------------------------
    // ★★★ 以下、イベント購読・処理機能 (一本道フロー版) ★★★
    // ----------------------------------------------------------------

    /// <summary>
    /// 各UIマネージャーのOnFlowFinishedイベントを購読する
    /// </summary>
    private void SubscribeToUIEvents()
    {
        // ★修正: TopUIManagerのOnFlowFinished(1つ)を購読する
        topUIManager?.OnFlowFinished.AddListener(HandleTopFlowFinished);

        //  quizUIManager?.OnFlowFinished.AddListener(HandleQuizFlowFinished);
        howtoUIManager?.OnFlowFinished.AddListener(HandleHowtoFlowFinished); // ★修正
        startCountDownUIManager?.OnFlowFinished.AddListener(HandleStartCountDownFinished);
        inGameUIManager?.OnFlowFinished.AddListener(HandleInGameFlowFinished);
        resultUIManager?.OnFlowFinished.AddListener(HandleResultFlowFinished);
    }

    /// <summary>
    /// イベント購読を解除する (OnDestroy用)
    /// </summary>
    private void UnsubscribeFromUIEvents()
    {
        // ★修正: TopUIManagerのOnFlowFinished(1つ)を解除する
        topUIManager?.OnFlowFinished.RemoveListener(HandleTopFlowFinished);

        //quizUIManager?.OnFlowFinished.RemoveListener(HandleQuizFlowFinished);
        howtoUIManager?.OnFlowFinished.RemoveListener(HandleHowtoFlowFinished); // ★修正
        startCountDownUIManager?.OnFlowFinished.RemoveListener(HandleStartCountDownFinished);
        inGameUIManager?.OnFlowFinished.RemoveListener(HandleInGameFlowFinished);
        resultUIManager?.OnFlowFinished.RemoveListener(HandleResultFlowFinished);
    }

    // --- イベントハンドラー (UIフローの遷移ロジック) ---

    private void HandleTopFlowFinished()
    {
        // Top が終わったら Quiz へ
        GameManager.Instance.SetState(GameManager.GameState.Quiz);
    }

    private void HandleQuizFlowFinished()
    {
        // Quiz が終わったら Howto へ
        GameManager.Instance.SetState(GameManager.GameState.Howto);
    }

    private void HandleHowtoFlowFinished()
    {
        // Howto が終わったら Start (カウントダウン) へ
        GameManager.Instance.SetState(GameManager.GameState.Start);
    }

    private void HandleStartCountDownFinished()
    {
        // カウントダウン が終わったら InGame へ
        GameManager.Instance.SetState(GameManager.GameState.InGame);
    }

    private void HandleInGameFlowFinished()
    {
        // InGameのUIフロー終了（＝ゴール）は、
        // Goal判定オブジェクト等が GameManager.GoToFinish() を呼ぶことで検知する
    }

    private void HandleResultFlowFinished()
    {
        // Result画面で決定ボタンが押されたら、ThankYouステートに移行
        GameManager.Instance.SetState(GameManager.GameState.ThankYou);
    }
}