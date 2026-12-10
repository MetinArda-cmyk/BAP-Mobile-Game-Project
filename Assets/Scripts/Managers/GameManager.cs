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

        GameObject managers = new GameObject("Managers");
        DontDestroyOnLoad(managers);
 
        managers.AddComponent<WordDataLoader>();
        managers.AddComponent<PlayerWordProgress>();
 
        Debug.Log("[GameManager] Managers otomatik oluşturuldu.");
    }
}
