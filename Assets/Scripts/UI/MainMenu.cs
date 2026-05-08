using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject levelSelectionPanel;

    [Header("Level Buttons")]
    public LevelSelectionButton[] levelButtons;

    private void Start()
    {
        ShowMainMenu();
    }

    public void ShowMainMenu()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (levelSelectionPanel != null)
            levelSelectionPanel.SetActive(false);
    }

    public void ShowLevelSelection()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (levelSelectionPanel != null)
            levelSelectionPanel.SetActive(true);

        RefreshAllLevelButtons();
    }

    public void RefreshAllLevelButtons()
    {
        if (levelButtons == null) return;

        foreach (LevelSelectionButton levelButton in levelButtons)
        {
            if (levelButton != null)
                levelButton.RefreshButton();
        }
    }

    public void UnlockNextLevelForTesting()
    {
        int currentHighest = LevelProgressManager.GetHighestUnlockedLevel();

        if (currentHighest < 8)
        {
            LevelProgressManager.UnlockLevel(currentHighest + 1);
            RefreshAllLevelButtons();
        }
    }

    public void UnlockAllLevelsForTesting()
    {
        LevelProgressManager.UnlockAllLevels();
        RefreshAllLevelButtons();
    }

    public void ResetProgress()
    {
        LevelProgressManager.ResetProgress();
        RefreshAllLevelButtons();
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}