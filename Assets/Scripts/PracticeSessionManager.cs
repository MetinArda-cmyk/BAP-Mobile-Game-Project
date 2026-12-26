using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

/// <summary>
/// Çoktan seçmeli pratik oturumunun UI ve akışını yönetir.
/// Havuz seçimi PracticePoolStore'a, öğrenme kayıtları LearningContentTracker'a bırakılır.
/// </summary>
public class PracticeSessionManager : MonoBehaviour
{
    [Header("Paneller")]
    [SerializeField] GameObject practicePanel;
    [SerializeField] GameObject questionPanel;
    [SerializeField] GameObject emptyPoolPanel;
    [SerializeField] GameObject resultPanel;

    [Header("Soru UI")]
    [SerializeField] TextMeshProUGUI questionText;
    [SerializeField] TextMeshProUGUI timerText;
    [SerializeField] TextMeshProUGUI feedbackText;
    [SerializeField] List<Button> answerButtons = new List<Button>();
    [Tooltip("Eski tasarımdaki Devam butonu. Yeni akışta otomatik gizlenir.")]
    [FormerlySerializedAs("continueButton")]
    [SerializeField] Button legacyContinueButton;

    [Header("Bilgi / Sonuç UI")]
    [SerializeField] TextMeshProUGUI emptyPoolText;
    [SerializeField] TextMeshProUGUI resultText;
    [SerializeField] Button newSessionButton;
    [Tooltip("PracticePanel'ın doğrudan çocuğu olan, her ekranda görünen geri butonu.")]
    [SerializeField] Button exitButton;
    [Tooltip("Boş havuz uyarısı içindeki isteğe bağlı Ana Menü butonu.")]
    [SerializeField] Button emptyPoolExitButton;
    [Tooltip("Oturum sonucu içindeki isteğe bağlı Ana Menü butonu.")]
    [SerializeField] Button resultExitButton;

    [Header("Geri Dönüş")]
    [SerializeField] string mainMenuSceneName = SceneNavigation.MainMenuSceneName;

    [Header("Oturum Kuralları")]
    [SerializeField, Min(1)] int maximumQuestionCount = 10;
    [SerializeField, Min(1f)] float secondsPerQuestion = 15f;
    [SerializeField] Color normalAnswerColor = Color.white;
    [SerializeField] Color correctAnswerColor = new Color(0.35f, 0.82f, 0.42f);
    [SerializeField] Color wrongAnswerColor = new Color(0.9f, 0.32f, 0.32f);

    readonly List<PracticeContentDefinition> sessionQuestions = new List<PracticeContentDefinition>();
    readonly List<string> currentAnswers = new List<string>();

    int questionIndex;
    int correctCount;
    int wrongCount;
    int timeoutCount;
    bool answerLocked;
    bool applicationPaused;
    Coroutine timerRoutine;
    Coroutine nextTapRoutine;

    public GameObject RootPanel => practicePanel;
    public event Action ExitRequested;

    void Awake()
    {
        if (legacyContinueButton != null)
            legacyContinueButton.gameObject.SetActive(false);

        newSessionButton?.onClick.AddListener(OpenPractice);
        AddExitListener(exitButton);
        AddExitListener(emptyPoolExitButton);
        AddExitListener(resultExitButton);
    }

    void OnApplicationPause(bool pauseStatus) => applicationPaused = pauseStatus;
    void OnApplicationFocus(bool hasFocus) => applicationPaused = !hasFocus;

    public void OpenPractice()
    {
        StopQuestionTimer();
        StopNextTapWait();
        if (practicePanel != null) practicePanel.SetActive(true);

        sessionQuestions.Clear();
        foreach (PracticePoolItem item in PracticePoolStore.CreateSession(maximumQuestionCount))
        {
            if (PracticeContentCatalog.TryResolve(item.contentId, out PracticeContentDefinition question))
            {
                sessionQuestions.Add(question);
            }
            else
            {
                Debug.LogWarning($"[Practice] Pratik soru tanımı bulunamadı: {item.contentId}");
            }
        }

        questionIndex = 0;
        correctCount = 0;
        wrongCount = 0;
        timeoutCount = 0;

        if (sessionQuestions.Count == 0)
        {
            ShowEmptyPoolMessage();
            return;
        }

        ShowQuestion();
    }

    public void ExitPractice()
    {
        StopQuestionTimer();
        StopNextTapWait();
        if (practicePanel != null) practicePanel.SetActive(false);

        if (ExitRequested != null)
        {
            ExitRequested.Invoke();
            return;
        }

        // Inspector'da MainMenuManager bağlantısı unutulursa oyuncu pratikte
        // kilitli kalmasın; ana menü sahnesini güvenli şekilde yeniden aç.
        Debug.LogWarning("[Practice] MainMenuManager bağlantısı bulunamadı; ana menü yeniden açılıyor.");
        LoadFallbackMainMenu();
    }

    void ShowQuestion()
    {
        StopQuestionTimer();
        if (questionIndex >= sessionQuestions.Count)
        {
            ShowResult();
            return;
        }

        SetPanelState(showQuestion: true, showEmpty: false, showResult: false);
        answerLocked = false;
        PracticeContentDefinition question = sessionQuestions[questionIndex];
        PracticePoolStore.MarkQuestionPresented(question.contentId);

        if (questionText != null) questionText.text = question.prompt;
        if (feedbackText != null) feedbackText.text = string.Empty;
        PrepareAnswerButtons(question);
        timerRoutine = StartCoroutine(CountDown());
    }

    void PrepareAnswerButtons(PracticeContentDefinition question)
    {
        currentAnswers.Clear();
        currentAnswers.Add(question.correctAnswer.Trim());

        List<string> distractors = PracticeContentCatalog.GetDistractorAnswers(
            question.contentId,
            question.correctAnswer,
            Mathf.Max(0, answerButtons.Count - 1)
        );
        currentAnswers.AddRange(distractors);
        Shuffle(currentAnswers);

        for (int i = 0; i < answerButtons.Count; i++)
        {
            Button button = answerButtons[i];
            if (button == null) continue;

            bool isUsed = i < currentAnswers.Count;
            button.gameObject.SetActive(isUsed);
            if (!isUsed) continue;

            string answer = currentAnswers[i];
            button.interactable = true;
            SetButtonText(button, answer);
            SetButtonColor(button, normalAnswerColor);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectAnswer(answer, button));
        }
    }

    IEnumerator CountDown()
    {
        float timeRemaining = secondsPerQuestion;
        UpdateTimerText(timeRemaining);

        while (timeRemaining > 0f && !answerLocked)
        {
            if (!applicationPaused)
                timeRemaining -= Time.unscaledDeltaTime;

            UpdateTimerText(Mathf.Max(0f, timeRemaining));
            yield return null;
        }

        if (!answerLocked)
            ResolveTimeout();
    }

    void SelectAnswer(string selectedAnswer, Button selectedButton)
    {
        if (answerLocked) return;

        answerLocked = true;
        StopQuestionTimer();
        SetAnswersInteractable(false);

        PracticeContentDefinition question = sessionQuestions[questionIndex];
        bool isCorrect = string.Equals(selectedAnswer.Trim(), question.correctAnswer.Trim(), StringComparison.OrdinalIgnoreCase);

        if (isCorrect)
        {
            correctCount++;
            SetButtonColor(selectedButton, correctAnswerColor);
            if (feedbackText != null) feedbackText.text = "✓ Doğru!";
        }
        else
        {
            wrongCount++;
            SetButtonColor(selectedButton, wrongAnswerColor);
            HighlightCorrectAnswer(question.correctAnswer);
            if (feedbackText != null) feedbackText.text = $"Doğru cevap: {question.correctAnswer}";
        }

        LearningContentTracker.RecordPracticeAnswer(question.contentId, isCorrect);
        WaitForNextTap();
    }

    void ResolveTimeout()
    {
        if (answerLocked) return;

        answerLocked = true;
        timeoutCount++;
        SetAnswersInteractable(false);

        PracticeContentDefinition question = sessionQuestions[questionIndex];
        HighlightCorrectAnswer(question.correctAnswer);
        if (feedbackText != null) feedbackText.text = $"Süre doldu. Doğru cevap: {question.correctAnswer}";

        LearningContentTracker.RecordPracticeAnswer(question.contentId, false, timedOut: true);
        WaitForNextTap();
    }

    void WaitForNextTap()
    {
        StopNextTapWait();
        nextTapRoutine = StartCoroutine(WaitForFreshTap());
    }

    IEnumerator WaitForFreshTap()
    {
        // Cevabı seçen dokunuşun yeni soruyu aynı anda açmaması için önce
        // o dokunuşun tamamlanmasını bekleriz.
        yield return null;
        while (Input.GetMouseButton(0) || Input.touchCount > 0)
            yield return null;

        bool tapReceived = false;
        while (!tapReceived)
        {
            if (Input.GetMouseButtonDown(0)) tapReceived = true;
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
                tapReceived = true;
            yield return null;
        }

        nextTapRoutine = null;
        questionIndex++;
        ShowQuestion();
    }

    void ShowResult()
    {
        StopQuestionTimer();
        SetPanelState(showQuestion: false, showEmpty: false, showResult: true);

        if (resultText != null)
        {
            resultText.text =
                $"Oturum tamamlandı!\n" +
                $"Doğru: {correctCount}\n" +
                $"Yanlış: {wrongCount}\n" +
                $"Süre doldu: {timeoutCount}\n\n" +
                $"Aktif havuzda kalan: {PracticePoolStore.ActiveCount}";
        }

        if (newSessionButton != null)
            newSessionButton.gameObject.SetActive(PracticePoolStore.ActiveCount > 0);
    }

    void ShowEmptyPoolMessage()
    {
        SetPanelState(showQuestion: false, showEmpty: true, showResult: false);
        if (emptyPoolText == null) return;

        emptyPoolText.text = PracticePoolStore.HasEncounteredContent
            ? "Aktif tekrar havuzunu tamamladın."
            : "Pratiğe başlamak için Öğrenme bölümünde ilerle.";
    }

    void SetPanelState(bool showQuestion, bool showEmpty, bool showResult)
    {
        if (questionPanel != null) questionPanel.SetActive(showQuestion);
        if (emptyPoolPanel != null) emptyPoolPanel.SetActive(showEmpty);
        if (resultPanel != null) resultPanel.SetActive(showResult);
    }

    void SetAnswersInteractable(bool value)
    {
        foreach (Button button in answerButtons)
            if (button != null && button.gameObject.activeSelf)
                button.interactable = value;
    }

    void HighlightCorrectAnswer(string correctAnswer)
    {
        for (int i = 0; i < answerButtons.Count && i < currentAnswers.Count; i++)
        {
            if (string.Equals(currentAnswers[i], correctAnswer, StringComparison.OrdinalIgnoreCase))
                SetButtonColor(answerButtons[i], correctAnswerColor);
        }
    }

    void StopQuestionTimer()
    {
        if (timerRoutine == null) return;
        StopCoroutine(timerRoutine);
        timerRoutine = null;
    }

    void StopNextTapWait()
    {
        if (nextTapRoutine == null) return;
        StopCoroutine(nextTapRoutine);
        nextTapRoutine = null;
    }

    void AddExitListener(Button button)
    {
        if (button != null) button.onClick.AddListener(ExitPractice);
    }

    void LoadFallbackMainMenu()
    {
        // Eski sahnelerde Inspector'da hâlâ "MainScene" yazıyor olabilir.
        // Güncel ortak menü sahnesi varsa onu önceliklendiririz.
        if (Application.CanStreamedLevelBeLoaded(SceneNavigation.MainMenuSceneName))
        {
            SceneNavigation.TryLoadMainMenu();
            return;
        }

        if (!string.IsNullOrWhiteSpace(mainMenuSceneName) &&
            Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
            return;
        }

        Debug.LogError(
            "[Practice] Ana menü sahnesi Build Profiles içindeki Scene List'te bulunamadı."
        );
    }

    void UpdateTimerText(float seconds)
    {
        if (timerText != null) timerText.text = $"{Mathf.CeilToInt(seconds)} sn";
    }

    static void SetButtonText(Button button, string value)
    {
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text == null) return;

        text.text = value;
        // Her kelime için elle kutu büyütmek yerine metin mevcut buton alanına
        // sığar: önce satıra böler, gerekirse okunabilir alt sınıra kadar küçülür.
        text.textWrappingMode = TextWrappingModes.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = Mathf.Max(22f, text.fontSize);
        text.overflowMode = TextOverflowModes.Ellipsis;
    }

    static void SetButtonColor(Button button, Color color)
    {
        Image image = button != null ? button.GetComponent<Image>() : null;
        if (image != null) image.color = color;
    }

    static void Shuffle<T>(IList<T> values)
    {
        for (int i = values.Count - 1; i > 0; i--)
        {
            int index = UnityEngine.Random.Range(0, i + 1);
            (values[i], values[index]) = (values[index], values[i]);
        }
    }
}
