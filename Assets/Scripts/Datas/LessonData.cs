using System.Collections.Generic;

// Ders verisi (JSON'dan otomatik okunur)

[System.Serializable]
public class LessonData
{
    public string lessonId;          // "cafe_01"
    public string lessonName;        // "Kafede"
    public string backgroundImage;   // Resources/Backgrounds/ altındaki dosya
    public List<DialogueLine> intro; // James'in giriş diyalogları
    public List<WordTask> tasks;     // Sırayla yapılacak kelime görevleri
} 

[System.Serializable]
public class DialogueLine
{
    public string speakerName;   // "James"
    public string text;          // "James'in cümlesi"
    public string audioFile;     // Resources/Audio/Dialogue/ altındaki dosya
    public string highlightWord; // Altı çizilecek kelime
    public string highlightWordTurkish; // "fincan / bardak"
}

[System.Serializable]
public class WordTask
{
    public string wordId;           // WordEntry ile eşleşir
    public string english;          // "cup"
    public string turkish;          // "fincan / bardak"
    public string partOfSpeech;     // "noun"
    public string pronunciation;    // "kʌp"
    public string exampleSentence;  // "I need a cup."
    public string targetObjectId;   // Sahnedeki hangi objeye tıklanacak: "cup_object"
    public string taskInstruction;  // "Find the: Cup"
    public string taskInstructionTR;// "Fincanı bul."
    public string audioFile;        // Kelime sesi
    public bool   showHintOnFirst;  // İlk görevde obje vurgulanacak mı
    public bool isTeachOnly; // sadece pop up için task değil
    public bool showTurkish; // true ise Türkçe göster, false ise gizle
}