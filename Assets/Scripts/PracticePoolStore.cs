using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Aktif pratik havuzunun kalıcı durumunu tutar.
/// Bu sınıf yalnızca "hangi içerik tekrar sorulmalı" kararından sorumludur;
/// cevap geçmişi PlayerWordProgress içinde kalır.
/// </summary>
public static class PracticePoolStore
{
    const string SaveKey = "PracticePool.v1";

    static PracticePoolSaveData data;

    public static int ActiveCount
    {
        get
        {
            EnsureLoaded();
            return data.activeItems.Count;
        }
    }

    public static bool HasEncounteredContent
    {
        get
        {
            EnsureLoaded();
            return data.encounteredContentIds.Count > 0;
        }
    }

    /// <summary>
    /// Öğrenme bölümünde içerik gösterildiğinde çağrılır.
    /// Daha önce havuzdan başarıyla çıkarılmış içerik yalnızca görülerek geri eklenmez.
    /// </summary>
    public static void RecordLearningEncounter(string contentId, PracticeContentDefinition questionDefinition = null)
    {
        contentId = Normalize(contentId);
        if (string.IsNullOrEmpty(contentId)) return;

        EnsureLoaded();
        if (data.encounteredContentIds.Contains(contentId))
        {
            PracticePoolItem existingItem = FindActiveItem(contentId);
            if (existingItem != null && ApplyQuestionDefinition(existingItem, questionDefinition))
                Save();
            return;
        }

        data.encounteredContentIds.Add(contentId);
        PracticePoolItem item = new PracticePoolItem
        {
            contentId = contentId,
            isPriority = false,
            lastPresentedTicks = 0
        };
        ApplyQuestionDefinition(item, questionDefinition);
        data.activeItems.Add(item);
        Save();
    }

    /// <summary>
    /// Öğrenme bölümündeki yanlış cevap, içeriği aktif havuzda öncelikli yapar.
    /// İçerik daha önce başarıyla çıkarılmış olsa bile yeniden eklenir.
    /// </summary>
    public static void RecordLearningWrong(string contentId, PracticeContentDefinition questionDefinition = null)
    {
        contentId = Normalize(contentId);
        if (string.IsNullOrEmpty(contentId)) return;

        EnsureLoaded();
        if (!data.encounteredContentIds.Contains(contentId))
            data.encounteredContentIds.Add(contentId);

        PracticePoolItem item = FindActiveItem(contentId);
        if (item == null)
        {
            item = new PracticePoolItem { contentId = contentId };
            data.activeItems.Add(item);
        }

        item.isPriority = true;
        ApplyQuestionDefinition(item, questionDefinition);
        Save();
    }

    /// <summary>
    /// Bir oturum için en fazla belirtilen sayıda, birbirinden farklı içerik seçer.
    /// Öncelikliler ilk; aynı grupta en uzun süredir sorulmayanlar önce gelir.
    /// </summary>
    public static List<PracticePoolItem> CreateSession(int maximumQuestionCount)
    {
        EnsureLoaded();
        maximumQuestionCount = Mathf.Max(1, maximumQuestionCount);

        return data.activeItems
            .Where(item => item != null && !string.IsNullOrEmpty(item.contentId))
            .GroupBy(item => item.contentId)
            .Select(group => group.OrderByDescending(item => item.isPriority).First())
            .OrderByDescending(item => item.isPriority)
            .ThenBy(item => item.lastPresentedTicks)
            .ThenBy(_ => UnityEngine.Random.value)
            .Take(maximumQuestionCount)
            .Select(item => item.Copy())
            .ToList();
    }

    /// <summary>İçerik ekranda soru olarak hazır olduğunda çağrılır.</summary>
    public static void MarkQuestionPresented(string contentId)
    {
        EnsureLoaded();
        PracticePoolItem item = FindActiveItem(Normalize(contentId));
        if (item == null) return;

        item.lastPresentedTicks = DateTime.UtcNow.Ticks;
        Save();
    }

    /// <summary>
    /// Pratik sonucu havuzu günceller. Doğru cevap içerikten çıkarır;
    /// yanlış veya süre dolması içerikte kalır ve onu önceliklendirir.
    /// </summary>
    public static void RecordPracticeResult(string contentId, bool wasCorrect)
    {
        contentId = Normalize(contentId);
        if (string.IsNullOrEmpty(contentId)) return;

        EnsureLoaded();
        if (wasCorrect)
        {
            data.activeItems.RemoveAll(item => item != null && item.contentId == contentId);
            Save();
            return;
        }

        PracticePoolItem item = FindActiveItem(contentId);
        if (item == null)
        {
            item = new PracticePoolItem { contentId = contentId };
            data.activeItems.Add(item);
        }

        item.isPriority = true;
        item.lastPresentedTicks = DateTime.UtcNow.Ticks;
        Save();
    }

    public static List<string> GetEncounteredContentIds()
    {
        EnsureLoaded();
        return new List<string>(data.encounteredContentIds);
    }

    public static bool TryGetStoredQuestion(string contentId, out PracticeContentDefinition definition)
    {
        EnsureLoaded();
        definition = null;
        PracticePoolItem item = FindActiveItem(Normalize(contentId));
        if (item == null || string.IsNullOrWhiteSpace(item.prompt) || string.IsNullOrWhiteSpace(item.correctAnswer))
            return false;

        definition = new PracticeContentDefinition
        {
            contentId = item.contentId,
            prompt = item.prompt,
            correctAnswer = item.correctAnswer,
            distractorAnswers = item.distractorAnswers == null
                ? new List<string>()
                : new List<string>(item.distractorAnswers)
        };
        return true;
    }

    static PracticePoolItem FindActiveItem(string contentId)
    {
        return data.activeItems.FirstOrDefault(item => item != null && item.contentId == contentId);
    }

    static bool ApplyQuestionDefinition(PracticePoolItem item, PracticeContentDefinition definition)
    {
        if (item == null || definition == null || !definition.IsValid) return false;

        bool changed = item.prompt != definition.prompt || item.correctAnswer != definition.correctAnswer;
        item.prompt = definition.prompt;
        item.correctAnswer = definition.correctAnswer;
        item.distractorAnswers = definition.distractorAnswers == null
            ? new List<string>()
            : new List<string>(definition.distractorAnswers);
        return changed;
    }

    static void EnsureLoaded()
    {
        if (data != null) return;

        string json = PlayerPrefs.GetString(SaveKey, "{}");
        data = JsonUtility.FromJson<PracticePoolSaveData>(json) ?? new PracticePoolSaveData();
        data.encounteredContentIds ??= new List<string>();
        data.activeItems ??= new List<PracticePoolItem>();
    }

    static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    static string Normalize(string contentId) => contentId?.Trim() ?? string.Empty;
}

[Serializable]
public class PracticePoolSaveData
{
    public List<string> encounteredContentIds = new List<string>();
    public List<PracticePoolItem> activeItems = new List<PracticePoolItem>();
}

[Serializable]
public class PracticePoolItem
{
    public string contentId;
    public bool isPriority;
    public long lastPresentedTicks;
    public string prompt;
    public string correctAnswer;
    public List<string> distractorAnswers = new List<string>();

    public PracticePoolItem Copy()
    {
        return new PracticePoolItem
        {
            contentId = contentId,
            isPriority = isPriority,
            lastPresentedTicks = lastPresentedTicks,
            prompt = prompt,
            correctAnswer = correctAnswer,
            distractorAnswers = distractorAnswers == null ? new List<string>() : new List<string>(distractorAnswers)
        };
    }
}
