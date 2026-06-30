using System.Collections.Generic;

// ─── Designer'ın master JSON formatına uygun veri modeli ───────────────────

[System.Serializable]
public class WordEntry
{
    public int id;
    public string english;
    public string turkishMeaning;
    public string partOfSpeech;   // null olabilir (kalıplarda)
    public string pronunciation;
    public string file;           // "File 1"
    public string section;        // "Vocabulary Bank – Days and numbers"

    // Oyun içi ek alanlar (designer JSON'unda yok, kod tarafında dolduruluyor)
    public string exampleSentence;
    public string audioFile;
    public string imageFile;
}

[System.Serializable]
public class WordListRoot
{
    public List<WordEntry> words;
}