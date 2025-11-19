using UnityEngine;

/// <summary>
/// クイズの選択肢1つ分のデータ構造。
/// 2つの回答テキスト（例: 日本語と英語、または別解）を保持できます。
/// Inspectorに表示するため [System.Serializable] を付与します。
/// </summary>
[System.Serializable]
public class QuizOptionData
{
    [Tooltip("表示テキスト1 (例: 日本語, 主回答)")]
    public string textA;
    
    [Tooltip("表示テキスト2 (例: 英語, 別解)")]
    public string textB;
}

/// <summary>
/// 1問あたりのクイズデータを格納するクラス
/// Inspectorに表示するため [System.Serializable] を付与
/// </summary>
[System.Serializable]
public class QuizData
{
    [TextArea(3, 5)]
    public string question; // 問題文
    
    [Tooltip("選択肢のデータ (必ず4つ設定してください)")]
    public QuizOptionData[] options = new QuizOptionData[4]; // 選択肢 (4つ)
    
    [Range(0, 3)]
    [Tooltip("正解のインデックス (0 = A, 1 = B, 2 = C, 3 = D)")]
    public int correctAnswerIndex; // 正解のインデックス (0-3)
}