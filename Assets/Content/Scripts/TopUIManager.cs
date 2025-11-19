using UnityEngine;
using DG.Tweening; // DOTweenを使用するために必要
using UnityEngine.Events; // UnityEventを使用するために必要

/// <summary>
/// TopシーンのUI表示状態を管理し、CanvasGroupのフェード切り替えを行います。
/// DOTweenのSequenceを使い、フェードアウトが完了してからフェードインします。
/// SetLinkを使用してメモリリークを防止します。
/// </summary>
public class TopUIManager : MonoBehaviour
{
    // singleton instance
    public static TopUIManager Instance { get; private set; }

    /// <summary>
    /// TopシーンのUI表示状態 (5つのステート例)
    /// </summary>
    public enum TopUIState
    {
        None,
        Title,         // タイトル表示
        GameCaption,   // ゲーム説明表示
        StageCaption,  // ステージ説明表示
        Finish          // すべて非表示
    }

    [Header("State")]
    [SerializeField]
    // 現在のステートを保持
    private TopUIState currentState = TopUIState.None; // 初期値はNone

    // 現在のステートを外部から読み取るためのプロパティ
    // (UIManagerとのAPI一貫性のため)
    public TopUIState CurrentState => currentState;

    [Header("CanvasGroup References")]
    [SerializeField] private CanvasGroup titleCG;
    [SerializeField] private CanvasGroup gameCaptionCG;
    [SerializeField] private CanvasGroup stageCaptionCG;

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
        currentState = TopUIState.Title;
        // Tweenを使わず即座に設定
        SetCanvasGroupImmediate(titleCG, 0f, false);
        SetCanvasGroupImmediate(gameCaptionCG, 0f, false);
        SetCanvasGroupImmediate(stageCaptionCG, 0f, false);
    }

    /// <summary>
    /// UIのステートを変更し、対応するCanvasGroupをシーケンスでフェード切り替えします。
    /// (フェードアウト -> フェードイン の順)
    /// </summary>
    /// <param name="newState">新しいUIステート</param>
    public void SetState(TopUIState newState)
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
            case TopUIState.Title:
                // (Init直後やNoneからの遷移を想定)
                activeSequence.Append(titleCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case TopUIState.GameCaption:
                // (Titleからの遷移を想定)
                activeSequence.Append(titleCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                activeSequence.Append(gameCaptionCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case TopUIState.StageCaption:
                // (GameCaptionからの遷移を想定)
                activeSequence.Append(gameCaptionCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                activeSequence.Append(stageCaptionCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case TopUIState.Finish:
                // すべてのCanvasGroupをフェードアウト
                activeSequence.Append(titleCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(gameCaptionCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(stageCaptionCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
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
    /// <returns>現在の TopUIState</returns>
    public TopUIState GetCurrentState()
    {
        return currentState;
    }

    /// <summary>
    /// ★追加: 現在のステートから次のステートへ遷移します。
    /// (Title -> GameCaption -> StageCaption)
    /// (InputManager の HandleConfirmAction から呼び出すことを想定)
    /// </summary>
    public void NextState()
    {
        // 実行中のシーケンスがあれば、それが終わるまで次へ行けないようにする (連打防止)
        if (activeSequence != null && activeSequence.IsActive())
        {
            Debug.LogWarning("TopUIManager: Transition already in progress. Ignoring NextState() call.");
            return;
        }

        TopUIState nextState;
        nextState = currentState;

        // 現在のステートに基づいて、次に遷移すべきステートを決定
        switch (currentState)
        {
            case TopUIState.None:
                nextState = TopUIState.Title;
                break;
            case TopUIState.Title:
                nextState = TopUIState.GameCaption;
                break;
            case TopUIState.GameCaption:
                nextState = TopUIState.StageCaption;
                break;
            case TopUIState.StageCaption:
                nextState = TopUIState.Finish;
                break; 
            case TopUIState.Finish:
                break;
            default:
                Debug.LogWarning($"TopUIManager: Unhandled state {currentState} in NextState().");
                return;
        }

        // 決定した次のステートへ遷移 (アニメーションを実行)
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