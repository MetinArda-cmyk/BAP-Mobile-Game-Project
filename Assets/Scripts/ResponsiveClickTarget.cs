using UnityEngine;

/// <summary>
/// Tıklanabilir UI alanını, arka plan görseli üzerinde yüzde koordinatla sabit tutar.
/// Inspector'da "Capture Current Layout" komutunu bir kez kullanmak yeterlidir.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ResponsiveClickTarget : MonoBehaviour
{
    [SerializeField] RectTransform referenceArea;
    [SerializeField] bool useNormalizedLayout;
    [SerializeField] Vector2 normalizedPosition = new Vector2(0.5f, 0.5f);
    [SerializeField] Vector2 normalizedSize = new Vector2(0.1f, 0.1f);

    RectTransform target;

    void Awake()
    {
        target = GetComponent<RectTransform>();
    }

    void OnEnable()
    {
        ApplyLayout();
    }

    void OnRectTransformDimensionsChange()
    {
        if (Application.isPlaying)
            ApplyLayout();
    }

    [ContextMenu("Capture Current Layout")]
    public void CaptureCurrentLayout()
    {
        EnsureTarget();
        if (referenceArea == null)
        {
            Debug.LogError("[ResponsiveClickTarget] Reference Area atanmadı.", this);
            return;
        }

        // Hedefi arka planın çocuğu yapar; ekrandaki mevcut konumunu korur.
        target.SetParent(referenceArea, true);
        Canvas.ForceUpdateCanvases();

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 min = referenceArea.InverseTransformPoint(corners[0]);
        Vector2 max = referenceArea.InverseTransformPoint(corners[2]);
        Rect area = referenceArea.rect;

        normalizedPosition = new Vector2(
            Mathf.InverseLerp(area.xMin, area.xMax, (min.x + max.x) * 0.5f),
            Mathf.InverseLerp(area.yMin, area.yMax, (min.y + max.y) * 0.5f)
        );
        normalizedSize = new Vector2(
            Mathf.Abs(max.x - min.x) / area.width,
            Mathf.Abs(max.y - min.y) / area.height
        );

        useNormalizedLayout = true;
        ApplyLayout();
    }

    void ApplyLayout()
    {
        EnsureTarget();
        if (!useNormalizedLayout || referenceArea == null ||
            referenceArea.rect.width <= 0f || referenceArea.rect.height <= 0f)
            return;

        target.anchorMin = normalizedPosition;
        target.anchorMax = normalizedPosition;
        target.pivot = new Vector2(0.5f, 0.5f);
        target.anchoredPosition = Vector2.zero;
        target.sizeDelta = new Vector2(
            referenceArea.rect.width * normalizedSize.x,
            referenceArea.rect.height * normalizedSize.y
        );
        target.localScale = Vector3.one;
    }

    void EnsureTarget()
    {
        if (target == null) target = GetComponent<RectTransform>();
    }
}
