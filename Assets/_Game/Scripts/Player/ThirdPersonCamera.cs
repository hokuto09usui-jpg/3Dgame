
using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Transform target;
    [SerializeField] private PlayerInputReader input;

    [Header("カメラ設定")]
    [SerializeField] private float distance = 5.5f;
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private float followSpeed = 15f;

    [Header("回転制限")]
    [SerializeField] private float minPitch = -10f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField] private float initialPitch = 20f;
    [SerializeField] private float initialYaw = 0f;

    [Header("障害物対策")]
    [SerializeField] private LayerMask collisionLayers;
    [SerializeField] private float collisionRadius = 0.2f;
    [SerializeField] private float collisionOffset = 0.1f;
    [SerializeField] private float minDistance = 0.5f;

    private float yaw;
    private float pitch;

    private Vector3 smoothTargetPosition;

    private bool wasPlaying;

    private void Start()
    {
        yaw = initialYaw;
        pitch = initialPitch;

        if (target == null)
        {
            Debug.LogError(
                "カメラのTargetが設定されていません"
            );

            enabled = false;
            return;
        }

        smoothTargetPosition = target.position;

        UpdateCameraPosition(true);
    }

    private void LateUpdate()
    {
        GameManager manager = GameManager.Instance;

        bool isPlaying =
            manager != null && manager.IsPlaying;

        // プレイ状態が変わったときだけ
        // カーソルの状態を変更する
        if (isPlaying != wasPlaying)
        {
            SetCursorLocked(isPlaying);
            wasPlaying = isPlaying;

            // 再開直後のマウス入力を無視
            if (isPlaying)
                return;
        }

        if (!isPlaying || input == null)
            return;

        Vector2 look = input.LookInput;

        yaw += look.x * sensitivity;
        pitch -= look.y * sensitivity;

        pitch = Mathf.Clamp(
            pitch, minPitch, maxPitch
        );

        yaw = Mathf.Repeat(yaw, 360f);

        UpdateCameraPosition(false);
    }

    private void UpdateCameraPosition(bool immediate)
    {
        float t = immediate
            ? 1f
            : 1f - Mathf.Exp(
                -followSpeed * Time.deltaTime
            );

        // プレイヤーへの追従をなめらかにする
        smoothTargetPosition = Vector3.Lerp(
            smoothTargetPosition,
            target.position,
            t
        );

        Quaternion rotation =
            Quaternion.Euler(pitch, yaw, 0f);

        Vector3 direction =
            rotation * Vector3.back;

        float actualDistance = distance;

        // 障害物へのめり込み防止
        if (Physics.SphereCast(
            smoothTargetPosition,
            collisionRadius,
            direction,
            out RaycastHit hit,
            distance,
            collisionLayers,
            QueryTriggerInteraction.Ignore
        ))
        {
            actualDistance = Mathf.Max(
                minDistance,
                hit.distance - collisionOffset
            );
        }

        Vector3 cameraPosition =
            smoothTargetPosition +
            direction * actualDistance;

        transform.SetPositionAndRotation(
            cameraPosition,
            rotation
        );
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !locked;
    }

    // 今後の設定画面から使用する
    public void SetSensitivity(float value)
    {
        sensitivity = Mathf.Max(0.01f, value);
    }

    private void OnDisable()
    {
        SetCursorLocked(false);
    }
}
