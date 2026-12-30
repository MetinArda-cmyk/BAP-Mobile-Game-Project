using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Diyalog, obje bulma ve eşleştirme adımlarını JSON'daki sıraya göre oynatır.
/// Var olan mekanikleri tekrar yazmak yerine onların public arayüzlerini kullanır.
/// </summary>
public class SequencedLessonManager : MonoBehaviour
{
    [Header("Ders")]
    [SerializeField] string lessonJsonFile;

    [Header("Mekanikler")]
    [SerializeField] DialogueChoiceManager dialogueChoiceManager;
    [SerializeField] PointClickGame pointClickGame;
    [SerializeField] WordMatchingGame wordMatchingGame;

    [Header("Bölüm Sonu")]
    [SerializeField] GameObject completionPanel;
    [SerializeField] TextMeshProUGUI completionText;
    [SerializeField] Button completionBackButton;
    [SerializeField] Button backButton;

    SequencedLessonData lessonData;

    void Start()
    {
        if (backButton != null) backButton.onClick.AddListener(BackToMainMenu);
        if (completionBackButton != null) completionBackButton.onClick.AddListener(BackToMainMenu);
        if (completionPanel != null) completionPanel.SetActive(false);
        StartCoroutine(RunLesson());
    }

    IEnumerator RunLesson()
    {
        lessonData = LoadLesson(lessonJsonFile);
        if (lessonData == null) yield break;

        foreach (LessonSequenceStep step in lessonData.steps)
        {
            if (step == null || string.IsNullOrWhiteSpace(step.type)) continue;

            switch (step.type.Trim().ToLowerInvariant())
            {
                case "dialogue":
                    if (dialogueChoiceManager == null)
                    {
                        Debug.LogError("[SequencedLessonManager] DialogueChoiceManager atanmamış.");
                        yield break;
                    }
                    dialogueChoiceManager.SetDialogueVisualsVisible(true);
                    yield return StartCoroutine(dialogueChoiceManager.PlayExchange(step.dialogue));
                    break;

                case "point_click":
                    if (pointClickGame == null || step.pointClick == null)
                    {
                        Debug.LogError("[SequencedLessonManager] PointClickGame veya görev verisi eksik.");
                        yield break;
                    }
                    dialogueChoiceManager?.SetDialogueVisualsVisible(false);
                    bool pointClickComplete = false;
                    pointClickGame.StartTask(step.pointClick, () => pointClickComplete = true);
                    yield return new WaitUntil(() => pointClickComplete);
                    break;

                case "matching":
                    if (wordMatchingGame == null)
                    {
                        Debug.LogError("[SequencedLessonManager] WordMatchingGame atanmamış.");
                        yield break;
                    }
                    dialogueChoiceManager?.SetDialogueVisualsVisible(false);
                    yield return StartCoroutine(wordMatchingGame.PlayRound(
                        step.matching,
                        $"Matching_{lessonData.lessonId}_{step.matching?.roundId}"
                    ));
                    break;

                default:
                    Debug.LogWarning($"[SequencedLessonManager] Bilinmeyen adım türü: {step.type}");
                    break;
            }
        }

        yield return StartCoroutine(ShowCompletion());
    }

    SequencedLessonData LoadLesson(string path)
    {
        TextAsset json = Resources.Load<TextAsset>(path);
        if (json == null)
        {
            Debug.LogError($"[SequencedLessonManager] JSON bulunamadı: Resources/{path}");
            return null;
        }

        SequencedLessonData data = JsonUtility.FromJson<SequencedLessonData>(json.text);
        if (data == null || data.steps == null)
        {
            Debug.LogError($"[SequencedLessonManager] JSON okunamadı: Resources/{path}");
            return null;
        }

        foreach (LessonSequenceStep step in data.steps)
        {
            if (step?.pointClick == null) continue;
            step.pointClick.wordId = step.pointClick.wordId?.Trim();
            step.pointClick.targetObjectId = step.pointClick.targetObjectId?.Trim();
        }
        return data;
    }

    IEnumerator ShowCompletion()
    {
        if (pointClickGame != null) pointClickGame.DisableAll();
        if (completionText != null)
            completionText.text = string.IsNullOrWhiteSpace(lessonData.completionMessage)
                ? $"{lessonData.lessonName} tamamlandı!"
                : lessonData.completionMessage;
        if (completionPanel != null)
        {
            completionPanel.SetActive(true);
            completionPanel.transform.SetAsLastSibling();
        }

        PlayerWordProgress.Instance?.SaveProgress();
        StoryProgress.CompleteActiveLevel();
        yield return null;
    }

    void BackToMainMenu()
    {
        PlayerWordProgress.Instance?.SaveProgress();
        StoryProgress.CancelActiveLevel();
        SceneNavigation.TryLoadStoryLevelSelect();
    }
}
