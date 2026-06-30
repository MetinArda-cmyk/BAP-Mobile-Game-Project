using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class TMPLinkClickHandler : MonoBehaviour, IPointerClickHandler
{
    TextMeshProUGUI tmpText;
    System.Action<string> onWordClicked;

    void Awake()
    {
        tmpText = GetComponent<TextMeshProUGUI>();
    }

    public void SetCallback(System.Action<string> callback)
    {
        onWordClicked = callback;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Camera cam = eventData.pressEventCamera;
        int linkIndex = TMP_TextUtilities.FindIntersectingLink(tmpText, eventData.position, cam);

        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo = tmpText.textInfo.linkInfo[linkIndex];
            string word = linkInfo.GetLinkID();
            onWordClicked?.Invoke(word);
        }
    }
}