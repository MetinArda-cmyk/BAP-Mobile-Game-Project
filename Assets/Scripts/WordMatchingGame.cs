using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// WordData/wordlist.json içindeki kelimeleri İngilizce-Türkçe eşleştirir.
/// Butonlar sahnede elle tasarlanır; bu sınıf yalnızca metinleri ve oyunun
/// çalışma durumunu yönetir.
/// </summary>
public class WordMatchingGame : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] GameObject matchingPanel;
    [SerializeField] TextMeshProUGUI instructionText;

    [Header("Butonlar")]
    [SerializeField] List<Button> englishButtons = new List<Button>();
    [SerializeField] List<Button> turkishButtons = new List<Button>();

    [Header("Renkler")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color selectedColor = new Color(1f, 0.9f, 0.35f);
    [SerializeField] Color correctColor = new Color(0.45f, 0.9f, 0.45f);
    [SerializeField] Color wrongColor = new Color(0.95f, 0.4f, 0.4f);
    [SerializeField] float wrongFeedbackDuration = 0.5f;

    [Header("VFX (Opsiyonel)")]
    [SerializeField] CorrectAnswerVFX correctAnswerVFX;

    [Header("Ses (Opsiyonel)")]
    [SerializeField] AudioClip correctSound;
    [SerializeField] AudioClip wrongSound;

    AudioSource audioSource;

    readonly Dictionary<Button, string> englishIds = new Dictionary<Button, string>();
    readonly Dictionary<Button, string> turkishIds = new Dictionary<Button, string>();
    readonly Dictionary<string, Button> englishById = new Dictionary<string, Button>();
    readonly Dictionary<string, Button> turkishById = new Dictionary<string, Button>();
    readonly Dictionary<string, PracticeContentDefinition> practiceDefinitions = new Dictionary<string, PracticeContentDefinition>();

    string selectedEnglishId;
    string selectedTurkishId;
    int matchedCount;
    int pairCount;
    bool roundComplete;
    bool resolvingPair;
    string currentContext;

    class ResolvedPair
    {
        public string id;
        public string english;
        public string turkish;
    }

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        if (matchingPanel != null) matchingPanel.SetActive(false);
    }

    public IEnumerator PlayRound(MatchingRound round, string context)
    {
        if (!PrepareRound(round, context)) yield break;

        while (!roundComplete)
            yield return null;

        if (correctAnswerVFX != null)
            yield return new WaitForSeconds(correctAnswerVFX.MaxEffectDuration);

        if (matchingPanel != null) matchingPanel.SetActive(false);
    }

    bool PrepareRound(MatchingRound round, string context)
    {
        bool hasWordIds = round != null && round.wordIds != null && round.wordIds.Count > 0;
        bool hasCustomPairs = round != null && round.customPairs != null && round.customPairs.Count > 0;
        if (round == null || (!hasWordIds && !hasCustomPairs))
        {
            Debug.LogError("[WordMatchingGame] Eşleştirme turu boş.");
            return false;
        }

        if (WordDataLoader.Instance == null)
        {
            Debug.LogError("[WordMatchingGame] WordDataLoader bulunamadı.");
            return false;
        }

        List<ResolvedPair> pairs = ResolvePairs(round);
        if (pairs == null || pairs.Count == 0) return false;

        pairCount = pairs.Count;
        if (englishButtons.Count < pairCount || turkishButtons.Count < pairCount)
        {
            Debug.LogError($"[WordMatchingGame] Bu tur için {pairCount} İngilizce ve {pairCount} Türkçe buton gerekli.");
            return false;
        }

        currentContext = context;
        practiceDefinitions.Clear();
        foreach (ResolvedPair pair in pairs)
        {
            PracticeContentDefinition definition = new PracticeContentDefinition
            {
                contentId = pair.id,
                prompt = $"{pair.english} kelimesinin anlamı nedir?",
                correctAnswer = pair.turkish
            };
            practiceDefinitions[pair.id] = definition;
            LearningContentTracker.RecordEncounter(pair.id, currentContext, definition);
        }

        roundComplete = false;
        resolvingPair = false;
        matchedCount = 0;
        selectedEnglishId = null;
        selectedTurkishId = null;
        englishIds.Clear();
        turkishIds.Clear();
        englishById.Clear();
        turkishById.Clear();

        if (matchingPanel != null) matchingPanel.SetActive(true);
        if (instructionText != null)
            instructionText.text = string.IsNullOrWhiteSpace(round.instruction)
                ? "Match the English words with their Turkish meanings."
                : round.instruction;

        List<ResolvedPair> englishOrder = new List<ResolvedPair>(pairs);
        List<ResolvedPair> turkishOrder = new List<ResolvedPair>(pairs);
        Shuffle(englishOrder);
        Shuffle(turkishOrder);

        SetupButtons(englishButtons, englishOrder, true);
        SetupButtons(turkishButtons, turkishOrder, false);
        SetUnusedButtonsInactive(englishButtons, pairCount);
        SetUnusedButtonsInactive(turkishButtons, pairCount);
        return true;
    }

    List<ResolvedPair> ResolvePairs(MatchingRound round)
    {
        List<ResolvedPair> pairs = new List<ResolvedPair>();

        if (round.wordIds != null)
        {
            foreach (int wordId in round.wordIds)
            {
                WordEntry word = WordDataLoader.Instance.GetWordById(wordId);
                if (word == null)
                {
                    Debug.LogError($"[WordMatchingGame] wordlist içinde kelime bulunamadı: {wordId}");
                    continue;
                }
                pairs.Add(new ResolvedPair { id = wordId.ToString(), english = word.english, turkish = word.turkishMeaning });
            }
        }

        if (round.customPairs != null)
        {
            foreach (MatchingPairOverride pair in round.customPairs)
            {
                if (pair == null || string.IsNullOrWhiteSpace(pair.pairId) ||
                    string.IsNullOrWhiteSpace(pair.english) || string.IsNullOrWhiteSpace(pair.turkish))
                {
                    Debug.LogError("[WordMatchingGame] Geçersiz özel eşleştirme çifti.");
                    continue;
                }
                pairs.Add(new ResolvedPair { id = pair.pairId, english = pair.english, turkish = pair.turkish });
            }
        }
        return pairs;
    }

    void SetupButtons(List<Button> buttons, List<ResolvedPair> pairs, bool isEnglish)
    {
        for (int i = 0; i < pairs.Count; i++)
        {
            Button button = buttons[i];
            ResolvedPair pair = pairs[i];
            button.gameObject.SetActive(true);
            button.interactable = true;
            SetButtonColor(button, normalColor);
            SetButtonText(button, isEnglish ? pair.english : pair.turkish);
            button.onClick.RemoveAllListeners();

            if (isEnglish)
            {
                englishIds[button] = pair.id;
                englishById[pair.id] = button;
                button.onClick.AddListener(() => SelectEnglish(pair.id));
            }
            else
            {
                turkishIds[button] = pair.id;
                turkishById[pair.id] = button;
                button.onClick.AddListener(() => SelectTurkish(pair.id));
            }
        }
    }

    void SetUnusedButtonsInactive(List<Button> buttons, int firstUnusedIndex)
    {
        for (int i = firstUnusedIndex; i < buttons.Count; i++)
            buttons[i].gameObject.SetActive(false);
    }

    void SelectEnglish(string wordId)
    {
        if (resolvingPair || roundComplete) return;
        if (selectedEnglishId == wordId)
        {
            selectedEnglishId = null;
            RefreshSelectionColors();
            return;
        }
        selectedEnglishId = wordId;
        RefreshSelectionColors();
        TryResolvePair();
    }

    void SelectTurkish(string wordId)
    {
        if (resolvingPair || roundComplete) return;
        if (selectedTurkishId == wordId)
        {
            selectedTurkishId = null;
            RefreshSelectionColors();
            return;
        }
        selectedTurkishId = wordId;
        RefreshSelectionColors();
        TryResolvePair();
    }

    void TryResolvePair()
    {
        if (string.IsNullOrEmpty(selectedEnglishId) || string.IsNullOrEmpty(selectedTurkishId)) return;

        if (selectedEnglishId == selectedTurkishId)
        {
            Button englishButton = englishById[selectedEnglishId];
            Button turkishButton = turkishById[selectedTurkishId];
            SetButtonColor(englishButton, correctColor);
            SetButtonColor(turkishButton, correctColor);
            englishButton.interactable = false;
            turkishButton.interactable = false;
            if (correctAnswerVFX != null)
            {
                correctAnswerVFX.PlayCorrectAnswerVFX(englishButton.GetComponent<RectTransform>());
                correctAnswerVFX.PlayCorrectAnswerVFX(turkishButton.GetComponent<RectTransform>());
            }
            if (correctSound != null && audioSource != null)
                audioSource.PlayOneShot(correctSound);
            LearningContentTracker.RecordLearningCorrect(selectedEnglishId, currentContext);

            matchedCount++;
            selectedEnglishId = null;
            selectedTurkishId = null;
            if (matchedCount >= pairCount) roundComplete = true;
            return;
        }

        StartCoroutine(ShowWrongPair());
    }

    IEnumerator ShowWrongPair()
    {
        resolvingPair = true;
        SetButtonColor(englishById[selectedEnglishId], wrongColor);
        SetButtonColor(turkishById[selectedTurkishId], wrongColor);
        if (wrongSound != null && audioSource != null)
            audioSource.PlayOneShot(wrongSound);
        practiceDefinitions.TryGetValue(selectedEnglishId, out PracticeContentDefinition definition);
        LearningContentTracker.RecordLearningWrong(selectedEnglishId, currentContext, definition);
        yield return new WaitForSeconds(wrongFeedbackDuration);

        selectedEnglishId = null;
        selectedTurkishId = null;
        RefreshSelectionColors();
        resolvingPair = false;
    }

    void RefreshSelectionColors()
    {
        foreach (Button button in englishIds.Keys)
            if (button.interactable) SetButtonColor(button, englishIds[button] == selectedEnglishId ? selectedColor : normalColor);
        foreach (Button button in turkishIds.Keys)
            if (button.interactable) SetButtonColor(button, turkishIds[button] == selectedTurkishId ? selectedColor : normalColor);
    }

    void SetButtonText(Button button, string value)
    {
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text == null) return;

        text.text = value;
        // Uzun İngilizce/Türkçe karşılıklar, sabit tasarımlı kutuların dışına
        // taşmak yerine satıra bölünür ve gerekirse font küçülür.
        text.enableWordWrapping = true;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = Mathf.Max(22f, text.fontSize);
        text.overflowMode = TextOverflowModes.Ellipsis;
    }

    void SetButtonColor(Button button, Color color)
    {
        Image image = button.GetComponent<Image>();
        if (image != null) image.color = color;
    }

    void Shuffle(List<ResolvedPair> values)
    {
        for (int i = values.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            ResolvedPair temporary = values[i];
            values[i] = values[swapIndex];
            values[swapIndex] = temporary;
        }
    }
}
