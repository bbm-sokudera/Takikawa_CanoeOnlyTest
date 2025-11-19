using UnityEngine;

public class MovementDeformerSpawner : MonoBehaviour
{
    [Header("Deformer Settings")]
    [Tooltip("デフォーマーを生成するスポーン地点")]
    [SerializeField]
    private Transform spawnPoint;

    [Tooltip("デフォーマーを生成する間隔（秒）")]
    [SerializeField]
    private float spawnInterval = 0.05f;

    [Tooltip("デフォーマーを生成する最低速度")]
    [SerializeField]
    private float minimumSpeed = 0.1f;

    // ▼▼▼変更点▼▼▼
    // Rigidbodyへの参照をキャッシュする変数
    private Rigidbody _rigidbody;
    private float _timer;
    private float _minimumSpeedSqr;

    private void Awake()
    {
        // ▼▼▼変更点▼▼▼
        // Rigidbodyコンポーネントを取得
        _rigidbody = GetComponent<Rigidbody>();
        _minimumSpeedSqr = minimumSpeed * minimumSpeed;

        // スポーン地点が設定されていない場合のエラーチェック
        if (spawnPoint == null)
        {
            Debug.LogWarning("Spawn Pointが設定されていません。このオブジェクトの位置を基準にします。", this);
            spawnPoint = this.transform;
        }
    }

    private void Update()
    {
        // ▼▼▼変更点▼▼▼
        // Rigidbodyの速度で移動を検知
        if (_rigidbody.linearVelocity.sqrMagnitude > _minimumSpeedSqr)
        {
            _timer += Time.deltaTime;
            if (_timer >= spawnInterval)
            {
                _timer = 0f;
                SpawnDeformer();
            }
        }
    }

    private void SpawnDeformer()
    {
        GameObject deformer = PoolManager.Instances[PoolManager.InstanceType.Deformer].getNextAvailable();

        if (deformer != null)
        {
            // ▼▼▼変更点▼▼▼
            // 指定されたspawnPointの位置と回転で生成する
            deformer.transform.position = spawnPoint.position;
            deformer.transform.rotation = spawnPoint.rotation;
            
            deformer.SetActive(true);
        }
    }
}