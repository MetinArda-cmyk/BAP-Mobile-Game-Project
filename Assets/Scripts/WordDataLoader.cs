using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Resources/WordData/wordlist.json dosyasını (designer master listesi) yükler.
/// Tek dosya, 'file' ve 'section' alanlarına göre gruplanır.
/// </summary>
public class WordDataLoader : MonoBehaviour
{
    public static WordDataLoader Instance { get; private set; }

    [SerializeField] string masterFileName = "WordData/wordlist";

    List<WordEntry> allWords = new List<WordEntry>();
    Dictionary<string, List<WordEntry>> wordsByFile = new Dictionary<string, List<WordEntry>>();
    Dictionary<int, WordEntry> wordsById = new Dictionary<int, WordEntry>();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadMasterFile();
    }

    void LoadMasterFile()
    {
        TextAsset json = Resources.Load<TextAsset>(masterFileName);
        if (json == null)
        {
            Debug.LogError($"[WordDataLoader] Master dosya bulunamadı: Resources/{masterFileName}");
            return;
        }

        WordListRoot root = JsonUtility.FromJson<WordListRoot>(json.text);
        if (root?.words == null)
        {
            Debug.LogError("[WordDataLoader] JSON parse edilemedi.");
            return;
        }

        allWords = root.words;

        // Trim ve gruplama
        foreach (var w in allWords)
        {
            w.english = w.english?.Trim();
            w.turkishMeaning = w.turkishMeaning?.Trim();
            w.file = w.file?.Trim();
            w.section = w.section?.Trim();

            if (!wordsByFile.ContainsKey(w.file))
                wordsByFile[w.file] = new List<WordEntry>();
            wordsByFile[w.file].Add(w);

            wordsById[w.id] = w;
        }

        Debug.Log($"[WordDataLoader] {allWords.Count} kelime yüklendi, {wordsByFile.Count} dosya.");
    }

    // ─── Erişim Fonksiyonları ───────────────────────────────────────────────

    public List<WordEntry> GetAllWords() => allWords;

    public List<WordEntry> GetWordsFromFile(string fileName)
    {
        return wordsByFile.ContainsKey(fileName) ? wordsByFile[fileName] : new List<WordEntry>();
    }

    public List<WordEntry> GetWordsFromFile(int fileNumber)
    {
        return GetWordsFromFile($"File {fileNumber}");
    }

    public List<WordEntry> GetWordsBySection(string sectionName)
    {
        return allWords.Where(w => w.section == sectionName).ToList();
    }

    public WordEntry GetWordById(int id)
    {
        return wordsById.ContainsKey(id) ? wordsById[id] : null;
    }

    public WordEntry GetWordById(string idStr)
    {
        if (int.TryParse(idStr, out int id)) return GetWordById(id);
        return null;
    }

    public List<string> GetAllFileNames() => wordsByFile.Keys.OrderBy(f => f).ToList();

    public List<string> GetSectionsInFile(string fileName)
    {
        return GetWordsFromFile(fileName)
            .Select(w => w.section)
            .Distinct()
            .ToList();
    }
}