using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class DialogueChoiceManager : MonoBehaviour
{
    [Header("Ders")]
    [SerializeField] string lessonJsonFile = "DialogueLessons/cafe_dialogue_01";
    [SerializeField] bool runLessonOnStart = true;

    [Header("Karakterler")]
    [SerializeField] RectTransform waiterTransform;
    [SerializeField] RectTransform jamesTransform;
    [SerializeField] Image waiterImage;
    [SerializeField] Image jamesImage;

    [Header("Diyalog UI")]
    [SerializeField] GameObject dialoguePanel;
    [SerializeField] TextMeshProUGUI speakerNameText;
    [SerializeField] TextMeshProUGUI dialogueText;
    [SerializeField] GameObject continueHint;
    [Tooltip("Açık olduğunda yalnızca dokunma ipucu görünür. Diyalog her durumda ekrana dokunarak ilerler.")]
    [SerializeField] bool showTapHint = false;

    [Header("Boşluk Cümle")]
    [SerializeField] GameObject blankSentencePanel;
    [SerializeField] TextMeshProUGUI blankSentenceText;

    [Header("Seçenekler")]
    [SerializeField] GameObject choicePanel;
    [SerializeField] List<ChoiceButtonController> choiceButtons;

    [Header("Feedback")]
    [SerializeField] GameObject feedbackPanel;
    [SerializeField] TextMeshProUGUI feedbackText;
    [Tooltip("Eski sahne atamasını korur; yeni akışta otomatik gizlenir.")]
    [FormerlySerializedAs("continueButton")]
    [SerializeField] Button legacyContinueButton;

    [Header("Doğru / Yanlış Rozeti")]
    [SerializeField] Image feedbackBadgeImage;
    [SerializeField] Sprite correctBadgeSprite;
    [SerializeField] Sprite wrongBadgeSprite;
    [SerializeField] Vector2 feedbackBadgePosition = new Vector2(0f, -175f);
    [SerializeField] Vector2 feedbackBadgeSize = new Vector2(310f, 310f);

    const string CorrectBadgeResourcePath = "Button Images/Feedback/feedback_dogru";
    const string WrongBadgeResourcePath = "Button Images/Feedback/feedback_yanlis";

    [Header("Bölüm Sonu")]
    [SerializeField] GameObject completionPanel;
    [SerializeField] TextMeshProUGUI completionText;
    [SerializeField] Button completionBackButton;
    bool lastAnswerCorrect = false;

    [Header("Sabit Butonlar")]
    [SerializeField] Button backButton; // Her zaman görünür kalır

    [Header("Animasyon")]
    [SerializeField] float typewriterSpeed = 0.04f;
    [SerializeField] float slideInDuration = 0.4f;

    [Header("Karakter Davranışı")]
    [Tooltip("Kapalıysa karakterler ekran dışından kayarak girmez; Inspector'daki konumlarında kalır.")]
    [SerializeField] bool animateCharacterEntrance = true;
    [Tooltip("Kapalıysa konuşmayan karakter solgunlaştırılmaz.")]
    [SerializeField] bool dimInactiveSpeaker = true;

    DialogueChoiceData lessonData;
    AudioSource audioSource;

    Vector3 waiterOnscreen, waiterOffscreen;
    Vector3 jamesOnscreen, jamesOffscreen;

    // Bekleme state'leri — her biri bağımsız
    bool tapReceived = false;
    bool choiceMade = false;
    string lastChoiceId = "";
    DialogueTurn lastShownTurn;
    string activeBlankTemplate = "";
    bool activeQuestionFillsDialogueBlank = false;

    void Awake()
    {
        // Eski "devam" butonu artık gerekmez: diyalog ve geri bildirim
        // ekranda herhangi bir yere dokunularak ilerler.
        if (legacyContinueButton) legacyContinueButton.gameObject.SetActive(false);

        audioSource = gameObject.AddComponent<AudioSource>();
        LoadFeedbackBadgeSprites();

        if (waiterTransform != null)
        {
            waiterOnscreen = waiterTransform.localPosition;
            waiterOffscreen = waiterOnscreen + new Vector3(-Screen.width * 0.6f, 0f, 0f);
            if (animateCharacterEntrance)
                waiterTransform.localPosition = waiterOffscreen;
        }
        if (jamesTransform != null)
        {
            jamesOnscreen = jamesTransform.localPosition;
            jamesOffscreen = jamesOnscreen + new Vector3(Screen.width * 0.6f, 0f, 0f);
            if (animateCharacterEntrance)
                jamesTransform.localPosition = jamesOffscreen;
        }

        HideGameUI();
    }

    void Start()
    {
        if (runLessonOnStart)
        {
            if (backButton) backButton.onClick.AddListener(OnBackPressed);
            if (completionBackButton) completionBackButton.onClick.AddListener(OnBackPressed);
            StartCoroutine(RunLesson());
        }
    }

    void HideGameUI()
    {
        if (dialoguePanel) dialoguePanel.SetActive(false);
        if (blankSentencePanel) blankSentencePanel.SetActive(false);
        if (choicePanel) choicePanel.SetActive(false);
        if (feedbackPanel) feedbackPanel.SetActive(false);
        if (completionPanel) completionPanel.SetActive(false);
        HideFeedbackBadge();
    }

    public void SetDialogueVisualsVisible(bool visible)
    {
        GameObject container = GetDialogueContainer();
        if (container != null)
            container.SetActive(visible);
        if (!visible)
            HideFeedbackBadge();
    }

    GameObject GetDialogueContainer()
    {
        if (speakerNameText != null && speakerNameText.transform.parent != null)
            return speakerNameText.transform.parent.gameObject;
        if (dialogueText != null && dialogueText.transform.parent != null)
            return dialogueText.transform.parent.gameObject;
        return dialoguePanel;
    }

    // ─── Ana Akış 

    IEnumerator RunLesson()
    {
        lessonData = LoadLesson(lessonJsonFile);
        if (lessonData == null) yield break;

        SetDialogueVisualsVisible(true);

        if (animateCharacterEntrance)
        {
            yield return StartCoroutine(SlideIn(waiterTransform, waiterOffscreen, waiterOnscreen));
            yield return StartCoroutine(SlideIn(jamesTransform, jamesOffscreen, jamesOnscreen));
        }

        foreach (var exchange in lessonData.exchanges)
        {
            yield return StartCoroutine(PlayExchange(exchange));
        }

        Debug.Log("[DialogueChoiceManager] Tüm exchangeler bitti, completion açılıyor.");
        yield return StartCoroutine(ShowCompletion());
    }

    /// <summary>
    /// Tek bir diyalog adımını oynatır. Airport gibi birden fazla mekaniği
    /// aynı akışta kullanan ders yöneticileri bu metodu çağırabilir.
    /// </summary>
    public IEnumerator PlayExchange(DialogueExchange exchange)
    {
        if (exchange == null) yield break;

        SetDialogueVisualsVisible(true);
        lastShownTurn = null;
        activeBlankTemplate = "";
        activeQuestionFillsDialogueBlank = false;

        if (exchange.turns != null)
        {
            foreach (var turn in exchange.turns)
            {
                yield return StartCoroutine(ShowDialogueTurn(turn));
                yield return StartCoroutine(WaitForTap());
                if (dialoguePanel) dialoguePanel.SetActive(false);
            }
        }

        // JsonUtility can create an empty question object for a dialogue-only exchange.
        // Finish its dialogue normally, then return to the sequenced lesson manager.
        if (exchange.question == null ||
            string.IsNullOrWhiteSpace(exchange.question.correctAnswerId) ||
            exchange.question.options == null ||
            exchange.question.options.Count == 0)
            yield break;

        bool questionSolved = false;
        while (!questionSolved)
        {
            yield return StartCoroutine(ShowQuestion(exchange.question));
            yield return StartCoroutine(ShowFeedback(exchange.question));
            questionSolved = lastAnswerCorrect;
        }

        if (blankSentencePanel) blankSentencePanel.SetActive(false);
        if (choicePanel) choicePanel.SetActive(false);
        if (feedbackPanel) feedbackPanel.SetActive(false);
        HideFeedbackBadge();
    }

    // ─── Diyalog Turu 

    IEnumerator ShowDialogueTurn(DialogueTurn turn)
    {
        lastShownTurn = turn;
        if (dialoguePanel) dialoguePanel.SetActive(true);
        if (continueHint) continueHint.SetActive(false);

        bool isNpc = !string.Equals(turn.speaker, "james", System.StringComparison.OrdinalIgnoreCase);
        HighlightSpeaker(isNpc);
        if (speakerNameText) speakerNameText.text = GetSpeakerDisplayName(turn.speaker);

        if (!string.IsNullOrEmpty(turn.audioFile))
        {
            AudioClip clip = Resources.Load<AudioClip>($"Audio/Dialogue/{turn.audioFile}");
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        yield return StartCoroutine(TypewriterEffect(turn.text));
        if (continueHint) continueHint.SetActive(showTapHint);
    }

    void HighlightSpeaker(bool waiterSpeaking)
    {
        if (!dimInactiveSpeaker)
        {
            if (waiterImage) waiterImage.color = Color.white;
            if (jamesImage) jamesImage.color = Color.white;
            return;
        }

        if (waiterImage) waiterImage.color = waiterSpeaking ? Color.white : new Color(0.6f, 0.6f, 0.6f);
        if (jamesImage) jamesImage.color = waiterSpeaking ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
    }

    string GetSpeakerDisplayName(string speaker)
    {
        if (string.Equals(speaker, "waiter", System.StringComparison.OrdinalIgnoreCase)) return "Garson";
        if (string.Equals(speaker, "james", System.StringComparison.OrdinalIgnoreCase)) return "James";
        return string.IsNullOrWhiteSpace(speaker) ? "" : speaker.Trim();
    }

    void ApplySpeakerPrefixToDialogueHeader(string speakerPrefix)
    {
        if (string.IsNullOrWhiteSpace(speakerPrefix)) return;

        bool isNpc = !string.Equals(speakerPrefix.Trim(), "james", System.StringComparison.OrdinalIgnoreCase);
        HighlightSpeaker(isNpc);

        if (speakerNameText == null) return;
        string display = GetSpeakerDisplayName(speakerPrefix);
        string current = speakerNameText.text ?? "";
        int tagIdx = current.IndexOf("<pos=", System.StringComparison.OrdinalIgnoreCase);
        if (tagIdx >= 0)
            speakerNameText.text = display + current.Substring(tagIdx);
        else
            speakerNameText.text = display;
    }

    // ─── Soru Göster

    IEnumerator ShowQuestion(ChoiceQuestion question)
    {
        // JSON'da contentId varsa bu soru öğrenme içeriği olarak pratik
        // havuzuna kaydedilir. Eski JSON'larda alan boş olabileceği için
        // optionId'yi içerik kimliği olarak kullanmıyoruz.
        string contentId = question.contentId?.Trim();
        if (!string.IsNullOrEmpty(contentId))
            LearningContentTracker.RecordEncounter(
                contentId,
                $"DialogueChoice_{lessonData?.lessonId}",
                BuildPracticeDefinition(question)
            );

        bool hasBlankInQuestion = !string.IsNullOrWhiteSpace(question.blankSentence) &&
                                  Regex.IsMatch(question.blankSentence, @"_{2,}");
        bool hasBlankInLastTurn = lastShownTurn != null &&
                                  !string.IsNullOrWhiteSpace(lastShownTurn.text) &&
                                  Regex.IsMatch(lastShownTurn.text, @"_{2,}");

        activeQuestionFillsDialogueBlank = hasBlankInQuestion || hasBlankInLastTurn;
        activeBlankTemplate = "";

        if (activeQuestionFillsDialogueBlank)
        {
            // Üstteki beyaz soru kutusunu tamamen gizle; cümle yalnızca alttaki diyalog alanında dursun.
            if (blankSentencePanel) blankSentencePanel.SetActive(false);
            SetDialogueVisualsVisible(true);

            if (hasBlankInLastTurn)
            {
                activeBlankTemplate = lastShownTurn.text;
            }
            else if (hasBlankInQuestion)
            {
                string rawBlank = question.blankSentence.Trim();
                Match speakerPrefixMatch = Regex.Match(rawBlank, @"^([A-Za-zÇĞİÖŞÜçğıöşü]+):\s*(.+)$");
                if (speakerPrefixMatch.Success)
                {
                    ApplySpeakerPrefixToDialogueHeader(speakerPrefixMatch.Groups[1].Value);
                    rawBlank = speakerPrefixMatch.Groups[2].Value;
                }
                activeBlankTemplate = Regex.Replace(rawBlank, @"_{2,}", "_____");
            }

            if (dialogueText != null && !string.IsNullOrEmpty(activeBlankTemplate))
                dialogueText.text = activeBlankTemplate;
        }
        else
        {
            string strippedPrompt = Regex.Replace(question.blankSentence ?? "", @"^[^:\n]+:\s*", "").Trim();
            bool isDuplicateOfLastTurn = lastShownTurn != null &&
                                         !string.IsNullOrWhiteSpace(lastShownTurn.text) &&
                                         string.Equals(strippedPrompt, lastShownTurn.text.Trim(), System.StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(question.blankSentence) || isDuplicateOfLastTurn)
            {
                if (blankSentencePanel) blankSentencePanel.SetActive(false);
            }
            else
            {
                if (blankSentencePanel)
                {
                    blankSentencePanel.SetActive(true);
                    blankSentencePanel.transform.SetAsLastSibling();
                }
                if (blankSentenceText) blankSentenceText.text = question.blankSentence;
            }
        }

        if (choicePanel)
        {
            choicePanel.SetActive(true);
            choicePanel.transform.SetAsLastSibling();
        }
        if (backButton != null)
            backButton.transform.SetAsLastSibling();

        // Butonları hazırla
        for (int i = 0; i < choiceButtons.Count; i++)
        {
            if (i < question.options.Count)
            {
                choiceButtons[i].gameObject.SetActive(true);
                choiceButtons[i].Setup(question.options[i], (selectedId) =>
                {
                    lastChoiceId = selectedId;
                    choiceMade = true;
                });
            }
            else
            {
                choiceButtons[i].gameObject.SetActive(false);
            }
        }

        // Seçim bekleniyor
        choiceMade = false;
        lastChoiceId = "";
        yield return new WaitUntil(() => choiceMade);
        // Butonları pasif et
        foreach (var btn in choiceButtons) btn.SetDisabled();
    }

    // ─── Feedback Göster

    IEnumerator ShowFeedback(ChoiceQuestion question)
    {
        bool isCorrect = lastChoiceId.Trim() == question.correctAnswerId.Trim();
        lastAnswerCorrect = isCorrect;
        RecordDialogueLearningResult(question, isCorrect);

        // Seçilen butonu renklendir
        for (int i = 0; i < choiceButtons.Count; i++)
        {
            if (i < question.options.Count &&
                question.options[i].optionId.Trim() == lastChoiceId.Trim())
            {
                if (isCorrect) choiceButtons[i].SetCorrect();
                else choiceButtons[i].SetWrong();
            }
        }

        // Karakterlerin ortasında "doğru" / "yanlış" rozetini göster
        ShowFeedbackBadge(isCorrect);

        if (isCorrect)
        {
            if (feedbackPanel) feedbackPanel.SetActive(false);
            string chosenOptionText = GetOptionText(question, lastChoiceId);

            if (activeQuestionFillsDialogueBlank && dialogueText != null && !string.IsNullOrEmpty(activeBlankTemplate))
            {
                dialogueText.text = Regex.Replace(
                    activeBlankTemplate,
                    @"_{2,}",
                    $"<color=#4CAF50><b>{chosenOptionText}</b></color>"
                );
            }
            else if (blankSentencePanel != null && blankSentencePanel.activeSelf && blankSentenceText != null && !string.IsNullOrEmpty(question.blankSentence))
            {
                blankSentenceText.text = Regex.Replace(
                    question.blankSentence,
                    @"_{2,}",
                    $"<color=#4CAF50><b>{chosenOptionText}</b></color>"
                );
            }
        }
        else
        {
            // Yanlış cevabı öğreten açıklama her zaman karakterlerin önünde görünür
            if (feedbackPanel)
            {
                PositionAndBringFeedbackPanelToFront();
                feedbackPanel.SetActive(true);
            }
            if (feedbackText)
            {
                string explanation = string.IsNullOrWhiteSpace(question.explanation)
                    ? "Tekrar deneyelim."
                    : question.explanation.Trim();
                feedbackText.color = new Color(0.96f, 0.94f, 0.90f, 1f);
                feedbackText.text = $"<color=#FF6B6B><b>Yanlış!</b></color> {explanation}";
            }
        }

        if (feedbackBadgeImage != null)
            feedbackBadgeImage.transform.SetAsLastSibling();
        if (backButton != null)
            backButton.transform.SetAsLastSibling();

        yield return new WaitForSeconds(0.35f);

        // Geri bildirim de diyalog gibi ekranda herhangi bir yere dokununca kapanır.
        yield return StartCoroutine(WaitForTap());
        if (feedbackPanel) feedbackPanel.SetActive(false);
        HideFeedbackBadge();

        if (!isCorrect)
        {
            // Butonları sıfırla, tekrar dene.
            foreach (var btn in choiceButtons) btn.ReEnable();
        }
    }

    void LoadFeedbackBadgeSprites()
    {
        if (correctBadgeSprite == null)
            correctBadgeSprite = LoadSpriteWithFallback(CorrectBadgeResourcePath);
        if (wrongBadgeSprite == null)
            wrongBadgeSprite = LoadSpriteWithFallback(WrongBadgeResourcePath);
    }

    static Sprite LoadSpriteWithFallback(string resourcePath)
    {
        Sprite sp = Resources.Load<Sprite>(resourcePath);
        if (sp != null) return sp;

        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);

        return null;
    }

    void EnsureFeedbackBadge()
    {
        if (feedbackBadgeImage != null) return;

        Transform parent = feedbackPanel != null && feedbackPanel.transform.parent != null
            ? feedbackPanel.transform.parent
            : (choicePanel != null && choicePanel.transform.parent != null ? choicePanel.transform.parent : transform);

        GameObject go = new GameObject("FeedbackBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = feedbackBadgePosition;
        rt.sizeDelta = feedbackBadgeSize;

        feedbackBadgeImage = go.GetComponent<Image>();
        feedbackBadgeImage.raycastTarget = false;
        feedbackBadgeImage.preserveAspect = true;
        go.SetActive(false);
    }

    void ShowFeedbackBadge(bool isCorrect)
    {
        LoadFeedbackBadgeSprites();
        EnsureFeedbackBadge();
        if (feedbackBadgeImage == null) return;

        Sprite badge = isCorrect ? correctBadgeSprite : wrongBadgeSprite;
        if (badge == null) return;

        feedbackBadgeImage.sprite = badge;
        feedbackBadgeImage.gameObject.SetActive(true);
        feedbackBadgeImage.transform.SetAsLastSibling();
        StartCoroutine(AnimateBadgePop(feedbackBadgeImage.rectTransform));
    }

    void HideFeedbackBadge()
    {
        if (feedbackBadgeImage != null)
            feedbackBadgeImage.gameObject.SetActive(false);
    }

    IEnumerator AnimateBadgePop(RectTransform badgeTransform)
    {
        if (badgeTransform == null) yield break;

        float elapsed = 0f;
        const float upDuration = 0.14f;
        while (elapsed < upDuration)
        {
            if (badgeTransform == null || !badgeTransform.gameObject.activeInHierarchy) yield break;
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(0.55f, 1.08f, Mathf.SmoothStep(0f, 1f, elapsed / upDuration));
            badgeTransform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        elapsed = 0f;
        const float settleDuration = 0.08f;
        while (elapsed < settleDuration)
        {
            if (badgeTransform == null || !badgeTransform.gameObject.activeInHierarchy) yield break;
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.08f, 1f, elapsed / settleDuration);
            badgeTransform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        if (badgeTransform != null)
            badgeTransform.localScale = Vector3.one;
    }

    void PositionAndBringFeedbackPanelToFront()
    {
        if (feedbackPanel == null) return;

        RectTransform rt = feedbackPanel.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 40f);
            rt.sizeDelta = new Vector2(-48f, 340f);
        }

        feedbackPanel.transform.SetAsLastSibling();
    }

    string GetOptionText(ChoiceQuestion question, string optionId)
    {
        foreach (var opt in question.options)
            if (opt.optionId.Trim() == optionId.Trim()) return opt.text;
        return "";
    }

    void RecordDialogueLearningResult(ChoiceQuestion question, bool wasCorrect)
    {
        string contentId = question.contentId?.Trim();
        if (string.IsNullOrEmpty(contentId)) return;

        string context = $"DialogueChoice_{lessonData?.lessonId}";
        if (wasCorrect)
            LearningContentTracker.RecordLearningCorrect(contentId, context);
        else
            LearningContentTracker.RecordLearningWrong(contentId, context, BuildPracticeDefinition(question));
    }

    PracticeContentDefinition BuildPracticeDefinition(ChoiceQuestion question)
    {
        string correctAnswer = string.IsNullOrWhiteSpace(question.practiceCorrectAnswer)
            ? GetOptionText(question, question.correctAnswerId)
            : question.practiceCorrectAnswer;

        List<string> distractors = question.practiceDistractorAnswers != null && question.practiceDistractorAnswers.Count > 0
            ? new List<string>(question.practiceDistractorAnswers)
            : new List<string>();

        if (distractors.Count == 0 && question.options != null)
        {
            foreach (ChoiceOption option in question.options)
                if (!string.Equals(option.optionId?.Trim(), question.correctAnswerId?.Trim(), System.StringComparison.OrdinalIgnoreCase))
                    distractors.Add(option.text);
        }

        return new PracticeContentDefinition
        {
            contentId = question.contentId,
            prompt = string.IsNullOrWhiteSpace(question.practicePrompt)
                ? question.blankSentence
                : question.practicePrompt,
            correctAnswer = correctAnswer,
            distractorAnswers = distractors
        };
    }

    // ─── Typewriter 

    IEnumerator TypewriterEffect(string text)
    {
        if (dialogueText == null) yield break;
        dialogueText.text = "";
        foreach (char c in text)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(typewriterSpeed);
        }
    }

    // ─── Tap Bekleme 

    IEnumerator WaitForTap()
    {
        tapReceived = false;
        while (!tapReceived)
        {
            if (Input.GetMouseButtonDown(0)) tapReceived = true;
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
                tapReceived = true;
            yield return null;
        }
        yield return new WaitForSeconds(0.1f);
    }

    // ─── Karakter Animasyonu 

    IEnumerator SlideIn(RectTransform rt, Vector3 from, Vector3 to)
    {
        if (rt == null) yield break;
        float elapsed = 0f;
        while (elapsed < slideInDuration)
        {
            elapsed += Time.deltaTime;
            rt.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, elapsed / slideInDuration));
            yield return null;
        }
        rt.localPosition = to;
    }

    // ─── Bölüm Sonu 

    IEnumerator ShowCompletion()
    {
        if (completionText)
            completionText.text = $"{lessonData.exchanges.Count} diyalog tamamlandı!";

        if (!completionPanel)
        {
            Debug.LogError("[DialogueChoiceManager] Completion Panel Inspector'da atanmamış.");
            yield break;
        }

        // Paneli hemen görünür yap ve diğer UI elemanlarının üstüne taşı.
        completionPanel.SetActive(true);
        completionPanel.transform.SetAsLastSibling();

        CanvasGroup cg = completionPanel.GetComponent<CanvasGroup>();
        if (cg == null) cg = completionPanel.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = true;
        cg.blocksRaycasts = true;

        float elapsed = 0f;
        const float fadeDuration = 0.4f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            yield return null;
        }
        cg.alpha = 1f;

        PlayerWordProgress.Instance?.SaveProgress();
        StoryProgress.CompleteActiveLevel();
        Debug.Log("[DialogueChoiceManager] Bölüm tamamlandı!");
    }

    // ─── JSON Yükleme 

    DialogueChoiceData LoadLesson(string path)
    {
        TextAsset json = Resources.Load<TextAsset>(path);
        if (json == null)
        {
            Debug.LogError($"[DialogueChoiceManager] JSON bulunamadı: Resources/{path}");
            return null;
        }

        var data = JsonUtility.FromJson<DialogueChoiceData>(json.text);
        if (data == null || data.exchanges == null)
        {
            Debug.LogError($"[DialogueChoiceManager] JSON verisi okunamadı: Resources/{path}");
            return null;
        }

        // Bazı Unity sürümlerinde iç içe JSON verisindeki bu alan boş kalabiliyor.
        // Doğru cevap kimliğini doğrudan kaynak JSON'dan doğrula.
        MatchCollection answerIdMatches = Regex.Matches(
            json.text,
            "\"correctAnswerId\"\\s*:\\s*\"(?<id>[^\"]+)\""
        );
        int questionIndex = 0;

        foreach (var ex in data.exchanges)
        {
            foreach (var turn in ex.turns)
                turn.text = turn.text?.Trim();

            if (ex.question != null)
            {
                if (string.IsNullOrWhiteSpace(ex.question.correctAnswerId) &&
                    questionIndex < answerIdMatches.Count)
                {
                    ex.question.correctAnswerId = answerIdMatches[questionIndex].Groups["id"].Value;
                }

                if (string.IsNullOrWhiteSpace(ex.question.correctAnswerId))
                {
                    // Geçersiz soru verisi akışı kilitlemesin; bu exchange yalnızca diyalog olarak çalışır.
                    Debug.LogWarning($"[DialogueChoiceManager] Geçersiz soru atlandı: {ex.exchangeId}");
                    ex.question = null;
                    continue;
                }

                ex.question.correctAnswerId = ex.question.correctAnswerId?.Trim();
                ex.question.blankSentence = ex.question.blankSentence?.Trim();
                foreach (var opt in ex.question.options)
                {
                    opt.optionId = opt.optionId?.Trim();
                    opt.text = opt.text?.Trim();
                }

                questionIndex++;
            }
        }

        return data;
    }

    void OnBackPressed()
    {
        PlayerWordProgress.Instance?.SaveProgress();
        StoryProgress.CancelActiveLevel();
        SceneNavigation.TryLoadStoryLevelSelect();
    }
}
