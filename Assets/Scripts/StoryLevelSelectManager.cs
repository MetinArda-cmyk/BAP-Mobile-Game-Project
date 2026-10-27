using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sahnede elle tasarlanan Story Mode panelini yönetir.
/// Scroll View, seviye düğmeleri ve yol çizgileri Unity Editor içinde konumlandırılır.
/// </summary>
public class StoryLevelSelectManager : MonoBehaviour
{
    [Header("Paneller")]
    [SerializeField] GameObject mainMenuPanel;
    [SerializeField] GameObject storyLevelPanel;
    [SerializeField] Button backButton;
    [SerializeField] ScrollRect levelScrollRect;

    [Header("Seviyeler")]
    [SerializeField] List<StoryLevelDefinition> levels = new List<StoryLevelDefinition>();

    /// <summary>
    /// Ana menü yöneticisi, kendi yönettiği paneli çalışma anında da bildirir.
    /// Böylece UI hiyerarşisi SafeArea altına taşınırken Inspector ataması
    /// unutulursa Story paneli ana menünün arkasında kalmaz.
    /// </summary>
    public void SetMainMenuPanel(GameObject panel)
    {
        if (panel != null)
            mainMenuPanel = panel;
    }

    void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(BackToMainMenu);

        if (storyLevelPanel != null)
            storyLevelPanel.SetActive(false);
    }

    void Reset()
    {
        if (levels == null) levels = new List<StoryLevelDefinition>();
        if (levels.Count > 0) return;

        levels.Add(new StoryLevelDefinition("level_01", "Kelime Avı", "WordCardScene"));
        levels.Add(new StoryLevelDefinition("level_02", "Kafede Sipariş", "DialogueScene"));
    }

    public void OpenStoryMode()
    {
        if (storyLevelPanel == null)
        {
            Debug.LogError("[StoryMode] Story Level Panel atanmadı.");
            return;
        }

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        storyLevelPanel.SetActive(true);
        RefreshLevelButtons();

        if (levelScrollRect != null)
            levelScrollRect.verticalNormalizedPosition = 1f;
    }

    public void BackToMainMenu()
    {
        if (storyLevelPanel != null) storyLevelPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void RefreshLevelButtons()
    {
        if (storyLevelPanel == null) return;

        StoryLevelButton[] levelButtons = storyLevelPanel.GetComponentsInChildren<StoryLevelButton>(true);
        foreach (StoryLevelButton levelButton in levelButtons)
        {
            int levelIndex = levelButton.LevelIndex;
            bool hasLevelData = levelIndex >= 0 && levelIndex < levels.Count;
            bool unlocked = hasLevelData && StoryProgress.IsUnlocked(levelIndex);
            levelButton.SetState(this, unlocked, hasLevelData);
        }
    }

    public void TryOpenLevel(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= levels.Count)
        {
            Debug.LogError($"[StoryMode] Seviye verisi bulunamadı: {levelIndex}");
            return;
        }

        if (!StoryProgress.IsUnlocked(levelIndex)) return;

        StoryLevelDefinition level = levels[levelIndex];
        if (string.IsNullOrWhiteSpace(level.sceneName) ||
            !Application.CanStreamedLevelBeLoaded(level.sceneName))
        {
            Debug.LogError($"[StoryMode] Build Settings içinde sahne bulunamadı: {level.sceneName}");
            return;
        }

        StoryProgress.StartLevel(levelIndex);
        SceneManager.LoadScene(level.sceneName);
    }
}
