using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// キーボード入力を監視し、CanoeController, GameManager, UIManager に操作を伝達する
/// </summary>
public class InputManager : MonoBehaviour
{
    // ===================================================================
    // 型の定義
    // ===================================================================

    /// <summary>
    /// パドル操作のアクション定義（CanoeControllerが使用）
    /// </summary>
    [System.Serializable]
    private struct PaddleKeyBinding
    {
        [Tooltip("監視するキー")]
        public KeyCode Key;
        
        [Tooltip("このキーでトリガーされるアクション")]
        public PaddleStroke StrokeAction; // ※ PaddleStroke enum が必要
    }

    /// <summary>
    /// ゲームシステム操作の定義 (UI操作を含む)
    /// </summary>
    public enum GameSystemAction
    {
        Confirm,      // 決定 / 次へ (Return, Space)
        ForceFinish,  // 強制ゴール (デバッグ用 G)
        NextScene     // ★追加: 次のシーンへ (デバッグ用 N)
    }

    /// <summary>
    /// システム操作のキーマッピング
    /// </summary>
    [System.Serializable]
    private struct SystemKeyBinding
    {
        [Tooltip("監視するキー")]
        public KeyCode Key;
        
        [Tooltip("このキーでトリガーされるシステムアクション")]
        public GameSystemAction SystemAction;
    }

    // ===================================================================
    // フィールドと参照
    // ===================================================================

    [Header("Paddle Bindings")]
    [Tooltip("パドル操作のキーマッピングリスト")]
    [SerializeField] private List<PaddleKeyBinding> paddleKeyBindings = new List<PaddleKeyBinding>
    {
        // デフォルト値
        new PaddleKeyBinding { Key = KeyCode.Q, StrokeAction = PaddleStroke.LeftForward },
        new PaddleKeyBinding { Key = KeyCode.E, StrokeAction = PaddleStroke.LeftBackward },
        new PaddleKeyBinding { Key = KeyCode.W, StrokeAction = PaddleStroke.RightForward },
        new PaddleKeyBinding { Key = KeyCode.R, StrokeAction = PaddleStroke.RightBackward }
    };

    [Header("Game System Bindings")]
    [Tooltip("ゲームシステム（ポーズ、決定など）のキーバインド")]
    [SerializeField] private List<SystemKeyBinding> systemKeyBindings = new List<SystemKeyBinding>
    {
        new SystemKeyBinding { Key = KeyCode.G, SystemAction = GameSystemAction.ForceFinish },
        new SystemKeyBinding { Key = KeyCode.Space, SystemAction = GameSystemAction.Confirm },
        new SystemKeyBinding { Key = KeyCode.N, SystemAction = GameSystemAction.NextScene } 
    };

    // 参照のキャッシュ
    private CanoeController canoeController;
    private GameManager gameManager;
    private UIManager uiManager; 

    // ===================================================================
    // Unityライフサイクル
    // ===================================================================

    void Start()
    {
        // 参照を一度だけ取得・キャッシュします
        canoeController = CanoeController.Instance;
        gameManager = GameManager.Instance;
        uiManager = UIManager.Instance;

        // 必須コンポーネントの存在チェック
        if (canoeController == null)
        {
            Debug.LogWarning("CanoeController.Instance が見つかりませんでした。" + 
                            "パドル入力は機能しません。", this);
        }
        
        if (gameManager == null)
        {
            Debug.LogWarning("GameManager.Instance が見つかりませんでした。" +
                            "ゲームシステム入力は機能しません。", this);
        }
        
        if (uiManager == null) 
        {
            Debug.LogWarning("UIManager.Instance が見つかりませんでした。" +
                            "UI入力は機能しません。", this);
        }

        // いずれかのマネージャーが見つからない場合でも、
        // 見つかったマネージャーに対する入力は処理を続ける
    }

    void Update()
    {
        //カヌー位置リセット
        if(Input.GetKeyDown(KeyCode.S))
        {
            canoeController.ResetPosition();
            CanoeMetricsCalculator.Instance.ResetMetrics();
            CanoeMetricsCalculator.Instance.StartMeasuring();
        }

    // --- 1. パドル入力の処理 ---
        // (CanoeController側が isOperable で入力をガードするため、
        //  InputManager側は常に呼び出してOK)
        if (canoeController != null)
        {
            foreach (var binding in paddleKeyBindings)
            {
                if (Input.GetKeyDown(binding.Key))
                {
                    canoeController.TriggerStroke(binding.StrokeAction);
                    break; // 1フレーム1パドルアクションとする
                }
            }
        }

        // --- 2. システム入力の処理 ---
        // (GameManager と UIManager 両方が必要になる可能性あり)
        if (gameManager != null || uiManager != null)
        {
            foreach (var binding in systemKeyBindings)
            {
                if (Input.GetKeyDown(binding.Key))
                {
                    HandleSystemAction(binding.SystemAction);
                }
            }
        }
        
        // --- 3. UI固有入力 (Quizの 1, 2キーなど) ---
        //if (uiManager != null && uiManager.CurrentState == UIType.Quiz)
        //{
            // QuizManager のインスタンスを直接参照
            //QuizManager quizManager = QuizManager.Instance;
            
            // quizManager が存在し、かつ「回答中」の場合のみ入力を送る
           // /
//                 else if (Input.GetKeyDown(KeyCode.LeftArrow))
//                 {
//                     // QuizManager の NavigateSelection を呼び出す
//                     quizManager.NavigateSelection(-1); // 上へ
//                 }
//                 else if (Input.GetKeyDown(KeyCode.RightArrow))
//                 {
//                     // QuizManager の NavigateSelection を呼び出す
//                     quizManager.NavigateSelection(1); // 下へ
//                 }
//             }
        }

    /// <summary>
    /// システムアクションをGameManagerやUIManagerに伝達する
    /// </summary>
    
    private void HandleSystemAction(GameSystemAction action)
    {
        //UIManagerの現在のステートを取得
        UIType currentUIState = (uiManager != null) ? uiManager.CurrentState : UIType.None;

        // アクションに応じて、適切なマネージャーのメソッドを呼び出す
        switch (action)
        {
            case GameSystemAction.Confirm:
                // 決定キーはUIが処理する
                //Debug.Log("InputManager: Confirm action triggered.");
                
                // ★★★ 修正箇所 ★★★
                // gameManager?.HandleConfirmAction(); // ← 削除
                uiManager?.HandleConfirmAction();    // ← UIManagerを呼び出す
                // ★★★ 修正完了 ★★★
                
                break;

            case GameSystemAction.ForceFinish:
                // 強制ゴールはGameManagerが処理する
                //gameManager?.GoToFinish();
                break;
                
            case GameSystemAction.NextScene: // ★追加
                // 次のシーンへの遷移はGameManagerが処理する
                // (GameManager側に LoadNextScene() メソッドの実装が必要)
                //gameManager?.LoadNextScene();
                break;
        }
    }
}