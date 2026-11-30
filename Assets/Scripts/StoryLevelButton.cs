using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Elle tasarlanan tek bir yuvarlak seviye düğmesine eklenir.
/// Açık/kilitli görselleri düğmede değil, StoryLevelSelectManager'da tek yerden atanır.
/// Kilit overlay'i ve durum yazısı isteğe bağlıdır, boş bırakılabilir.
/// </summary>
[RequireComponent(typeof(Button))]
public class StoryLevelButton : MonoBehaviour
{
    [SerializeField, Min(0)] int levelIndex;
    [SerializeField] GameObject lockOverlay;
    [SerializeField] TextMeshProUGUI stateText;
    [SerializeField] Image backgroundImage;

    Button button;
    StoryLevelSelectManager levelSelectManager;
    bool clickListenerAdded;

    public int LevelIndex => levelIndex;

    void Awake()
    {
        EnsureReferences();
    }

    public void SetState(
        StoryLevelSelectManager manager,
        bool unlocked,
        bool hasLevelData,
        Sprite unlockedSprite = null,
        Sprite lockedSprite = null)
    {
        EnsureReferences();
        levelSelectManager = manager;

        gameObject.SetActive(hasLevelData);
        if (!hasLevelData) return;

        button.interactable = unlocked;

        if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
        if (stateText != null) stateText.text = unlocked ? "AÇIK" : "KİLİTLİ";

        if (backgroundImage != null)
        {
            Sprite target = unlocked ? unlockedSprite : lockedSprite;
            if (target != null) backgroundImage.sprite = target;
        }
    }

    void OnClicked()
    {
        levelSelectManager?.TryOpenLevel(levelIndex);
    }

    void EnsureReferences()
    {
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