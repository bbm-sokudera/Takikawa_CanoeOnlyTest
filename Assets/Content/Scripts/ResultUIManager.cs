using UnityEngine;
using DG.Tweening; // DOTweenを使用するために必要
using UnityEngine.Events; // UnityEventを使用するために必要

/// <summary>
/// ResultシーンのUI表示状態を管理し、CanvasGroupのフェード切り替えを行います。
/// DOTweenのSequenceを使い、フェードアウトが完了してからフェードインします。
/// SetLinkを使用してメモリリークを防止します。
/// </summary>
public class ResultUIManager : MonoBehaviour
{
    // singleton instance
    public static ResultUIManager Instance { get; private set; }

    /// <summary>
    /// ResultシーンのUI表示状態
    /// </summary>
    public enum ResultUIState
    {
        None,         // すべて非表示
        Result,       // リザルト表示
        Thankyou,     // サンキュー表示
        Finish
    }

    [Header("State")]
    [SerializeField]
    // 現在のステートを保持
    private ResultUIState currentState = ResultUIState.None; // 初期値はNone

    // ★追加: 現在のステートを外部から読み取るためのプロパティ
    public ResultUIState CurrentState => currentState;

    [Header("CanvasGroup References")]
    [SerializeField] private CanvasGroup resultCG;
    [SerializeField] private CanvasGroup thankyouCG;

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
        currentState = ResultUIState.Result;
        // Tweenを使わず即座に設定
        SetCanvasGroupImmediate(resultCG, 0f, false);
        SetCanvasGroupImmediate(thankyouCG, 0f, false);
    }

    /// <summary>
    /// UIのステートを変更し、対応するCanvasGroupをシーケンスでフェード切り替えします。
    /// (フェードアウト -> フェードイン の順)
    /// </summary>
    /// <param name="newState">新しいUIステート</param>
    public void SetState(ResultUIState newState)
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
            case ResultUIState.Result:
                // (Init / None からの遷移を想定)
                activeSequence.Append(resultCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case ResultUIState.Thankyou:
                // (Result からの遷移を想定)
                activeSequence.Append(resultCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(1f); // 少し間を空ける
                activeSequence.Append(thankyouCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case ResultUIState.Finish:
                // すべてのCanvasGroupをフェードアウト
                activeSequence.Append(resultCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(thankyouCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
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
    /// <returns>現在の ResultUIState</returns>
    public ResultUIState GetCurrentState()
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
            Debug.LogWarning("ResultUIManager: Transition already in progress. Ignoring NextState() call.");
            return;
        }

        ResultUIState nextState;
        nextState = currentState;

        // 現在のステートに基づいて、次に遷移すべきステートを決定
        switch (currentState)
        {
            case ResultUIState.Result:
                nextState = ResultUIState.Thankyou;
                break;

            case ResultUIState.Thankyou:
                nextState = ResultUIState.Finish;
                break;
            
            case ResultUIState.Finish:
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