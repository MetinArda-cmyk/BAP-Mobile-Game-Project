using UnityEditor;
using UnityEngine;

public static class StoryProgressDebugMenu
{
    const string AutoUnlockOnceKey = "BAP.AutoUnlockedLevel30Once";

    [InitializeOnLoadMethod]
    static void AutoUnlockUpToLevel30Once()
    {
        if (EditorPrefs.GetBool(AutoUnlockOnceKey, false))
            return;

        EditorPrefs.SetBool(AutoUnlockOnceKey, true);
        StoryProgress.UnlockUpTo(29); // Level 1..30 (index 0..29)
        Debug.Log("[StoryMode] Editor'da Seviye 30'a kadarki bölümlerin kilidi açıldı (HighestUnlocked = 29).");
    }

    [MenuItem("Tools/Story Mode/Seviye 30'a Kadar Kilidi Aç")]
    static void UnlockToLevel30()
    {
        StoryProgress.UnlockUpTo(29); // Level 1..30 (index 0..29)
        Debug.Log("[StoryMode] Seviye 30'a kadarki bölümler açıldı (HighestUnlocked = 29).");
    }

    [MenuItem("Tools/Story Mode/Tüm Bölümleri Aç (38)")]
    static void UnlockAllLevels()
    {
        StoryProgress.UnlockUpTo(37); // Level 1..38 (index 0..37)
        Debug.Log("[StoryMode] Tüm bölümler açıldı (HighestUnlocked = 37).");
    }

    [MenuItem("Tools/Story Mode/İlerlemeyi Sıfırla (Sadece Level 1 Açık)")]
    static void ResetProgress()
    {
        StoryProgress.ResetStoryProgress();
        Debug.Log("[StoryMode] İlerleme sıfırlandı (HighestUnlocked = 0).");
    }
}
