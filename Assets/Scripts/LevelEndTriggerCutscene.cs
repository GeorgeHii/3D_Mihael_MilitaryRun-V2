using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class LevelEndTriggerCutscene : MonoBehaviour
{
    [Header("Who Can Trigger")]
    [Tooltip("Tag of the playable truck that triggers the ending cutscene.")]
    public string truckTag = "Truck";

    [Header("Mission Progression")]
    [Tooltip("Number of the current mission. Example: Level 2 = 2.")]
    [Min(1)]
    public int currentLevelNumber = 1;

    [Tooltip("Total number of missions in the game.")]
    [Min(1)]
    public int totalLevels = 8;

    [Tooltip("Unlock the next mission when this mission is completed.")]
    public bool unlockNextLevelOnComplete = true;

    [Header("Cutscene")]
    [Tooltip("Playable Director that contains the ending Timeline.")]
    public PlayableDirector cutscene;

    public bool playOnTrigger = true;

    [Header("Cutscene Cameras")]
    [Tooltip("Parent containing only the Cinemachine cameras used for the ending cutscene.")]
    public GameObject cutsceneCamerasRoot;

    [Tooltip("Keep the cutscene cameras disabled during normal gameplay.")]
    public bool hideCutsceneCamerasUntilTrigger = true;

    [Header("Truck Cutscene Swap")]
    [Tooltip("The real playable truck used during gameplay.")]
    public GameObject gameplayTruckRoot;

    [Tooltip("The visual-only duplicate truck animated by the Timeline.")]
    public GameObject cutsceneTruckRoot;

    [Tooltip("The exact start position for the cutscene truck before the Timeline begins.")]
    public Transform cutsceneTruckStartPoint;

    [Tooltip("Hide the real truck when the cutscene truck appears.")]
    public bool hideGameplayTruckDuringCutscene = true;

    [Header("UI")]
    [Tooltip("Mission completed panel shown after the cutscene.")]
    public GameObject winPanel;

    [Header("Disable During Cutscene - Optional")]
    [Tooltip("Gameplay scripts to disable when the ending cutscene begins.")]
    public Behaviour[] componentsToDisable;

    [Tooltip("Gameplay objects to hide when the ending cutscene begins, such as gameplay HUD.")]
    public GameObject[] objectsToDisable;

    [Header("Scene Names")]
    [Tooltip("Leave empty to load the next scene by Build Index.")]
    public string nextSceneName = "";

    [Tooltip("Exact name of the Main Menu scene.")]
    public string mainMenuSceneName = "MainMenu";

    [Header("One Shot")]
    public bool oneShot = true;

    private bool triggered;
    private bool panelShown;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();

        if (col != null)
            col.isTrigger = true;
    }

    private void Start()
    {
        triggered = false;
        panelShown = false;

        if (winPanel != null)
            winPanel.SetActive(false);

        if (cutscene != null)
        {
            cutscene.playOnAwake = false;
            cutscene.Stop();
            cutscene.stopped += OnCutsceneStopped;
        }

        // Prevent cinematic cameras from taking control during normal gameplay.
        if (hideCutsceneCamerasUntilTrigger && cutsceneCamerasRoot != null)
            cutsceneCamerasRoot.SetActive(false);

        // The cinematic truck must not be visible before reaching the destination.
        if (cutsceneTruckRoot != null)
            cutsceneTruckRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (cutscene != null)
            cutscene.stopped -= OnCutsceneStopped;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered && oneShot)
            return;

        if (!IsTruck(other))
            return;

        triggered = true;

        // Save progression immediately when the player successfully reaches the base.
        UnlockNextMission();

        DisableGameplay();
        PrepareCutsceneTruck();

        if (cutscene != null && playOnTrigger)
        {
            StartEndingCutscene();
        }
        else
        {
            ShowWinPanel();
        }
    }

    private bool IsTruck(Collider other)
    {
        if (other.CompareTag(truckTag))
            return true;

        if (other.transform.root.CompareTag(truckTag))
            return true;

        TruckHealth truckHealth = other.GetComponentInParent<TruckHealth>();

        return truckHealth != null;
    }

    private void UnlockNextMission()
    {
        if (!unlockNextLevelOnComplete)
            return;

        if (currentLevelNumber >= totalLevels)
            return;

        int nextLevelNumber = currentLevelNumber + 1;

        LevelProgressManager.UnlockLevel(nextLevelNumber);
        PlayerPrefs.Save();

        Debug.Log(
            $"[LevelEndTriggerCutscene] Mission {currentLevelNumber} completed. " +
            $"Mission {nextLevelNumber} unlocked."
        );
    }

    private void DisableGameplay()
    {
        if (componentsToDisable != null)
        {
            foreach (Behaviour component in componentsToDisable)
            {
                if (component != null)
                    component.enabled = false;
            }
        }

        if (objectsToDisable != null)
        {
            foreach (GameObject obj in objectsToDisable)
            {
                if (obj != null)
                    obj.SetActive(false);
            }
        }
    }

    private void PrepareCutsceneTruck()
    {
        if (cutsceneTruckRoot != null)
        {
            if (cutsceneTruckStartPoint != null)
            {
                cutsceneTruckRoot.transform.SetPositionAndRotation(
                    cutsceneTruckStartPoint.position,
                    cutsceneTruckStartPoint.rotation
                );
            }

            cutsceneTruckRoot.SetActive(true);
        }

        if (hideGameplayTruckDuringCutscene && gameplayTruckRoot != null)
            gameplayTruckRoot.SetActive(false);
    }

    private void StartEndingCutscene()
    {
        if (cutsceneCamerasRoot != null)
            cutsceneCamerasRoot.SetActive(true);

        cutscene.time = 0d;
        cutscene.Evaluate();
        cutscene.Play();
    }

    private void OnCutsceneStopped(PlayableDirector director)
    {
        ShowWinPanel();
    }

    private void ShowWinPanel()
    {
        if (panelShown)
            return;

        panelShown = true;

        if (winPanel != null)
            winPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Win Panel shown. Waiting for player button click.");
    }

    public void NextLevelButton()
    {
        LoadNextLevel();
    }

    public void MainMenuButton()
    {
        Debug.Log("Main Menu button clicked.");

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        LoadingScreen.LoadScene(
            mainMenuSceneName,
            "RETURNING TO BASE",
            "Loading command center..."
        );
    }

    private void LoadNextLevel()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            LoadingScreen.LoadScene(
                nextSceneName,
                "LOADING NEXT MISSION",
                "Preparing next tactical operation..."
            );

            return;
        }

        int current = SceneManager.GetActiveScene().buildIndex;
        int next = current + 1;

        if (next >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("[LevelEndTriggerCutscene] No next scene found in Build Settings.");
            return;
        }

        LoadingScreen.LoadSceneByBuildIndex(
            next,
            "LOADING NEXT MISSION",
            "Preparing next tactical operation..."
        );
    }
}