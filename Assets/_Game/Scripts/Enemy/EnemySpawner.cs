
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EnemyPool))]
public class EnemySpawner : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform arenaCenter;

    [Header("出現範囲")]
    [SerializeField] private float minSpawnRadius = 11f;
    [SerializeField] private float maxSpawnRadius = 13.5f;
    [SerializeField] private float minPlayerDistance = 6f;
    [SerializeField] private float arenaRadius = 14.3f;

    [Header("出現位置設定")]
    [SerializeField] private float spawnHeight = 0.3f;
    [SerializeField] private float spawnCheckRadius = 0.6f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("デバッグ")]
    [SerializeField] private int activeEnemyCount;
    [SerializeField] private float currentHPMultiplier = 1f;

    private EnemyPool pool;
    private float spawnTimer;

    private readonly HashSet<SlimeController> activeEnemies =
        new HashSet<SlimeController>();

    public int ActiveEnemyCount =>
        activeEnemies.Count;

    private void Awake()
    {
        pool = GetComponent<EnemyPool>();
    }

    private void Update()
    {
        GameManager manager =
            GameManager.Instance;

        if (manager == null ||
            !manager.IsPlaying ||
            player == null)
            return;

        StageData stage =
            manager.CurrentStage;

        if (stage == null)
            return;

        currentHPMultiplier =
            CalculateHPMultiplier(stage);

        // 最大出現数に達している
        if (activeEnemies.Count >= stage.maxEnemies)
        {
            spawnTimer = 0f;
            return;
        }

        spawnTimer += Time.deltaTime;

        float interval = Mathf.Max(
            0.1f,
            stage.spawnInterval
        );

        if (spawnTimer >= interval)
        {
            spawnTimer = 0f;

            SpawnEnemy(stage);
        }
    }

    private void SpawnEnemy(StageData stage)
    {
        // 出現位置を探す
        if (!TryGetSpawnPosition(
            out Vector3 position
        ))
            return;

        // アオスラの出現確率
        bool isBlue =
            Random.value < stage.blueSlimeRate;

        SlimeController enemy = pool.Get(
            isBlue,
            position,
            Quaternion.identity
        );

        enemy.Initialize(
            player,
            arenaCenter,
            arenaRadius,
            currentHPMultiplier
        );

        enemy.OnDefeated += HandleEnemyDefeated;

        activeEnemies.Add(enemy);

        activeEnemyCount =
            activeEnemies.Count;
    }

    private bool TryGetSpawnPosition(
        out Vector3 position
    )
    {
        Vector3 center = arenaCenter != null
            ? arenaCenter.position
            : Vector3.zero;

        // 最大20回、出現位置を探す
        for (int i = 0; i < 20; i++)
        {
            float angle =
                Random.Range(0f, Mathf.PI * 2f);

            float radius = Mathf.Sqrt(
                Random.Range(
                    minSpawnRadius * minSpawnRadius,
                    maxSpawnRadius * maxSpawnRadius
                )
            );

            Vector3 candidate =
                center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    spawnHeight,
                    Mathf.Sin(angle) * radius
                );

            Vector3 playerOffset =
                candidate - player.position;

            playerOffset.y = 0f;

            // プレイヤーに近すぎる
            if (playerOffset.sqrMagnitude <
                minPlayerDistance * minPlayerDistance)
                continue;

            // 他の敵と重なる場所を避ける
            if (Physics.CheckSphere(
                candidate + Vector3.up * 0.5f,
                spawnCheckRadius,
                enemyLayer,
                QueryTriggerInteraction.Ignore
            ))
                continue;

            position = candidate;

            return true;
        }

        position = Vector3.zero;

        return false;
    }

    private float CalculateHPMultiplier(
        StageData stage
    )
    {
        if (!stage.increaseEnemyHP)
            return 1f;

        float interval = Mathf.Max(
            1f,
            stage.hpIncreaseInterval
        );

        int increaseCount = Mathf.FloorToInt(
            GameManager.Instance.ElapsedTime /
            interval
        );

        return 1f +
            increaseCount * stage.hpIncreaseRate;
    }

    private void HandleEnemyDefeated(
        SlimeController enemy
    )
    {
        enemy.OnDefeated -= HandleEnemyDefeated;

        activeEnemies.Remove(enemy);

        activeEnemyCount =
            activeEnemies.Count;

        pool.Return(enemy);
    }

    // Sceneビューで出現範囲を表示
    private void OnDrawGizmosSelected()
    {
        Vector3 center = arenaCenter != null
            ? arenaCenter.position
            : Vector3.zero;

        center.y += spawnHeight;

        Gizmos.color = Color.green;

        DrawCircle(center, minSpawnRadius);
        DrawCircle(center, maxSpawnRadius);

        if (player != null)
        {
            Gizmos.color = Color.red;

            DrawCircle(
                player.position,
                minPlayerDistance
            );
        }
    }

    private void DrawCircle(
        Vector3 center,
        float radius
    )
    {
        const int segments = 64;

        Vector3 previous =
            center + Vector3.right * radius;

        for (int i = 1; i <= segments; i++)
        {
            float angle =
                i * Mathf.PI * 2f / segments;

            Vector3 next =
                center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius
                );

            Gizmos.DrawLine(previous, next);

            previous = next;
        }
    }
}
