using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// クイズデータのリストを管理し、シャッフルされた順序でクイズを提供するデータベース。
/// </summary>
[AddComponentMenu("Quiz/Quiz Database")]
public class QuizDatabase : MonoBehaviour
{
    [Header("クイズデータ")]
    [Tooltip("このデータベースが管理するクイズの全リスト (マスターデータ)")]
    [SerializeField]
    private List<QuizData> _masterQuizList = new List<QuizData>();

    // --- 内部状態 ---
    private List<QuizData> _shuffledQuizList; // シャッフルされた出題リスト
    private int _shuffledQuizListIndex = -1;  // シャッフルリストの現在のインデックス
    private System.Random _random;            // 乱数生成器

    /// <summary>
    /// データベースの初期化。
    /// 乱数生成器の準備と、リストの初回シャッフルを行います。
    /// </summary>
    public void Initialize()
    {
        _random = new System.Random();
        _shuffledQuizList = new List<QuizData>();
        PrepareAndShuffleList();
    }

    /// <summary>
    /// マスターリストから出題用リストを準備し、シャッフルします。
    /// </summary>
    private void PrepareAndShuffleList()
    {
        if (_masterQuizList == null || _masterQuizList.Count == 0)
        {
            Debug.LogError("[QuizDatabase] シャッフル対象のクイズがありません。_masterQuizList を Inspector で設定してください。", this);
            _shuffledQuizList.Clear();
            return;
        }

        // マスターリストのコピーをシャッフル対象とする
        _shuffledQuizList = new List<QuizData>(_masterQuizList);

        // Fisher-Yates アルゴリズムによるシャッフル
        int n = _shuffledQuizList.Count;
        while (n > 1)
        {
            n--;
            int k = _random.Next(n + 1); // 0 <= k <= n
            
            // 値を交換
            (_shuffledQuizList[k], _shuffledQuizList[n]) = (_shuffledQuizList[n], _shuffledQuizList[k]);
        }

        // インデックスをリセット
        _shuffledQuizListIndex = -1;
        
        Debug.Log("[QuizDatabase] クイズリストがシャッフルされました。");
    }

    /// <summary>
    /// シャッフルされたリストから「次」のクイズを取得します。
    /// リストを使い切った場合は、再度シャッフル（周回）します。
    /// </summary>
    /// <returns>次の QuizData。クイズがない場合は null。</returns>
    public QuizData GetNextShuffledQuiz()
    {
        if (_shuffledQuizList == null || _shuffledQuizList.Count == 0)
        {
            // マスターリストにデータがあるのにシャッフルリストが空なら、再準備
            if (_masterQuizList.Count > 0)
            {
                Debug.LogWarning("[QuizDatabase] シャッフルリストが空です。再シャッフルします。");
                PrepareAndShuffleList();
            }
            
            // それでも空（マスターが空）なら、null を返す
            if (_shuffledQuizList.Count == 0)
            {
                Debug.LogError("[QuizDatabase] 選定対象のクイズがありません。");
                return null;
            }
        }
        
        // 1. インデックスを進める
        _shuffledQuizListIndex++;

        // 2. リストの終端に達したかチェック
        if (_shuffledQuizListIndex >= _shuffledQuizList.Count)
        {
            Debug.Log("[QuizDatabase] 全てのクイズを出題しました。リストを再度シャッフルします。");
            // リストを再度シャッフルして、周回する
            PrepareAndShuffleList();
            _shuffledQuizListIndex = 0; // インデックスを最初に戻す
        }
        
        // 3. クイズを返す
        return _shuffledQuizList[_shuffledQuizListIndex];
    }
    
    /// <summary>
    /// マスターリストから「指定したインデックス」のクイズを取得します。
    /// (主にデバッグ用、または特定の順序で出したい場合)
    /// </summary>
    /// <param name="index">_masterQuizList のインデックス</param>
    /// <returns>指定された QuizData。インデックス無効の場合は null。</returns>
    public QuizData GetQuizByIndex(int index)
    {
        if (index < 0 || index >= _masterQuizList.Count)
        {
            Debug.LogError($"[QuizDatabase] 無効なクイズインデックス {index} が指定されました。", this);
            return null;
        }
        return _masterQuizList[index];
    }

    /// <summary>
    /// マスターリストのクイズ総数を取得します。
    /// </summary>
    public int GetMasterListCount()
    {
        return _masterQuizList.Count;
    }
}