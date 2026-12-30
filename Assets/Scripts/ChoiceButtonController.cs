using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ChoiceButtonController : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI buttonText;
    [SerializeField] Image buttonImage;

    [Header("Görsel")]
    [SerializeField] Sprite defaultButtonSprite;

    [Header("Renkler")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color correctColor = new Color(0.45f, 0.88f, 0.45f);
    [SerializeField] Color wrongColor = new Color(0.92f, 0.4f, 0.4f);
    [SerializeField] Color disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.9f);

    const string DefaultSpriteResourcePath = "Button Images/New Designs/Sliced/btn_secondary_shadow";

    Button button;
    string optionId;
    System.Action<string> onSelected;

    void Awake()
    {
        button = GetComponent<Button>();
        if (buttonImage == null) buttonImage = GetComponent<Image>();
        if (buttonText == null) buttonText = GetComponentInChildren<TextMeshProUGUI>();

        if (defaultButtonSprite == null)
            defaultButtonSprite = Resources.Load<Sprite>(DefaultSpriteResourcePath);

        if (buttonImage != null && defaultButtonSprite != null)
        {
            if (buttonImage.sprite == null || buttonImage.sprite.name == "UISprite")
                buttonImage.sprite = defaultButtonSprite;
            buttonImage.type = Image.Type.Sliced;
            buttonImage.pixelsPerUnitMultiplier = 1f;
        }

        if (buttonText != null && buttonText.color.r > 0.75f && buttonText.color.g > 0.75f && buttonText.color.b > 0.75f)
            buttonText.color = new Color(0.20f, 0.16f, 0.14f, 1f);
    }

    public void Setup(ChoiceOption option, System.Action<string> callback)
    {
        optionId = option.optionId;
        onSelected = callback;
        if (buttonText) buttonText.text = option.text;
        SetNormal();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnClicked);
        button.interactable = true;
    }

    public void ReEnable()
    {
        button.interactable = true;
        SetNormal();
    }

    void OnClicked() => onSelected?.Invoke(optionId);

    public void SetNormal()
    {
        StopAllCoroutines();
        if (buttonImage) buttonImage.color = normalColor;
        transform.localScale = Vector3.one;
    }

    public void SetCorrect()
    {
        StopAllCoroutines();
        if (buttonImage) buttonImage.color = correctColor;
        StartCoroutine(CorrectAnimation());
    }

    public void SetWrong()
    {
        StopAllCoroutines();
        StartCoroutine(WrongAnimation());
    }

    public void SetDisabled()
    {
        button.interactable = false;
        if (buttonImage) buttonImage.color = disabledColor;
    }

    IEnumerator CorrectAnimation()
    {
        float elapsed = 0f;
        while (elapsed < 0.15f)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.1f, elapsed / 0.15f);
            yield return null;
        }
        elapsed = 0f;
        while (elapsed < 0.15f)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(Vector3.one * 1.1f, Vector3.one, elapsed / 0.15f);
            yield return null;
        }
        transform.localScale = Vector3.one;
    }

    IEnumerator WrongAnimation()
    {
        if (buttonImage) buttonImage.color = wrongColor;
        Vector3 startPos = transform.localPosition;
        float elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;
            float x = Mathf.Sin(elapsed * 40f) * 10f * (1f - elapsed / 0.3f);
            transform.localPosition = startPos + new Vector3(x, 0f, 0f);
            yield return null;
        }
        transform.localPosition = startPos;
    }
}