
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewEnemyData",
    menuName = "SlimeRush/Enemy Data"
)]
public class EnemyData : ScriptableObject
{
    [Header("基本情報")]
    public string enemyName;

    [Header("ステータス")]
    [Min(1)]
    public int maxHP = 30;

    [Min(0f)]
    public float moveSpeed = 3.5f;

    [Min(0)]
    public int score = 100;

    [Header("戦闘設定")]
    [Min(0)]
    public int attackDamage = 10;

    [Min(0.1f)]
    public float attackInterval = 2f;

    [Min(0.1f)]
    public float attackRange = 1.6f;

    [Header("回復アイテム出現確率")]
    [Range(0f, 1f)]
    public float healDropRate = 0.05f;
}
