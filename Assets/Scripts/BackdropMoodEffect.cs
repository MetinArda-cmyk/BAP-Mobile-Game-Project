using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Arka plan görseline iki şey ekler:
/// 1) Alttan yukarı sisli yeşil bir ton (referans görseldeki hava).
/// 2) İzlenen paneller (diyalog balonu vb.) aktifken hafif blur.
///
/// Mevcut diyalog scriptlerine dokunmaz: sadece panellerin aktif olup olmadığına bakar.
/// Screen Space - Overlay canvas'ta çalışır, shader/grab pass gerektirmez.
/// Blur, sprite'ın küçültülmüş kopyasının bilinear büyütülmesiyle yapılır (mobilde ucuz).
///
/// Kurulum: Boş bir objeye ekle, Backdrop alanına arka plan Image'ını,
/// Focus While Active listesine DialogueBubble / DialoguePanel'i ver.
/// </summary>
[DisallowMultipleComponent]
public class BackdropMoodEffect : MonoBehaviour
{
    [Header("Hedef")]
    [Tooltip("Sprite'ı atanmış arka plan Image'ı (örn. SceneBackground).")]
    [SerializeField] Image backdrop;
    [Tooltip("Bunlardan herhangi biri aktifken blur açılır (örn. DialogueBubble).")]
    [SerializeField] GameObject[] focusWhileActive;
    [Tooltip("Bunlardan herhangi biri aktifken blur ve degrade kapanır (örn. TaskPanel / PointClick).")]
    [SerializeField] GameObject[] clearWhileActive;

    [Header("Blur")]
    [Tooltip("1 = çok hafif, 3 = orta, 5 = güçlü.")]
    [SerializeField, Range(1, 5)] int blurSteps = 1;
    [Tooltip("Blur katmanının maksimum opaklığı (düşük değer = daha hafif blur).")]
    [SerializeField, Range(0f, 1f)] float blurMaxAlpha = 0.4f;
    [SerializeField] float fadeDuration = 0.35f;

    [Header("Ton (özel degrade görseli veya otomatik sis)")]
    [Tooltip("Atanırsa otomatik yeşil sis yerine bu sprite kullanılır (örn. degradearayuz_overlay).")]
    [SerializeField] Sprite fogSprite;
    [Tooltip("Sprite Inspector'dan atanmazsa Resources altından yüklenir.")]
    [SerializeField] string fogSpriteResourcePath = "Bg Images/Text Backgrounds/degradearayuz_overlay";
    [SerializeField] Color tintColor = new Color32(0x51, 0x6D, 0x5F, 255);
    [Tooltip("Sisin başladığı yükseklik, ekranın üstünden itibaren (0 = en üst, 1 = en alt).")]
    [SerializeField, Range(0f, 1f)] float fogStart = 0.40f;
    [SerializeField, Range(0f, 1f)] float fogMaxAlpha = 0.75f;
    [Tooltip("Diyalog yokken sisin gücü (diyalogda 1'e çıkar).")]
    [SerializeField, Range(0f, 1f)] float idleTintStrength = 0.5f;

    RawImage blurImage;
    Graphic fogImage;
    RenderTexture[] blurChain;
    Texture2D fogTexture;
    float focus; // 0 = net, 1 = blur + tam ton

    void Start()
    {
        if (backdrop == null)
        {
            Debug.LogError("[BackdropMoodEffect] Backdrop atanmamış.");
            enabled = false;
            return;
        }

        BuildFog();
        BuildBlur();
        Apply();
    }

    void Update()
    {
        float target = IsFocusActive() ? 1f : 0f;
        if (Mathf.Approximately(focus, target)) return;

        focus = Mathf.MoveTowards(focus, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeDuration));
        Apply();
    }

    bool IsFocusActive()
    {
        if (clearWhileActive != null)
            foreach (GameObject go in clearWhileActive)
                if (go != null && go.activeInHierarchy) return false;

        if (focusWhileActive == null) return false;
        foreach (GameObject go in focusWhileActive)
            if (go != null && go.activeInHierarchy) return true;
        return false;
    }

    void Apply()
    {
        if (blurImage != null) blurImage.color = new Color(1f, 1f, 1f, blurMaxAlpha * focus);
        if (fogImage != null)
            fogImage.color = new Color(1f, 1f, 1f, fogMaxAlpha * Mathf.Lerp(idleTintStrength, 1f, focus));
    }

    // ─── Ton (üstten alta doğru artan yeşil sis) ──────────────────────────

    void BuildFog()
    {
        Sprite customSprite = fogSprite;
        if (customSprite == null && !string.IsNullOrWhiteSpace(fogSpriteResourcePath))
            customSprite = Resources.Load<Sprite>(fogSpriteResourcePath);

        // Sıra: [0] blur, [1] sis/degrade, sonra arka planın diğer çocukları (tıklanabilir objeler vb.).
        // Böylece oyun objeleri ton ve blur'un üstünde net kalır.
        if (customSprite != null)
        {
            Image spriteFog = CreateStretchedChild<Image>("BackdropFog", 1);
            spriteFog.sprite = customSprite;
            spriteFog.preserveAspect = false;
            fogImage = spriteFog;
            return;
        }

        if (!string.IsNullOrWhiteSpace(fogSpriteResourcePath))
        {
            Texture2D customTexture = Resources.Load<Texture2D>(fogSpriteResourcePath);
            if (customTexture != null)
            {
                RawImage texFog = CreateStretchedChild<RawImage>("BackdropFog", 1);
                texFog.texture = customTexture;
                fogImage = texFog;
                return;
            }
        }

        const int height = 128;
        fogTexture = new Texture2D(1, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int y = 0; y < height; y++)
        {
            // y = 0 en alt satır. fromTop: 0 en üst, 1 en alt.
            float fromTop = 1f - y / (float)(height - 1);
            float k = Mathf.InverseLerp(fogStart, 1f, fromTop);
            float alpha = Mathf.SmoothStep(0f, 1f, k);
            fogTexture.SetPixel(0, y, new Color(tintColor.r, tintColor.g, tintColor.b, alpha));
        }
        fogTexture.Apply();

        RawImage rawFog = CreateStretchedChild<RawImage>("BackdropFog", 1);
        rawFog.texture = fogTexture;
        fogImage = rawFog;
    }

    // ─── Blur (küçült → bilinear büyüt) ──────────────────────────────────

    void BuildBlur()
    {
        Sprite sprite = backdrop.sprite;
        if (sprite == null || sprite.texture == null)
        {
            Debug.LogWarning("[BackdropMoodEffect] Backdrop'ta sprite yok, blur oluşturulamadı.");
            return;
        }

        Texture source = sprite.texture;
        Rect rect = sprite.textureRect;
        Vector2 scale = new Vector2(rect.width / source.width, rect.height / source.height);
        Vector2 offset = new Vector2(rect.x / source.width, rect.y / source.height);

        int w = Mathf.Max(8, Mathf.RoundToInt(rect.width));
        int h = Mathf.Max(8, Mathf.RoundToInt(rect.height));

        blurChain = new RenderTexture[blurSteps];
        for (int i = 0; i < blurSteps; i++)
        {
            w = Mathf.Max(8, w / 2);
            h = Mathf.Max(8, h / 2);

            RenderTexture rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            rt.Create();
            blurChain[i] = rt;

            if (i == 0) Graphics.Blit(source, rt, scale, offset);
            else Graphics.Blit(blurChain[i - 1], rt);
        }

        blurImage = CreateStretchedChild<RawImage>("BackdropBlur", 0);
        blurImage.texture = blurChain[blurChain.Length - 1];
    }

    T CreateStretchedChild<T>(string childName, int siblingIndex) where T : Graphic
    {
        GameObject go = new GameObject(childName, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(backdrop.rectTransform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.SetSiblingIndex(siblingIndex);

        T graphic = go.AddComponent<T>();
        graphic.raycastTarget = false; // Tıklamaları engellemesin
        return graphic;
    }

    void OnDestroy()
    {
        if (blurChain != null)
        {
            foreach (RenderTexture rt in blurChain)
            {
                if (rt == null) continue;
                rt.Release();
                Destroy(rt);
            }
        }
        if (fogTexture != null) Destroy(fogTexture);
    }
}