using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LevelSelectionButton : MonoBehaviour
{
    [Header("Level Data")]
    [Min(1)]
    public int levelNumber = 1;

    public string sceneName = "Level 1";

    [Header("Visual State")]
    [Tooltip("Shown when this mission is available to play.")]
    public GameObject unlockedVisual;

    [Tooltip("Shown when this mission is still locked.")]
    public GameObject lockedVisual;

    private Button cardButton;

    private void Awake()
    {
        cardButton = GetComponent<Button>();

        cardButton.onClick.RemoveListener(OpenLevel);
        cardButton.onClick.AddListener(OpenLevel);
    }

    private void OnEnable()
    {
        RefreshButton();
    }

    public void RefreshButton()
    {
        bool isUnlocked = LevelProgressManager.IsLevelUnlocked(levelNumber);

        cardButton.interactable = isUnlocked;

        if (unlockedVisual != null)
            unlockedVisual.SetActive(isUnlocked);

        if (lockedVisual != null)
            lockedVisual.SetActive(!isUnlocked);
    }

    public void OpenLevel()
    {
        if (!LevelProgressManager.IsLevelUnlocked(levelNumber))
            return;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError($"[LevelSelectionButton] Scene name is empty on {gameObject.name}.");
            return;
        }

        LoadingScreen.LoadScene(
            sceneName,
            $"LOADING MISSION {levelNumber:00}",
            "Preparing tactical delivery route..."
        );
    }
}