using UnityEngine;

/// <summary>
/// Öğrenme mekanikleri ile pratik havuzu arasındaki tek bağlantı noktasıdır.
/// Yeni bir öğrenme mekaniği yalnızca bu üç metodu çağırmalıdır.
/// </summary>
public static class LearningContentTracker
{
    public static void RecordEncounter(string contentId, string context, PracticeContentDefinition questionDefinition = null)
    {
        if (!IsValid(contentId)) return;

        PlayerWordProgress.Instance?.RecordWordSeen(contentId);
        PracticePoolStore.RecordLearningEncounter(contentId, questionDefinition);
    }

    public static void RecordLearningCorrect(string contentId, string context)
    {
        if (!IsValid(contentId)) return;
        PlayerWordProgress.Instance?.RecordCorrect(contentId, context);
    }

    public static void RecordLearningWrong(string contentId, string context, PracticeContentDefinition questionDefinition = null)
    {
        if (!IsValid(contentId)) return;

        PlayerWordProgress.Instance?.RecordWrong(contentId, context);
        PracticePoolStore.RecordLearningWrong(contentId, questionDefinition);
    }

    public static void RecordPracticeAnswer(string contentId, bool wasCorrect, bool timedOut = false)
    {
        if (!IsValid(contentId)) return;

        PlayerWordProgress.Instance?.RecordPracticeAttempt(contentId, wasCorrect, timedOut);
        PracticePoolStore.RecordPracticeResult(contentId, wasCorrect);
    }

    static bool IsValid(string contentId)
    {
        if (!string.IsNullOrWhiteSpace(contentId)) return true;
        Debug.LogWarning("[LearningContentTracker] İçerik kimliği boş olduğu için kayıt yapılmadı.");
        return false;
    }
}
