using UnityEngine;
using System.Collections.Generic;

/// Resources/WordData/ klasöründeki JSON dosyalarını yükler.
/// Herhangi bir Manager objesine ekle, DontDestroyOnLoad ile singleton yap.
public class WordDataLoader : MonoBehaviour
{
    public static WordDataLoader Instance { get; private set; }

    // Yüklenen tüm file'lar — key: fileId
    Dictionary<int, FileData> loadedFiles = new Dictionary<int, FileData>();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadAllFiles();
    }

    void LoadAllFiles()
    {
        // Resources/WordData/ altındaki tüm JSON'ları yükle
        TextAsset[] jsonFiles = Resources.LoadAll<TextAsset>("WordData");

        foreach (var jsonFile in jsonFiles)
        {
            FileData fileData = JsonUtility.FromJson<FileData>(jsonFile.text);
            if (fileData != null)
            {
                loadedFiles[fileData.fileId] = fileData;
                Debug.Log($"[WordDataLoader] Yüklendi: File {fileData.fileId} — " +
                          $"{fileData.GetAllWords().Count} kelime");
            }
        }

        Debug.Log($"[WordDataLoader] Toplam {loadedFiles.Count} dosya yüklendi.");
    }

    // Belirli bir file'ın tüm kelimelerini al
    public List<WordEntry> GetWordsFromFile(int fileId)
    {
        if (loadedFiles.ContainsKey(fileId))
            return loadedFiles[fileId].GetAllWords();

        Debug.LogWarning($"[WordDataLoader] File {fileId} bulunamadı.");
        return new List<WordEntry>();
    }

    // Belirli bir file'ın belirli section'ını al
    public List<WordEntry> GetWordsBySection(int fileId, string sectionId)
    {
        if (loadedFiles.ContainsKey(fileId))
            return loadedFiles[fileId].GetWordsBySection(sectionId);

        return new List<WordEntry>();
    }

    // Tüm file'ların tüm kelimelerini al (örn. günlük tekrar için)
    public List<WordEntry> GetAllWords()
    {
        List<WordEntry> all = new List<WordEntry>();
        foreach (var file in loadedFiles.Values)
            all.AddRange(file.GetAllWords());
        return all;
    }

    // Belirli ID'li kelimeyi bul
    public WordEntry GetWordById(string wordId)
    {
        foreach (var file in loadedFiles.Values)
            foreach (var word in file.GetAllWords())
                if (word.id == wordId) return word;
        return null;
    }
}