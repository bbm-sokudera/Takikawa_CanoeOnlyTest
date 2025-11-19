using UnityEngine;
using TMPro; // TextMeshProを使用するために必要

/// <summary>
/// カヌーの速度(m/s)と総移動距離(m)を計算・表示するシングルトンクラス。
/// StartMeasuring() / StopMeasuring() でゲーム中の計測を制御できます。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CanoeMetricsCalculator : MonoBehaviour
{
    // --- シングルトンインスタンス ---
    public static CanoeMetricsCalculator Instance { get; private set; }

    // --- UI設定 ---
    [Header("UI References (TextMeshPro)")]
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI distanceText;

    [Header("Calculation Settings")]
    [SerializeField] private float uiUpdateInterval = 0.1f;

    // --- 現在の計測値 (外部アクセス用) ---
    public float CurrentSpeedMs { get; private set; }
    public float TotalDistance { get; private set; }

    // --- 内部計算用 ---
    private Rigidbody canoeRb;
    private Vector3 lastPosition;
    private float timeSinceLastUiUpdate = 0f;

    /// <summary>
    /// 現在、計測中かどうか
    /// </summary>
    [SerializeField]
    private bool isMeasuring = true;

    /// <summary>
    /// 現在の計測値を保持するための構造体
    /// </summary>
    public struct MetricsData
    {
        public float Speed;
        public float Distance;
    }

    // ===================================================================
    // Unityライフサイクル
    // ===================================================================

    void Awake()
    {
        // シングルトンパターンの実装
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.LogWarning("CanoeMetricsCalculator のインスタンスが既に存在します。新しいインスタンスを破棄します。");
            Destroy(this);
            return; // 破棄する場合は以降の処理を行わない
        }

        // 必須コンポーネントであるRigidbodyを取得
        canoeRb = GetComponent<Rigidbody>();
        if (canoeRb == null)
        {
            Debug.LogError("CanoeMetricsCalculatorにはRigidbodyが必要です。");
            this.enabled = false;
        }
    }

    void Start()
    {
        // ゲーム開始時は計測をリセット＆停止状態から開始
        ResetMetrics();
    }

    /// <summary>
    /// 物理演算の更新（固定フレームレート）
    /// </summary>
    void FixedUpdate()
    {
        // Rigidbodyがないか、計測中でなければ処理を行わない
        if (canoeRb == null || !isMeasuring)
        {
            return;
        }

        // --- 計測中の処理 ---

        // 1. 現在の速度 (m/s) を計算
        CurrentSpeedMs = canoeRb.linearVelocity.magnitude;

        // 2. 移動距離の計算
        Vector3 currentPosition = canoeRb.position;
        TotalDistance += Vector3.Distance(currentPosition, lastPosition);
        
        // 「最後の位置」を現在位置で更新
        lastPosition = currentPosition;
    }

    /// <summary>
    /// 描画フレームごとの更新
    /// </summary>
    void Update()
    {
        // UIの更新処理 (指定した間隔ごと)
        // (isMeasuringがfalseの間は、CurrentSpeedMsとTotalDistanceの値が更新されないため、
        //  UIの表示も停止/リセットされた状態のままとなる)
        timeSinceLastUiUpdate += Time.deltaTime;
        if (timeSinceLastUiUpdate >= uiUpdateInterval)
        {
            UpdateUI();
            timeSinceLastUiUpdate = 0f;
        }
    }

    // ===================================================================
    // 公開 API (外部呼び出し用)
    // ===================================================================

    /// <summary>
    /// 計測を開始します。
    /// (ゲームスタート時などに呼び出します)
    /// </summary>
    public void StartMeasuring()
    {
        if (isMeasuring) return; // 既に計測中の場合は何もしない

        isMeasuring = true;

        // 計測開始/再開時の位置を「最後の位置」として記録
        // これにより、停止していた間の位置ずれを距離として加算しない
        if (canoeRb != null)
        {
            lastPosition = canoeRb.position;
        }
    }

    /// <summary>
    /// 計測を停止します。
    /// (ゴール時やポーズ時などに呼び出します)
    /// </summary>
    public void StopMeasuring()
    {
        isMeasuring = false;

        // 計測停止時は、速度を0として表示する
        CurrentSpeedMs = 0f;

        // UIを即時更新
        UpdateUI();
        timeSinceLastUiUpdate = 0f;
    }

    /// <summary>
    /// 現在の計測値（速度と距離）を取得します。
    /// </summary>
    /// <returns>速度と距離を格納した MetricsData 構造体</returns>
    public MetricsData GetCurrentMetrics()
    {
        return new MetricsData
        {
            Speed = this.CurrentSpeedMs,
            Distance = this.TotalDistance
        };
    }

    /// <summary>
    /// 計測値をリセット（初期化）し、計測を停止します。
    /// (リスタート時やタイトルに戻る時などに呼び出します)
    /// </summary>
    public void ResetMetrics()
    {
        // 1. 計測を停止（速度が0になり、UIが更新される）
        StopMeasuring();

        // 2. 距離をリセット
        TotalDistance = 0f;

        // 3. 基準位置を更新
        if (canoeRb != null)
        {
            lastPosition = canoeRb.position;
        }

        // 4. UIを即時更新（距離のリセットを反映）
        UpdateUI();
        timeSinceLastUiUpdate = 0f;
    }

    // ===================================================================
    // 内部処理
    // ===================================================================

    /// <summary>
    /// UIのテキスト表示を更新します。
    /// </summary>
    private void UpdateUI()
    {
        // "F1" は「小数点以下1桁まで」のフォーマット指定子
        
        if (speedText != null)
        {
            speedText.text = CurrentSpeedMs.ToString("F1") + " m/s";
        }

        if (distanceText != null)
        {
            distanceText.text = TotalDistance.ToString("F1") + " m";
        }
    }
}