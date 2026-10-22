using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Pratikte sorulacak içeriğin soru biçimini tanımlar.
/// WordData/wordlist.json içindeki kelimeler otomatik desteklenir.
/// Kalıplar için Inspector'dan customContents listesine tanım eklenir.
/// </summary>
public class PracticeContentCatalog : MonoBehaviour
{
    public static PracticeContentCatalog Instance { get; private set; }

    [Header("Kalıp / özel içerik tanımları")]
    [SerializeField] List<PracticeContentDefinition> customContents = new List<PracticeContentDefinition>();

    [Header("Yeterli öğrenilmiş yanlış seçenek yoksa")]
    [SerializeField] List<string> fallbackDistractors = new List<string>
    {
        "Kitap", "Sandalye", "Kapı", "Kalem", "Masa", "Çanta", "Bilet"
    };

    Dictionary<string, PracticeContentDefinition> customById;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildIndex();
    }

    public static bool TryResolve(string contentId, out PracticeContentDefinition definition)
    {
        if (PracticePoolStore.TryGetStoredQuestion(contentId, out definition)) return true;

        if (Instance != null && Instance.TryGetContent(contentId, out definition)) return true;
        return TryGetWordContent(contentId, out definition);
    }

    public static List<string> GetDistractorAnswers(string contentId, string correctAnswer, int count)
    {
        if (Instance != null)
            return Instance.GetDistractors(contentId, correctAnswer, count);

        return DefaultDistractors(correctAnswer, count);
    }

    public bool TryGetContent(string contentId, out PracticeContentDefinition definition)
    {
        definition = null;
        contentId = contentId?.Trim();
        if (string.IsNullOrEmpty(contentId)) return false;

        BuildIndex();
        if (customById.TryGetValue(contentId, out PracticeContentDefinition custom))
        {
            definition = custom.Copy();
            return definition.IsValid;
        }

        return TryGetWordContent(contentId, out definition);
    }

    static bool TryGetWordContent(string contentId, out PracticeContentDefinition definition)
    {
        definition = null;
        WordEntry word = WordDataLoader.Instance?.GetWordById(contentId);
        if (word == null || string.IsNullOrWhiteSpace(word.english) || string.IsNullOrWhiteSpace(word.turkishMeaning))
            return false;

        definition = new PracticeContentDefinition
        {
            contentId = contentId,
            prompt = $"{word.english} kelimesinin anlamı nedir?",
            correctAnswer = word.turkishMeaning,
            distractorAnswers = new List<string>()
        };
        return true;
    }

    public List<string> GetDistractors(string contentId, string correctAnswer, int count)
    {
        BuildIndex();
        List<string> candidates = new List<string>();

        if (TryResolve(contentId, out PracticeContentDefinition current) && current.distractorAnswers != null)
            candidates.AddRange(current.distractorAnswers);

        foreach (string knownContentId in PracticePoolStore.GetEncounteredContentIds())
        {
            if (knownContentId == contentId) continue;
            if (TryResolve(knownContentId, out PracticeContentDefinition known))
                candidates.Add(known.correctAnswer);
        }

        foreach (PracticeContentDefinition custom in customById.Values)
            candidates.Add(custom.correctAnswer);

        candidates.AddRange(fallbackDistractors ?? new List<string>());

        return candidates
            .Where(answer => !string.IsNullOrWhiteSpace(answer))
            .Where(answer => !string.Equals(answer.Trim(), correctAnswer?.Trim(), StringComparison.OrdinalIgnoreCase))
            .GroupBy(answer => answer.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First().Trim())
            .OrderBy(_ => UnityEngine.Random.value)
            .Take(count)
            .ToList();
    }

    static List<string> DefaultDistractors(string correctAnswer, int count)
    {
        string[] defaults = { "Kitap", "Sandalye", "Kapı", "Kalem", "Masa", "Çanta", "Bilet" };
        return defaults
            .Where(answer => !string.Equals(answer, correctAnswer, StringComparison.OrdinalIgnoreCase))
            .Take(count)
            .ToList();
    }

    void BuildIndex()
    {
        if (customById != null) return;

        customById = new Dictionary<string, PracticeContentDefinition>();
        foreach (PracticeContentDefinition content in customContents)
        {
            if (content == null || !content.IsValid) continue;
            if (customById.ContainsKey(content.contentId))
            {
                Debug.LogWarning($"[PracticeContentCatalog] Aynı contentId iki kez tanımlanmış: {content.contentId}");
                continue;
            }
            customById.Add(content.contentId.Trim(), content);
        }
    }
}

[Serializable]
public class PracticeContentDefinition
{
    [Tooltip("Öğrenme JSON'undaki wordId veya contentId ile birebir aynı olmalı.")]
    public string contentId;
    [TextArea(2, 4)] public string prompt;
    public string correctAnswer;
    public List<string> distractorAnswers = new List<string>();

    public bool IsValid => !string.IsNullOrWhiteSpace(contentId)
                           && !string.IsNullOrWhiteSpace(prompt)
                           && !string.IsNullOrWhiteSpace(correctAnswer);

    public PracticeContentDefinition Copy()
    {
        return new PracticeContentDefinition
        {
            contentId = contentId?.Trim(),
            prompt = prompt,
            correctAnswer = correctAnswer?.Trim(),
            distractorAnswers = distractorAnswers == null ? new List<string>() : new List<string>(distractorAnswers)
        };
    }
}
