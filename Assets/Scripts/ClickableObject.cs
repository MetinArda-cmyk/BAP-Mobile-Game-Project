using UnityEngine;
using UnityEngine.UI;
using System.Collections;
public class ClickableObject : MonoBehaviour
{
    [Header("Obje Kimliği")]
    public string objectId;  // LessonData'daki targetObjectId ile eşleşmeli

    [Header("Görsel")]
    [SerializeField] Image objectImage;
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color hintColor = new Color(1f, 0.95f, 0.5f, 1f);    // Sarımsı ipucu
    [SerializeField] Color correctColor = new Color(0.5f, 1f, 0.5f, 1f);  // Yeşil doğru
    [SerializeField] Color wrongColor = new Color(1f, 0.4f, 0.4f, 1f);    // Kırmızı yanlış

    [Header("Parıltı (Hint)")]
    [SerializeField] GameObject glowEffect;  // Objenin etrafındaki parıltı objesi

    bool isInteractable = false;
    System.Action<string> onClickCallback;
    Coroutine hintPulseCoroutine;

    void Awake()
    {
        objectId = objectId.Trim();
        if (objectImage == null) objectImage = GetComponent<Image>();
        if (glowEffect != null) glowEffect.SetActive(false);

        // Button yoksa otomatik ekle
        Button btn = GetComponent<Button>();
        if (btn == null) btn = gameObject.AddComponent<Button>();
        btn.onClick.AddListener(OnObjectClicked);
    
        // Button'ın görsel transition'ını kapat, kendi animasyonlarımız var
        btn.transition = Selectable.Transition.None;
        btn.interactable = isInteractable;
        if (objectImage != null) objectImage.raycastTarget = isInteractable;
    }

    //  Dışarıdan kontrol
    
    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        StopAllCoroutines();
        gameObject.SetActive(false);
    }
    public void SetInteractable(bool state, System.Action<string> callback = null)
    {
        isInteractable = state;
        onClickCallback = callback;
        Button btn = GetComponent<Button>();
        if (btn != null) btn.interactable = state;
        if (objectImage != null) objectImage.raycastTarget = state;
    }

    public void ShowHint(bool show)
    {
        if (glowEffect != null) glowEffect.SetActive(show);

        if (hintPulseCoroutine != null)
        {
            StopCoroutine(hintPulseCoroutine);
            hintPulseCoroutine = null;
        }

        if (!show)
        {
            if (objectImage != null) objectImage.color = normalColor;
            return;
        }

        if (objectImage != null) objectImage.color = hintColor;
        hintPulseCoroutine = StartCoroutine(PulseHint());
    }

    public void ShowCorrect()
    {
        ShowHint(false);
        if (objectImage != null) objectImage.color = correctColor;
        StartCoroutine(CorrectAnimation());
    }

    public void ShowWrong()
    {
        StartCoroutine(WrongAnimation());
    }

    public void ResetVisual()
    {
        StopAllCoroutines();
        ShowHint(false);
        if (objectImage != null) objectImage.color = normalColor;
        transform.localScale = Vector3.one;
    }

    //Tıklama

    public void OnObjectClicked()
    {
        if (!isInteractable) return;
        onClickCallback?.Invoke(objectId);
    }

    // Animasyonlar 

    IEnumerator PulseHint()
    {
        while (true)
        {
            float elapsed = 0f;
            float duration = 0.8f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.PingPong(elapsed * 2f, 1f);
                if (objectImage) objectImage.color = Color.Lerp(normalColor, hintColor, t);
                yield return null;
            }
        }

    }

    IEnumerator CorrectAnimation()
    {
        // Scale up → down
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration / 2f);
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.3f, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < duration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration / 2f);
            transform.localScale = Vector3.Lerp(Vector3.one * 1.3f, Vector3.one, t);
            yield return null;
        }

        transform.localScale = Vector3.one;
    }

    IEnumerator WrongAnimation()
    {
        // Sağa sola salla (shake)
        Color original = objectImage != null ? objectImage.color : Color.white;
        if (objectImage) objectImage.color = wrongColor;

        float duration = 0.4f;
        float elapsed = 0f;
        Vector3 startPos = transform.localPosition;
        float shakeAmount = 15f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float x = Mathf.Sin(elapsed * 40f) * shakeAmount * (1f - elapsed / duration);
            transform.localPosition = startPos + new Vector3(x, 0f, 0f);
            yield return null;
        }

        transform.localPosition = startPos;
        if (objectImage) objectImage.color = original;
    }
}
