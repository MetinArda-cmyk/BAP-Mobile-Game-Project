using System;
using System.Collections.Generic;

[System.Serializable]
public class WordProgress
{
    public string wordId;
    public int timesShown;
    public int timesCorrect;
    public int timesWrong;
    public long lastSeenTicks;
    public int masteryLevel;

    public float AccuracyRate => timesShown == 0 ? 0f : (float)timesCorrect / timesShown;

    public DateTime LastSeen
    {
        get => new DateTime(lastSeenTicks);
        set => lastSeenTicks = value.Ticks;
    }

    public double DaysSinceLastSeen => (DateTime.Now - LastSeen).TotalDays;
}

[System.Serializable]
public class PlayerProgressData
{
    public List<WordProgress> wordProgresses = new List<WordProgress>();
}