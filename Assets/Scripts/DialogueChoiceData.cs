using System.Collections.Generic;

[System.Serializable]
public class DialogueChoiceData
{
    public string lessonId;        // "cafe_dialogue_01"
    public string lessonName;      // "Kafede Sipariş"
    public List<DialogueExchange> exchanges; // Sırayla gelen diyalog adımları
}

[System.Serializable]
public class DialogueExchange
{
    public string exchangeId;         // "ex_01"
    public List<DialogueTurn> turns;  // Bu adımdaki konuşma sırası
    public ChoiceQuestion question;   // Boşluk doldurma sorusu (null ise sadece diyalog)
}

[System.Serializable]
public class DialogueTurn
{
    public string speaker;       // "waiter" veya "james"
    public string text;          // Konuşma metni
    public string audioFile;     // Ses dosyası
}

[System.Serializable]
public class ChoiceQuestion
{
    // Pratik havuzu için kalıcı içerik kimliği. Örnek: "12" veya "airport_pattern_how_much".
    // optionId kullanılmaz; optionId yalnızca bu tek sorudaki seçenekleri ayırır.
    public string contentId;
    // Boş bırakılırsa blankSentence ve mevcut seçenekler pratik sorusu olarak kullanılır.
    public string practicePrompt;
    public string practiceCorrectAnswer;
    public List<string> practiceDistractorAnswers;
    public string blankSentence;     // "I'd like ___, please."
    public string correctAnswerId;   // "opt_a"
    public string explanation;       // Yanlış cevapta gösterilecek açıklama
    public List<ChoiceOption> options;
}

[System.Serializable]
public class ChoiceOption
{
    public string optionId;   // "opt_a"
    public string text;       // "a coffee"
}
