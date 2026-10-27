using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ortak sahne geçiş isimlerini tek yerde tutar.
/// Build Profile'da bulunmayan bir sahne yüklenmeye çalışılmadan önce
/// açıklayıcı hata verir.
/// </summary>
public static class SceneNavigation
{
    public const string MainMenuSceneName = "MainMenuScene";

    public static bool TryLoadMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
        {
            Debug.LogError(
                $"[SceneNavigation] '{MainMenuSceneName}' Build Profiles içindeki Scene List'e eklenmemiş. " +
                "File > Build Profiles bölümünden sahneyi ekleyin."
            );
            return false;
        }

        SceneManager.LoadScene(MainMenuSceneName);
        return true;
    }
}
