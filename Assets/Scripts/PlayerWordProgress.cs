using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Oyuncunun kelime bazlı tüm performansını tutar.
/// "Hangi kelime, ne zaman, nerede, doğru mu yanlış mı" detaylı kaydedilir.
/// </summary>
public class PlayerWordProgress : MonoBehaviour
{
    public static PlayerWordProgress Instance { get; private set; }

    const string SAVE_KEY = "PlayerWordProgress";
    const int MAX_ATTEMPTS_PER_WORD = 50; // Hafıza şişmesin diye limit

    Dictionary<string, WordProgress> progressMap = new Dictionary<string, WordProgress>();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadProgress();
    }

    // ─── Kayıt / Yükleme 

    void LoadProgress()
    {
        string json = PlayerPrefs.GetString(SAVE_KEY, "{}");
        PlayerProgressData data = JsonUtility.FromJson<PlayerProgressData>(json);

        if (data?.wordProgresses != null)
            foreach (var wp in data.wordProgresses)
                progressMap[wp.wordId] = wp;

        Debug.Log($"[Progress] {progressMap.Count} kelime verisi yüklendi.");
    }

    public void SaveProgress()
    {
        PlayerProgressData data = new PlayerProgressData();
        data.wordProgresses = new List<WordProgress>(progressMap.Values);
        PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    // ─── Kelime Güncelleme

    public void RecordWordSeen(string wordId)
    {
        WordProgress wp = GetOrCreate(wordId);
        wp.timesShown++;
        wp.LastSeen = System.DateTime.Now;
        SaveProgress();
    }

    /// <param name="context">Hangi mekanik/sahne/ders: "PointClick_cafe_01", "DialogueChoice_ex02" gibi</param>
    public void RecordCorrect(string wordId, string context = "unknown")
    {
        WordProgress wp = GetOrCreate(wordId);
        wp.timesCorrect++;
        AddAttempt(wp, true, context);
        UpdateMasteryLevel(wp);
        SaveProgress();
    }

    public void RecordWrong(string wordId, string context = "unknown")
    {
        WordProgress wp = GetOrCreate(wordId);
        wp.timesWrong++;
        AddAttempt(wp, false, context);
        wp.masteryLevel = Mathf.Max(0, wp.masteryLevel - 1);
        SaveProgress();
    }

    /// <summary>
    /// Pratik oturumundaki sonucu öğrenme mekaniklerinden ayrı saklar.
    /// Böylece araştırma analizinde ilk öğrenme hataları ile tekrar hataları
    /// birbirine karışmaz.
    /// </summary>
    public void RecordPracticeAttempt(string wordId, bool wasCorrect, bool timedOut = false)
    {
        WordProgress wp = GetOrCreate(wordId);

        if (wasCorrect)
            wp.practiceCorrectCount++;
        else if (timedOut)
            wp.practiceTimeoutCount++;
        else
            wp.practiceWrongCount++;

        AddAttempt(wp, wasCorrect, timedOut ? "Practice.Timeout" : "Practice.MultipleChoice");
        SaveProgress();
    }

    void AddAttempt(WordProgress wp, bool correct, string context)
    {
        wp.attempts.Add(new WordAttempt
        {
            timestampTicks = System.DateTime.Now.Ticks,
            wasCorrect = correct,
            context = context
        });

        // Limit aş, en eskileri at
        if (wp.attempts.Count > MAX_ATTEMPTS_PER_WORD)
            wp.attempts.RemoveAt(0);
    }

    // ─── Mastery Hesaplama 

    void UpdateMasteryLevel(WordProgress wp)
    {
        if (wp.timesCorrect >= 5 && wp.AccuracyRate >= 0.85f)
            wp.masteryLevel = 3;
        else if (wp.timesCorrect >= 3 && wp.AccuracyRate >= 0.70f)
            wp.masteryLevel = 2;
        else if (wp.timesCorrect >= 1)
            wp.masteryLevel = 1;
        else
            wp.masteryLevel = 0;
    }

    // ─── Spaced Repetition 

    public List<WordEntry> GetPrioritizedWords(List<WordEntry> words, int maxCount = 10)
    {
        List<(WordEntry word, float priority)> scored = new List<(WordEntry, float)>();

        foreach (var word in words)
            scored.Add((word, CalculatePriority(word.id.ToString())));

        scored.Sort((a, b) => b.priority.CompareTo(a.priority));

        List<WordEntry> result = new List<WordEntry>();
        for (int i = 0; i < Mathf.Min(maxCount, scored.Count); i++)
            result.Add(scored[i].word);

        return result;
    }

    float CalculatePriority(string wordId)
    {
        if (!progressMap.ContainsKey(wordId))
            return 100f;

        WordProgress wp = progressMap[wordId];
        float priority = 0f;
        priority += (1f - wp.AccuracyRate) * 50f;
        priority += (3 - wp.masteryLevel) * 20f;
        priority += Mathf.Min((float)wp.DaysSinceLastSeen, 30f);
        return priority;
    }

    // ─── Erişim

    WordProgress GetOrCreate(string wordId)
    {
        if (!progressMap.ContainsKey(wordId))
            progressMap[wordId] = new WordProgress
            {
                wordId = wordId,
                LastSeen = System.DateTime.Now
            };
        return progressMap[wordId];
    }

    public WordProgress GetProgress(string wordId)
    {
        return progressMap.ContainsKey(wordId) ? progressMap[wordId] : null;
    }

    // ─── Designer / Debug Raporlama ─────────────────────────────────────

    // En çok yanlış yapılan kelimeler (zorlanılan kelimeler)
    public List<WordProgress> GetMostStruggledWords(int count = 10)
    {
        return progressMap.Values
            .Where(wp => wp.timesShown > 0)
            .OrderByDescending(wp => wp.timesWrong)
            .ThenBy(wp => wp.AccuracyRate)
            .Take(count)
            .ToList();
    }

    // En iyi bilinen kelimeler
    public List<WordProgress> GetMasteredWords()
    {
        return progressMap.Values.Where(wp => wp.masteryLevel >= 3).ToList();
    }

    // Genel istatistik özeti
    public string GetSummaryReport()
    {
        int totalSeen = progressMap.Count;
        int mastered = progressMap.Values.Count(wp => wp.masteryLevel >= 3);
        int learning = progressMap.Values.Count(wp => wp.masteryLevel == 1 || wp.masteryLevel == 2);
        int newWords = progressMap.Values.Count(wp => wp.masteryLevel == 0);

        return $"Toplam görülen: {totalSeen} | Ustalaşılan: {mastered} | " +
               $"Öğreniliyor: {learning} | Yeni: {newWords}";
    }

    public void DebugPrintAll()
    {
        Debug.Log($"[Progress Summary] {GetSummaryReport()}");

        foreach (var wp in progressMap.Values.OrderByDescending(w => w.timesWrong))
        {
            Debug.Log($"[Kelime {wp.wordId}] Görüldü:{wp.timesShown} " +
                      $"Doğru:{wp.timesCorrect} Yanlış:{wp.timesWrong} " +
                      $"Mastery:{wp.masteryLevel} Doğruluk:%{wp.AccuracyRate * 100:F0} " +
                      $"En zorlandığı yer: {wp.MostProblematicContext()}");
        }
    }

    public void ResetAllProgress()
    {
        progressMap.Clear();
        PlayerPrefs.DeleteKey(SAVE_KEY);
        PlayerPrefs.Save();
        Debug.Log("[Progress] Tüm ilerleme sıfırlandı.");
    }
}
