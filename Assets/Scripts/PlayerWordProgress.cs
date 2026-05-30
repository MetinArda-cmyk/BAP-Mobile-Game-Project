using UnityEngine;
using System.Collections.Generic;

public class PlayerWordProgress : MonoBehaviour
{
    public static PlayerWordProgress Instance { get; private set; }

    const string SAVE_KEY = "PlayerWordProgress";

    Dictionary<string, WordProgress> progressMap = new Dictionary<string, WordProgress>();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadProgress();
    }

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

    public void RecordWordSeen(string wordId)
    {
        WordProgress wp = GetOrCreate(wordId);
        wp.timesShown++;
        wp.LastSeen = System.DateTime.Now;
        SaveProgress();
    }

    public void RecordCorrect(string wordId)
    {
        WordProgress wp = GetOrCreate(wordId);
        wp.timesCorrect++;
        UpdateMasteryLevel(wp);
        SaveProgress();
    }

    public void RecordWrong(string wordId)
    {
        WordProgress wp = GetOrCreate(wordId);
        wp.timesWrong++;
        wp.masteryLevel = Mathf.Max(0, wp.masteryLevel - 1);
        SaveProgress();
    }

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

    public List<WordEntry> GetPrioritizedWords(List<WordEntry> words, int maxCount = 10)
    {
        List<(WordEntry word, float priority)> scored = new List<(WordEntry, float)>();

        foreach (var word in words)
            scored.Add((word, CalculatePriority(word.id)));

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

    public void DebugPrintAll()
    {
        foreach (var kvp in progressMap)
        {
            var wp = kvp.Value;
            Debug.Log($"[{wp.wordId}] Görüldü:{wp.timesShown} " +
                      $"Doğru:{wp.timesCorrect} Yanlış:{wp.timesWrong} " +
                      $"Mastery:{wp.masteryLevel} Doğruluk:%{wp.AccuracyRate*100:F0}");
        }
    }
}