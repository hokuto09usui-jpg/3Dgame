
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerCombat : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private JustGuardUI justGuardUI;

    [Header("通常攻撃")]
    [SerializeField] private int attackDamage = 15;
    [SerializeField] private float attackRange = 2.5f;

    [Range(0f, 360f)]
    [SerializeField] private float attackAngle = 120f;

    [SerializeField] private float attackHeight = 0.8f;

    [Header("通常攻撃タイミング")]
    [SerializeField] private float attackHitDelay = 0.25f;
    [SerializeField] private float attackDuration = 0.6f;

    [Header("ガード設定")]
    [Range(0f, 360f)]
    [SerializeField] private float guardAngle = 180f;

    [SerializeField] private float guardDrainRate = 15f;
    [SerializeField] private float guardRecoverRate = 20f;
    [SerializeField] private float guardHitCost = 10f;
    [SerializeField] private float guardRotationSpeed = 20f;

    [Header("通常反撃")]
    [SerializeField] private int counterDamage = 30;
    [SerializeField] private float counterRange = 2.5f;
    [SerializeField] private float guardHitDuration = 0.2f;
    [SerializeField] private float counterHitDelay = 0.25f;
    [SerializeField] private float counterDuration = 0.7f;

    [Header("ジャストガード")]
    [SerializeField] private float justGuardWindow = 0.15f;
    [SerializeField] private int justCounterDamage = 60;
    [SerializeField] private float justCounterRange = 3f;
    [SerializeField] private float justCounterHitDelay = 0.3f;
    [SerializeField] private float justCounterDuration = 0.9f;

    [Header("スロー演出")]
    [Range(0.01f, 1f)]
    [SerializeField] private float slowTimeScale = 0.1f;

    [SerializeField] private float slowDuration = 0.4f;

    [Header("現在の状態（確認用）")]
    [SerializeField] private bool isGuarding;
    [SerializeField] private bool isCountering;
    [SerializeField] private bool isGuardBroken;
    [SerializeField] private bool isJustCountering;
    [SerializeField] private bool isSlowMotion;
    [SerializeField] private float justGuardTimer;

    private PlayerController player;
    private PlayerInputReader input;

    private Coroutine combatRoutine;

    private SlimeController counterTarget;
    private bool counterTargetDefeated;

    private float originalFixedDeltaTime;
    private bool guardPressConsumed;

    private readonly Collider[] hitBuffer =
        new Collider[128];

    private readonly HashSet<SlimeController> hitEnemies =
        new HashSet<SlimeController>();

    private static readonly int AttackHash =
        Animator.StringToHash("Attack");

    private static readonly int GuardHash =
        Animator.StringToHash("IsGuarding");

    private static readonly int GuardHitHash =
        Animator.StringToHash("GuardHit");

    private static readonly int CounterHash =
        Animator.StringToHash("Counter");

    private static readonly int JustCounterHash =
        Animator.StringToHash("JustCounter");

    public bool IsAttacking { get; private set; }

    public bool IsGuarding => isGuarding;
    public bool IsCountering => isCountering;
    public bool IsGuardBroken => isGuardBroken;
    public bool IsJustCountering => isJustCountering;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        input = GetComponent<PlayerInputReader>();

        originalFixedDeltaTime = Time.fixedDeltaTime;

        if (cameraTransform == null &&
            Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null)
            return;

        if (!manager.IsPlaying)
        {
            justGuardTimer = 0f;

            if (manager.State == GameState.Finished ||
                manager.State == GameState.Result)
            {
                ResetCombat();
            }

            return;
        }

        UpdateGuardBreak(manager);

        // ジャストガード受付時間を減らす
        justGuardTimer = Mathf.Max(
            0f,
            justGuardTimer - Time.deltaTime
        );

        if (!input.GuardHeld)
        {
            guardPressConsumed = false;
        }

        // 攻撃・反撃中
        if (IsAttacking || isCountering)
        {
            justGuardTimer = 0f;

            if (input.GuardHeld)
            {
                guardPressConsumed = true;
            }

            RecoverGuard(manager);
            return;
        }

        UpdateGuard(manager);

        if (isGuarding)
        {
            RotateToCamera();

            // 新しく右クリックを押したときだけ
            // ジャストガード受付開始
            if (input.GuardPressed &&
                !guardPressConsumed)
            {
                justGuardTimer = justGuardWindow;
                guardPressConsumed = true;
            }

            manager.ConsumeGuard(
                guardDrainRate * Time.deltaTime
            );

            if (manager.CurrentGuard <= 0f)
            {
                BreakGuard();
            }

            return;
        }

        justGuardTimer = 0f;

        RecoverGuard(manager);

        // 通常攻撃
        if (input.AttackPressed &&
            player.IsGrounded &&
            !player.IsMovementLocked &&
            !input.GuardHeld)
        {
            combatRoutine =
                StartCoroutine(AttackRoutine());
        }
    }

    // ========================================
    // 通常攻撃
    // ========================================

    private IEnumerator AttackRoutine()
    {
        IsAttacking = true;

        player.SetMovementLocked(true);

        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }

        float duration = Mathf.Max(
            0.1f,
            attackDuration
        );

        float hitDelay = Mathf.Clamp(
            attackHitDelay,
            0f,
            duration
        );

        yield return new WaitForSeconds(hitDelay);

        if (GameManager.Instance != null &&
            GameManager.Instance.IsPlaying)
        {
            DealDamage(
                attackDamage,
                attackRange,
                attackAngle
            );
        }

        yield return new WaitForSeconds(
            duration - hitDelay
        );

        IsAttacking = false;

        player.SetMovementLocked(false);

        combatRoutine = null;
    }

    private void DealDamage(
        int damage,
        float range,
        float angle
    )
    {
        Vector3 center =
            transform.position +
            Vector3.up * attackHeight;

        int count = Physics.OverlapSphereNonAlloc(
            center,
            range,
            hitBuffer,
            enemyLayer,
            QueryTriggerInteraction.Collide
        );

        hitEnemies.Clear();

        for (int i = 0; i < count; i++)
        {
            Collider hit = hitBuffer[i];

            if (hit == null)
                continue;

            SlimeController enemy =
                hit.GetComponentInParent<SlimeController>();

            if (enemy == null || enemy.IsDead)
                continue;

            if (hitEnemies.Contains(enemy))
                continue;

            Vector3 direction =
                enemy.transform.position -
                transform.position;

            direction.y = 0f;

            if (direction.magnitude > range)
                continue;

            float targetAngle = Vector3.Angle(
                transform.forward,
                direction
            );

            if (targetAngle > angle * 0.5f)
                continue;

            hitEnemies.Add(enemy);

            enemy.TakeDamage(damage);
        }
    }

    // ========================================
    // ガード
    // ========================================

    private void UpdateGuard(GameManager manager)
    {
        bool canGuard =
            input.GuardHeld &&
            player.IsGrounded &&
            !isGuardBroken &&
            manager.CurrentGuard > 0f;

        if (canGuard && !isGuarding)
        {
            StartGuard();
        }
        else if (!canGuard && isGuarding)
        {
            StopGuard();
        }
    }

    private void StartGuard()
    {
        isGuarding = true;

        player.SetMovementLocked(true);

        if (animator != null)
        {
            animator.SetBool(GuardHash, true);
        }
    }

    private void StopGuard()
    {
        isGuarding = false;
        justGuardTimer = 0f;

        if (animator != null)
        {
            animator.SetBool(GuardHash, false);
        }

        if (!IsAttacking && !isCountering)
        {
            player.SetMovementLocked(false);
        }
    }

    private void RotateToCamera()
    {
        if (cameraTransform == null)
            return;

        Vector3 direction = cameraTransform.forward;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            1f - Mathf.Exp(
                -guardRotationSpeed * Time.deltaTime
            )
        );
    }

    private bool IsAttackerInGuardRange(
        SlimeController attacker
    )
    {
        if (attacker == null)
            return false;

        Vector3 direction =
            attacker.transform.position -
            transform.position;

        direction.y = 0f;

        float angle = Vector3.Angle(
            transform.forward,
            direction
        );

        return angle <= guardAngle * 0.5f;
    }

    // ========================================
    // ガードゲージ
    // ========================================

    private void RecoverGuard(GameManager manager)
    {
        if (isGuarding)
            return;

        if (manager.CurrentGuard >= manager.MaxGuard)
            return;

        manager.RecoverGuard(
            guardRecoverRate * Time.deltaTime
        );
    }

    private void BreakGuard()
    {
        isGuardBroken = true;

        StopGuard();

        Debug.Log("GUARD BREAK!");
    }

    private void UpdateGuardBreak(GameManager manager)
    {
        if (!isGuardBroken)
            return;

        if (manager.CurrentGuard >=
            manager.MaxGuard - 0.001f)
        {
            isGuardBroken = false;

            Debug.Log("GUARD RECOVERED!");
        }
    }

    // ========================================
    // ダメージ受付
    // ========================================

    public void ReceiveDamage(
        int damage,
        SlimeController attacker
    )
    {
        GameManager manager = GameManager.Instance;

        if (manager == null || !manager.IsPlaying)
            return;

        if (damage <= 0)
            return;

        // ジャストガードのスロー演出中は
        // 追加ダメージを受けない
        if (isJustCountering && isSlowMotion)
            return;

        bool guardSuccess =
            isGuarding &&
            !isGuardBroken &&
            !isCountering &&
            manager.CurrentGuard > 0f &&
            IsAttackerInGuardRange(attacker);

        if (guardSuccess)
        {
            // ジャストガード判定
            bool justGuardSuccess =
                justGuardTimer > 0f;

            justGuardTimer = 0f;
            guardPressConsumed = true;

            if (justGuardSuccess)
            {
                Debug.Log("JUST GUARD!");

                if (justGuardUI != null)
                {
                    justGuardUI.Show();
                }

                combatRoutine = StartCoroutine(
                    CounterRoutine(attacker, true)
                );

                return;
            }

            // 通常ガード
            manager.ConsumeGuard(guardHitCost);

            Debug.Log("GUARD!");

            if (manager.CurrentGuard <= 0f)
            {
                BreakGuard();
                return;
            }

            combatRoutine = StartCoroutine(
                CounterRoutine(attacker, false)
            );

            return;
        }

        manager.TakeDamage(damage);
    }

    // ========================================
    // 通常反撃・ジャストガード反撃
    // ========================================

    private IEnumerator CounterRoutine(
        SlimeController attacker,
        bool isJust
    )
    {
        isCountering = true;
        isJustCountering = isJust;
        isGuarding = false;

        player.SetMovementLocked(true);

        SetCounterTarget(attacker);

        if (animator != null)
        {
            // Animatorの状態を確実に切り替える
            animator.ResetTrigger(GuardHitHash);

            animator.CrossFadeInFixedTime(
                "GuardHit",
                0.02f
            );
        }

        // ジャストガード専用演出
        if (isJust)
        {
            yield return StartCoroutine(
                SlowMotionRoutine()
            );
        }

        // ガード成功アニメーション
        yield return new WaitForSeconds(
            Mathf.Max(0.05f, guardHitDuration)
        );

        if (IsCounterTargetValid())
        {
            FaceAttacker(counterTarget);
        }

        if (animator != null)
        {
            animator.SetBool(GuardHash, false);

            animator.SetTrigger(
                isJust ? JustCounterHash : CounterHash
            );
        }

        int damage =
            isJust ? justCounterDamage : counterDamage;

        float range =
            isJust ? justCounterRange : counterRange;

        float duration = Mathf.Max(
            0.1f,
            isJust ? justCounterDuration : counterDuration
        );

        float hitDelay = Mathf.Clamp(
            isJust ? justCounterHitDelay : counterHitDelay,
            0f,
            duration
        );

        yield return new WaitForSeconds(hitDelay);

        GameManager manager = GameManager.Instance;

        if (manager != null &&
            manager.IsPlaying &&
            IsCounterTargetValid())
        {
            Vector3 offset =
                counterTarget.transform.position -
                transform.position;

            offset.y = 0f;

            if (offset.magnitude <= range)
            {
                counterTarget.TakeDamage(damage);
            }
        }

        ClearCounterTarget();

        yield return new WaitForSeconds(
            duration - hitDelay
        );

        isCountering = false;
        isJustCountering = false;

        combatRoutine = null;

        // 長押ししていた場合は通常ガードに戻る
        if (manager != null &&
            manager.IsPlaying &&
            input.GuardHeld &&
            player.IsGrounded &&
            !isGuardBroken &&
            manager.CurrentGuard > 0f)
        {
            StartGuard();
        }
        else
        {
            StopGuard();
        }
    }

    // ========================================
    // 反撃対象の管理
    // ========================================

    private void SetCounterTarget(
        SlimeController attacker
    )
    {
        ClearCounterTarget();

        counterTarget = attacker;
        counterTargetDefeated = false;

        if (counterTarget != null)
        {
            counterTarget.OnDefeated +=
                OnCounterTargetDefeated;
        }
    }

    private void OnCounterTargetDefeated(
        SlimeController enemy
    )
    {
        counterTargetDefeated = true;
    }

    private bool IsCounterTargetValid()
    {
        return counterTarget != null &&
            !counterTargetDefeated &&
            !counterTarget.IsDead &&
            counterTarget.gameObject.activeInHierarchy;
    }

    private void ClearCounterTarget()
    {
        if (counterTarget != null)
        {
            counterTarget.OnDefeated -=
                OnCounterTargetDefeated;
        }

        counterTarget = null;
        counterTargetDefeated = false;
    }

    private void FaceAttacker(
        SlimeController attacker
    )
    {
        Vector3 direction =
            attacker.transform.position -
            transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation =
                Quaternion.LookRotation(direction);
        }
    }

    // ========================================
    // スローモーション
    // ========================================

    private IEnumerator SlowMotionRoutine()
    {
        isSlowMotion = true;

        ApplySlowMotion();

        float elapsed = 0f;

        while (elapsed < slowDuration)
        {
            GameManager manager = GameManager.Instance;

            if (manager == null)
                break;

            // ポーズ中は演出時間も停止
            if (manager.State == GameState.Paused)
            {
                yield return null;
                continue;
            }

            if (!manager.IsPlaying)
                break;

            // ポーズ解除後にもスローを維持
            ApplySlowMotion();

            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        RestoreTimeScale();
    }

    private void ApplySlowMotion()
    {
        float scale = Mathf.Clamp(
            slowTimeScale,
            0.01f,
            1f
        );

        Time.timeScale = scale;

        Time.fixedDeltaTime =
            originalFixedDeltaTime * scale;
    }

    private void RestoreTimeScale()
    {
        if (!isSlowMotion)
            return;

        isSlowMotion = false;

        Time.fixedDeltaTime = originalFixedDeltaTime;

        GameManager manager = GameManager.Instance;

        if (manager != null &&
            !manager.IsPlaying)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    // ========================================
    // 状態リセット
    // ========================================

    private void ResetCombat()
    {
        if (combatRoutine != null)
        {
            StopCoroutine(combatRoutine);
            combatRoutine = null;
        }

        StopAllCoroutines();

        RestoreTimeScale();

        ClearCounterTarget();

        IsAttacking = false;
        isGuarding = false;
        isCountering = false;
        isJustCountering = false;

        justGuardTimer = 0f;
        guardPressConsumed = false;

        if (animator != null)
        {
            animator.SetBool(GuardHash, false);

            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(GuardHitHash);
            animator.ResetTrigger(CounterHash);
            animator.ResetTrigger(JustCounterHash);
        }

        if (justGuardUI != null)
        {
            justGuardUI.Hide();
        }

        if (player != null)
        {
            player.SetMovementLocked(false);
        }
    }

    private void OnDisable()
    {
        ResetCombat();
    }

    // ========================================
    // Sceneビューで判定範囲を表示
    // ========================================

    private void OnDrawGizmosSelected()
    {
        Vector3 center =
            transform.position +
            Vector3.up * attackHeight;

        DrawSector(
            center,
            attackRange,
            attackAngle,
            Color.yellow
        );

        DrawSector(
            center,
            2f,
            guardAngle,
            Color.cyan
        );

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            center,
            justCounterRange
        );
    }

    private void DrawSector(
        Vector3 center,
        float range,
        float angle,
        Color color
    )
    {
        Gizmos.color = color;

        const int segments = 40;

        float halfAngle = angle * 0.5f;

        Vector3 previous =
            center +
            Quaternion.AngleAxis(
                -halfAngle,
                Vector3.up
            ) *
            transform.forward * range;

        Gizmos.DrawLine(center, previous);

        for (int i = 1; i <= segments; i++)
        {
            float currentAngle = Mathf.Lerp(
                -halfAngle,
                halfAngle,
                (float)i / segments
            );

            Vector3 next =
                center +
                Quaternion.AngleAxis(
                    currentAngle,
                    Vector3.up
                ) *
                transform.forward * range;

            Gizmos.DrawLine(previous, next);

            previous = next;
        }

        Gizmos.DrawLine(center, previous);
    }
}
