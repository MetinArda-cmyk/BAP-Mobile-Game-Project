using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class SceneDialogueSystem : MonoBehaviour
{
    [Header("James Karakteri")]
    [SerializeField] RectTransform jamesTransform;
    [SerializeField] Image jamesImage;

    [Header("Diyalog Balonu")]
    [SerializeField] GameObject dialogueBubble;
    [SerializeField] TextMeshProUGUI dialogueText;
    [SerializeField] TextMeshProUGUI continueHint;

    [Header("Kelime Vurgu")]
    [SerializeField] GameObject wordPopup;           // Türkçe anlam popup'ı
    [SerializeField] TextMeshProUGUI wordPopupText;  // "cup = fincan"

    [Header("Animasyon Ayarları")]
    [SerializeField] float slideInDuration = 0.5f;
    [SerializeField] float slideOutDuration = 0.4f;
    [SerializeField] float typewriterSpeed = 0.04f;  // Saniyede bir karakter

    // James ekran dışı başlangıç pozisyonu (soldan girer)
    Vector3 jamesOffscreenPos;
    Vector3 jamesOnscreenPos;

    AudioSource audioSource;
    bool waitingForTap = false;

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();

        // James başlangıçta ekran dışında (sol taraf)
        if (jamesTransform != null)
        {
            jamesOnscreenPos = new Vector3(-300f, -200f, 0f); // James'in olması gereken pozisyon
            jamesOffscreenPos = jamesOnscreenPos + new Vector3(-Screen.width * 0.6f, 0f, 0f);
            jamesTransform.localPosition = jamesOffscreenPos;
        }

        HideAll();
    }

    void HideAll()
    {
        if (dialogueBubble) dialogueBubble.SetActive(false);
        if (wordPopup) wordPopup.SetActive(false);
        if (continueHint) continueHint.gameObject.SetActive(false);
    }

    // Ana Diyalog Akışı 

    public IEnumerator PlayIntroSequence(List<DialogueLine> lines, System.Action onComplete)
    {
        // James ekrana gir
        yield return StartCoroutine(SlideJamesIn());

        // Her diyalog satırını sırayla oynat
        foreach (var line in lines)
        {
            yield return StartCoroutine(ShowDialogueLine(line));
            yield return StartCoroutine(WaitForTap());
        }

        onComplete?.Invoke();
    }

    public IEnumerator SlideJamesIn()
    {
        if (jamesTransform == null) yield break;

        jamesTransform.localPosition = jamesOffscreenPos;
        float elapsed = 0f;

        while (elapsed < slideInDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / slideInDuration);
            jamesTransform.localPosition = Vector3.Lerp(jamesOffscreenPos, jamesOnscreenPos, t);
            yield return null;
        }

        jamesTransform.localPosition = jamesOnscreenPos;
    }

    public IEnumerator SlideJamesOut()
    {
        if (jamesTransform == null) yield break;

        if (dialogueBubble) dialogueBubble.SetActive(false);

        float elapsed = 0f;
        Vector3 startPos = jamesTransform.localPosition;

        while (elapsed < slideOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / slideOutDuration);
            jamesTransform.localPosition = Vector3.Lerp(startPos, jamesOffscreenPos, t);
            yield return null;
        }
    }

    IEnumerator ShowDialogueLine(DialogueLine line)
    {
        if (dialogueBubble) dialogueBubble.SetActive(true);
        if (continueHint) continueHint.gameObject.SetActive(false);

        // Ses çal
        if (!string.IsNullOrEmpty(line.audioFile))
        {
            AudioClip clip = Resources.Load<AudioClip>($"Audio/Dialogue/{line.audioFile}");
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        // Typewriter efekti — vurgulu kelimeyi renkli göster
        yield return StartCoroutine(TypewriterEffect(line.text, line.highlightWord));

        // Dokun ipucu
        if (continueHint) continueHint.gameObject.SetActive(true);
    }

    IEnumerator TypewriterEffect(string fullText, string highlightWord)
    {
        if (dialogueText == null) yield break;

        dialogueText.text = "";

        // Kelimeyi TMP rich text ile vurgula
        string processedText = fullText;
        if (!string.IsNullOrEmpty(highlightWord))
        {
            processedText = fullText.Replace(
                highlightWord,
                $"<color=#FFD700><u>{highlightWord}</u></color>"
            );
        }

        // Karakter karakter yaz (TMP rich tag'lerini atlayarak)
        for (int i = 0; i <= processedText.Length; i++)
        {
            dialogueText.text = processedText.Substring(0, i);
            // Tag başlangıcındaysa hızlıca atla
            if (i < processedText.Length && processedText[i] == '<')
            {
                int closeIdx = processedText.IndexOf('>', i);
                if (closeIdx > 0) i = closeIdx;
            }
            yield return new WaitForSeconds(typewriterSpeed);
        }

        dialogueText.text = processedText;
    }

    IEnumerator WaitForTap()
    {
        waitingForTap = true;

        while (waitingForTap)
        {
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
                waitingForTap = false;

            // Editor'da mouse ile test 
            if (Input.GetMouseButtonDown(0))
                waitingForTap = false;

            yield return null;
        }

        yield return new WaitForSeconds(0.1f);
    }

    // Kelime Popup 

    public IEnumerator ShowWordPopup(string english, string turkish, float duration = 2f)
    {
        if (wordPopup == null) yield break;

        if (wordPopupText) wordPopupText.text = $"{english} = {turkish}";
        wordPopup.SetActive(true);

        // Fade in
        CanvasGroup cg = wordPopup.GetComponent<CanvasGroup>();
        if (cg == null) cg = wordPopup.AddComponent<CanvasGroup>();

        yield return StartCoroutine(FadeCanvasGroup(cg, 0f, 1f, 0.2f));
        yield return new WaitForSeconds(duration);
        yield return StartCoroutine(FadeCanvasGroup(cg, 1f, 0f, 0.3f));

        wordPopup.SetActive(false);
    }

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
    {
        float elapsed = 0f;
        cg.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        cg.alpha = to;
    }
}