using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LevelSelectionButton : MonoBehaviour
{
    [Header("Level Data")]
    public int levelNumber = 1;
    public string sceneName = "Level 1";
    public string missionName = "Mission 1 – Ammunition";

    [Header("UI References")]
    public Button button;
    public TMP_Text missionText;
    public GameObject lockIcon;

    [Header("Optional Visuals")]
    public GameObject unlockedVisual;
    public GameObject lockedVisual;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (button != null)
        {
            button.onClick.RemoveListener(OpenLevel);
            button.onClick.AddListener(OpenLevel);
        }
    }

    private void OnEnable()
    {
        RefreshButton();
    }

    public void RefreshButton()
    {
        bool isUnlocked = LevelProgressManager.IsLevelUnlocked(levelNumber);

        if (button != null)
            button.interactable = isUnlocked;

        if (missionText != null)
            missionText.text = missionName;

        if (lockIcon != null)
            lockIcon.SetActive(!isUnlocked);

        if (unlockedVisual != null)
            unlockedVisual.SetActive(isUnlocked);

        if (lockedVisual != null)
            lockedVisual.SetActive(!isUnlocked);
    }

    public void OpenLevel()
    {
        if (!LevelProgressManager.IsLevelUnlocked(levelNumber))
            return;

        SceneManager.LoadScene(sceneName);
    }
}