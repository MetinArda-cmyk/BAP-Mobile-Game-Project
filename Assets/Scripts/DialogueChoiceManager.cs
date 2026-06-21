using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

/// <summary>
/// Diyalog seçme mini oyununun ana yöneticisi.
///
/// Hierarchy:
/// Canvas > SafeArea > ScreenPanel    ← bu script buraya
///   ├── CharacterLayer
///   │    ├── WaiterCharacter         (Image - sol taraf)
///   │    └── JamesCharacter          (Image - sağ taraf)
///   ├── DialoguePanel
///   │    ├── SpeakerNameText         (TMP)
///   │    ├── DialogueText            (TMP)
///   │    └── ContinueHint            (TMP)
///   ├── BlankSentencePanel
///   │    └── BlankSentenceText       (TMP - "I'd like ___, please.")
///   ├── ChoicePanel
///   │    ├── ChoiceButton_A          (ChoiceButtonController)
///   │    ├── ChoiceButton_B
///   │    └── ChoiceButton_C
///   ├── FeedbackPanel
///   │    ├── FeedbackText            (TMP)
///   │    └── ContinueButton          (Button)
///   ├── CompletionPanel
///   └── BackButton
/// </summary>
public class DialogueChoiceManager : MonoBehaviour
{
    [Header("Ders")]
    [SerializeField] string lessonJsonFile = "DialogueLessons/cafe_dialogue_01";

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

    [Header("Boşluk Cümle")]
    [SerializeField] GameObject blankSentencePanel;
    [SerializeField] TextMeshProUGUI blankSentenceText;

    [Header("Seçenekler")]
    [SerializeField] GameObject choicePanel;
    [SerializeField] List<ChoiceButtonController> choiceButtons;

    [Header("Feedback")]
    [SerializeField] GameObject feedbackPanel;
    [SerializeField] TextMeshProUGUI feedbackText;
    [SerializeField] Button continueButton;

    [Header("Bölüm Sonu")]
    [SerializeField] GameObject completionPanel;
    [SerializeField] TextMeshProUGUI completionText;
    [SerializeField] Button backButton;
    [SerializeField] Button completionBackButton;

    [Header("Animasyon")]
    [SerializeField] float typewriterSpeed = 0.04f;
    [SerializeField] float slideInDuration = 0.4f;

    DialogueChoiceData lessonData;
    AudioSource audioSource;
    bool waitingForTap = false;
    bool waitingForContinue = false;

    Vector3 waiterOnscreen, waiterOffscreen;
    Vector3 jamesOnscreen, jamesOffscreen;

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();

        if (waiterTransform != null)
        {
            waiterOnscreen = waiterTransform.localPosition;
            waiterOffscreen = waiterOnscreen + new Vector3(-Screen.width * 0.6f, 0f, 0f);
            waiterTransform.localPosition = waiterOffscreen;
        }
        if (jamesTransform != null)
        {
            jamesOnscreen = jamesTransform.localPosition;
            jamesOffscreen = jamesOnscreen + new Vector3(Screen.width * 0.6f, 0f, 0f);
            jamesTransform.localPosition = jamesOffscreen;
        }

        HideAll();
    }

    void Start()
    {
        if (backButton) backButton.onClick.AddListener(OnBackPressed);
        if (completionBackButton) completionBackButton.onClick.AddListener(OnBackPressed);
        if (continueButton) continueButton.onClick.AddListener(OnContinuePressed);
        StartCoroutine(RunLesson());
    }

    void HideAll()
    {
        if (dialoguePanel) dialoguePanel.SetActive(false);
        if (blankSentencePanel) blankSentencePanel.SetActive(false);
        if (choicePanel) choicePanel.SetActive(false);
        if (feedbackPanel) feedbackPanel.SetActive(false);
        if (completionPanel) completionPanel.SetActive(false);
    }

    // ─── Ana Akış 

    IEnumerator RunLesson()
    {
        lessonData = LoadLesson(lessonJsonFile);
        if (lessonData == null) yield break;

        yield return StartCoroutine(SlideIn(waiterTransform, waiterOffscreen, waiterOnscreen));
        yield return StartCoroutine(SlideIn(jamesTransform, jamesOffscreen, jamesOnscreen));

        foreach (var exchange in lessonData.exchanges)
        {
            foreach (var turn in exchange.turns)
            {
                yield return StartCoroutine(ShowDialogueTurn(turn));
                yield return StartCoroutine(WaitForTap());
            }

            if (exchange.question != null)
                yield return StartCoroutine(ShowQuestion(exchange.question));
        }

        yield return StartCoroutine(ShowCompletion());
    }

    // ─── Diyalog Turu 

    IEnumerator ShowDialogueTurn(DialogueTurn turn)
    {
        if (dialoguePanel) dialoguePanel.SetActive(true);
        if (continueHint) continueHint.SetActive(false);

        bool isWaiter = turn.speaker.ToLower() == "waiter";
        HighlightSpeaker(isWaiter);

        if (speakerNameText)
            speakerNameText.text = isWaiter ? "Garson" : "James";

        if (!string.IsNullOrEmpty(turn.audioFile))
        {
            AudioClip clip = Resources.Load<AudioClip>($"Audio/Dialogue/{turn.audioFile}");
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        yield return StartCoroutine(TypewriterEffect(turn.text));
        if (continueHint) continueHint.SetActive(true);
    }

    void HighlightSpeaker(bool waiterSpeaking)
    {
        if (waiterImage) waiterImage.color = waiterSpeaking ? Color.white : new Color(0.6f, 0.6f, 0.6f);
        if (jamesImage) jamesImage.color = waiterSpeaking ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
    }

    // ─── Soru 

    IEnumerator ShowQuestion(ChoiceQuestion question)
    {
        if (dialoguePanel) dialoguePanel.SetActive(false);
        if (blankSentencePanel) blankSentencePanel.SetActive(true);
        if (blankSentenceText) blankSentenceText.text = question.blankSentence;
        if (choicePanel) choicePanel.SetActive(true);

        for (int i = 0; i < choiceButtons.Count; i++)
        {
            if (i < question.options.Count)
            {
                choiceButtons[i].gameObject.SetActive(true);
                int idx = i;
                choiceButtons[i].Setup(question.options[i], (selectedId) =>
                    StartCoroutine(HandleChoice(selectedId, question)));
            }
            else
            {
                choiceButtons[i].gameObject.SetActive(false);
            }
        }

        waitingForContinue = true;
        yield return new WaitUntil(() => !waitingForContinue);
    }

    IEnumerator HandleChoice(string selectedId, ChoiceQuestion question)
    {
        foreach (var btn in choiceButtons) btn.SetDisabled();

        bool isCorrect = selectedId == question.correctAnswerId.Trim();

        for (int i = 0; i < choiceButtons.Count; i++)
        {
            if (i < question.options.Count &&
                question.options[i].optionId.Trim() == selectedId)
            {
                if (isCorrect) choiceButtons[i].SetCorrect();
                else choiceButtons[i].SetWrong();
            }
        }

        yield return new WaitForSeconds(0.8f);

        if (feedbackPanel) feedbackPanel.SetActive(true);
        if (feedbackText)
        {
            if (isCorrect)
            {
                feedbackText.text = "✓ Doğru!";
                feedbackText.color = new Color(0.2f, 0.8f, 0.2f);

                if (blankSentenceText)
                    blankSentenceText.text = question.blankSentence.Replace(
                        "___",
                        $"<color=#4CAF50><b>{GetOptionText(question, selectedId)}</b></color>"
                    );

                PlayerWordProgress.Instance?.RecordCorrect(selectedId);
            }
            else
            {
                feedbackText.text = $"✗ {question.explanation}";
                feedbackText.color = new Color(0.9f, 0.3f, 0.3f);
                PlayerWordProgress.Instance?.RecordWrong(selectedId);
            }
        }

        waitingForContinue = true;
        yield return new WaitUntil(() => !waitingForContinue);

        if (feedbackPanel) feedbackPanel.SetActive(false);

        if (!isCorrect)
        {
            // Butonları sıfırla, tekrar dene
            foreach (var btn in choiceButtons) btn.SetNormal();
            if (choicePanel) choicePanel.SetActive(true);
            foreach (var btn in choiceButtons) btn.ReEnable();

            waitingForContinue = true;
            yield return new WaitUntil(() => !waitingForContinue);
        }
        else
        {
            if (blankSentencePanel) blankSentencePanel.SetActive(false);
            if (choicePanel) choicePanel.SetActive(false);
            waitingForContinue = false;
        }
    }

    string GetOptionText(ChoiceQuestion question, string optionId)
    {
        foreach (var opt in question.options)
            if (opt.optionId.Trim() == optionId) return opt.text;
        return "";
    }

    void OnContinuePressed() => waitingForContinue = false;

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
        bool tapped = false;
        while (!tapped)
        {
            if (Input.GetMouseButtonDown(0)) tapped = true;
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
                tapped = true;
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
        yield return new WaitForSeconds(0.5f);

        if (completionText)
            completionText.text = $"{lessonData.exchanges.Count} diyalog tamamlandı!";

        if (completionPanel)
        {
            completionPanel.SetActive(true);
            CanvasGroup cg = completionPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = completionPanel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            float elapsed = 0f;
            while (elapsed < 0.4f)
            {
                elapsed += Time.deltaTime;
                cg.alpha = Mathf.Lerp(0f, 1f, elapsed / 0.4f);
                yield return null;
            }
            cg.alpha = 1f;
        }

        PlayerWordProgress.Instance?.SaveProgress();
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

        // Trim uygula
        foreach (var ex in data.exchanges)
        {
            foreach (var turn in ex.turns)
                turn.text = turn.text?.Trim();

            if (ex.question != null)
            {
                ex.question.correctAnswerId = ex.question.correctAnswerId?.Trim();
                foreach (var opt in ex.question.options)
                    opt.optionId = opt.optionId?.Trim();
            }
        }

        return data;
    }

    void OnBackPressed()
    {
        PlayerWordProgress.Instance?.SaveProgress();
        SceneManager.LoadScene("MainScene");
    }
}