
using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SlimeController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private EnemyData enemyData;
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyHPBar hpBar;

    [Header("移動設定")]
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float gravity = -25f;

    [Header("敵同士の分離")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float separationRadius = 1.1f;
    [SerializeField] private float separationStrength = 2f;

    private CharacterController controller;
    private Transform target;
    private Transform arenaCenter;

    private float arenaRadius;
    private float verticalVelocity;

    private bool initialized;

    // 毎フレームの配列生成を防ぐ
    private readonly Collider[] nearbyEnemies =
        new Collider[16];

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    public EnemyData Data => enemyData;

    public int MaxHP { get; private set; }
    public int CurrentHP { get; private set; }

    public bool IsDead { get; private set; }
    public bool IsMoving { get; private set; }

    public bool IsAttacking { get; private set; }
    public Transform Target => target;

    public event Action<SlimeController> OnDefeated;

    private void Awake()
    {
        controller =
            GetComponent<CharacterController>();
    }

    // 出現時に呼び出す
    public void Initialize(
        Transform player,
        Transform center,
        float radius,
        float hpMultiplier
    )
    {
        target = player;
        arenaCenter = center;
        arenaRadius = radius;

        MaxHP = Mathf.Max(
            1,
            Mathf.RoundToInt(
                enemyData.maxHP * hpMultiplier
            )
        );

        CurrentHP = MaxHP;

        IsDead = false;
        IsMoving = false;
        verticalVelocity = 0f;

        initialized = true;

        controller.enabled = true;

        IsAttacking = false;

        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
            animator.SetFloat(SpeedHash, 0f);
        }

        UpdateHPBar();
    }

    private void Update()
    {
        if (!initialized || IsDead)
            return;

        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return;

        if (target == null)
            return;

        // 攻撃中は移動しない
        if (IsAttacking)
            return;

        MoveToPlayer();
    }

    private void MoveToPlayer()
    {
        float deltaTime = Time.deltaTime;

        Vector3 direction =
            target.position - transform.position;

        direction.y = 0f;

        float distance = direction.magnitude;

        Vector3 moveDirection = Vector3.zero;

        // プレイヤーの近くまで移動
        if (distance > enemyData.attackRange)
        {
            moveDirection = direction.normalized;
        }

        // 他の敵との重なりを防止
        Vector3 separation =
            CalculateSeparation();

        Vector3 velocity =
            moveDirection * enemyData.moveSpeed +
            separation * separationStrength;

        velocity = Vector3.ClampMagnitude(
            velocity,
            enemyData.moveSpeed
        );

        // プレイヤーの方向を向く
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                1f - Mathf.Exp(
                    -rotationSpeed * deltaTime
                )
            );
        }

        // 重力
        if (controller.isGrounded &&
            verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * deltaTime;

        Vector3 movement =
            velocity * deltaTime;

        movement = LimitArenaMovement(movement);

        movement.y =
            verticalVelocity * deltaTime;

        Vector3 previousPosition =
            transform.position;

        CollisionFlags flags =
            controller.Move(movement);

        if ((flags & CollisionFlags.Below) != 0 &&
            verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // 実際に移動した距離から判定
        Vector3 actualMovement =
            transform.position - previousPosition;

        actualMovement.y = 0f;

        IsMoving =
            actualMovement.sqrMagnitude > 0.00001f;

        if (animator != null)
        {
            animator.SetFloat(
                SpeedHash,
                IsMoving ? 1f : 0f,
                0.1f,
                deltaTime
            );
        }
    }

    private Vector3 CalculateSeparation()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            separationRadius,
            nearbyEnemies,
            enemyLayer,
            QueryTriggerInteraction.Ignore
        );

        Vector3 separation = Vector3.zero;

        for (int i = 0; i < count; i++)
        {
            Collider other = nearbyEnemies[i];

            if (other == null ||
                other == controller ||
                other.transform.IsChildOf(transform))
                continue;

            Vector3 away =
                transform.position -
                other.transform.position;

            away.y = 0f;

            float distance = away.magnitude;

            if (distance < 0.001f ||
                distance >= separationRadius)
                continue;

            float strength =
                1f - distance / separationRadius;

            separation +=
                away.normalized * strength;
        }

        return Vector3.ClampMagnitude(
            separation, 1f
        );
    }

    private Vector3 LimitArenaMovement(
        Vector3 movement
    )
    {
        Vector3 center = arenaCenter != null
            ? arenaCenter.position
            : Vector3.zero;

        Vector3 nextPosition =
            transform.position + movement;

        Vector3 offset =
            nextPosition - center;

        offset.y = 0f;

        if (offset.magnitude > arenaRadius)
        {
            offset =
                offset.normalized * arenaRadius;

            Vector3 limitedPosition =
                center + offset;

            movement.x =
                limitedPosition.x -
                transform.position.x;

            movement.z =
                limitedPosition.z -
                transform.position.z;
        }

        return movement;
    }

    // ダメージを受ける
    public void TakeDamage(int damage)
    {
        if (!initialized ||
            IsDead ||
            damage <= 0)
            return;

        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return;

        CurrentHP = Mathf.Max(
            0,
            CurrentHP - damage
        );

        UpdateHPBar();

        if (CurrentHP <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        IsMoving = false;

        GameManager.Instance.AddScore(
            enemyData.score
        );

        // EnemySpawnerへ撃破を通知
        OnDefeated?.Invoke(this);
    }

    private void UpdateHPBar()
    {
        if (hpBar != null)
        {
            hpBar.SetHP(CurrentHP, MaxHP);
        }
    }

    public void SetAttacking(bool attacking)
    {
        IsAttacking = attacking;

        if (attacking)
        {
            IsMoving = false;

            if (animator != null)
            {
                animator.SetFloat(SpeedHash, 0f);
            }
        }
    }
}
