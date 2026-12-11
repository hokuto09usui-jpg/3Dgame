
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EnemyPool))]
public class EnemySpawner : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform arenaCenter;
    [SerializeField] private HealItemSpawner healItemSpawner;

    [Header("出現範囲")]
    [SerializeField] private float minSpawnRadius = 11f;
    [SerializeField] private float maxSpawnRadius = 13.5f;
    [SerializeField] private float minPlayerDistance = 6f;
    [SerializeField] private float arenaRadius = 14.3f;

    [Header("出現判定")]
    [SerializeField] private float spawnHeight = 0.3f;
    [SerializeField] private float spawnCheckRadius = 0.6f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("確認用")]
    [SerializeField] private int activeEnemyCount;
    [SerializeField] private float currentHPMultiplier = 1f;

    private EnemyPool pool;

    private float spawnTimer;

    private readonly HashSet<SlimeController> activeEnemies =
        new HashSet<SlimeController>();

    private readonly HashSet<SlimeController> dyingEnemies =
        new HashSet<SlimeController>();

    public int ActiveEnemyCount => activeEnemies.Count;

    private void Awake()
    {
        pool = GetComponent<EnemyPool>();
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null ||
            !manager.IsPlaying ||
            player == null)
            return;

        StageData stage = manager.CurrentStage;

        if (stage == null)
            return;

        currentHPMultiplier =
            CalculateHPMultiplier(stage);

        if (activeEnemies.Count +
            dyingEnemies.Count >= stage.maxEnemies)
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
        if (!TryGetSpawnPosition(
            out Vector3 position))
            return;

        bool isBlue =
            stage.blueSlimeRate >= 1f ||
            (
                stage.blueSlimeRate > 0f &&
                Random.value < stage.blueSlimeRate
            );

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

        enemy.OnDeathFinished += HandleDeathFinished;

        activeEnemies.Add(enemy);

        activeEnemyCount = activeEnemies.Count;
    }

    private bool TryGetSpawnPosition(
        out Vector3 position
    )
    {
        Vector3 center = arenaCenter != null
            ? arenaCenter.position
            : Vector3.zero;

        for (int i = 0; i < 20; i++)
        {
            float angle = Random.Range(
                0f,
                Mathf.PI * 2f
            );

            float radius = Mathf.Sqrt(
                Random.Range(
                    minSpawnRadius * minSpawnRadius,
                    maxSpawnRadius * maxSpawnRadius
                )
            );

            Vector3 candidate = center +
                new Vector3(
                    Mathf.Cos(angle) * radius,
                    spawnHeight,
                    Mathf.Sin(angle) * radius
                );

            Vector3 playerOffset =
                candidate - player.position;

            playerOffset.y = 0f;

            if (playerOffset.sqrMagnitude <
                minPlayerDistance * minPlayerDistance)
                continue;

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

    // ========================================
    // HP0になった瞬間
    // ========================================

    private void HandleEnemyDefeated(
        SlimeController enemy
    )
    {
        enemy.OnDefeated -= HandleEnemyDefeated;

        activeEnemies.Remove(enemy);

        dyingEnemies.Add(enemy);

        activeEnemyCount = activeEnemies.Count;

        // 回復アイテムの抽選
        if (healItemSpawner != null)
        {
            healItemSpawner.TrySpawn(
                enemy.transform.position,
                enemy.Data.healDropRate
            );
        }
    }

    // ========================================
    // 撃破アニメーション終了時
    // ========================================

    private void HandleDeathFinished(
        SlimeController enemy
    )
    {
        enemy.OnDeathFinished -= HandleDeathFinished;

        dyingEnemies.Remove(enemy);

        pool.Return(enemy);
    }

    private void OnDestroy()
    {
        foreach (SlimeController enemy in activeEnemies)
        {
            if (enemy == null)
                continue;

            enemy.OnDefeated -= HandleEnemyDefeated;

            enemy.OnDeathFinished -= HandleDeathFinished;
        }

        foreach (SlimeController enemy in dyingEnemies)
        {
            if (enemy == null)
                continue;

            enemy.OnDeathFinished -= HandleDeathFinished;
        }
    }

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

            Vector3 next = center +
                new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius
                );

            Gizmos.DrawLine(previous, next);

            previous = next;
        }
    }
}
