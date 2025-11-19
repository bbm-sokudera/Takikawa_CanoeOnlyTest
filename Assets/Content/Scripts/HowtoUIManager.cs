using UnityEngine;
using DG.Tweening; // DOTweenを使用するために必要
using UnityEngine.Events; // UnityEventを使用するために必要
using System.Collections.Generic; // ★追加: Listを使用するために必要

/// <summary>
/// TopシーンのUI表示状態を管理し、CanvasGroupのフェード切り替えを行います。
/// DOTweenのSequenceを使い、フェードアウトが完了してからフェードインします。
/// SetLinkを使用してメモリリークを防止します。
/// </summary>
public class HowtoUIManager : MonoBehaviour
{
    // singleton instance
    public static HowtoUIManager Instance { get; private set; }

    /// <summary>
    /// TopシーンのUI表示状態 (5つのステート例)
    /// </summary>
    public enum HowtoUIState
    {
        None,
        Howto1,
        Howto2,   
        Howto3,
        Howto4,
        Howto5,
        Finish        // すべて非表示
    }

    [Header("State")]
    [SerializeField]
    // 現在のステートを保持
    private HowtoUIState currentState = HowtoUIState.None; // 初期値はNone

    // ★追加: 現在のステートを外部から読み取るためのプロパティ
    // (UIManagerとのAPI一貫性のため)
    public HowtoUIState CurrentState => currentState;

    [Header("CanvasGroup References")]
    [SerializeField] private CanvasGroup fixCG;
    [SerializeField] private CanvasGroup howto1CG;
    [SerializeField] private CanvasGroup howto2CG;
    [SerializeField] private CanvasGroup howto3CG;
    [SerializeField] private CanvasGroup howto4CG;
    [SerializeField] private CanvasGroup howto5CG;

    // ページ番号のGameObjectを管理するList
    [Header("Page Number References")]
    [Tooltip("Howto1〜5に対応するページ番号GameObjectを順番に設定")]
    [SerializeField] private List<GameObject> pageNumberObjects;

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
        SetState(HowtoUIState.Howto1);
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
        currentState = HowtoUIState.None;
        // Tweenを使わず即座に設定
        SetCanvasGroupImmediate(fixCG, 0f, false);
        SetCanvasGroupImmediate(howto1CG, 0f, false);
        SetCanvasGroupImmediate(howto2CG, 0f, false);
        SetCanvasGroupImmediate(howto3CG, 0f, false);
        SetCanvasGroupImmediate(howto4CG, 0f, false);
        SetCanvasGroupImmediate(howto5CG, 0f, false);

        // ページ番号もすべて非表示に
        UpdatePageNumbers(0);
    }

    /// <summary>
    /// UIのステートを変更し、対応するCanvasGroupをシーケンスでフェード切り替えします。
    /// (フェードアウト -> フェードイン の順)
    /// </summary>
    /// <param name="newState">新しいUIステート</param>
    public void SetState(HowtoUIState newState)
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
            case HowtoUIState.Howto1:
                // (Init直後やNoneからの遷移を想定)
                activeSequence.Append(fixCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                //ページ番号(1)を表示
                //activeSequence.AppendCallback(() => UpdatePageNumbers(0));
                activeSequence.Append(howto1CG.DOFade(1f, 0));
                break;
            case HowtoUIState.Howto2:
                // (Titleからの遷移を想定)
                activeSequence.Append(howto1CG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                // ページ番号(2)を表示
                activeSequence.AppendCallback(() => UpdatePageNumbers(1));
                activeSequence.Append(howto2CG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case HowtoUIState.Howto3:
                // (GameCaptionからの遷移を想定)
                activeSequence.Append(howto2CG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                // ページ番号(3)を表示
                activeSequence.AppendCallback(() => UpdatePageNumbers(2));
                activeSequence.Append(howto3CG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case HowtoUIState.Howto4:
                // (GameCaptionからの遷移を想定)
                activeSequence.Append(howto3CG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                // ページ番号(4)を表示
                activeSequence.AppendCallback(() => UpdatePageNumbers(3));
                activeSequence.Append(howto4CG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case HowtoUIState.Howto5:
                // (GameCaptionからの遷移を想定)
                activeSequence.Append(howto4CG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                // ページ番号(5)を表示
                activeSequence.AppendCallback(() => UpdatePageNumbers(4));
                activeSequence.Append(howto5CG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                break;
            case HowtoUIState.Finish:
                // ページ番号を非表示
                activeSequence.AppendCallback(() => UpdatePageNumbers(-1));
                // すべてのCanvasGroupをフェードアウト
                activeSequence.Append(fixCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(howto5CG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.OnComplete(() =>
                {
                    // フロー完了イベントを呼び出す
                    OnFlowFinished?.Invoke();
                });
                break;
        }
    }

    /// <summary>
    /// 現在のUIステートを返します。
    /// </summary>
    /// <returns>現在の TopUIState</returns>
    public HowtoUIState GetCurrentState()
    {
        return currentState;
    }

    /// <summary>
    /// 現在のステートから次のステートへ遷移します。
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

        HowtoUIState nextState;
        nextState = currentState;

        // 現在のステートに基づいて、次に遷移すべきステートを決定
        switch (currentState)
        {
            // case HowtoUIState.None:
            //     nextState = HowtoUIState.Howto1;
            //     break;
            case HowtoUIState.Howto1:
                nextState = HowtoUIState.Howto2;
                break;
            case HowtoUIState.Howto2:
                nextState = HowtoUIState.Howto3;
                break;
            
            case HowtoUIState.Howto3:
                nextState = HowtoUIState.Howto4;
                break;

            case HowtoUIState.Howto4:
                nextState = HowtoUIState.Howto5;
                break;

            case HowtoUIState.Howto5:
                nextState = HowtoUIState.Finish;
                break;

            case HowtoUIState.Finish:
                break;
                
            default:
                Debug.LogWarning($"HowtoUIManager: Unhandled state {currentState} in NextState().");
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

    /// <summary>
    /// 指定されたインデックスのページ番号UIのみをアクティブにします。
    /// </summary>
    /// <param name="pageIndex">アクティブにするページのインデックス (0-based)。-1ですべて非表示。</param>
    private void UpdatePageNumbers(int pageIndex)
    {
        if (pageNumberObjects == null || pageNumberObjects.Count == 0)
        {
            // ページ番号が設定されていない場合は何もしない
            return;
        }

        for (int i = 0; i < pageNumberObjects.Count; i++)
        {
            if (pageNumberObjects[i] != null)
            {
                // 指定されたインデックスと一致する場合のみアクティブに
                pageNumberObjects[i].SetActive(i == pageIndex);
            }
        }
    }
}