using UnityEngine;
using System.Collections.Generic;

// ─── Ham JSON veri sınıfları (Serializable) ───────────────────────────────

[System.Serializable]
public class WordEntry
{
    public string id;
    public string english;
    public string turkish;       // Şimdilik boş, designer sonradan doldurur
    public string partOfSpeech;  // Kalıplarda boş olabilir, normal
    public string pronunciation;
    public string exampleSentence;
    public string audioFile;     // Resources/Audio/ altındaki dosya adı
    public string imageFile;     // Resources/Images/ altındaki dosya adı
}

[System.Serializable]
public class SectionData
{
    public string sectionId;
    public string sectionName;
    public List<WordEntry> words;
}

[System.Serializable]
public class FileData
{
    public int fileId;
    public string fileName;
    public List<SectionData> sections;

    // Tüm kelimeleri düz liste olarak döndür (section fark etmez)
    public List<WordEntry> GetAllWords()
    {
        List<WordEntry> all = new List<WordEntry>();
        foreach (var section in sections)
            all.AddRange(section.words);
        return all;
    }

    // Belirli section'ın kelimelerini döndür
    public List<WordEntry> GetWordsBySection(string sectionId)
    {
        foreach (var section in sections)
            if (section.sectionId == sectionId)
                return section.words;
        return new List<WordEntry>();
    }
}