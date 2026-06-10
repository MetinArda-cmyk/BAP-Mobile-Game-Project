using UnityEngine;
using System.Collections;
using System.Collections.Generic;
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
    [SerializeField] UnityEngine.UI.Button backButton;

    LessonData lessonData;

    void Start()
    {
        if (backButton) backButton.onClick.AddListener(OnBackPressed);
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

        // Intro diyaloğu
        if (lessonData.intro != null && lessonData.intro.Count > 0)
        {
            bool introDone = false;
            yield return StartCoroutine(
                dialogueSystem.PlayIntroSequence(lessonData.intro, () => introDone = true)
            );
            yield return new WaitUntil(() => introDone);
            yield return StartCoroutine(dialogueSystem.SlideJamesOut());
        }

        // Görevleri sırayla yap
        foreach (var task in lessonData.tasks)
        {
            // Kelime popup
            yield return StartCoroutine(
                dialogueSystem.ShowWordPopup(task.english, task.turkish, 2f)
            );

            // Görevi başlat ve bitişini bekle
            bool taskDone = false;
            pointClickGame.StartTask(task, () => taskDone = true);

            yield return new WaitUntil(() => taskDone);
            Debug.Log($"[LessonManager] Görev tamamlandı: {task.english}");

            yield return new WaitForSeconds(0.3f); // Görevler arası kısa bekleme
        }

        Debug.Log("[LessonManager] Tüm görevler bitti, completion açılıyor.");
        yield return StartCoroutine(ShowCompletion());
    }

    LessonData LoadLesson(string path)
    {
        TextAsset json = Resources.Load<TextAsset>(path);
        if (json == null)
        {
            Debug.LogError($"[LessonManager] JSON bulunamadı: Resources/{path}");
            return null;
        }
        return JsonUtility.FromJson<LessonData>(json.text);
    }

    IEnumerator ShowCompletion()
    {
        yield return new WaitForSeconds(0.5f);
        if (completionPanel) completionPanel.SetActive(true);
        PlayerWordProgress.Instance?.SaveProgress();
        Debug.Log("[LessonManager] Bölüm tamamlandı!");
    }

    void OnBackPressed()
    {
        PlayerWordProgress.Instance?.SaveProgress();
        SceneManager.LoadScene("MainScene");
    }
}