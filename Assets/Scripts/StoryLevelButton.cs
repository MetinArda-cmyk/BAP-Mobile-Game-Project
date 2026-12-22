using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Elle tasarlanan tek bir yuvarlak seviye düğmesine eklenir.
/// Açık/kilitli görselleri düğmede değil, StoryLevelSelectManager'da tek yerden atanır.
/// Kilit overlay'i ve durum yazısı isteğe bağlıdır, boş bırakılabilir.
/// </summary>
[RequireComponent(typeof(Button))]
public class StoryLevelButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField, Min(0)] int levelIndex;
    [SerializeField] GameObject lockOverlay;
    [SerializeField] TextMeshProUGUI stateText;
    [SerializeField] Image backgroundImage;

    [Header("Basım Geri Bildirimi")]
    [SerializeField] float pressScale = 0.92f;
    [SerializeField] float pressAnimDuration = 0.08f;

    Button button;
    StoryLevelSelectManager levelSelectManager;
    bool clickListenerAdded;
    Vector3 baseScale = Vector3.one;
    bool baseScaleCaptured;
    Coroutine scaleRoutine;

    public int LevelIndex => levelIndex;

    void Awake()
    {
        EnsureReferences();
    }

    void OnDisable()
    {
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }
        if (baseScaleCaptured)
            transform.localScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button == null || !button.interactable) return;
        AnimateScale(baseScale * pressScale);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!baseScaleCaptured) return;
        AnimateScale(baseScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!baseScaleCaptured) return;
        AnimateScale(baseScale);
    }

    void AnimateScale(Vector3 targetScale)
    {
        if (!gameObject.activeInHierarchy)
        {
            transform.localScale = targetScale;
            return;
        }

        if (scaleRoutine != null) StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(ScaleTo(targetScale));
    }

    IEnumerator ScaleTo(Vector3 targetScale)
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, pressAnimDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            yield return null;
        }

        transform.localScale = targetScale;
        scaleRoutine = null;
    }

    public void SetState(
        StoryLevelSelectManager manager,
        bool unlocked,
        bool hasLevelData,
        Sprite unlockedSprite = null,
        Sprite lockedSprite = null,
        bool completed = false,
        Sprite completedSprite = null)
    {
        EnsureReferences();
        levelSelectManager = manager;

        gameObject.SetActive(hasLevelData);
        if (!hasLevelData) return;

        button.interactable = unlocked;

        if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
        if (stateText != null)
            stateText.text = !unlocked ? "KİLİTLİ" : (completed ? "TAMAMLANDI" : "AÇIK");

        if (backgroundImage != null)
        {
            Sprite target = !unlocked
                ? lockedSprite
                : (completed && completedSprite != null ? completedSprite : unlockedSprite);
            if (target != null) backgroundImage.sprite = target;
        }
    }

    void OnClicked()
    {
        levelSelectManager?.TryOpenLevel(levelIndex);
    }

    void EnsureReferences()
    {
        if (!baseScaleCaptured)
        {
            baseScale = transform.localScale;
            baseScaleCaptured = true;
        }
        if (button == null) button = GetComponent<Button>();
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();

        // Görseller hazır olduğu için hiçbir renk değişimi olmasın:
        // Button'ın kendi tint'i (özellikle kilitliyken gri Disabled rengi) sprite'ı boyamasın.
        if (button != null) button.transition = Selectable.Transition.None;
        if (backgroundImage != null) backgroundImage.color = Color.white;

        if (!clickListenerAdded && button != null)
        {
            button.onClick.AddListener(OnClicked);
            clickListenerAdded = true;
        }
    }
}