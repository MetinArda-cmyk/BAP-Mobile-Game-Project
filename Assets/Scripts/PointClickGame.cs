using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class PointClickGame : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] GameObject taskPanel;
    [SerializeField] TextMeshProUGUI taskText;
    [SerializeField] TextMeshProUGUI taskTextTR;
    [SerializeField] TextMeshProUGUI feedbackText;

    [Header("Ses")]
    [SerializeField] AudioClip correctSound;
    [SerializeField] AudioClip wrongSound;

    [Header("Ayarlar")]
    [SerializeField] float feedbackDuration = 1.5f;
    [SerializeField] int maxWrongAttempts = 2;

    List<ClickableObject> allObjects = new List<ClickableObject>();
    AudioSource audioSource;

    string currentTargetId;
    string currentWordId;
    PracticeContentDefinition currentPracticeDefinition;
    int wrongAttempts = 0;
    System.Action onTaskComplete;
    bool taskActive = false;
    bool processingClick = false;
    int taskGeneration = 0; // Her yeni task'ta artar, eski coroutine'leri geçersiz kılar

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        if (taskPanel) taskPanel.SetActive(false);
        allObjects.AddRange(FindObjectsByType<ClickableObject>());
    }

    public void StartTask(WordTask task, System.Action onComplete)
    {
        taskGeneration++; // Eski coroutine'ler bu sayıyı kontrol edip durur
        
        onTaskComplete = onComplete;
        currentTargetId = task.targetObjectId;
        currentWordId = task.wordId;
        wrongAttempts = 0;
        taskActive = true;           
        processingClick = false;

        // Bu içerik öğrenme bölümünde ilk kez gösterildiğinde aktif pratik
        // havuzuna eklenir. Aynı içerik daha sonra yeniden gösterilse de
        // havuzda ikinci kayıt oluşmaz.
        currentPracticeDefinition = new PracticeContentDefinition
        {
            contentId = currentWordId,
            prompt = $"{task.english} kelimesinin anlamı nedir?",
            correctAnswer = task.turkish
        };
        LearningContentTracker.RecordEncounter(currentWordId, "PointClick", currentPracticeDefinition);
        
        if (taskTextTR) taskTextTR.gameObject.SetActive(task.showTurkish); // jsonda kontrol etmek için
        // "showTurkish": true   // Türkçe görünür
        // "showTurkish": false  // Sadece İngilizce
        if (taskPanel)
        {
            taskPanel.SetActive(true);
            Transform panelParent = taskPanel.transform.parent;
            taskPanel.transform.SetAsLastSibling();

            // Tıklanabilir hedefler TaskPanel ile aynı ebeveyndeyse (örn. 1. bölüm çanta objeleri),
            // yeşil/kırmızı tıklama vurgusunun görünmesi için TaskPanel'in üstünde tut.
            if (panelParent != null)
            {
                foreach (var obj in allObjects)
                {
                    if (obj != null && obj.transform.parent == panelParent)
                        obj.transform.SetAsLastSibling();
                }

                for (int i = 0; i < panelParent.childCount; i++)
                {
                    Transform sibling = panelParent.GetChild(i);
                    if (sibling != null && sibling.name.Trim().StartsWith("BackButton", System.StringComparison.OrdinalIgnoreCase))
                    {
                        sibling.SetAsLastSibling();
                        break;
                    }
                }
            }
        }
        if (taskText) taskText.text = task.taskInstruction;
        if (taskTextTR) taskTextTR.text = task.taskInstructionTR;
        if (feedbackText) feedbackText.text = "";

        foreach (var obj in allObjects)
        {
            obj.ResetVisual();
            obj.SetInteractable(true, OnObjectClicked);
        }

        if (task.showHintOnFirst) ShowHintOnTarget();
    }

    void ShowHintOnTarget()
    {
        foreach (var obj in allObjects)
            if (obj.objectId == currentTargetId)
                obj.ShowHint(true);
    }

    void OnObjectClicked(string clickedId)
    {
        Debug.Log($"[Click] clickedId uzunluk: {clickedId.Length}, hedef uzunluk: {currentTargetId.Length}");
        Debug.Log($"[Click] Eşit mi: {clickedId == currentTargetId}");
        Debug.Log($"[Click] Tıklandı: {clickedId}");
        if (!taskActive || processingClick) return;

        Debug.Log($"[Click] Coroutine başlatılıyor");
        if (clickedId == currentTargetId)
        {
            Debug.Log($"[Click] HandleCorrect çağrılıyor");
            StartCoroutine(HandleCorrect(clickedId, taskGeneration));
        }
        else
            StartCoroutine(HandleWrong(clickedId, taskGeneration));
    }

    IEnumerator HandleCorrect(string objectId, int generation)
    {
        Debug.Log($"[HandleCorrect] Başladı. generation: {generation}, taskGeneration: {taskGeneration}");
        taskActive = false;
        processingClick = true;

        foreach (var obj in allObjects)
        {
            obj.SetInteractable(false);
            obj.ShowHint(false);
        }

        foreach (var obj in allObjects)
            if (obj.objectId == objectId)
                obj.ShowCorrect();

        if (correctSound != null) audioSource.PlayOneShot(correctSound);
        if (feedbackText)
        {
            feedbackText.text = "✓ Doğru!";
            feedbackText.color = new Color(0.2f, 0.8f, 0.2f);
        }

        LearningContentTracker.RecordLearningCorrect(currentWordId, "PointClick");

        yield return new WaitForSeconds(feedbackDuration);
        Debug.Log($"[HandleCorrect] Bekleme bitti. generation: {generation}, taskGeneration: {taskGeneration}");

        // Bu coroutine hâlâ geçerliyse devam et
        if (generation != taskGeneration) yield break;
        Debug.Log($"[HandleCorrect] Generation uyuşmadı, çıkılıyor!");

        foreach (var obj in allObjects) obj.ResetVisual();
        if (taskPanel) taskPanel.SetActive(false);
        if (feedbackText) feedbackText.text = "";

        processingClick = false;

        Debug.Log($"[HandleCorrect] Callback çağrılıyor.");
        var callback = onTaskComplete;
        onTaskComplete = null;
        callback?.Invoke();
    }

    IEnumerator HandleWrong(string objectId, int generation)
    {
        processingClick = true;

        foreach (var obj in allObjects)
            if (obj.objectId == objectId)
                obj.ShowWrong();

        if (wrongSound != null) audioSource.PlayOneShot(wrongSound);

        wrongAttempts++;

        if (feedbackText)
        {
            feedbackText.color = new Color(0.9f, 0.3f, 0.3f);
            feedbackText.text = wrongAttempts >= maxWrongAttempts
                ? "İpucu: Sarı parlayan objeye bak!"
                : "Tekrar dene!";
        }

        if (wrongAttempts >= maxWrongAttempts)
            ShowHintOnTarget();

        LearningContentTracker.RecordLearningWrong(currentWordId, "PointClick", currentPracticeDefinition);

        yield return new WaitForSeconds(feedbackDuration);

        if (generation != taskGeneration) yield break;

        if (feedbackText) feedbackText.text = "";
        processingClick = false;
    }

    public void DisableAll()
    {
        taskGeneration++;
        taskActive = false;
        processingClick = false;

        foreach (var obj in allObjects)
        {
            obj.SetInteractable(false);
            obj.ResetVisual();
        }

        if (taskPanel) taskPanel.SetActive(false);
        if (feedbackText) feedbackText.text = "";
    }
}
