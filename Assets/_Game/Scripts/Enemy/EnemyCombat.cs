
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SlimeController))]
public class EnemyCombat : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Animator animator;

    [Header("攻撃タイミング")]
    [Min(0f)]
    [SerializeField] private float attackHitDelay = 0.5f;

    [Min(0.1f)]
    [SerializeField] private float attackDuration = 1f;

    [Header("出現直後の待機時間")]
    [SerializeField] private float initialCooldown = 0.5f;

    [Header("攻撃判定")]
    [SerializeField] private float verticalTolerance = 1.5f;

    private SlimeController slime;

    private float cooldown;

    private Coroutine attackRoutine;

    private static readonly int AttackHash =
        Animator.StringToHash("Attack");

    private void Awake()
    {
        slime = GetComponent<SlimeController>();
    }

    private void OnEnable()
    {
        cooldown = initialCooldown;
        attackRoutine = null;
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null || !manager.IsPlaying)
            return;

        if (slime.IsDead || slime.Target == null)
            return;

        if (slime.IsAttacking || slime.IsHitStunned)
            return;

        // 攻撃間隔の計算
        cooldown = Mathf.Max(
            0f,
            cooldown - Time.deltaTime
        );

        if (cooldown > 0f)
            return;

        // プレイヤーが攻撃範囲内か確認
        if (IsPlayerInRange())
        {
            attackRoutine =
                StartCoroutine(AttackRoutine());
        }
    }

    private bool IsPlayerInRange()
    {
        if (slime.Target == null)
            return false;

        Vector3 offset =
            slime.Target.position -
            transform.position;

        // 高さの差を確認
        if (Mathf.Abs(offset.y) > verticalTolerance)
            return false;

        offset.y = 0f;

        return offset.sqrMagnitude <=
            slime.Data.attackRange *
            slime.Data.attackRange;
    }

    private IEnumerator AttackRoutine()
    {
        slime.SetAttacking(true);

        // プレイヤーの方向を向く
        Vector3 direction =
            slime.Target.position -
            transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation =
                Quaternion.LookRotation(direction);
        }

        // 攻撃アニメーション
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }

        float hitDelay = Mathf.Clamp(
            attackHitDelay,
            0f,
            attackDuration
        );

        // ダメージ判定まで待機
        yield return new WaitForSeconds(hitDelay);

        GameManager manager = GameManager.Instance;

        if (manager != null &&
            manager.IsPlaying &&
            !slime.IsDead)
        {
            // 判定発生時にもう一度距離を確認
            if (IsPlayerInRange())
            {
                AttackPlayer();
            }
        }

        // 攻撃終了まで待機
        yield return new WaitForSeconds(
            Mathf.Max(
                0f,
                attackDuration - hitDelay
            )
        );

        slime.SetAttacking(false);

        // 次の攻撃までの待機時間
        cooldown = Mathf.Max(
            0f,
            slime.Data.attackInterval -
            attackDuration
        );

        attackRoutine = null;
    }

    private void AttackPlayer()
    {
        if (slime.Target == null)
            return;

        PlayerCombat playerCombat =
            slime.Target.GetComponent<PlayerCombat>();

        if (playerCombat == null)
            return;

        playerCombat.ReceiveDamage(
            slime.Data.attackDamage,
            slime
        );
    }

    private void OnDisable()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (slime != null)
        {
            slime.SetAttacking(false);
        }
    }

    public void CancelAttack()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (slime != null)
        {
            slime.SetAttacking(false);
        }

        if (animator != null)
        {
            animator.ResetTrigger(AttackHash);
        }

        cooldown = 0.5f;
    }
}
