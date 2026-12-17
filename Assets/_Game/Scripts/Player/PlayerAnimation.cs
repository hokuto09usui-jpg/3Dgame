
using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController player;

    [Header("アニメーション設定")]
    [SerializeField] private float dampTime = 0.1f;

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int GroundedHash =
        Animator.StringToHash("IsGrounded");

    private static readonly int VerticalSpeedHash =
        Animator.StringToHash("VerticalSpeed");

    private void Update()
    {
        if (animator == null || player == null)
            return;

        GameManager manager = GameManager.Instance;

        if (manager == null)
            return;

        // チュートリアル・開始演出中は待機
        if (manager.State == GameState.Tutorial ||
            manager.State == GameState.Ready)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetBool(GroundedHash, true);
            animator.SetFloat(VerticalSpeedHash, 0f);

            return;
        }

        // ポーズ中・終了後は更新しない
        if (!manager.IsPlaying)
            return;

        // 既存の歩行用ブレンド範囲を維持する。
        float animationSpeed = Mathf.InverseLerp(
            0f, player.WalkSpeed, player.CurrentSpeed) * 0.5f;
        if (player.IsDashing && player.DashSpeed <= player.WalkSpeed)
        {
            animationSpeed = Mathf.InverseLerp(0f, player.DashSpeed, player.CurrentSpeed);
        }
        else if (player.IsDashing && player.CurrentSpeed >= player.WalkSpeed)
        {
            animationSpeed = 0.5f + 0.5f * Mathf.InverseLerp(
                player.WalkSpeed, player.DashSpeed, player.CurrentSpeed);
        }

        animator.SetFloat(
            SpeedHash,
            animationSpeed,
            dampTime,
            Time.deltaTime
        );

        animator.SetBool(
            GroundedHash,
            player.IsGrounded
        );

        animator.SetFloat(
            VerticalSpeedHash,
            player.VerticalVelocity
        );
    }
}
