using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

public class LessonManager : MonoBehaviour
{
    [Header("Sistem Referansları")]
    [SerializeField] SceneDialogueSystem dialogueSystem;
    [SerializeField] PointClickGame pointClickGame;

    [Header("Ders")]
    [SerializeField] string lessonJsonFile = "Lessons/cafe_01";

    [Header("Bölüm Sonu UI")]
    [SerializeField] GameObject completionPanel;
    [SerializeField] TextMeshProUGUI completionStatsText;
    [SerializeField] Button completionBackButton;
    [SerializeField] Button backButton;

    LessonData lessonData;
    int totalTasks = 0;

    void Start()
    {
        if (backButton) backButton.onClick.AddListener(OnBackPressed);
        if (completionBackButton) completionBackButton.onClick.AddListener(OnBackPressed);
        if (completionPanel) completionPanel.SetActive(false);
        StartCoroutine(RunLesson());
    }

    IEnumerator RunLesson()
    {
        lessonData = LoadLesson(lessonJsonFile);
        if (lessonData == null)
        {
            Debug.LogError($"[LessonManager] Ders yüklenemedi: {lessonJsonFile}");
            yield break;
        }

        totalTasks = lessonData.tasks.Count;

        if (lessonData.intro != null && lessonData.intro.Count > 0)
        {
            bool introDone = false;
            yield return StartCoroutine(
                dialogueSystem.PlayIntroSequence(lessonData.intro, () => introDone = true)
            );
            yield return new WaitUntil(() => introDone);
            yield return StartCoroutine(dialogueSystem.SlideJamesOut());
        }

        foreach (var task in lessonData.tasks)
        {
            Debug.Log($"[LessonManager] Görev başlıyor: {task.english}");
            yield return StartCoroutine(
                dialogueSystem.ShowWordPopup(task.english, task.turkish, 2f)
            );
            
            // Sadece öğretme amaçlıysa görevi atla
            if (task.isTeachOnly)
            {
                Debug.Log($"[LessonManager] Öğretme modu: {task.english}");
                continue;
            }

            bool taskDone = false;
            pointClickGame.StartTask(task, () => taskDone = true);
            Debug.Log($"[LessonManager] Bekleniyor: {task.english}");
            yield return new WaitUntil(() => taskDone);

            Debug.Log($"[LessonManager] Görev tamamlandı: {task.english}");
            yield return new WaitForSeconds(0.3f);
        }

        Debug.Log("[LessonManager] Tüm görevler bitti.");
        yield return StartCoroutine(ShowCompletion());
    }

    LessonData LoadLesson(string path)
    {
        TextAsset json = Resources.Load<TextAsset>(path);
        if (json == null) { /* ... */ return null; }
    
        LessonData data = JsonUtility.FromJson<LessonData>(json.text);

        // Bu yönetici yalnızca intro + tasks biçimindeki eski point-and-click
        // derslerini çalıştırır. Airport gibi steps biçimindeki dersler
        // SequencedLessonManager ile açılmalıdır.
        if (data == null || data.tasks == null)
        {
            Debug.LogError(
                $"[LessonManager] Bu JSON point-and-click ders formatında değil: {path}. " +
                "Airport derslerinde SequencedLessonManager kullanın."
            );
            return null;
        }
    
        // Tüm string'leri temizle
        foreach (var task in data.tasks)
        {
            task.targetObjectId = task.targetObjectId.Trim();
            task.wordId = task.wordId.Trim();
        }
    
        return data;
    }

    IEnumerator ShowCompletion()
    {
        Debug.Log("[LessonManager] ShowCompletion başladı!");

        pointClickGame.DisableAll();

        yield return new WaitForSeconds(0.5f);

        if (completionStatsText)
            completionStatsText.text = $"{totalTasks} kelime tamamlandı!";

        if (completionPanel)
        {
            completionPanel.SetActive(true);

            CanvasGroup cg = completionPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = completionPanel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            float elapsed = 0f;
            float duration = 0.4f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                cg.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
                yield return null;
            }
            cg.alpha = 1f;
        }

        PlayerWordProgress.Instance?.SaveProgress();
        StoryProgress.CompleteActiveLevel();
        Debug.Log("[LessonManager] Bölüm tamamlandı!");
    }

    void OnBackPressed()
    {
        PlayerWordProgress.Instance?.SaveProgress();
        StoryProgress.CancelActiveLevel();
        SceneNavigation.TryLoadStoryLevelSelect();
    }
}
