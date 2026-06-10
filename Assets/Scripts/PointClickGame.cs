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

    [Header("Feedback Süresi")]
    [SerializeField] float feedbackDuration = 1.5f;
    [SerializeField] int maxWrongAttempts = 2;

    List<ClickableObject> allObjects = new List<ClickableObject>();
    AudioSource audioSource;
    string currentTargetId;
    int wrongAttempts = 0;
    System.Action onTaskComplete;
    bool taskActive = false;
    bool processingClick = false; // Tıklama işlenirken yeni tıklamayı engelle

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        if (taskPanel) taskPanel.SetActive(false);
        allObjects.AddRange(FindObjectsByType<ClickableObject>(FindObjectsSortMode.None));
    }

    public void StartTask(WordTask task, System.Action onComplete)
    {
        onTaskComplete = onComplete;
        currentTargetId = task.targetObjectId;
        wrongAttempts = 0;
        taskActive = true;
        processingClick = false;

        if (taskPanel) taskPanel.SetActive(true);
        if (taskText) taskText.text = task.taskInstruction;
        if (taskTextTR) taskTextTR.text = task.taskInstructionTR;
        if (feedbackText) feedbackText.text = "";

        if (task.showHintOnFirst)
            ShowHintOnTarget();

        foreach (var obj in allObjects)
            obj.SetInteractable(true, OnObjectClicked);
    }

    void ShowHintOnTarget()
    {
        foreach (var obj in allObjects)
            if (obj.objectId == currentTargetId)
                obj.ShowHint(true);
    }

    void OnObjectClicked(string clickedId)
    {
        // Görev aktif değilse veya zaten bir tıklama işleniyorsa yoksay
        if (!taskActive || processingClick) return;

        if (clickedId == currentTargetId)
            StartCoroutine(HandleCorrect(clickedId));
        else
            StartCoroutine(HandleWrong(clickedId));
    }

    IEnumerator HandleCorrect(string objectId)
    {
        taskActive = false;
        processingClick = true;

        // Tüm objeleri hemen pasif et
        foreach (var obj in allObjects)
        {
            obj.SetInteractable(false);
            obj.ShowHint(false);
        }

        // Doğru objeyi vurgula
        foreach (var obj in allObjects)
            if (obj.objectId == objectId)
                obj.ShowCorrect();

        if (correctSound != null) audioSource.PlayOneShot(correctSound);
        if (feedbackText)
        {
            feedbackText.text = "✓ Doğru!";
            feedbackText.color = new Color(0.2f, 0.8f, 0.2f);
        }

        PlayerWordProgress.Instance?.RecordCorrect(objectId);

        yield return new WaitForSeconds(feedbackDuration);

        foreach (var obj in allObjects) obj.ResetVisual();
        if (taskPanel) taskPanel.SetActive(false);
        if (feedbackText) feedbackText.text = "";

        processingClick = false;
        onTaskComplete?.Invoke(); // Callback en sonda
    }

    IEnumerator HandleWrong(string objectId)
    {
        processingClick = true; // İşlem süresince yeni tıklamayı engelle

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

        PlayerWordProgress.Instance?.RecordWrong(currentTargetId);

        yield return new WaitForSeconds(feedbackDuration);

        if (feedbackText) feedbackText.text = "";
        processingClick = false; // Tekrar tıklamaya izin ver
        // taskActive hâlâ true, oyuncu tekrar deneyebilir
    }
}