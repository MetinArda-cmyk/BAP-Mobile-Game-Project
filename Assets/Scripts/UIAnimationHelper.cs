using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

/// <summary>
/// Her butona ekle. Press, hover ve idle animasyonlarını yönetir.
/// </summary>
public class UIButtonAnimator : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Scale Animasyonu")]
    [SerializeField] float pressScale = 0.93f;
    [SerializeField] float hoverScale = 1.04f;
    [SerializeField] float animDuration = 0.1f;

    [Header("Renk Animasyonu (opsiyonel)")]
    [SerializeField] bool useColorAnimation = false;
    [SerializeField] Color pressColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    
    RectTransform rectTransform;
    Image buttonImage;
    Color originalColor;
    Vector3 originalScale;
    Coroutine currentAnim;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        buttonImage = GetComponent<Image>();
        originalScale = rectTransform.localScale;
        if (buttonImage) originalColor = buttonImage.color;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        AnimateTo(originalScale * pressScale);
        if (useColorAnimation && buttonImage)
            buttonImage.color = pressColor;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateTo(originalScale);
        if (useColorAnimation && buttonImage)
            buttonImage.color = originalColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Mobilde hover genellikle çalışmaz ama tablet için bırakıyoruz
        AnimateTo(originalScale * hoverScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        AnimateTo(originalScale);
    }

    void AnimateTo(Vector3 targetScale)
    {
        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(ScaleCoroutine(targetScale));
    }

    IEnumerator ScaleCoroutine(Vector3 target)
    {
        Vector3 start = rectTransform.localScale;
        float elapsed = 0f;

        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / animDuration);
            rectTransform.localScale = Vector3.Lerp(start, target, t);
            yield return null;
        }

        rectTransform.localScale = target;
    }
}