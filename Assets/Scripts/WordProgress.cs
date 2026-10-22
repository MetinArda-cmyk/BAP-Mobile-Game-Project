using System;
using System.Collections.Generic;
using System.Linq;

// ─── Tek bir deneme kaydı (her doğru/yanlış cevap bir kayıt) ───────────────

[System.Serializable]
public class WordAttempt
{
    public long timestampTicks;   // Ne zaman
    public bool wasCorrect;       // Doğru mu yanlış mı
    public string context;        // Nerede: "PointClickGame_cafe_01", "DialogueChoice_cafe_dialogue_01" vs.

    public DateTime Timestamp => new DateTime(timestampTicks);
}

// ─── Bir kelimenin tüm geçmişi ───────────────────────────────────────────────

[System.Serializable]
public class WordProgress
{
    public string wordId;
    public int timesShown;
    public int timesCorrect;
    public int timesWrong;
    public int practiceCorrectCount;
    public int practiceWrongCount;
    public int practiceTimeoutCount;
    public long lastSeenTicks;
    public int masteryLevel;      // 0=Yeni, 1=Öğreniliyor, 2=Öğrenildi, 3=Ustalaşıldı

    public List<WordAttempt> attempts = new List<WordAttempt>();

    public float AccuracyRate => timesShown == 0 ? 0f : (float)timesCorrect / timesShown;

    public DateTime LastSeen
    {
        get => new DateTime(lastSeenTicks);
        set => lastSeenTicks = value.Ticks;
    }

    public double DaysSinceLastSeen => (DateTime.Now - LastSeen).TotalDays;

    // Son N denemedeki başarı oranı (son zamanlardaki performansı görmek için)
    public float RecentAccuracy(int lastN = 5)
    {
        if (attempts.Count == 0) return 0f;
        var recent = attempts.OrderByDescending(a => a.timestampTicks).Take(lastN).ToList();
        int correct = recent.Count(a => a.wasCorrect);
        return (float)correct / recent.Count;
    }

    // En sık yanlış yapılan context (hangi mekanikte zorlanıyor)
    public string MostProblematicContext()
    {
        var wrongAttempts = attempts.Where(a => !a.wasCorrect).ToList();
        if (wrongAttempts.Count == 0) return "Yok";

        return wrongAttempts
            .GroupBy(a => a.context)
            .OrderByDescending(g => g.Count())
            .First().Key;
    }
}

[System.Serializable]
public class PlayerProgressData
{
    public List<WordProgress> wordProgresses = new List<WordProgress>();
}
