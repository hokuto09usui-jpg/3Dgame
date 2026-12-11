
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScoreStatusVisual : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Image scoreFill;
    [SerializeField] private Slider scoreSlider;
    [SerializeField] private TMP_Text scoreLabel;

    [Header("カラー")]
    [SerializeField] private Color normalColor =
        new Color32(255, 206, 88, 255);

    [SerializeField] private Color completeColor =
        new Color32(123, 230, 163, 255);

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null ||
            manager.CurrentStage == null)
            return;

        StageData stage = manager.CurrentStage;

        if (stage.isEndless)
        {
            if (scoreSlider != null)
            {
                scoreSlider.gameObject.SetActive(false);
            }

            if (scoreLabel != null)
            {
                scoreLabel.text = "ENDLESS SCORE";
                scoreLabel.color = Color.white;
            }

            return;
        }

        if (scoreSlider != null)
        {
            scoreSlider.gameObject.SetActive(true);
        }

        bool targetComplete =
            manager.Score >= stage.targetScore;

        if (scoreFill != null)
        {
            scoreFill.color = targetComplete
                ? completeColor
                : normalColor;
        }

        if (scoreLabel != null)
        {
            scoreLabel.text = targetComplete
                ? "TARGET COMPLETE!"
                : "SCORE";

            scoreLabel.color = targetComplete
                ? completeColor
                : Color.white;
        }
    }
}
