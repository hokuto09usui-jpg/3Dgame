 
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

    [Header("通常攻撃2")]
    [SerializeField] private int attack2Damage = 20;
    [SerializeField] private float attack2Range = 2.5f;
    [Range(0f, 360f)]
    [SerializeField] private float attack2Angle = 120f;
    [SerializeField] private float attack2HitDelay = 0.3f;
    [SerializeField] private float attack2Duration = 0.7f;
    [SerializeField] private float comboResetTime = 1f;

    [Header("通常攻撃の速度と硬直")]
    [SerializeField, Min(0.01f)] private float attackAnimationSpeed = 1.25f;
    [SerializeField, Min(0f)] private float attackRecovery = 0.12f;

    [Header("自動方向補正")]
    [SerializeField, Min(0f)] private float aimRange = 3.2f;
    [SerializeField, Range(0f, 360f)] private float aimAngle = 100f;

    [Header("踏み込み")]
    [SerializeField, Min(0f)] private float stepDistance = 0.65f;
    [SerializeField, Min(0.01f)] private float stepDuration = 0.12f;
    [SerializeField, Min(0f)] private float stopDistance = 1.15f;

    [Header("回避（距離はm、時間は秒）")]
    [SerializeField, Min(0f)] private float dodgeDistance = 3f;
    [SerializeField, Min(0.01f)] private float dodgeDuration = 0.25f;
    [SerializeField, Min(0f)] private float invincibleDuration = 0.20f;
    [SerializeField, Min(0f)] private float dodgeCooldown = 0.40f;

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
    [SerializeField] private float counterHitDelay = 0.3f;
    [SerializeField] private float counterDuration = 0.8f;

    [Header("ジャストガード")]
    [SerializeField] private float justGuardWindow = 0.15f;
    [SerializeField] private int justCounterDamage = 60;
    [SerializeField] private float justCounterRange = 4f;
    [SerializeField] private float justCounterHitDelay = 0.5f;
    [SerializeField] private float justCounterDuration = 1.2f;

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
    private bool attackQueued;
    private bool nextAttackIsSecond;
    private float comboIdleTime;
    private float savedAnimatorSpeed;
    private float attackElapsed;
    private float stepElapsed;
    private float hitTime;
    private bool hitProcessed;
    private bool secondAttack;
    private static readonly int Attack2Hash = Animator.StringToHash("Attack2");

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
    
    private static readonly int GetHitHash =
        Animator.StringToHash("GetHit");

    private static readonly int DieHash =
        Animator.StringToHash("Die");

    public bool IsAttacking { get; private set; }
    public bool IsDodging { get; private set; }
    public bool IsDodgeInvincible => invincibleRemaining > 0f;

    private Vector3 dodgeDirection;
    private float dodgeRemaining;
    private float invincibleRemaining;
    private float cooldownRemaining;
    private bool hasDodgeAnimation;
    private bool hasDodgeX;
    private bool hasDodgeY;
    private static readonly int DodgeXHash = Animator.StringToHash("DodgeX");
    private static readonly int DodgeYHash = Animator.StringToHash("DodgeY");
    private static readonly int DodgeHash = Animator.StringToHash("Dodge");
    private static readonly int DodgeState = Animator.StringToHash("Base Layer.Dodge");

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

    private void Start()
    {
        // ステートとトリガーが揃うまでは移動と無敵判定だけを行う。
        if (animator != null && animator.runtimeAnimatorController != null &&
            animator.HasState(0, DodgeState))
        {
            foreach (var parameter in animator.parameters)
            {
                if (parameter.nameHash == DodgeHash &&
                    parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    hasDodgeAnimation = true;
                }
                if (parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasDodgeX |= parameter.nameHash == DodgeXHash;
                    hasDodgeY |= parameter.nameHash == DodgeYHash;
                }
            }
        }

        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += HandleStateChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(GameState state)
    {
        if (state != GameState.Playing && state != GameState.Paused)
            ResetDodge();

        if (state != GameState.Playing && IsAttacking)
            EndNormalAttack(true);
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (SceneTransition.Instance != null && SceneTransition.Instance.IsTransitioning)
        {
            ResetDodge();
            return;
        }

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

        // 攻撃していない時間で交互攻撃をリセット
        if (!IsAttacking)
        {
            comboIdleTime += Time.deltaTime;
            if (comboIdleTime >= comboResetTime)
                nextAttackIsSecond = false;
        }

        // 命中判定や先行入力の処理より先に回避を確定する。
        if (UpdateDodge())
        {
            justGuardTimer = 0f;
            RecoverGuard(manager);
            return;
        }

        // 攻撃中は次の入力を1回分予約
        if (IsAttacking && input.AttackPressed && !input.GuardHeld)
            attackQueued = true;
        if (input.GuardHeld)
            attackQueued = false;

        // 攻撃・反撃中
        if (IsAttacking || isCountering)
        {
            justGuardTimer = 0f;

            if (input.GuardHeld)
            {
                guardPressConsumed = true;
            }

            RecoverGuard(manager);
            if (IsAttacking)
                UpdateNormalAttack();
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
            BeginNormalAttack();
        }
    }

    // ========================================
    // 回避
    // ========================================

    private bool UpdateDodge()
    {
        // プレイ中だけ進める。無敵と再使用待ちは動作終了後も独立して扱う。
        float dt = Time.deltaTime;
        // 回避が成立した押下だけを長押しダッシュにつなげる。
        if (!input.DodgeHeld || input.DodgePressed)
            player.SetDashHold(false);

        invincibleRemaining = TickTimer(invincibleRemaining, dt);
        cooldownRemaining = TickTimer(cooldownRemaining, dt);

        if (IsDodging && dodgeRemaining <= 0f)
            EndDodge();

        if (!IsDodging && input.DodgePressed && player.IsGrounded &&
            cooldownRemaining <= 0f && !isCountering && !isJustCountering &&
            (!player.IsMovementLocked || IsAttacking || isGuarding))
        {
            EndNormalAttack(true);
            if (isGuarding)
                StopGuard();

            dodgeDirection = player.GetInputDirection().normalized;
            if (dodgeDirection == Vector3.zero)
                dodgeDirection = -transform.forward;

            IsDodging = true;
            dodgeRemaining = dodgeDuration;
            invincibleRemaining = invincibleDuration;
            cooldownRemaining = dodgeCooldown;
            player.SetMovementLocked(true);
            player.SetDashHold(input.DodgeHeld);
            if (hasDodgeAnimation)
            {
                // 開始時の向きで固定し、カメラの回転には追従させない。
                Vector3 local = transform.InverseTransformDirection(dodgeDirection);
                if (hasDodgeX && hasDodgeY)
                {
                    animator.SetFloat(DodgeXHash, local.x);
                    animator.SetFloat(DodgeYHash, local.z);
                }
                animator.SetTrigger(DodgeHash);
            }
        }

        if (!IsDodging)
            return false;

        // 最終フレームは残り時間分だけ移動し、Move後の次の入力処理で解除する。
        float stepTime = Mathf.Min(dt, dodgeRemaining);
        player.SetDodgeStep(dodgeDirection * (dodgeDistance * stepTime / dodgeDuration));
        dodgeRemaining = TickTimer(dodgeRemaining, stepTime);
        return true;
    }

    private static float TickTimer(float remaining, float dt)
    {
        // 浮動小数点の丸め誤差で解除が1フレーム遅れるのを防ぐ。
        return remaining - dt > 0.000001f ? remaining - dt : 0f;
    }

    private void EndDodge()
    {
        IsDodging = false;
        dodgeRemaining = 0f;
        player.SetMovementLocked(false);
        if (hasDodgeAnimation && animator != null && animator.isActiveAndEnabled)
        {
            animator.ResetTrigger(DodgeHash);
            if (animator.GetCurrentAnimatorStateInfo(0).fullPathHash == DodgeState &&
                !animator.IsInTransition(0))
                animator.Play("Base Layer.Locomotion", 0, 0f);
        }
    }

    private void ResetDodge()
    {
        if (player != null)
            player.ResetDash();
        if (IsDodging)
            EndDodge();
        invincibleRemaining = 0f;
        cooldownRemaining = 0f;
    }

    // 通常攻撃
    private void BeginNormalAttack()
    {
        if (!IsAttacking && animator != null)
            savedAnimatorSpeed = animator.speed;

        IsAttacking = true;
        player.SetMovementLocked(true);
        attackQueued = false;
        secondAttack = nextAttackIsSecond;
        nextAttackIsSecond = !secondAttack;
        comboIdleTime = 0f;
        attackElapsed = 0f;
        hitProcessed = false;
        FaceAttackDirection();

        float speed = Mathf.Max(0.01f, attackAnimationSpeed);
        // 既存のヒット時刻は等速時の秒数。硬直は再生倍率に依存させない。
        float duration = secondAttack ? attack2Duration : attackDuration;
        hitTime = Mathf.Clamp(secondAttack ? attack2HitDelay : attackHitDelay,
            0f, Mathf.Max(0.1f, duration)) / speed;

        if (animator != null)
        {
            animator.speed = savedAnimatorSpeed * speed;
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(Attack2Hash);
            animator.CrossFadeInFixedTime(secondAttack ? "Attack2" : "Attack", 0.05f, 0, 0f);
        }

        stepElapsed = 0f;
        QueueStep();
    }

    private void UpdateNormalAttack()
    {
        attackElapsed += Time.deltaTime;
        if (!hitProcessed && attackElapsed >= hitTime)
        {
            hitProcessed = true;
            DealDamage(secondAttack ? attack2Damage : attackDamage,
                secondAttack ? attack2Range : attackRange,
                secondAttack ? attack2Angle : attackAngle);
            // フレーム落ちでも実際の命中判定から硬直時間を確保する。
            hitTime = attackElapsed;
        }

        if (!hitProcessed || attackElapsed < hitTime + attackRecovery)
        {
            QueueStep();
            return;
        }

        if (attackQueued && !input.GuardHeld && player.IsGrounded)
            BeginNormalAttack();
        else
            EndNormalAttack(false);
    }

    private void EndNormalAttack(bool cancelled)
    {
        if (!IsAttacking)
            return;

        if (animator != null)
        {
            animator.speed = savedAnimatorSpeed;
            if (animator.isActiveAndEnabled)
                animator.Play("Base Layer.Locomotion", 0, 0f);
        }

        if (cancelled)
            nextAttackIsSecond = false;
        attackQueued = false;
        comboIdleTime = 0f;
        IsAttacking = false;
        player.SetMovementLocked(false);
    }

    private void FaceAttackDirection()
    {
        Vector3 basis = player.GetInputDirection().normalized;
        if (basis == Vector3.zero)
            basis = transform.forward;

        Vector3 facing = basis;
        float nearest = aimRange * aimRange;
        int count = FindEnemies(aimRange);
        for (int i = 0; i < count; i++)
        {
            if (!TryGetEnemyOffset(i, out Vector3 offset))
                continue;
            float distance = offset.sqrMagnitude;
            if (distance < 0.0001f || distance > nearest ||
                Vector3.Angle(basis, offset) > aimAngle * 0.5f)
                continue;

            nearest = distance;
            facing = offset;
        }
        transform.rotation = Quaternion.LookRotation(facing);
    }

    private void QueueStep()
    {
        if (stepElapsed >= stepDuration || stepDistance <= 0f)
            return;

        float dt = Mathf.Min(Time.deltaTime, stepDuration - stepElapsed);
        stepElapsed += dt;
        float distance = stepDistance * dt / stepDuration;
        // 補正対象以外の敵も含め、前方の敵との距離を毎フレーム確認する。
        int count = FindEnemies(stopDistance + distance);
        for (int i = 0; i < count; i++)
        {
            if (!TryGetEnemyOffset(i, out Vector3 offset) ||
                Vector3.Dot(transform.forward, offset) <= 0f)
                continue;

            distance = Mathf.Min(distance, Mathf.Max(0f, offset.magnitude - stopDistance));
        }
        player.SetAttackStep(distance);
    }

    private bool TryGetEnemyOffset(int index, out Vector3 offset)
    {
        offset = Vector3.zero;
        SlimeController enemy = hitBuffer[index].GetComponentInParent<SlimeController>();
        if (enemy == null || enemy.IsDead || !enemy.isActiveAndEnabled)
            return false;
        offset = enemy.transform.position - transform.position;
        offset.y = 0f;
        return true;
    }

    private int FindEnemies(float range)
    {
        return Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * attackHeight,
            range, hitBuffer, enemyLayer, QueryTriggerInteraction.Collide);
    }

    private void DealDamage(
        int damage,
        float range,
        float angle
    )
    {
        int count = FindEnemies(range);

        hitEnemies.Clear();

        for (int i = 0; i < count; i++)
        {
            Collider hit = hitBuffer[i];

            if (hit == null)
                continue;

            SlimeController enemy =
                hit.GetComponentInParent<SlimeController>();

            if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy)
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

        // 回避成功の判定はガード・被弾・HP処理より先に行う。
        if (IsDodgeInvincible)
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

        if (manager.CurrentHP <= 0)
        {
            ResetCombat();

            if (animator != null)
            {
                animator.ResetTrigger(GetHitHash);
                animator.SetTrigger(DieHash);
            }

            return;
        }

        // 攻撃やガード中はアニメーションを
        // 中断しない
        if (!IsAttacking &&
            !isCountering &&
            !isGuarding)
        {
            if (animator != null)
            {
                animator.SetTrigger(GetHitHash);
            }
        }

        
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
            manager.IsPlaying)
        {
            if (isJust)
            {
                DealDamage(damage, range, 360f);
            }
            else if (IsCounterTargetValid())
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
        ResetDodge();
        EndNormalAttack(true);
        if (combatRoutine != null)
        {
            StopCoroutine(combatRoutine);
            combatRoutine = null;
        }

        StopAllCoroutines();

        RestoreTimeScale();

        ClearCounterTarget();

        attackQueued = false;
        nextAttackIsSecond = false;
        comboIdleTime = 0f;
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
            animator.ResetTrigger(Attack2Hash);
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












