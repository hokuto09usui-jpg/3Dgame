
using System.Collections.Generic;
using UnityEngine;

public class EnemyPool : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private SlimeController redSlimePrefab;
    [SerializeField] private SlimeController blueSlimePrefab;

    [Header("生成先")]
    [SerializeField] private Transform enemyParent;

    [Header("初期生成数")]
    [SerializeField] private int redPrewarmCount = 15;
    [SerializeField] private int bluePrewarmCount = 15;

    private readonly Queue<SlimeController> redPool =
        new Queue<SlimeController>();

    private readonly Queue<SlimeController> bluePool =
        new Queue<SlimeController>();

    private readonly Dictionary<SlimeController, bool>
        enemyTypes =
        new Dictionary<SlimeController, bool>();

    private readonly HashSet<SlimeController> rented =
        new HashSet<SlimeController>();

    private void Awake()
    {
        Prewarm(false, redPrewarmCount);
        Prewarm(true, bluePrewarmCount);
    }

    private void Prewarm(bool isBlue, int count)
    {
        for (int i = 0; i < count; i++)
        {
            SlimeController enemy =
                CreateEnemy(isBlue);

            GetQueue(isBlue).Enqueue(enemy);
        }
    }

    private SlimeController CreateEnemy(bool isBlue)
    {
        SlimeController prefab = isBlue
            ? blueSlimePrefab
            : redSlimePrefab;

        SlimeController enemy = Instantiate(
            prefab,
            enemyParent
        );

        enemy.gameObject.SetActive(false);

        enemyTypes.Add(enemy, isBlue);

        return enemy;
    }

    private Queue<SlimeController> GetQueue(
        bool isBlue
    )
    {
        return isBlue ? bluePool : redPool;
    }

    public SlimeController Get(
        bool isBlue,
        Vector3 position,
        Quaternion rotation
    )
    {
        Queue<SlimeController> pool =
            GetQueue(isBlue);

        SlimeController enemy =
            pool.Count > 0
            ? pool.Dequeue()
            : CreateEnemy(isBlue);

        enemy.transform.SetPositionAndRotation(
            position,
            rotation
        );

        rented.Add(enemy);

        enemy.gameObject.SetActive(true);

        return enemy;
    }

    public void Return(SlimeController enemy)
    {
        if (enemy == null)
            return;

        // 二重返却を防止
        if (!rented.Remove(enemy))
            return;

        if (!enemyTypes.TryGetValue(
            enemy, out bool isBlue
        ))
            return;

        enemy.gameObject.SetActive(false);

        GetQueue(isBlue).Enqueue(enemy);
    }
}
