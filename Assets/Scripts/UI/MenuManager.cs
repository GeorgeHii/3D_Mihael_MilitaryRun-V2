using TMPro;
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject levelSelectionPanel;

    [Header("Level Buttons")]
    public LevelSelectionButton[] levelButtons;

    [Header("Progress UI")]
    [Tooltip("Assign the TMP text that displays: OPERATION PROGRESS | 1 / 8")]
    public TMP_Text operationProgressText;

    [SerializeField, Min(1)] private int totalLevels = 8;

    private void Start()
    {
        ShowMainMenu();
        RefreshProgressText();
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

        RefreshLevelSelectionUI();
    }

    public void RefreshLevelSelectionUI()
    {
        RefreshAllLevelButtons();
        RefreshProgressText();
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

    private void RefreshProgressText()
    {
        if (operationProgressText == null)
            return;

        int highestUnlockedLevel = LevelProgressManager.GetHighestUnlockedLevel();
        highestUnlockedLevel = Mathf.Clamp(highestUnlockedLevel, 1, totalLevels);

        operationProgressText.text =
            $"OPERATION PROGRESS  |  {highestUnlockedLevel} / {totalLevels}";
    }

    public void UnlockNextLevelForTesting()
    {
        int currentHighest = LevelProgressManager.GetHighestUnlockedLevel();

        if (currentHighest < totalLevels)
        {
            LevelProgressManager.UnlockLevel(currentHighest + 1);
        }

        RefreshLevelSelectionUI();
    }

    public void UnlockAllLevelsForTesting()
    {
        LevelProgressManager.UnlockAllLevels();
        RefreshLevelSelectionUI();
    }

    public void ResetProgress()
    {
        LevelProgressManager.ResetProgress();
        RefreshLevelSelectionUI();
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}