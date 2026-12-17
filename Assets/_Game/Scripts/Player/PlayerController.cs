
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform arenaCenter;

    [Header("移動設定")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField, Min(0.01f)] private float dashSpeed = 9f;
    [SerializeField] private float acceleration = 25f;
    [SerializeField] private float deceleration = 30f;
    [SerializeField] private float rotationSpeed = 15f;

    [Header("ジャンプ設定")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -25f;

    [Header("フィールド設定")]
    [SerializeField] private float arenaRadius = 14.3f;

    private CharacterController controller;
    private PlayerInputReader input;

    private Vector3 horizontalVelocity;
    private Vector3 actionStep;
    private bool dashHeldAfterDodge;
    private float verticalVelocity;

    // 他のスクリプトから参照する情報
    public bool IsGrounded { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsDashing { get; private set; }
    public bool IsMovementLocked { get; private set; }

    public float CurrentSpeed =>
        horizontalVelocity.magnitude;

    public float WalkSpeed => walkSpeed;
    public float DashSpeed => dashSpeed;
    public float VerticalVelocity => verticalVelocity;

    private void Awake()
    {
        controller =
            GetComponent<CharacterController>();

        input =
            GetComponent<PlayerInputReader>();
    }

    private void Update()
    {
        

        // プレイ中以外は操作しない
        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return;

        if (cameraTransform == null)
            return;

        HandleMovement();
    }

    private void HandleMovement()
    {
        float deltaTime = Time.deltaTime;

        IsGrounded = controller.isGrounded;

        if (IsGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        Vector3 moveDirection = IsMovementLocked
            ? Vector3.zero
            : GetInputDirection();

        bool wasDashing = IsDashing;
        IsDashing = dashHeldAfterDodge && input.DodgeHeld && IsGrounded &&
            !input.JumpPressed && !IsMovementLocked && moveDirection.sqrMagnitude > 0.01f;

        if (wasDashing && !IsDashing)
            horizontalVelocity = moveDirection * walkSpeed;

        Vector3 targetVelocity = moveDirection * (IsDashing ? dashSpeed : walkSpeed);

        float changeSpeed =
            moveDirection.sqrMagnitude > 0.01f
            ? acceleration
            : deceleration;

        // なめらかな加速・減速
        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            changeSpeed * deltaTime
        );

        if (IsMovementLocked)
        {
            horizontalVelocity = Vector3.zero;
        }

        // 移動方向へキャラクターを回転
        if (moveDirection.sqrMagnitude > 0.01f &&
            !IsMovementLocked)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(moveDirection);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                1f - Mathf.Exp(
                    -rotationSpeed * deltaTime
                )
            );
        }

        // ジャンプ
        if (input.JumpPressed &&
            IsGrounded &&
            !IsMovementLocked)
        {
            verticalVelocity = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );

            IsGrounded = false;
        }

        // 重力
        verticalVelocity += gravity * deltaTime;

        // 踏み込みと回避は同じ枠を使い、通常移動とは排他的に処理する。
        Vector3 movement = IsMovementLocked ? actionStep : horizontalVelocity * deltaTime;
        actionStep = Vector3.zero;

        // 円形フィールドからの落下防止
        movement = LimitArenaMovement(movement);

        movement.y =
            verticalVelocity * deltaTime;

        CollisionFlags flags =
            controller.Move(movement);

        // 地面に着地した場合
        IsGrounded =
            (flags & CollisionFlags.Below) != 0;

        if (IsGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // 頭上に衝突した場合
        if ((flags & CollisionFlags.Above) != 0 &&
            verticalVelocity > 0f)
        {
            verticalVelocity = 0f;
        }

        IsMoving =
            horizontalVelocity.sqrMagnitude > 0.01f;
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

    // 攻撃中も移動ロック前の入力方向を取得できる。
    public Vector3 GetInputDirection()
    {
        if (cameraTransform == null)
            return Vector3.zero;

        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        return Vector3.ClampMagnitude(
            forward * input.MoveInput.y + right * input.MoveInput.x, 1f);
    }

    public void SetAttackStep(float distance)
    {
        actionStep = transform.forward * distance;
    }

    public void SetDodgeStep(Vector3 displacement)
    {
        actionStep = displacement;
    }

    public void SetDashHold(bool held)
    {
        dashHeldAfterDodge = held;
    }

    public void ResetDash()
    {
        dashHeldAfterDodge = false;
        if (!IsDashing)
            return;

        IsDashing = false;
        IsMoving = false;
        horizontalVelocity = Vector3.zero;
    }

    public void SetMovementLocked(bool locked)
    {
        actionStep = Vector3.zero;
        IsMovementLocked = locked;

        if (locked)
        {
            IsDashing = false;
            horizontalVelocity = Vector3.zero;
            IsMoving = false;
        }
    }
}

