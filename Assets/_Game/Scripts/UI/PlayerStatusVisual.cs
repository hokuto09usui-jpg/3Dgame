
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerStatusVisual : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Image hpFill;
    [SerializeField] private Image guardFill;
    [SerializeField] private TMP_Text guardBreakText;
    [SerializeField] private PlayerCombat playerCombat;

    [Header("HP設定")]
    [SerializeField] private Color normalHPColor =
        new Color32(123, 230, 163, 255);

    [SerializeField] private Color lowHPColor =
        new Color32(255, 98, 98, 255);

    [Range(0f, 1f)]
    [SerializeField] private float lowHPThreshold = 0.3f;

    [Header("ガード設定")]
    [SerializeField] private Color normalGuardColor =
        new Color32(96, 200, 239, 255);

    [SerializeField] private Color brokenGuardColor =
        new Color32(255, 98, 98, 255);

    [Header("点滅設定")]
    [SerializeField] private float flashSpeed = 5f;

    private void Start()
    {
        if (guardBreakText != null)
        {
            guardBreakText.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null || !manager.IsPlaying)
            return;

        UpdateHPVisual(manager);
        UpdateGuardVisual();
    }

    private void UpdateHPVisual(GameManager manager)
    {
        if (hpFill == null)
            return;

        float hpRate =
            (float)manager.CurrentHP /
            Mathf.Max(1, manager.MaxHP);

        if (hpRate <= lowHPThreshold)
        {
            float flash =
                (Mathf.Sin(Time.time * flashSpeed) + 1f)
                * 0.5f;

            hpFill.color = Color.Lerp(
                lowHPColor,
                Color.white,
                flash * 0.35f
            );
        }
        else
        {
            hpFill.color = normalHPColor;
        }
    }

    private void UpdateGuardVisual()
    {
        if (playerCombat == null)
            return;

        bool isBroken = playerCombat.IsGuardBroken;

        if (guardFill != null)
        {
            guardFill.color = isBroken
                ? brokenGuardColor
                : normalGuardColor;
        }

        if (guardBreakText != null)
        {
            guardBreakText.gameObject.SetActive(isBroken);

            if (isBroken)
            {
                float alpha = Mathf.Lerp(
                    0.5f,
                    1f,
                    (Mathf.Sin(Time.time * flashSpeed)
                    + 1f) * 0.5f
                );

                Color color = brokenGuardColor;
                color.a = alpha;

                guardBreakText.color = color;
            }
        }
    }
}
