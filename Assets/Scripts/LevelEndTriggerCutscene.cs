using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class LevelEndTriggerCutscene : MonoBehaviour
{
    [Header("Who can trigger")]
    public string truckTag = "Truck";

    [Header("Cutscene")]
    public PlayableDirector cutscene;
    public bool playOnTrigger = true;

    [Header("UI")]
    public GameObject winPanel;

    [Header("Disable During Cutscene - Optional")]
    public Behaviour[] componentsToDisable;
    public GameObject[] objectsToDisable;

    [Header("Scene Names")]
    [Tooltip("Leave empty to load the next scene by Build Index.")]
    public string nextSceneName = "";

    [Tooltip("Exact name of your Main Menu scene.")]
    public string mainMenuSceneName = "MainMenu";

    [Header("One-shot")]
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
        if (winPanel != null)
            winPanel.SetActive(false);

        if (cutscene != null)
        {
            cutscene.playOnAwake = false;
            cutscene.stopped += OnCutsceneStopped;
        }
    }

    private void OnDestroy()
    {
        if (cutscene != null)
            cutscene.stopped -= OnCutsceneStopped;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered && oneShot) return;
        if (!IsTruck(other)) return;

        triggered = true;

        DisableGameplay();

        if (cutscene != null && playOnTrigger)
        {
            cutscene.Play();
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
        if (truckHealth != null)
            return true;

        return false;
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

    private void OnCutsceneStopped(PlayableDirector director)
    {
        ShowWinPanel();
    }

    private void ShowWinPanel()
    {
        if (panelShown) return;
        panelShown = true;

        if (winPanel != null)
            winPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Win Panel shown. Waiting for player button click.");
    }

    public void NextLevelButton()
    {
        Debug.Log("Next Level button clicked.");
        LoadNextLevel();
    }

    public void MainMenuButton()
    {
        Debug.Log("Main Menu button clicked.");
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void LoadNextLevel()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        int current = SceneManager.GetActiveScene().buildIndex;
        int next = current + 1;

        if (next >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("[LevelEndTriggerCutscene] No next scene found in Build Settings.");
            return;
        }

        SceneManager.LoadScene(next);
    }
}