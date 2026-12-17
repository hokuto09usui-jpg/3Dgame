

using System.Collections;
using UnityEngine;

public class JustGuardUI : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform textTransform;

    [Header("演出設定")]
    [SerializeField] private float displayDuration = 0.8f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float startScale = 1.5f;

    private Coroutine showRoutine;

    private void Awake()
    {
        Hide();
    }

    public void Show()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
        }

        showRoutine = StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        canvasGroup.alpha = 1f;

        textTransform.localScale =
            Vector3.one * startScale;

        float elapsed = 0f;

        // 拡大した文字を通常サイズに戻す
        while (elapsed < 0.15f)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / 0.15f);

            textTransform.localScale = Vector3.Lerp(
                Vector3.one * startScale,
                Vector3.one,
                t
            );

            yield return null;
        }

        textTransform.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(
            displayDuration
        );

        // フェードアウト
        elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            canvasGroup.alpha = 1f -
                Mathf.Clamp01(elapsed / fadeDuration);

            yield return null;
        }

        canvasGroup.alpha = 0f;

        showRoutine = null;
    }

    public void Hide()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (textTransform != null)
        {
            textTransform.localScale = Vector3.one;
        }
    }
}
