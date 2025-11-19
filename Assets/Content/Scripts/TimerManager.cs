using UnityEngine;
using UnityEngine.Events; // UnityEvent を使用するため

/// <summary>
/// [改修版]
/// 汎用的な「カウントダウン」タイマーを管理するコンポーネント
/// （シングルトンを廃止し、複数設置に対応）
/// </summary>
[AddComponentMenu("Utility/Time Manager")]
public class TimeManager : MonoBehaviour
{
    /// <summary>
    /// タイマーの状態
    /// </summary>
    public enum TimerState
    {
        Idle,     // 待機中
        Running,  // 実行中 (カウントダウン中)
        Paused,   // 一時停止中
        Finished  // 終了 (時間切れ or ストップ)
    }

    [Header("タイマー設定")]
    [SerializeField]
    private float _defaultTimeLimit = 10.0f; // デフォルトの制限時間

    [Header("現在の状態 (Read Only)")]
    [SerializeField]
    private TimerState _currentState = TimerState.Idle;
    [SerializeField]
    private float _currentTime;
    
    private float _activeTimeLimit; // 現在実行中のタイマーの最大時間

    [Header("イベント")]
    [Tooltip("タイマーが開始された時に呼ばれる")]
    public UnityEvent OnTimerStart;
    
    [Tooltip("タイマーが更新されるたびに呼ばれる (float: 現在時間, float: 最大時間)")]
    public UnityEvent<float, float> OnTimerUpdated;
    
    [Tooltip("タイマーが一時停止した時に呼ばれる")]
    public UnityEvent OnTimerPaused;

    [Tooltip("タイマーが再開された時に呼ばれる")]
    public UnityEvent OnTimerResumed;

    [Tooltip("タイマーが（時間切れ以外で）停止した時に呼ばれる")]
    public UnityEvent OnTimerStopped;

    [Tooltip("時間切れになった時に呼ばれる")]
    public UnityEvent OnTimeUp;

    // --- パブリックプロパティ (外部からの参照用) ---
    
    public TimerState CurrentState => _currentState;
    public float CurrentTime => _currentTime;
    public float NormalizedTime => (_activeTimeLimit > 0) ? Mathf.Clamp01(_currentTime / _activeTimeLimit) : 0f;

    // --- Unityライフサイクル ---

    private void Start()
    {
        // 初期状態を設定
        ResetTimer(false); // イベントを発行せずにリセット
    }

    private void Update()
    {
        // 実行中(Running)でなければ、Update処理は不要
        if (_currentState != TimerState.Running)
        {
            return;
        }

        _currentTime -= Time.deltaTime;
        
        // UI更新用にイベント発行
        OnTimerUpdated?.Invoke(_currentTime, _activeTimeLimit);

        if (_currentTime <= 0)
        {
            HandleTimeUp();
        }
    }

    // --- パブリックメソッド (外部からの制御用) ---

    /// <summary>
    /// デフォルト設定の制限時間でタイマーを開始します
    /// </summary>
    public void StartTimer()
    {
        StartTimer(_defaultTimeLimit);
    }

    /// <summary>
    /// 指定した制限時間でタイマーを開始（リセット＆スタート）します
    /// </summary>
    /// <param name="timeLimit">制限時間 (秒)</param>
    public void StartTimer(float timeLimit)
    {
        _activeTimeLimit = Mathf.Max(0, timeLimit); // 負の時間を防ぐ
        _currentTime = _activeTimeLimit;
        _currentState = TimerState.Running;

        OnTimerStart?.Invoke();
        OnTimerUpdated?.Invoke(_currentTime, _activeTimeLimit); // 初期値をUIに反映
    }

    /// <summary>
    /// タイマーを（時間切れとしてではなく）停止します
    /// 状態は Finished になります
    /// </summary>
    public void StopTimer()
    {
        if (_currentState == TimerState.Idle || _currentState == TimerState.Finished) return;

        _currentState = TimerState.Finished;
        OnTimerStopped?.Invoke();
    }

    /// <summary>
    /// タイマーを一時停止します (Running の時のみ有効)
    /// </summary>
    public void PauseTimer()
    {
        if (_currentState != TimerState.Running) return;

        _currentState = TimerState.Paused;
        OnTimerPaused?.Invoke();
    }

    /// <summary>
    /// タイマーを再開します (Paused の時のみ有効)
    /// </summary>
    public void ResumeTimer()
    {
        if (_currentState != TimerState.Paused) return;

        _currentState = TimerState.Running;
        OnTimerResumed?.Invoke();
    }

    /// <summary>
    /// タイマーを初期状態 (Idle) にリセットします
    /// </summary>
    public void ResetTimer(bool invokeUpdateEvent = true)
    {
        _currentState = TimerState.Idle;
        _activeTimeLimit = _defaultTimeLimit;
        _currentTime = _defaultTimeLimit;
        
        if (invokeUpdateEvent)
        {
            // UIをリセットするためにイベント発行
            OnTimerUpdated?.Invoke(_currentTime, _activeTimeLimit);
        }
    }
    
    /// <summary>
    /// 指定した秒数を現在の時間に追加します (マイナス値も可)
    /// </summary>
    /// <param name="secondsToAdd">追加する秒数</param>
    public void AddTime(float secondsToAdd)
    {
        if (_currentState == TimerState.Idle || _currentState == TimerState.Finished) return;
        
        _currentTime += secondsToAdd;
        if (_currentTime < 0) _currentTime = 0; 
        
        OnTimerUpdated?.Invoke(_currentTime, _activeTimeLimit);
    }

    // --- プライベートメソッド (内部処理) ---

    /// <summary>
    /// 時間切れになった時の処理
    /// </summary>
    private void HandleTimeUp()
    {
        _currentTime = 0;
        _currentState = TimerState.Finished;
        
        OnTimerUpdated?.Invoke(0, _activeTimeLimit); // UIを 0.0 に確定させる
        OnTimeUp?.Invoke(); // 時間切れイベントを発行
    }
}