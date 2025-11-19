using UnityEngine;
using extOSC;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class OSCManager : MonoBehaviour
{
    //[SerializeField] private int boothIndex = 0;
    //[SerializeField] private GameObject connectCheckCanvas;

    private OSCReceiver receiver;
    private OSCTransmitter transmitter;

    private bool isInitialized = false; // 初期化が完了したか

    // シングルトン
    public static OSCManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // ConfigLoaderのロード完了イベントを購読する
        ConfigLoader.OnConfigLoaded += HandleConfigLoaded;
        ConfigLoader.OnConfigLoadFailed += HandleConfigLoadFailed;
    }

    private void OnDestroy()
    {
        // イベント購読を解除
        ConfigLoader.OnConfigLoaded -= HandleConfigLoaded;
        ConfigLoader.OnConfigLoadFailed -= HandleConfigLoadFailed;
    }

    private void Start()
    {
        //connectCheckCanvas.SetActive(true);
    }

    /// <summary>
    /// Configロード完了時に呼び出されるイベントハンドラ
    /// </summary>
    private void HandleConfigLoaded()
    {
        if (isInitialized) return; // 既に初期化済みなら何もしない

        Debug.Log("Config loaded. Initializing OSCManager...");
        
        // OSCの初期化を実行
        Load();

        isInitialized = true;
    }

    /// <summary>
    /// Configロード失敗時に呼び出されるイベントハンドラ
    /// </summary>
    private void HandleConfigLoadFailed()
    {
        Debug.LogError("Config load failed. OSCManager cannot be initialized.");
        this.enabled = false; // OSCManagerの動作を停止
    }

    /// <summary>
    /// OSCの初期化 (Configロード後に呼ばれる)
    /// </summary>
    private void Load()
    {
        //boothIndex = ConfigLoader.Instance.config.BOOTH_INDEX;

        // ConfigLoaderから設定を取得
        var config = ConfigLoader.Instance.config;
        if (config == null)
        {
            Debug.LogError("Config data is null in ConfigLoader. OSC setup failed.");
            return;
        }

        // 受信機の初期化
        // 既にアタッチされているか確認 (動的追加の重複防止)
        if (receiver == null) 
        {
            receiver = gameObject.AddComponent<OSCReceiver>();
        }
        receiver.LocalPort = config.PORT_CONTENT;

        // 送信機の初期化
        if (transmitter == null)
        {
            transmitter = gameObject.AddComponent<OSCTransmitter>();
        }
        transmitter.RemoteHost = config.IP_SENSOR;
        transmitter.RemotePort = config.PORT_SENSOR;

        // 受信のバインド
        BindReceivers();
    }

    /// <summary>
    /// OSC受信のバインド設定
    /// </summary>
    private void BindReceivers()
    {
        //receiver.Bind($"/{boothIndex}/boot", BootReceived);
        receiver.Bind("/paddle", Received_PaddleStroke);
    }

    //----------------------------------------------------------------------
    // 送信メソッド
    //----------------------------------------------------------------------

/*
    private void SendMessage(string path, params OSCValue[] values)
    {
        var message = new OSCMessage(path);
        foreach (var value in values)
        {
            message.AddValue(value);
        }
        transmitter.Send(message);
    }

    /// <summary>
    /// 最初のタッチを送信
    /// </summary>
    public void SendIsTouchFirst(bool isTouchFirst)
    {
        SendMessage("/isFirstTouched", OSCValue.Int(boothIndex), OSCValue.Int(isTouchFirst ? 0 : 1));
    }
*/

    // ----------------------------------------------------------------------
    // 受信メソッド
    // ----------------------------------------------------------------------
    /*
    //接続が成功したことを受信
    private void BootReceived(OSCMessage message)
    {
        connectCheckCanvas.SetActive(false);
    }
    */

    /// <summary>
    /// センサーからのパドル操作を受信
    /// (データが 1〜4 の int 型で送られてくる場合)
    /// </summary>
    private void Received_PaddleStroke(OSCMessage message)
    {
        // 1. シングルトンインスタンスが利用可能かチェック
        if (CanoeController.Instance == null)
        {
            Debug.LogWarning("CanoeController is not initialized yet.");
            return;
        }

        int strokeIndex = message.Values[0].IntValue;
        // 3. int を PaddleStroke enum にキャスト（型変換）
        PaddleStroke strokeType = (PaddleStroke)strokeIndex;

        // 4. 値が 1〜4 の有効な範囲内かチェック
        if (strokeType >= PaddleStroke.RightForward && strokeType <= PaddleStroke.LeftBackward)
        {
            // 5. CanoeControllerにストローク操作をトリガー
            CanoeController.Instance.TriggerStroke(strokeType);
        }
        else
        {
            Debug.LogWarning($"Received unknown stroke index: {strokeIndex}. Expected 1-4.");
        }
    }

    /*
    //最初のタッチを受信
    private void FirstTouchReceived(OSCMessage message)
    {
        StartSceneManager.Instance.SetStartScreen();
    }
    //他のブースの終了を待つ信号を受信
    private void WaitingOtherFinishReceived(OSCMessage message)
    {
        StartSceneManager.Instance.OnWaitingOtherFinish();
    }
    //待機UIを表示する信号を受信
    private void JoinWaitingUIReceived(OSCMessage message)
    {
        StartSceneManager.Instance._waitingBar.gameObject.SetActive(true);

        // スワイプ状態に応じてバーの位置を変更
        if (message.Values[1].IntValue == 0)
        {
            StartSceneManager.Instance._waitingBar.SetBarHeightUp();
        }
        else
        {
            StartSceneManager.Instance._waitingBar.SetBarHeightDown();
        }

        // 残り時間を設定
        float countTime = message.Values[0].FloatValue;
        StartSceneManager.Instance._waitingBar.SetCountTime(countTime);
    }
    //チュートリアルシーンへ遷移
    private void MoveTutorialReceived(OSCMessage message)
    {
        StartSceneManager.Instance._whiteCanvas.gameObject.SetActive(true);
        StartSceneManager.Instance._whiteCanvas.alpha = 0;
        StartSceneManager.Instance._whiteCanvas.DOFade(1f, 0.5f).OnComplete(() =>
        {
            SceneController.Instance.GotoGameScene();//シーン切り替え
        });
    }
    //ムービーシーンへ遷移
    private void MoveMovieSceneReceived(OSCMessage message)
    {
        SceneManager.LoadScene("SceneTop");
        BGMManager.Instance.FadeBGMVolume(0, 1f);
        DOVirtual.DelayedCall(1f, () => BGMManager.Instance.StopBGM(), false);
    }
    */
}