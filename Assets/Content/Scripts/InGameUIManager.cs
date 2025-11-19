using UnityEngine;
using DG.Tweening; // DOTweenを使用するために必要
using UnityEngine.Events; // UnityEventを使用するために必要
using TMPro; // TextMeshProUGUI を使用するため
using UnityEngine.UI; // Image を使用するため

/// <summary>
/// InGameシーンのUI表示状態を管理し、CanvasGroupのフェード切り替えを行います。
/// DOTweenのSequenceを使い、フェードアウトが完了してからフェードインします。
/// SetLinkを使用してメモリリークを防止します。
/// </summary>
public class InGameUIManager : MonoBehaviour
{
    // singleton instance
    public static InGameUIManager Instance { get; private set; }

    /// <summary>
    /// InGameシーンのUI表示状態
    /// </summary>
    public enum InGameUIState
    {
        None,
        InGame,       // ゲーム中
        GameFinish,       // ゴール表示
        Finish          // すべて非表示
    }

    [Header("State")]
    [SerializeField]
    // 現在のステートを保持
    private InGameUIState currentState = InGameUIState.None; // 初期値はNone
    // 現在のステートを外部から読み取るためのプロパティ
    public InGameUIState CurrentState => currentState;

    [Header("CanvasGroup References")]
    [SerializeField] private CanvasGroup gameCG;
    [SerializeField] private CanvasGroup finishCG;

    [Header("Fade Settings")]
    [Tooltip("フェードの所要時間")]
    [SerializeField] private float fadeDuration = 0.5f;

    //このUIフローが完了したことを通知するイベント
    [Header("Events")]
    [Tooltip("このUIフロー（タイトル→説明）が完了したときに呼ばれる")]
    public UnityEvent OnFlowFinished;

    // 実行中のシーケンス
    private Sequence activeSequence;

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
            return;
        }
    }

    void Start()
    {
        // 初期化
        Init();
    }

    //初期化
    public void Init()
    {
        InitializeCanvasGroups();
    }

    /// <summary>
    /// 起動時にすべてのCanvasGroupを即座に非表示（透明）にする
    /// </summary>
    private void InitializeCanvasGroups()
    {
        currentState = InGameUIState.InGame;
        // Tweenを使わず即座に設定
        SetCanvasGroupImmediate(gameCG, 0f, false);
        SetCanvasGroupImmediate(finishCG, 0f, false);
    }

    /// <summary>
    /// UIのステートを変更し、対応するCanvasGroupをシーケンスでフェード切り替えします。
    /// (フェードアウト -> フェードイン の順)
    /// </summary>
    /// <param name="newState">新しいUIステート</param>
    public void SetState(InGameUIState newState)
    {
        if (currentState == newState) return; // 既にそのステートなら何もしない
        
        // 実行中のシーケンスがあれば停止（古い切り替えをキャンセル）
        if (activeSequence != null && activeSequence.IsActive())
        {
            activeSequence.Kill();
        }

        //ステートを更新
        currentState = newState;

        // 新しいシーケンスを作成
        activeSequence = DOTween.Sequence();
        activeSequence.SetLink(this.gameObject); 

        switch (newState)
        {
            case InGameUIState.InGame:
                // (Init / None からの遷移を想定)
                activeSequence.Append(gameCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case InGameUIState.GameFinish:
                // (InGame からの遷移を想定)
                activeSequence.Append(gameCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(finishCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case InGameUIState.Finish:
                // すべてのCanvasGroupをフェードアウト
                activeSequence.Append(gameCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(finishCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.OnComplete(() =>
                {
                    // フロー完了イベントを呼び出す
                    OnFlowFinished?.Invoke();
                });
                break;
        }
    }

    // ----------------------------------------------------------------
    // ★★★ 以下、追加機能 ★★★
    // ----------------------------------------------------------------

    /// <summary>
    /// ★追加: 現在のUIステートを返します。
    /// </summary>
    /// <returns>現在の InGameUIState</returns>
    public InGameUIState GetCurrentState()
    {
        return currentState;
    }

    /// <summary>
    /// ★追加: 現在のステートから次のステートへ遷移します (「決定」キー押下時を想定)。
    /// </summary>
    public void NextState()
    {
        // 実行中のシーケンスがあれば、それが終わるまで次へ行けないようにする (連打防止)
        if (activeSequence != null && activeSequence.IsActive())
        {
            Debug.LogWarning("InGameUIManager: Transition already in progress. Ignoring NextState() call.");
            return;
        }

        InGameUIState nextState;
        nextState = currentState;

        // 現在のステートに基づいて、次に遷移すべきステートを決定
        switch (currentState)
        {
            case InGameUIState.InGame:
                nextState = InGameUIState.GameFinish;
                break;

            case InGameUIState.GameFinish:
                nextState = InGameUIState.Finish;
                break;
            
            case InGameUIState.Finish:
                break;

            default:
                Debug.LogWarning($"TopUIManager: Unhandled state {currentState} in NextState().");
                return;
        }

        SetState(nextState);
    }

    // ----------------------------------------------------------------


    /// <summary>
    /// CanvasGroupの状態を即座に変更します（Tweenなし）
    /// </summary>
    private void SetCanvasGroupImmediate(CanvasGroup cg, float alpha, bool interactable)
    {
        if (cg == null) return;
        cg.alpha = alpha;
        cg.interactable = interactable;
        cg.blocksRaycasts = interactable;
    }
}