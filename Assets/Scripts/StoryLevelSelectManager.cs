using System.Collections;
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

    [Header("Seviye Düğmesi Görselleri (tüm düğmeler için ortak)")]
    [SerializeField] Sprite unlockedSprite;
    [SerializeField] Sprite completedSprite;
    [SerializeField] Sprite lockedSprite;

    Coroutine focusRoutine;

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

        // Inspector referansı kaybolmuşsa panelin içinden bul.
        if (levelScrollRect == null)
        {
            levelScrollRect = storyLevelPanel.GetComponentInChildren<ScrollRect>(true);
            if (levelScrollRect != null)
                Debug.LogWarning("[StoryMode] Level Scroll Rect Inspector'da boştu, panelden otomatik bulundu. Inspector'dan atamayı unutma.");
        }

        if (levelScrollRect == null)
        {
            Debug.LogWarning("[StoryMode] ScrollRect bulunamadı, odaklama yapılamıyor.");
            return;
        }

        if (focusRoutine != null) StopCoroutine(focusRoutine);
        focusRoutine = StartCoroutine(FocusCurrentLevel());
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
            bool completed = hasLevelData && StoryProgress.IsCompleted(levelIndex);
            levelButton.SetState(this, unlocked, hasLevelData, unlockedSprite, lockedSprite, completed, completedSprite);
        }
    }

    IEnumerator FocusCurrentLevel()
    {
        // Panel yeni açıldı: layout'un tamamen oturması için iki kare bekle.
        yield return null;
        yield return null;

        RectTransform content = levelScrollRect.content;
        if (content == null)
        {
            Debug.LogWarning("[StoryMode] ScrollRect'in Content alanı atanmamış.");
            yield break;
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        RectTransform viewport = levelScrollRect.viewport != null
            ? levelScrollRect.viewport
            : levelScrollRect.GetComponent<RectTransform>();

        float scrollableHeight = content.rect.height - viewport.rect.height;
        if (scrollableHeight <= 1f)
        {
            Debug.LogWarning($"[StoryMode] Content ({content.rect.height:F0}) viewport'tan ({viewport.rect.height:F0}) uzun değil, kaydırılacak alan yok.");
            levelScrollRect.verticalNormalizedPosition = 1f;
            yield break;
        }

        int highestUnlocked = StoryProgress.HighestUnlockedIndex;
        int targetLevelIndex = Mathf.Clamp(highestUnlocked, 0, Mathf.Max(0, levels.Count - 1));

        StoryLevelButton targetButton = null;
        foreach (StoryLevelButton candidate in storyLevelPanel.GetComponentsInChildren<StoryLevelButton>(true))
        {
            if (candidate.LevelIndex == targetLevelIndex)
            {
                targetButton = candidate;
                break;
            }
        }

        if (targetButton == null)
        {
            Debug.LogWarning($"[StoryMode] Level {targetLevelIndex} için StoryLevelButton bulunamadı (Level Index değerlerini kontrol et).");
            levelScrollRect.verticalNormalizedPosition = 1f;
            yield break;
        }

        Bounds targetBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
            content,
            targetButton.GetComponent<RectTransform>()
        );

        float distanceFromTop = content.rect.yMax - targetBounds.center.y;
        float desiredTopOffset = distanceFromTop - viewport.rect.height * 0.5f;
        float normalizedPosition = 1f - Mathf.Clamp01(desiredTopOffset / scrollableHeight);

        levelScrollRect.StopMovement();
        levelScrollRect.verticalNormalizedPosition = normalizedPosition;

        Debug.Log($"[StoryMode] Odak: HighestUnlocked={highestUnlocked}, hedef level={targetLevelIndex}, normalized={normalizedPosition:F2}");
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