using UnityEngine;

// --- PaddleStroke Enum ---
/// <summary>
/// カヌーのパドル操作の種類を定義する列挙型
/// </summary>
public enum PaddleStroke
{
    None,           // 何もしていない
    RightForward,   // 右パドルで前進 (→ 船は左に曲がる)
    LeftForward,    // 左パドルで前進 (→ 船は右に曲がる)
    RightBackward,  // 右パドルで後進 (→ 船は右に曲がる)
    LeftBackward    // 左パドルで後進 (→ 船は左に曲がる)
}

/// <summary>
/// 外部からのパドル操作トリガーに基づき、カヌーの物理挙動を制御する
/// (シングルトン)
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CanoeController : MonoBehaviour
{
    // --- シングルトンインスタンス ---
    public static CanoeController Instance { get; private set; }
    // ----------------------------

    [Header("Canoe Parameters")]
    [Tooltip("パドルを一回漕いだときに加わる推進力（前方）")]
    [SerializeField]
    private float forwardStrokeForce = 1000f;
    
    [Tooltip("パドルを一回漕いだときに加わる推進力（後方）")]
    [SerializeField]
    private float backwardStrokeForce = 800f;

    [Tooltip("船の中心からパドルまでの横方向の距離")]
    [SerializeField]
    private float paddleOffset = 0.5f;

    private Rigidbody rb;

    // 次に実行すべきパドル操作
    private PaddleStroke pendingStroke = PaddleStroke.None;

    public Vector3 InitialPosition; //カヌー初期位置保存用
    public Vector3 InitialRotation; //カヌー初期回転存用

    // デフォルトは false にし、外部から明示的に許可されるまで操作不可とする
    [SerializeField]
    private bool isOperable = true;
    [SerializeField]
    private bool isForward = true;
    [SerializeField]
    private bool isBackward = true;


    private void Awake()
    {
        // --- シングルトン初期化 ---
        if (Instance == null)
        {
            Instance = this;
            // (もしカヌーがシーンをまたいで存在する必要がある場合)
            // DontDestroyOnLoad(gameObject); 
        }
        else
        {
            // 既にインスタンスが存在する場合は、このオブジェクトを破棄する
            Debug.LogWarning("CanoeControllerのインスタンスが既に存在するため、新しいインスタンスを破棄しました。");
            Destroy(gameObject);
            return;
        }
        // ------------------------

        rb = GetComponent<Rigidbody>();

        // 物理的な抵抗（水の抵抗）を設定
        //rb.linearDamping = 0.8f;      // 直進方向の抵抗
        //rb.angularDamping = 1.5f; // 回転方向の抵抗
    }
    
    //リセット機能
    public void ResetPosition()
    {
        transform.position = InitialPosition;
        transform.eulerAngles = InitialRotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    /// <summary>
    /// カヌーの操作可否を設定する
    /// </summary>
    /// <param name="operable">操作可能にする場合は true</param>
    public void SetOperable(bool operable)
    {
        isOperable = operable;

        // 操作不可になった瞬間に、保留中の操作をクリアする
        // (例: ポーズした瞬間に、漕ぎかけのパドル入力をキャンセルする)
        if (!isOperable)
        {
            pendingStroke = PaddleStroke.None;
        }
    }

    /// <summary>
    /// 外部 (OSCManager) からパドル操作をトリガーする。
    /// </summary>
    public void TriggerStroke(PaddleStroke strokeType)
    {
        // 操作不可能な状態であれば、入力を無視する (ガード節)
        if (!isOperable)
        {
            return;
        }
        pendingStroke = strokeType;
    }

    /// <summary>
    /// 物理演算の更新 (固定フレームレート)
    /// </summary>
    private void FixedUpdate()
    {
        // 操作不可、または保留中の操作がない場合は即時リターン
        if (!isOperable || pendingStroke == PaddleStroke.None)
        {
            return;
        }

        Vector3 forceDirection = Vector3.zero;
        Vector3 paddlePosition = Vector3.zero;
        float forceMagnitude = 0;

        Vector3 rightPaddlePos = transform.position + (transform.right * paddleOffset);
        Vector3 leftPaddlePos = transform.position - (transform.right * paddleOffset);

        // トリガーされた操作に応じて、力と位置を決定
        switch (pendingStroke)
        {
            case PaddleStroke.RightForward:
                if(!isForward) break;
                forceDirection = transform.forward;
                forceMagnitude = forwardStrokeForce;
                paddlePosition = rightPaddlePos; 
                break;

            case PaddleStroke.LeftForward:
                if(!isForward) break;
                forceDirection = transform.forward;
                forceMagnitude = forwardStrokeForce;
                paddlePosition = leftPaddlePos;
                break;

            case PaddleStroke.RightBackward:
                if(!isBackward) break;
                forceDirection = -transform.forward;
                forceMagnitude = backwardStrokeForce;
                paddlePosition = rightPaddlePos;
                break;

            case PaddleStroke.LeftBackward:
                if(!isBackward) break;
                forceDirection = -transform.forward;
                forceMagnitude = backwardStrokeForce;
                paddlePosition = leftPaddlePos;
                break;
        }

        // 決定した力と位置で、物理的な力を加える (Impulse: 瞬発力)
        if (forceMagnitude > 0)
        {
            rb.AddForceAtPosition(forceDirection * forceMagnitude, paddlePosition, ForceMode.Impulse);
        }

        // 力を加えたら、必ず状態をリセットする
        pendingStroke = PaddleStroke.None;
    }
}