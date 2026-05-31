using UnityEngine;
using UnityEngine.SceneManagement;

public static class LoadingScreen
{
    public const string LoadingSceneName = "LoadingScreen";

    public static string TargetSceneName { get; private set; } = "";
    public static int TargetSceneBuildIndex { get; private set; } = -1;

    public static string LoadingTitle { get; private set; } = "LOADING";
    public static string LoadingSubtitle { get; private set; } = "Preparing operation...";

    public static bool UseBuildIndex => TargetSceneBuildIndex >= 0;

    public static void LoadScene(string targetSceneName, string title = "LOADING MISSION", string subtitle = "Preparing operation area...")
    {
        if (string.IsNullOrWhiteSpace(targetSceneName))
        {
            Debug.LogError("[LoadingScreen] Target scene name is empty.");
            return;
        }

        TargetSceneName = targetSceneName;
        TargetSceneBuildIndex = -1;

        LoadingTitle = title;
        LoadingSubtitle = subtitle;

        PrepareBeforeLoading();

        SceneManager.LoadScene(LoadingSceneName);
    }

    public static void LoadSceneByBuildIndex(int targetBuildIndex, string title = "LOADING MISSION", string subtitle = "Preparing operation area...")
    {
        if (targetBuildIndex < 0 || targetBuildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError($"[LoadingScreen] Invalid target build index: {targetBuildIndex}");
            return;
        }

        TargetSceneBuildIndex = targetBuildIndex;
        TargetSceneName = "";

        LoadingTitle = title;
        LoadingSubtitle = subtitle;

        PrepareBeforeLoading();

        SceneManager.LoadScene(LoadingSceneName);
    }

    private static void PrepareBeforeLoading()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}