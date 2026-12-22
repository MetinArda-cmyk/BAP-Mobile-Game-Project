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

    static bool openStoryLevelSelectOnLoad;

    /// <summary>
    /// Bölüm sahnelerinden geri çıkıldığında doğrudan Ana Menü yerine
    /// Bölüm Seçme (Story Level Select) panelini açmak için kullanılır.
    /// </summary>
    public static bool TryLoadStoryLevelSelect()
    {
        openStoryLevelSelectOnLoad = true;
        if (!TryLoadMainMenu())
        {
            openStoryLevelSelectOnLoad = false;
            return false;
        }
        return true;
    }

    public static bool ConsumeOpenStoryLevelSelectOnLoad()
    {
        bool shouldOpen = openStoryLevelSelectOnLoad;
        openStoryLevelSelectOnLoad = false;
        return shouldOpen;
    }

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
