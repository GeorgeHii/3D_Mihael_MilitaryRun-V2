using UnityEngine;
using UnityEngine.Playables; // Timeline
using UnityEngine.SceneManagement; // Scene loading

public class LevelEndTriggerCutscene : MonoBehaviour
{
    [Header("Who can trigger")]
    [Tooltip("Tag of the truck GameObject that should trigger the cutscene.")]
    public string truckTag = "Truck";

    [Header("Cutscene")]
    [Tooltip("Pre-made Timeline to play when the truck enters.")]
    public PlayableDirector cutscene;   // Assign your prepared Timeline here
    public bool playOnTrigger = true;   // Keep true

    [Header("UI")]
    [Tooltip("Panel to show after the cutscene finishes (e.g., 'Mission Complete').")]
    public GameObject winPanel;         // Keep inactive in the scene

    [Header("Next Level")]
    [Tooltip("If true, the game will auto-advance to the next level after a short delay.")]
    public bool autoAdvance = false;

    [Tooltip("Seconds to wait before loading the next level (if autoAdvance is true).")]
    public float nextLevelDelay = 2.0f;

    [Tooltip("If set, this scene name will be loaded. If empty, we'll load current buildIndex + 1.")]
    public string nextSceneName = "";

    [Header("One-shot")]
    public bool oneShot = true;

    private bool triggered;
    private bool panelShown;

    private void Reset()
    {
        // Ensure this collider acts as a trigger.
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered && oneShot) return;
        if (!other.CompareTag(truckTag)) return;

        triggered = true;

        if (cutscene != null && playOnTrigger)
        {
            // Subscribe once, then play.
            cutscene.stopped += OnCutsceneStopped;
            cutscene.Play();
        }
        else
        {
            // No timeline: show panel immediately.
            ShowWinPanel();
        }
    }

    private void OnCutsceneStopped(PlayableDirector director)
    {
        // Unsubscribe (safety).
        cutscene.stopped -= OnCutsceneStopped;
        ShowWinPanel();
    }

    private void ShowWinPanel()
    {
        if (panelShown) return; // Prevent double-show
        panelShown = true;

        if (winPanel != null)
            winPanel.SetActive(true);

        // Unlock cursor for UI interaction
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (autoAdvance)
            Invoke(nameof(LoadNextLevel), nextLevelDelay);
    }

    /// <summary>
    /// Public hook for a UI Button on the Win Panel (OnClick -> NextLevelButton).
    /// </summary>
    public void NextLevelButton()
    {
        LoadNextLevel();
    }

    /// <summary>
    /// Loads the next scene, either by name (if provided) or by build index + 1.
    /// </summary>
    private void LoadNextLevel()
    {
        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        int current = SceneManager.GetActiveScene().buildIndex;
        int next = current + 1;

        // Optional: guard if next index is out of range
        if (next >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("[LevelEndTriggerCutscene] Next scene index is out of range. Reloading current scene instead.");
            next = current;
        }

        SceneManager.LoadScene(next);
    }
}
