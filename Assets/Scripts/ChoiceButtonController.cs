using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ChoiceButtonController : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI buttonText;
    [SerializeField] Image buttonImage;

    [Header("Renkler")]
    [SerializeField] Color normalColor = new Color(0.95f, 0.95f, 0.95f);
    [SerializeField] Color correctColor = new Color(0.4f, 0.9f, 0.4f);
    [SerializeField] Color wrongColor = new Color(0.9f, 0.3f, 0.3f);
    [SerializeField] Color disabledColor = new Color(0.7f, 0.7f, 0.7f);

    Button button;
    string optionId;
    System.Action<string> onSelected;

    void Awake()
    {
        button = GetComponent<Button>();
        if (buttonImage == null) buttonImage = GetComponent<Image>();
        if (buttonText == null) buttonText = GetComponentInChildren<TextMeshProUGUI>();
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

    public void SetCorrect(bool playScaleAnimation = true)
    {
        StopAllCoroutines();
        if (buttonImage) buttonImage.color = correctColor;
        if (playScaleAnimation)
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
        if (buttonImage) buttonImage.color = normalColor;
    }
}