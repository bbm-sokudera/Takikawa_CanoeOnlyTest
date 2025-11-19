using UnityEngine;
using DG.Tweening; // DOTweenを使用するために必要
using UnityEngine.Events; // UnityEventを使用するために必要

/// <summary>
/// スタートカウントダウンのUI表示状態を管理し、CanvasGroupのフェード切り替えを行います。
/// DOTweenのSequenceを使い、フェードアウトが完了してからフェードインします。
/// SetLinkを使用してメモリリークを防止します。
/// </summary>
public class StartCountDownUIManager : MonoBehaviour
{
    // singleton instance
    public static StartCountDownUIManager Instance { get; private set; }

    /// <summary>
    /// スタートカウントダウンのUI表示状態
    /// </summary>
    public enum StartCountDownState
    {
        None,
        Caption,     // 説明
        CountDown,   // カウントダウン表示
        Start,       // スタート表示
        Finish        // すべて非表示
    }

    [Header("State")]
    [SerializeField]
    // 現在のステートを保持
    private StartCountDownState currentState = StartCountDownState.None; // 初期値はNone
    // 現在のステートを外部から読み取るためのプロパティ
    public StartCountDownState CurrentState => currentState;

    [Header("CanvasGroup References")]
    [SerializeField] private CanvasGroup captionCG;
    [SerializeField] private CanvasGroup timeCG;
    [SerializeField] private CanvasGroup startCG;

    [Header("Fade Settings")]
    [Tooltip("フェードの所要時間")]
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Timer Settings")]
    [Tooltip("Captionを表示する時間（秒）")]
    [SerializeField] private float captionDisplayTime = 3.0f;
    [Tooltip("カウントダウンを実行する TimeManager への参照")]
    [SerializeField] private TimeManager countDownTimer; 
    
    [Tooltip("カウントダウンの秒数（TimeManagerに渡す）")]
    [SerializeField] private float countDownDuration = 3.0f;
    
    [Tooltip("「START」を表示する時間（秒）")]
    [SerializeField] private float startDisplayTime = 1.0f;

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

    // TimeManager のイベント購読
    private void OnEnable()
    {
        if (countDownTimer != null)
        {
            // 時間切れになったら、Start ステートに移行
            countDownTimer.OnTimeUp.AddListener(HandleTimeUp);
        }
        else
        {
            Debug.LogError("countDownTimer が Inspector で設定されていません！", this);
        }
    }

    // 購読を解除
    private void OnDisable()
    {
        if (countDownTimer != null)
        {
            countDownTimer.OnTimeUp.RemoveListener(HandleTimeUp);
        }
    }

    //初期化
    public void Init()
    {
        InitializeCanvasGroups();
        countDownTimer?.ResetTimer(true); // TimeManagerもリセット
    }

    /// <summary>
    /// 起動時にすべてのCanvasGroupを即座に非表示（透明）にする
    /// </summary>
    private void InitializeCanvasGroups()
    {
        currentState = StartCountDownState.None;
        // Tweenを使わず即座に設定
        SetCanvasGroupImmediate(captionCG, 0f, false);
        SetCanvasGroupImmediate(timeCG, 0f, false);
        SetCanvasGroupImmediate(startCG, 0f, false);
    }

    /// <summary>
    /// UIのステートを変更し、対応するCanvasGroupをシーケンスでフェード切り替えします。
    /// (フェードアウト -> フェードイン の順)
    /// </summary>
    /// <param name="newState">新しいUIステート</param>
    public void SetState(StartCountDownState newState)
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
            case StartCountDownState.Caption:
                // (Init / None からの遷移を想定)
                activeSequence.Append(captionCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(captionDisplayTime);
                activeSequence.OnComplete(() =>
                {
                    SetState(StartCountDownState.CountDown);
                });
                break;
            case StartCountDownState.CountDown:
                // (Caption からの遷移を想定)
                activeSequence.Append(captionCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.5f); // 少し間を空ける
                activeSequence.Append(timeCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.OnComplete(() =>
                {
                    if (countDownTimer != null)
                    {
                        countDownTimer.StartTimer(countDownDuration);
                    }
                });
                break;
            case StartCountDownState.Start:
                // (CountDown からの遷移を想定)
                activeSequence.Append(timeCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(0.2f); // 少し間を空ける
                activeSequence.Append(startCG.DOFade(1f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.AppendInterval(startDisplayTime);
                activeSequence.OnComplete(() =>
                {
                    SetState(StartCountDownState.Finish);
                });
                break;
            case StartCountDownState.Finish:
                // すべてのCanvasGroupをフェードアウト
                activeSequence.Append(captionCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(timeCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
                activeSequence.Join(startCG.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad));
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
    /// <returns>現在の StartCountDownState</returns>
    public StartCountDownState GetCurrentState()
    {
        return currentState;
    }

    /// <summary>
    /// 現在のステートから次のステートへ遷移します (「決定」キー押下時やタイマー処理を想定)。
    /// </summary>
    public void NextState()
    {
        // 実行中のシーケンスがあれば、それが終わるまで次へ行けないようにする (連打防止)
        if (activeSequence != null && activeSequence.IsActive())
        {
            // ★修正: Caption 以外では連打防止を貫通させない
            if (currentState != StartCountDownState.Caption)
            {
                Debug.LogWarning("StartCountDownUIManager: Transition is automatic. Ignoring NextState() call.");
                return;
            }
        }

        // 現在のステートが Caption の場合のみ、キー入力で CountDown にスキップ
        if (currentState == StartCountDownState.Caption)
        {
            // 実行中のシーケンス (Caption の待機) を Kill して、即座に CountDown に移行
            activeSequence?.Kill();
            SetState(StartCountDownState.CountDown);
        }
        else
        {
            Debug.LogWarning($"StartCountDownUIManager: Unhandled state {currentState} in NextState(). Flow is automatic.");
        }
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
    /// TimeManager からの時間切れイベント
    /// </summary>
    private void HandleTimeUp()
    {
        // 時間切れになったら "Start" ステートに移行
        SetState(StartCountDownState.Start);
    }
}