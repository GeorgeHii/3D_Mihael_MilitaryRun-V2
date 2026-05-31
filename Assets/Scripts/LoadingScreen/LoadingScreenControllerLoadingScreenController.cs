using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreenController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text percentText;
    [SerializeField] private Slider progressSlider;

    [Header("Loading Settings")]
    [Tooltip("Minimum time to keep the loading screen visible, even if the scene loads quickly.")]
    [SerializeField, Min(0f)] private float minimumLoadingTime = 0.75f;

    [Tooltip("Small delay after reaching 100%, to make the transition feel smoother.")]
    [SerializeField, Min(0f)] private float activationDelay = 0.15f;

    [Tooltip("How fast the displayed progress bar catches up to the real loading progress.")]
    [SerializeField, Min(0.1f)] private float progressFillSpeed = 1.8f;

    private void Start()
    {
        if (titleText != null)
            titleText.text = LoadingScreen.LoadingTitle;

        if (subtitleText != null)
            subtitleText.text = LoadingScreen.LoadingSubtitle;

        SetProgress(0f);

        StartCoroutine(LoadTargetSceneRoutine());
    }

    private IEnumerator LoadTargetSceneRoutine()
    {
        AsyncOperation operation;

        if (LoadingScreen.UseBuildIndex)
            operation = SceneManager.LoadSceneAsync(LoadingScreen.TargetSceneBuildIndex);
        else
            operation = SceneManager.LoadSceneAsync(LoadingScreen.TargetSceneName);

        if (operation == null)
        {
            Debug.LogError("[LoadingScreenController] Could not start async scene loading.");
            yield break;
        }

        operation.allowSceneActivation = false;

        float timer = 0f;
        float displayedProgress = 0f;

        while (!operation.isDone)
        {
            timer += Time.unscaledDeltaTime;

            // Unity async scene loading usually reports progress up to 0.9 before activation.
            float realProgress = Mathf.Clamp01(operation.progress / 0.9f);

            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                realProgress,
                Time.unscaledDeltaTime * progressFillSpeed
            );

            SetProgress(displayedProgress);

            bool sceneReady = operation.progress >= 0.9f;
            bool progressVisuallyComplete = displayedProgress >= 0.99f;
            bool minimumTimePassed = timer >= minimumLoadingTime;

            if (sceneReady && progressVisuallyComplete && minimumTimePassed)
            {
                SetProgress(1f);

                if (activationDelay > 0f)
                    yield return new WaitForSecondsRealtime(activationDelay);

                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    private void SetProgress(float value)
    {
        value = Mathf.Clamp01(value);

        if (progressSlider != null)
            progressSlider.value = value;

        if (percentText != null)
            percentText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
}