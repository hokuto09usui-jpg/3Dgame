
using System.Collections;
using UnityEngine;
using TMPro;

public class ResultUI : MonoBehaviour
{
    [Header("Canvas Group")]
    [SerializeField] private CanvasGroup resultPanel;
    [SerializeField] private CanvasGroup resultGroup;
    [SerializeField] private CanvasGroup scoreGroup;
    [SerializeField] private CanvasGroup newRecordGroup;
    [SerializeField] private CanvasGroup backButtonGroup;

    [Header("テキスト")]
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text finalScoreText;

    [Header("結果の色")]
    [SerializeField] private Color clearColor =
        new Color(1f, 0.85f, 0.25f);

    [SerializeField] private Color failedColor =
        new Color(0.8f, 0.85f, 0.9f);

    [Header("演出時間")]
    [SerializeField] private float backgroundFadeTime = 0.5f;
    [SerializeField] private float resultFadeTime = 0.5f;
    [SerializeField] private float scoreFadeTime = 0.4f;
    [SerializeField] private float countUpTime = 1.2f;
    [SerializeField] private float recordFadeTime = 0.4f;
    [SerializeField] private float buttonFadeTime = 0.4f;
    [SerializeField] private float displayInterval = 0.3f;

    private bool isShowing;

    public void ShowResult(GameManager manager)
    {
        // 二重実行を防止
        if (isShowing)
            return;

        isShowing = true;

        // ハイスコアの保存
        bool isNewRecord =
            HighScoreManager.TrySaveScore(
                manager.CurrentStage.stageId,
                manager.Score
            );

        resultPanel.gameObject.SetActive(true);

        // 結果の設定
        if (manager.CurrentStage.isEndless)
        {
            resultText.text = "FINISH!";
            resultText.color = clearColor;
        }
        else if (manager.IsCleared)
        {
            resultText.text = "CLEAR!";
            resultText.color = clearColor;
        }
        else
        {
            resultText.text = "FAILED...";
            resultText.color = failedColor;
        }

        StartCoroutine(
            ResultRoutine(
                manager.Score,
                isNewRecord
            )
        );
    }

    private IEnumerator ResultRoutine(
        int finalScore,
        bool isNewRecord
    )
    {
        // 最初はすべて非表示
        SetGroup(resultPanel, 0f);
        SetGroup(resultGroup, 0f);
        SetGroup(scoreGroup, 0f);
        SetGroup(newRecordGroup, 0f);
        SetGroup(backButtonGroup, 0f);

        // 背後のボタン操作を禁止
        resultPanel.blocksRaycasts = true;

        finalScoreText.text = "0 pt";

        // ① 背景の暗転
        yield return Fade(
            resultPanel,
            1f,
            backgroundFadeTime
        );

        // ② CLEAR / FAILED
        yield return Fade(
            resultGroup,
            1f,
            resultFadeTime
        );

        yield return new WaitForSecondsRealtime(
            displayInterval
        );

        // ③ スコア表示
        yield return Fade(
            scoreGroup,
            1f,
            scoreFadeTime
        );

        // スコアカウントアップ
        yield return CountUpScore(finalScore);

        yield return new WaitForSecondsRealtime(
            displayInterval
        );

        // ④ 新記録表示
        if (isNewRecord)
        {
            yield return Fade(
                newRecordGroup,
                1f,
                recordFadeTime
            );

            yield return new WaitForSecondsRealtime(
                displayInterval
            );
        }

        // ⑤ 戻るボタン表示
        yield return Fade(
            backButtonGroup,
            1f,
            buttonFadeTime
        );

        resultPanel.interactable = true;

        backButtonGroup.interactable = true;
        backButtonGroup.blocksRaycasts = true;
    }

    private IEnumerator CountUpScore(int finalScore)
    {
        float elapsed = 0f;

        while (elapsed < countUpTime)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / countUpTime
            );

            // 最後に向かってゆっくりになる
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            int displayedScore = Mathf.RoundToInt(
                Mathf.Lerp(0, finalScore, eased)
            );

            finalScoreText.text =
                displayedScore.ToString("N0") + " pt";

            yield return null;
        }

        finalScoreText.text =
            finalScore.ToString("N0") + " pt";
    }

    private IEnumerator Fade(
        CanvasGroup group,
        float targetAlpha,
        float duration
    )
    {
        float startAlpha = group.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            group.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                t
            );

            yield return null;
        }

        group.alpha = targetAlpha;
    }

    private void SetGroup(
        CanvasGroup group,
        float alpha
    )
    {
        group.alpha = alpha;
        group.interactable = false;
        group.blocksRaycasts = false;
    }
}

