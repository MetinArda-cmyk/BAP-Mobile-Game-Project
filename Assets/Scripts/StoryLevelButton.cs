using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Elle tasarlanan tek bir yuvarlak seviye düğmesine eklenir.
/// Kilit görseli ve renk alanları isteğe bağlıdır.
/// </summary>
[RequireComponent(typeof(Button))]
public class StoryLevelButton : MonoBehaviour
{
    [SerializeField, Min(0)] int levelIndex;
    [SerializeField] GameObject lockOverlay;
    [SerializeField] TextMeshProUGUI stateText;
    [SerializeField] Image backgroundImage;
    [SerializeField] Color unlockedColor = Color.white;
    [SerializeField] Color lockedColor = new Color(0.38f, 0.38f, 0.38f, 1f);

    Button button;
    StoryLevelSelectManager levelSelectManager;
    bool clickListenerAdded;

    public int LevelIndex => levelIndex;

    void Awake()
    {
        EnsureReferences();
    }

    public void SetState(StoryLevelSelectManager manager, bool unlocked, bool hasLevelData)
    {
        EnsureReferences();
        levelSelectManager = manager;

        gameObject.SetActive(hasLevelData);
        if (!hasLevelData) return;

        button.interactable = unlocked;

        if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
        if (stateText != null) stateText.text = unlocked ? "AÇIK" : "KİLİTLİ";
        if (backgroundImage != null)
            backgroundImage.color = unlocked ? unlockedColor : lockedColor;

    }

    void OnClicked()
    {
        levelSelectManager?.TryOpenLevel(levelIndex);
    }

    void EnsureReferences()
    {
        if (button == null) button = GetComponent<Button>();
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
        if (!clickListenerAdded && button != null)
        {
            button.onClick.AddListener(OnClicked);
            clickListenerAdded = true;
        }
    }
}
