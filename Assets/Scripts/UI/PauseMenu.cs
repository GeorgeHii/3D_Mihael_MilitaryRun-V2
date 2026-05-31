using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using InfimaGames.LowPolyShooterPack;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseMenu : MonoBehaviour
{
    public static bool GameIsPaused = false;

    [Header("UI References")]
    [Tooltip("The normal pause panel. This must be PausePanel only, NOT VehicleOverturnedPanel.")]
    public GameObject pauseMenuUI;

    [Tooltip("Optional confirmation panel shown before quitting.")]
    public GameObject quitConfirmationPanel;

    [Tooltip("Panels that should block the pause menu from opening, such as VehicleOverturnedPanel, WinPanel, MissionCompletePanel, etc.")]
    public GameObject[] panelsThatBlockPause;

    [Header("Scene Settings")]
    [Tooltip("Write the exact name of your main menu scene here.")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Cursor Settings")]
    [Tooltip("For FPS gameplay, keep this enabled so the cursor locks again after Resume.")]
    public bool lockCursorWhenGameplayResumes = true;

    [Tooltip("Keeps the cursor unlocked every frame while the pause menu is open. This prevents other FPS scripts from locking it again.")]
    public bool forceCursorUnlockedWhilePaused = true;

    [Tooltip("After Resume, wait until the ESC key is released before restoring gameplay input. This prevents FPS/vehicle input from receiving the same ESC press and changing cursor state.")]
    public bool waitForEscapeReleaseBeforeRestoringInput = true;

    [Tooltip("Extra frames to force cursor lock after Resume. Useful when another controller script changes cursor state late in the frame.")]
    [Range(0, 10)] public int extraCursorLockFramesAfterResume = 3;

    [Header("Pause Control")]
    [Tooltip("Disable this during win cutscenes or mission complete UI if needed.")]
    public bool allowPause = true;

    [Header("Gameplay Input")]
    [Tooltip("Recommended: disable gameplay PlayerInput components while paused so UI receives clicks cleanly.")]
    public bool disableGameplayInputWhilePaused = true;

#if ENABLE_INPUT_SYSTEM
    [Tooltip("Assign the FPS player PlayerInput here, if available.")]
    public PlayerInput playerInput;

    [Tooltip("Assign the vehicle/truck PlayerInput here, if available.")]
    public PlayerInput vehicleInput;
#endif

    [Tooltip("Assign the FPS Character component here. This keeps the Low Poly Shooter Pack internal cursorLocked value synced with the pause menu.")]
    public Character playerCharacter;

    [Header("UI Selection")]
    [Tooltip("Optional: assign the Resume Mission button here so UI focus is reset correctly when pause opens.")]
    public GameObject firstSelectedButton;

    [Tooltip("If true, refreshes EventSystem selection after opening the pause menu. This helps prevent the 'button needs second click' issue.")]
    public bool refreshEventSystemSelection = true;

#if ENABLE_INPUT_SYSTEM
    private bool playerInputWasEnabled;
    private bool vehicleInputWasEnabled;
#endif

    private Coroutine selectButtonRoutine;
    private Coroutine resumeRoutine;

    private void Awake()
    {
        Time.timeScale = 1f;
        GameIsPaused = false;

        if (pauseMenuUI != null)
            pauseMenuUI.SetActive(false);

        if (quitConfirmationPanel != null)
            quitConfirmationPanel.SetActive(false);

        if (playerCharacter == null)
            playerCharacter = FindObjectOfType<Character>();

        LockCursorForGameplay();
    }

    private void Update()
    {
        if (!allowPause)
            return;

        if (!WasPauseKeyPressed())
            return;

        if (IsAnyBlockingPanelOpen())
            return;

        if (quitConfirmationPanel != null && quitConfirmationPanel.activeInHierarchy)
        {
            CloseQuitConfirmation();
            return;
        }

        if (GameIsPaused)
            Resume();
        else
            Pause();
    }

    private void LateUpdate()
    {
        // Important: some FPS packages try to control the cursor too.
        // While paused, the UI must always keep the cursor unlocked and visible.
        if (forceCursorUnlockedWhilePaused && IsPauseUIOpen())
            UnlockCursorForUI();
    }

    private bool WasPauseKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private bool IsPauseUIOpen()
    {
        return GameIsPaused ||
               (pauseMenuUI != null && pauseMenuUI.activeInHierarchy) ||
               (quitConfirmationPanel != null && quitConfirmationPanel.activeInHierarchy);
    }

    private bool IsAnyBlockingPanelOpen()
    {
        if (panelsThatBlockPause == null)
            return false;

        foreach (GameObject panel in panelsThatBlockPause)
        {
            if (panel != null && panel.activeInHierarchy)
                return true;
        }

        return false;
    }

    public void Pause()
    {
        if (GameIsPaused)
            return;

        if (IsAnyBlockingPanelOpen())
            return;

        if (resumeRoutine != null)
        {
            StopCoroutine(resumeRoutine);
            resumeRoutine = null;
        }

        CacheAndDisableGameplayInput();

        if (pauseMenuUI != null)
            pauseMenuUI.SetActive(true);

        if (quitConfirmationPanel != null)
            quitConfirmationPanel.SetActive(false);

        Time.timeScale = 0f;
        GameIsPaused = true;

        UnlockCursorForUI();
        RefreshUISelection();
    }

    public void Resume()
    {
        if (!GameIsPaused)
            return;

        if (quitConfirmationPanel != null)
            quitConfirmationPanel.SetActive(false);

        if (pauseMenuUI != null)
            pauseMenuUI.SetActive(false);

        Time.timeScale = 1f;
        GameIsPaused = false;

        ClearUISelection();

        if (resumeRoutine != null)
            StopCoroutine(resumeRoutine);

        resumeRoutine = StartCoroutine(ResumeGameplaySafely());
    }

    private IEnumerator ResumeGameplaySafely()
    {
        // Wait one frame so the ESC/button click that closed the menu does not also affect gameplay scripts.
        yield return null;

#if ENABLE_INPUT_SYSTEM
        if (waitForEscapeReleaseBeforeRestoringInput && Keyboard.current != null)
        {
            while (Keyboard.current.escapeKey.isPressed)
                yield return null;
        }
#endif

        RestoreGameplayInput();

        if (lockCursorWhenGameplayResumes)
        {
            for (int i = 0; i <= extraCursorLockFramesAfterResume; i++)
            {
                LockCursorForGameplay();
                yield return null;
            }
        }

        resumeRoutine = null;
    }

    private void UnlockCursorForUI()
    {
        if (playerCharacter != null)
            playerCharacter.SetCursorLocked(false);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Force again after syncing the character internal state.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LockCursorForGameplay()
    {
        if (playerCharacter != null)
            playerCharacter.SetCursorLocked(true);
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Force again after syncing the character internal state.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void CacheAndDisableGameplayInput()
    {
        if (!disableGameplayInputWhilePaused)
            return;

#if ENABLE_INPUT_SYSTEM
        if (playerInput != null)
        {
            playerInputWasEnabled = playerInput.enabled;
            playerInput.enabled = false;
        }

        if (vehicleInput != null)
        {
            vehicleInputWasEnabled = vehicleInput.enabled;
            vehicleInput.enabled = false;
        }
#endif
    }

    private void RestoreGameplayInput()
    {
        if (!disableGameplayInputWhilePaused)
            return;

#if ENABLE_INPUT_SYSTEM
        if (playerInput != null)
            playerInput.enabled = playerInputWasEnabled;

        if (vehicleInput != null)
            vehicleInput.enabled = vehicleInputWasEnabled;
#endif
    }

    private void RefreshUISelection()
    {
        if (!refreshEventSystemSelection)
            return;

        if (selectButtonRoutine != null)
            StopCoroutine(selectButtonRoutine);

        selectButtonRoutine = StartCoroutine(SelectButtonNextFrame());
    }

    private IEnumerator SelectButtonNextFrame()
    {
        yield return null;

        if (EventSystem.current == null)
            yield break;

        EventSystem.current.SetSelectedGameObject(null);

        if (firstSelectedButton != null && firstSelectedButton.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(firstSelectedButton);
    }

    private void ClearUISelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void RestartMission()
    {
        Time.timeScale = 1f;
        GameIsPaused = false;

        RestoreGameplayInput();
        ClearUISelection();
        UnlockCursorForUI();

        int currentSceneBuildIndex = SceneManager.GetActiveScene().buildIndex;

        LoadingScreen.LoadSceneByBuildIndex(
            currentSceneBuildIndex,
            "RESTARTING MISSION",
            "Reloading tactical operation..."
        );
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        GameIsPaused = false;

        RestoreGameplayInput();
        ClearUISelection();
        UnlockCursorForUI();

        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            Debug.LogError("[PauseMenu] Main menu scene name is empty.");
            return;
        }

        LoadingScreen.LoadScene(
            mainMenuSceneName,
            "RETURNING TO BASE",
            "Loading command center..."
        );
    }

    // Optional compatibility if an old button still calls LoadMenu().
    public void LoadMenu()
    {
        ReturnToMainMenu();
    }

    public void OpenQuitConfirmation()
    {
        if (!GameIsPaused)
            Pause();

        if (quitConfirmationPanel != null)
            quitConfirmationPanel.SetActive(true);

        UnlockCursorForUI();
        RefreshUISelection();
    }

    public void CloseQuitConfirmation()
    {
        if (quitConfirmationPanel != null)
            quitConfirmationPanel.SetActive(false);

        UnlockCursorForUI();
        RefreshUISelection();
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        GameIsPaused = false;

        RestoreGameplayInput();
        ClearUISelection();
        UnlockCursorForUI();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetPauseAllowed(bool allowed)
    {
        allowPause = allowed;

        if (!allowPause && GameIsPaused)
            Resume();
    }

    private void OnDisable()
    {
        if (resumeRoutine != null)
        {
            StopCoroutine(resumeRoutine);
            resumeRoutine = null;
        }

        if (!GameIsPaused)
            return;

        Time.timeScale = 1f;
        GameIsPaused = false;

        RestoreGameplayInput();
    }
}