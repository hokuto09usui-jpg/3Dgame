
using UnityEngine;

public class HealItem : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Transform visual;

    [Header("回復設定")]
    [SerializeField] private int healAmount = 20;
    [SerializeField] private float lifeTime = 15f;

    [Header("演出設定")]
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float floatHeight = 0.15f;
    [SerializeField] private float floatSpeed = 3f;

    private Vector3 initialVisualPosition;

    private float elapsedTime;

    private bool collected;

    private void Start()
    {
        if (visual != null)
        {
            initialVisualPosition =
                visual.localPosition;
        }
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null || !manager.IsPlaying)
            return;

        elapsedTime += Time.deltaTime;

        if (elapsedTime >= lifeTime)
        {
            Destroy(gameObject);
            return;
        }

        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (visual == null)
            return;

        // 回転
        visual.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.Self
        );

        // 上下に浮遊
        float offset = Mathf.Sin(
            elapsedTime * floatSpeed
        ) * floatHeight;

        visual.localPosition =
            initialVisualPosition +
            Vector3.up * offset;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider other)
    {
        if (collected)
            return;

        GameManager manager = GameManager.Instance;

        if (manager == null || !manager.IsPlaying)
            return;

        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player == null)
            return;

        // HP満タンなら回収しない
        if (manager.CurrentHP >= manager.MaxHP)
            return;

        collected = true;

        manager.Heal(healAmount);

        Debug.Log("HEAL! +" + healAmount);

        Destroy(gameObject);
    }
}
