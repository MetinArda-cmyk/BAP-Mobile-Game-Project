using UnityEngine;

public class GameManager : MonoBehaviour
{
    static bool initialized = false;
 
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (initialized) return;
        initialized = true;

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

#if UNITY_STANDALONE && !UNITY_EDITOR
        int targetHeight = Mathf.Clamp(Mathf.RoundToInt(Screen.currentResolution.height * 0.84f), 640, 1440);
        int targetWidth = Mathf.RoundToInt(targetHeight * (9f / 16f));
        Screen.SetResolution(targetWidth, targetHeight, FullScreenMode.Windowed);
#endif

        GameObject managers = new GameObject("Managers");
        DontDestroyOnLoad(managers);
 
        managers.AddComponent<WordDataLoader>();
        managers.AddComponent<PlayerWordProgress>();
 
        Debug.Log("[GameManager] Managers otomatik oluşturuldu.");
    }
}
