using UnityEngine;

public static class LevelProgressManager
{
    private const string HighestUnlockedLevelKey = "HighestUnlockedLevel";

    public static int GetHighestUnlockedLevel()
    {
        return PlayerPrefs.GetInt(HighestUnlockedLevelKey, 1);
    }

    public static bool IsLevelUnlocked(int levelNumber)
    {
        return levelNumber <= GetHighestUnlockedLevel();
    }

    public static void UnlockLevel(int levelNumber)
    {
        int currentHighest = GetHighestUnlockedLevel();

        if (levelNumber > currentHighest)
        {
            PlayerPrefs.SetInt(HighestUnlockedLevelKey, levelNumber);
            PlayerPrefs.Save();
        }
    }

    public static void UnlockNextLevel(int completedLevelNumber)
    {
        int nextLevel = completedLevelNumber + 1;

        if (nextLevel <= 8)
            UnlockLevel(nextLevel);
    }

    public static void ResetProgress()
    {
        PlayerPrefs.SetInt(HighestUnlockedLevelKey, 1);
        PlayerPrefs.Save();
    }

    public static void UnlockAllLevels()
    {
        PlayerPrefs.SetInt(HighestUnlockedLevelKey, 8);
        PlayerPrefs.Save();
    }
}