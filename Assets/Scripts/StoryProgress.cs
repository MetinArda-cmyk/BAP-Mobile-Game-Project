using UnityEngine;

[System.Serializable]
public class StoryLevelDefinition
{
    public string levelId;
    public string title;
    public string sceneName;

    public StoryLevelDefinition(string levelId, string title, string sceneName)
    {
        this.levelId = levelId;
        this.title = title;
        this.sceneName = sceneName;
    }
}

/// <summary>
/// Story Mode seviye kilitlerini PlayerPrefs içinde tutar.
/// Seviye 0 her zaman açıktır; bir seviye tamamlanınca sonraki seviye açılır.
/// </summary>
public static class StoryProgress
{
    const string HighestUnlockedKey = "StoryMode.HighestUnlocked";
    const string ActiveLevelKey = "StoryMode.ActiveLevel";

    public static int HighestUnlockedIndex => Mathf.Max(0, PlayerPrefs.GetInt(HighestUnlockedKey, 0));

    public static bool IsUnlocked(int levelIndex)
    {
        return levelIndex >= 0 && levelIndex <= HighestUnlockedIndex;
    }

    public static bool IsCompleted(int levelIndex)
    {
        return levelIndex >= 0 && levelIndex < HighestUnlockedIndex;
    }

    public static void StartLevel(int levelIndex)
    {
        if (!IsUnlocked(levelIndex)) return;

        PlayerPrefs.SetInt(ActiveLevelKey, levelIndex);
        PlayerPrefs.Save();
    }

    public static void CompleteActiveLevel()
    {
        int activeLevelIndex = PlayerPrefs.GetInt(ActiveLevelKey, -1);
        if (activeLevelIndex < 0) return;

        int nextLevelIndex = activeLevelIndex + 1;
        if (nextLevelIndex > HighestUnlockedIndex)
            PlayerPrefs.SetInt(HighestUnlockedKey, nextLevelIndex);

        PlayerPrefs.DeleteKey(ActiveLevelKey);
        PlayerPrefs.Save();
    }

    public static void CancelActiveLevel()
    {
        PlayerPrefs.DeleteKey(ActiveLevelKey);
        PlayerPrefs.Save();
    }

    // Unity Editor'da test etmek için çağrılabilir.
    public static void UnlockUpTo(int maxLevelIndex)
    {
        PlayerPrefs.SetInt(HighestUnlockedKey, Mathf.Max(0, maxLevelIndex));
        PlayerPrefs.DeleteKey(ActiveLevelKey);
        PlayerPrefs.Save();
    }

    // Unity Editor'da test etmek için çağrılabilir.
    public static void ResetStoryProgress()
    {
        PlayerPrefs.DeleteKey(HighestUnlockedKey);
        PlayerPrefs.DeleteKey(ActiveLevelKey);
        PlayerPrefs.Save();
    }
}
