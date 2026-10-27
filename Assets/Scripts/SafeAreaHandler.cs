using UnityEngine;

/// Notch, Dynamic Island, punch-hole kameralarda UI'yi güvende tutar.

[RequireComponent(typeof(RectTransform))]
public class SafeAreaHandler : MonoBehaviour
{
    RectTransform rectTransform;
    Rect lastSafeArea = Rect.zero;
    int lastScreenWidth = -1;
    int lastScreenHeight = -1;
    bool isApplying;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySafeAreaIfNeeded(true);
    }

    void OnEnable()
    {
        ApplySafeAreaIfNeeded(true);
    }

    void OnRectTransformDimensionsChange()
    {
        ApplySafeAreaIfNeeded();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus) ApplySafeAreaIfNeeded();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus) ApplySafeAreaIfNeeded();
    }

    void ApplySafeAreaIfNeeded(bool force = false)
    {
        if (isApplying) return;

        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        Rect safeArea = Screen.safeArea;
        int screenWidth = Screen.width;
        int screenHeight = Screen.height;

        if (!force && safeArea == lastSafeArea &&
            screenWidth == lastScreenWidth && screenHeight == lastScreenHeight)
            return;

        lastSafeArea = safeArea;
        lastScreenWidth = screenWidth;
        lastScreenHeight = screenHeight;

        // Normalize et (0-1 arası)
        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x /= screenWidth;
        anchorMin.y /= screenHeight;
        anchorMax.x /= screenWidth;
        anchorMax.y /= screenHeight;

        isApplying = true;
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        // SafeArea üzerinde eski Inspector offsetleri varsa çentik payını
        // tekrar bozmasın; panel anchor'larına tam otursun.
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        isApplying = false;
    }
}
