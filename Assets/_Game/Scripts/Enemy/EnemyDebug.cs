
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EnemyDebug : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private int testDamage = 10;

    private void Update()
    {
        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return;

        if (TestKeyPressed())
        {
            DamageNearestEnemy();
        }
    }

    private bool TestKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null &&
            Keyboard.current.tKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.T);

#else
        return false;
#endif
    }

    private void DamageNearestEnemy()
    {
        if (player == null)
            return;

        SlimeController[] enemies =
            FindObjectsByType<SlimeController>(
                FindObjectsSortMode.None
            );

        SlimeController nearest = null;

        float minDistance = float.MaxValue;

        foreach (SlimeController enemy in enemies)
        {
            if (enemy.IsDead)
                continue;

            float distance =
                (enemy.transform.position -
                 player.position).sqrMagnitude;

            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = enemy;
            }
        }

        if (nearest != null)
        {
            nearest.TakeDamage(testDamage);

            Debug.Log(
                nearest.Data.enemyName +
                " HP: " +
                nearest.CurrentHP +
                "/" +
                nearest.MaxHP
            );
        }
    }
}
