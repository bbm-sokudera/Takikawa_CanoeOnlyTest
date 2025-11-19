using UnityEngine;
using UnityEngine.UI; // Slider, Image
using TMPro;          // TextMeshProUGUI


/// <summary>
/// TimeManagerからのイベントを受け取り、
/// TextMeshPro や Slider/Image などのUIに反映するビュークラス
/// </summary>
[AddComponentMenu("UI/Timer Display")]
public class TimerDisplay : MonoBehaviour
{
    [Header("テキスト表示設定")]
    [SerializeField]
    private TextMeshProUGUI _textDisplay;

    [Tooltip("時間のフォーマット (F0 = 10, F1 = 10.0, F2 = 10.00)")]
    [SerializeField]
    private string _textFormat = "F1";

    [Header("ゲージ表示設定")]
    // [SerializeField]
    // private Slider _sliderDisplay;
    
    [SerializeField]
    private Image _imageFillDisplay; // fillAmount を持つImage (e.g., Radial)

    /// <summary>
    /// TimeManager の OnTimerUpdated イベントから呼び出すための public メソッド
    /// </summary>
    /// <param name="currentTime">現在の残り時間</param>
    /// <param name="maxTime">最大時間</param>
    public void UpdateDisplay(float currentTime, float maxTime)
    {
        // 1. テキストの更新
        if (_textDisplay != null)
        {
            // currentTime を指定のフォーマットで文字列に変換
            _textDisplay.text = currentTime.ToString(_textFormat);
        }

        // 2. ゲージ（正規化された値 0.0〜1.0）の更新
        float normalizedTime = (maxTime > 0) ? Mathf.Clamp01(currentTime / maxTime) : 0f;

        // if (_sliderDisplay != null)
        // {
        //     _sliderDisplay.value = normalizedTime;
        // }

        if (_imageFillDisplay != null)
        {
            _imageFillDisplay.fillAmount = normalizedTime;
        }
    }
}