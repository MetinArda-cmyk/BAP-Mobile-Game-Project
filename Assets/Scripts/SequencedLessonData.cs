using System.Collections.Generic;

/// <summary>
/// Birden fazla mekaniği aynı sırada çalıştıran derslerin JSON modeli.
/// Airport 1 ve Airport 3 bu modeli kullanır.
/// </summary>
[System.Serializable]
public class SequencedLessonData
{
    public string lessonId;
    public string lessonName;
    public string completionMessage;
    public List<LessonSequenceStep> steps;
}

[System.Serializable]
public class LessonSequenceStep
{
    // "dialogue", "point_click" veya "matching"
    public string type;
    public DialogueExchange dialogue;
    public WordTask pointClick;
    public MatchingRound matching;
}

[System.Serializable]
public class MatchingRound
{
    public string roundId;
    public string instruction;
    public List<int> wordIds;
    // wordlist içinde bulunmayan, yalnızca yeni dersin ihtiyaç duyduğu çiftler.
    public List<MatchingPairOverride> customPairs;
}

[System.Serializable]
public class MatchingPairOverride
{
    public string pairId;
    public string english;
    public string turkish;
}
