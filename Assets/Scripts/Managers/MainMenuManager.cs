using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class MainMenuManager : MonoBehaviour
{
    [Header("Paneller")]
    [SerializeField] GameObject mainMenuPanel;
    [SerializeField] GameObject settingsPanel;
    [SerializeField] GameObject profilePanel;

    [Header("Oyuncu Bilgisi UI")]
    [SerializeField] TextMeshProUGUI playerNameText;
    [SerializeField] TextMeshProUGUI streakText;
    [SerializeField] TextMeshProUGUI totalWordsText;
    [SerializeField] Image xpBarFill;

    [Header("Butonlar")]
    [SerializeField] Button playButton;
    [SerializeField] Button dailyReviewButton;
    [SerializeField] Button practiceButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button profileButton;
    [SerializeField] Button dialogueButton;

    [Header("Story Mode")]
    [SerializeField] StoryLevelSelectManager storyLevelSelect;

    [Header("Pratik")]
    [SerializeField] PracticeSessionManager practiceSessionManager;

    [Header("Animasyon")]
    [SerializeField] float panelFadeDuration = 0.25f;

    // SaveSystem ile entegre edilecek
    int currentStreak = 5;
    int totalWordsLearned = 42;
    float xpProgress = 0.6f; // 0-1 arası
    void Start()
    {
        if (storyLevelSelect == null)
            storyLevelSelect = GetComponent<StoryLevelSelectManager>();
        if (practiceSessionManager == null)
            practiceSessionManager = GetComponent<PracticeSessionManager>();

        // Story ekranının hangi paneli gizleyeceğini tek noktadan bildir.
        // Inspector'daki bağlantı taşınma sırasında silinse bile menü çalışır.
        storyLevelSelect?.SetMainMenuPanel(mainMenuPanel);

        if (practiceSessionManager != null)
            practiceSessionManager.ExitRequested += BackToMainMenu;

        SetupButtons();
        RefreshUI();
        
        // Uygulama açılış animasyonu
        if (SceneNavigation.ConsumeOpenStoryLevelSelectOnLoad() && storyLevelSelect != null)
        {
            CanvasGroup mainCG = mainMenuPanel != null ? mainMenuPanel.GetComponent<CanvasGroup>() : null;
            if (mainCG != null) mainCG.alpha = 1f;
            storyLevelSelect.OpenStoryMode();
            return;
        }
        StartCoroutine(PlayOpeningAnimation());
    }

    void SetupButtons()
    {
        playButton?.onClick.AddListener(OpenStoryMode);
        // Eski Daily Review alanı sahnede Pratik için kullanılmış olabilir.
        // Yeni bir Practice Button atanırsa yalnızca o kullanılır.
        (practiceButton != null ? practiceButton : dailyReviewButton)?.onClick.AddListener(OpenPractice);
        settingsButton?.onClick.AddListener(OpenSettings);
        profileButton?.onClick.AddListener(OpenProfile);

        // Mevcut iki ana menü butonunu Story Mode ve Ayarlar olarak kullanır.
        if (settingsButton == null)
            dialogueButton?.onClick.AddListener(OpenSettings);
    }

    void OnDestroy()
    {
        if (practiceSessionManager != null)
            practiceSessionManager.ExitRequested -= BackToMainMenu;
    }

    void RefreshUI()
    {
        if (playerNameText) playerNameText.text = "Merhaba, Alex!";
        if (streakText) streakText.text = $"🔥 {currentStreak} günlük seri";
        if (totalWordsText) totalWordsText.text = $"{totalWordsLearned} kelime öğrenildi";
        if (xpBarFill) xpBarFill.fillAmount = xpProgress;
    }

    void OpenStoryMode()
    {
        if (storyLevelSelect == null)
        {
            Debug.LogError("[MainMenu] StoryLevelSelectManager atanmadı.");
            return;
        }

        storyLevelSelect.OpenStoryMode();
    }

    void OpenSettings()
    {
        // Inspector üzerinden özel bir ayarlar paneli atanırsa onu kullanır.
        if (settingsPanel != null)
        {
            ShowPanel(settingsPanel);
            return;
        }

        Debug.LogError("[MainMenu] Ayarlar paneli atanmadı.");
    }

    void OpenProfile()
    {
        if (profilePanel != null)
        {
            ShowPanel(profilePanel);
            return;
        }

        Debug.LogError("[MainMenu] Profil paneli atanmadı.");
    }

    void OpenPractice()
    {
        if (practiceSessionManager == null || practiceSessionManager.RootPanel == null)
        {
            Debug.LogError("[MainMenu] PracticeSessionManager veya Practice Panel atanmamış.");
            return;
        }

        StartCoroutine(OpenPracticePanel());
    }

    IEnumerator OpenPracticePanel()
    {
        yield return StartCoroutine(TransitionToPanel(practiceSessionManager.RootPanel));
        practiceSessionManager.OpenPractice();
    }

    void OnDailyReviewPressed()
    {
        bool hasDailyTask = PlayerPrefs.GetInt("DailyTaskDone", 0) == 0;
        
        if (hasDailyTask)
        {
            Debug.Log("[MainMenu] Günlük tekrar başlatılıyor");
            // İleride: DailyReviewScene veya mini oyun başlatma
        }
        else
        {
            Debug.Log("[MainMenu] Bugünkü görev zaten tamamlandı");
            // İleride: "Yarın tekrar gel!" popup'ı
        }
    }

    // Panel geçiş sistemi
    public void ShowPanel(GameObject targetPanel)
    {
        StartCoroutine(TransitionToPanel(targetPanel));
    }

    public void BackToMainMenu()
    {
        ShowPanel(mainMenuPanel);
    }

    IEnumerator TransitionToPanel(GameObject targetPanel)
    {
        // Tüm panelleri bul ve gizle (fade out)
        GameObject practicePanel = practiceSessionManager != null
            ? practiceSessionManager.RootPanel
            : null;
        GameObject[] allPanels = { mainMenuPanel, settingsPanel, profilePanel, practicePanel };
        
        foreach (var panel in allPanels)
        {
            if (panel != null && panel.activeSelf && panel != targetPanel)
            {
                yield return StartCoroutine(FadePanel(panel, false));
                panel.SetActive(false);
            }
        }

        // Hedef paneli aç ve fade in
        SetMainButtonsVisible(targetPanel == mainMenuPanel);
        if (targetPanel != null)
        {
            targetPanel.SetActive(true);
            yield return StartCoroutine(FadePanel(targetPanel, true));
        }
    }

    void SetMainButtonsVisible(bool visible)
    {
        Button[] mainButtons = { playButton, dailyReviewButton, practiceButton, settingsButton, profileButton, dialogueButton };
        foreach (Button btn in mainButtons)
        {
            if (btn != null && btn.gameObject != null)
                btn.gameObject.SetActive(visible);
        }
    }

    IEnumerator FadePanel(GameObject panel, bool fadeIn)
    {
        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();

        float startAlpha = fadeIn ? 0f : 1f;
        float endAlpha = fadeIn ? 1f : 0f;
        float elapsed = 0f;

        cg.alpha = startAlpha;

        while (elapsed < panelFadeDuration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(startAlpha, endAlpha, elapsed / panelFadeDuration);
            yield return null;
        }

        cg.alpha = endAlpha;
    }

    IEnumerator PlayOpeningAnimation()
    {
        // Başlangıçta tüm UI'yi gizle
        CanvasGroup mainCG = mainMenuPanel?.GetComponent<CanvasGroup>();
        if (mainCG == null && mainMenuPanel != null)
            mainCG = mainMenuPanel.AddComponent<CanvasGroup>();

        if (mainCG != null)
        {
            mainCG.alpha = 0f;
            yield return new WaitForSeconds(0.1f);
            yield return StartCoroutine(FadePanel(mainMenuPanel, true));
        }
    }
}
