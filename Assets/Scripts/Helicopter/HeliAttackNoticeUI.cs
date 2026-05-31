using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HeliAttackNoticeUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HeliHealth health;

    [Tooltip("The complete notification object that becomes visible during helicopter stall.")]
    [SerializeField] private GameObject panelRoot;

    [Tooltip("CanvasGroup on HeliNoticeHolder, used for smooth fading.")]
    [SerializeField] private CanvasGroup panelCanvasGroup;

    [Tooltip("RectTransform of HeliNoticeHolder, used for the subtle slide animation.")]
    [SerializeField] private RectTransform noticeWindow;

    [Tooltip("Countdown text inside TimerBadge.")]
    [SerializeField] private TMP_Text timerText;

    [Tooltip("The green progress fill image.")]
    [SerializeField] private Image progressFill;

    [Header("Animation")]
    [SerializeField, Min(0.01f)] private float enterDuration = 0.22f;
    [SerializeField, Min(0.01f)] private float exitDuration = 0.18f;
    [SerializeField] private float slideDistance = 18f;

    private float stallTotalDuration = 1f;
    private Vector2 visiblePosition;
    private Coroutine animationRoutine;

    private void Awake()
    {
        if (panelRoot != null)
        {
            if (panelCanvasGroup == null)
                panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();

            if (noticeWindow == null)
                noticeWindow = panelRoot.GetComponent<RectTransform>();
        }

        if (noticeWindow != null)
            visiblePosition = noticeWindow.anchoredPosition;

        HideInstantly();
    }

    private void OnEnable()
    {
        if (health == null)
            return;

        health.OnStallStarted += HandleStallStarted;
        health.OnStallTick += HandleStallTick;
        health.OnStallEnded += HandleStallEnded;
    }

    private void OnDisable()
    {
        if (health == null)
            return;

        health.OnStallStarted -= HandleStallStarted;
        health.OnStallTick -= HandleStallTick;
        health.OnStallEnded -= HandleStallEnded;
    }

    private void HandleStallStarted(float duration)
    {
        stallTotalDuration = Mathf.Max(0.01f, duration);

        UpdateTimer(duration);
        PlayAnimation(true);
    }

    private void HandleStallTick(float remaining)
    {
        UpdateTimer(remaining);
    }

    private void HandleStallEnded()
    {
        UpdateTimer(0f);
        PlayAnimation(false);
    }

    private void UpdateTimer(float remaining)
    {
        float safeRemaining = Mathf.Max(0f, remaining);

        if (timerText != null)
            timerText.text = $"{Mathf.CeilToInt(safeRemaining)}s";

        if (progressFill != null)
            progressFill.fillAmount = Mathf.Clamp01(safeRemaining / stallTotalDuration);
    }

    private void PlayAnimation(bool show)
    {
        if (panelRoot == null)
            return;

        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = StartCoroutine(AnimateNotice(show));
    }

    private IEnumerator AnimateNotice(bool show)
    {
        if (show)
            panelRoot.SetActive(true);

        float duration = show ? enterDuration : exitDuration;
        float timer = 0f;

        float startAlpha = panelCanvasGroup != null ? panelCanvasGroup.alpha : (show ? 0f : 1f);
        float targetAlpha = show ? 1f : 0f;

        Vector2 startPosition = visiblePosition;
        Vector2 targetPosition = visiblePosition;

        if (noticeWindow != null)
        {
            startPosition = noticeWindow.anchoredPosition;
            targetPosition = show
                ? visiblePosition
                : visiblePosition + Vector2.right * slideDistance;

            if (show)
            {
                startPosition = visiblePosition + Vector2.right * slideDistance;
                noticeWindow.anchoredPosition = startPosition;
            }
        }

        if (panelCanvasGroup != null && show)
            panelCanvasGroup.alpha = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);
            float smoothT = 1f - Mathf.Pow(1f - t, 3f);

            if (panelCanvasGroup != null)
                panelCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, smoothT);

            if (noticeWindow != null)
                noticeWindow.anchoredPosition = Vector2.Lerp(startPosition, targetPosition, smoothT);

            yield return null;
        }

        if (panelCanvasGroup != null)
            panelCanvasGroup.alpha = targetAlpha;

        if (noticeWindow != null)
            noticeWindow.anchoredPosition = show ? visiblePosition : targetPosition;

        if (!show)
            panelRoot.SetActive(false);

        animationRoutine = null;
    }

    private void HideInstantly()
    {
        if (panelCanvasGroup != null)
            panelCanvasGroup.alpha = 0f;

        if (noticeWindow != null)
            noticeWindow.anchoredPosition = visiblePosition + Vector2.right * slideDistance;

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }
}