using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI-based star burst, shockwave frame, and OutBack button punch-scale VFX for correct answers.
/// Works inside any Screen Space - Overlay (or Camera/World) Canvas without changing Render Mode.
/// </summary>
public class CorrectAnswerVFX : MonoBehaviour
{
    public enum ParticleTheme
    {
        Star,
        Suitcase,
        WhiteboardMarker,
        RoomKey,
        Backpack,
        CoffeeCup,
        Sandwich,
        NameBadge,
        Pillow,
        ClothesHanger,
        Camera,
        MusicNote,
        Calendar
    }

    [Header("Theme")]
    [SerializeField] ParticleTheme particleTheme = ParticleTheme.Star;
    [Tooltip("Doluysa tema yerine bu özel sprite kullanılır.")]
    [SerializeField] Sprite customParticleSprite;

    [Header("Burst Settings")]
    [SerializeField] int minParticleCount = 18;
    [SerializeField] int maxParticleCount = 22;
    [SerializeField] float minLifetime = 0.6f;
    [SerializeField] float maxLifetime = 0.8f;

    [Header("Physics & Motion (UI Units)")]
    [SerializeField] float minHorizontalSpeed = 320f;
    [SerializeField] float maxHorizontalSpeed = 760f;
    [SerializeField] float minVerticalSpeed = 320f;
    [SerializeField] float maxVerticalSpeed = 780f;
    [SerializeField] float gravity = 1150f;
    [SerializeField] float drag = 1.1f;
    [SerializeField] float minAngularSpeed = -360f;
    [SerializeField] float maxAngularSpeed = 360f;

    [Header("Particle Appearance")]
    [SerializeField] Vector2 confettiSizeMin = new Vector2(25f, 40f);
    [SerializeField] Vector2 confettiSizeMax = new Vector2(40f, 60f);
    [SerializeField] float starSizeMin = 55f;
    [SerializeField] float starSizeMax = 90f;
    [Range(0f, 1f)]
    [SerializeField] float starRatio = 1f;

    [Header("Button Punch Scale")]
    [SerializeField] float punchScale = 1.1f;
    [SerializeField] float punchDuration = 0.15f;

    [Header("Shockwave Frame")]
    [SerializeField] float shockwaveDuration = 0.45f;
    [SerializeField] float shockwaveExpandPixels = 90f;
    [SerializeField] Color shockwaveColor = new Color(0.55f, 0.95f, 0.58f, 0.9f);

    [Header("Color Palette")]
    [SerializeField] Color[] palette = new Color[]
    {
        new Color(0.298f, 0.686f, 0.314f, 1f), // #4CAF50
        new Color(0.400f, 0.733f, 0.416f, 1f), // #66BB6A
        new Color(0.506f, 0.780f, 0.518f, 1f), // #81C784
        new Color(1.000f, 0.835f, 0.310f, 1f), // #FFD54F
        new Color(1.000f, 0.792f, 0.157f, 1f), // #FFCA28
        Color.white
    };

    class ParticleInstance
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float angularVelocity;
        public float elapsed;
        public float lifetime;
        public Color baseColor;
        public bool active;
    }

    RectTransform containerRect;
    readonly List<ParticleInstance> pool = new List<ParticleInstance>();
    readonly List<ParticleInstance> activeParticles = new List<ParticleInstance>();
    readonly Dictionary<RectTransform, Coroutine> activePunchCoroutines = new Dictionary<RectTransform, Coroutine>();

    Sprite confettiSprite;
    Sprite starSprite;
    Sprite suitcaseSprite;
    Sprite markerSprite;
    Sprite roomKeySprite;
    Sprite backpackSprite;
    Sprite coffeeCupSprite;
    Sprite sandwichSprite;
    Sprite nameBadgeSprite;
    Sprite pillowSprite;
    Sprite hangerSprite;
    Sprite cameraSprite;
    Sprite musicNoteSprite;
    Sprite calendarSprite;
    Sprite shockwaveSprite;
    Texture2D confettiTexture;
    Texture2D starTexture;
    Texture2D suitcaseTexture;
    Texture2D markerTexture;
    Texture2D roomKeyTexture;
    Texture2D backpackTexture;
    Texture2D coffeeCupTexture;
    Texture2D sandwichTexture;
    Texture2D nameBadgeTexture;
    Texture2D pillowTexture;
    Texture2D hangerTexture;
    Texture2D cameraTexture;
    Texture2D musicNoteTexture;
    Texture2D calendarTexture;
    Texture2D shockwaveTexture;

    void Awake()
    {
        containerRect = GetComponent<RectTransform>();
        CreateProceduralSprites();
        PrewarmPool(maxParticleCount);
    }

    void OnDestroy()
    {
        if (confettiSprite != null) Destroy(confettiSprite);
        if (starSprite != null) Destroy(starSprite);
        if (suitcaseSprite != null) Destroy(suitcaseSprite);
        if (markerSprite != null) Destroy(markerSprite);
        if (roomKeySprite != null) Destroy(roomKeySprite);
        if (backpackSprite != null) Destroy(backpackSprite);
        if (coffeeCupSprite != null) Destroy(coffeeCupSprite);
        if (sandwichSprite != null) Destroy(sandwichSprite);
        if (nameBadgeSprite != null) Destroy(nameBadgeSprite);
        if (pillowSprite != null) Destroy(pillowSprite);
        if (hangerSprite != null) Destroy(hangerSprite);
        if (cameraSprite != null) Destroy(cameraSprite);
        if (musicNoteSprite != null) Destroy(musicNoteSprite);
        if (calendarSprite != null) Destroy(calendarSprite);
        if (shockwaveSprite != null) Destroy(shockwaveSprite);
        if (confettiTexture != null) Destroy(confettiTexture);
        if (starTexture != null) Destroy(starTexture);
        if (suitcaseTexture != null) Destroy(suitcaseTexture);
        if (markerTexture != null) Destroy(markerTexture);
        if (roomKeyTexture != null) Destroy(roomKeyTexture);
        if (backpackTexture != null) Destroy(backpackTexture);
        if (coffeeCupTexture != null) Destroy(coffeeCupTexture);
        if (sandwichTexture != null) Destroy(sandwichTexture);
        if (nameBadgeTexture != null) Destroy(nameBadgeTexture);
        if (pillowTexture != null) Destroy(pillowTexture);
        if (hangerTexture != null) Destroy(hangerTexture);
        if (cameraTexture != null) Destroy(cameraTexture);
        if (musicNoteTexture != null) Destroy(musicNoteTexture);
        if (calendarTexture != null) Destroy(calendarTexture);
        if (shockwaveTexture != null) Destroy(shockwaveTexture);
    }

    /// <summary>
    /// Longest duration among particle lifetime, shockwave, and button punch-scale effects.
    /// </summary>
    public float MaxEffectDuration => Mathf.Max(maxLifetime, Mathf.Max(shockwaveDuration, punchDuration));

    /// <summary>
    /// Plays the OutBack punch-scale, shockwave light frame, and star burst from across targetButton.
    /// </summary>
    public void PlayCorrectAnswerVFX(RectTransform targetButton)
    {
        if (targetButton == null) return;

        if (containerRect == null)
            containerRect = GetComponent<RectTransform>();

        TriggerButtonPunch(targetButton);
        SpawnShockwave(targetButton);
        SpawnBurst(targetButton);
    }

    void TriggerButtonPunch(RectTransform targetButton)
    {
        if (activePunchCoroutines.TryGetValue(targetButton, out Coroutine running) && running != null)
            StopCoroutine(running);

        targetButton.localScale = Vector3.one;
        activePunchCoroutines[targetButton] = StartCoroutine(PunchScaleRoutine(targetButton));
    }

    IEnumerator PunchScaleRoutine(RectTransform target)
    {
        float upDuration = Mathf.Max(0.01f, punchDuration * 0.45f);
        float downDuration = Mathf.Max(0.01f, punchDuration * 0.55f);
        Vector3 peakScale = Vector3.one * punchScale;

        // 1.0 -> 1.1 with OutBack easing
        float elapsed = 0f;
        while (elapsed < upDuration)
        {
            if (target == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / upDuration);
            float eased = EaseOutBack(t);
            target.localScale = Vector3.LerpUnclamped(Vector3.one, peakScale, eased);
            yield return null;
        }

        // 1.1 -> 1.0 smooth settle
        elapsed = 0f;
        while (elapsed < downDuration)
        {
            if (target == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / downDuration);
            float eased = t * t * (3f - 2f * t);
            target.localScale = Vector3.LerpUnclamped(peakScale, Vector3.one, eased);
            yield return null;
        }

        if (target != null)
            target.localScale = Vector3.one;

        activePunchCoroutines.Remove(target);
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float tm1 = t - 1f;
        return 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
    }

    void SpawnShockwave(RectTransform targetButton)
    {
        GameObject go = new GameObject("VFX_Shockwave", typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(containerRect, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        Vector3 worldCenter = targetButton.TransformPoint(targetButton.rect.center);
        rt.anchoredPosition = containerRect.InverseTransformPoint(worldCenter);
        rt.sizeDelta = targetButton.rect.size;

        Image img = go.GetComponent<Image>();
        img.sprite = shockwaveSprite;
        img.type = Image.Type.Sliced;
        img.color = shockwaveColor;
        img.raycastTarget = false;

        StartCoroutine(ShockwaveRoutine(go, rt, img, targetButton.rect.size));
    }

    IEnumerator ShockwaveRoutine(GameObject go, RectTransform rt, Image img, Vector2 startSize)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, shockwaveDuration);
        Color baseCol = shockwaveColor;

        while (elapsed < duration)
        {
            if (go == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic

            float expand = shockwaveExpandPixels * eased;
            rt.sizeDelta = startSize + new Vector2(expand * 1.4f, expand);

            Color c = baseCol;
            c.a = baseCol.a * (1f - t);
            img.color = c;
            yield return null;
        }

        if (go != null)
            Destroy(go);
    }

    void SpawnBurst(RectTransform targetButton)
    {
        Rect btnRect = targetButton.rect;
        float halfWidth = btnRect.width * 0.45f;
        float halfHeight = btnRect.height * 0.25f;

        Sprite themedSprite = GetActiveParticleSprite();

        int count = Random.Range(minParticleCount, maxParticleCount + 1);
        for (int i = 0; i < count; i++)
        {
            ParticleInstance p = AcquireParticle();
            bool isStar = Random.value <= starRatio;

            p.image.sprite = isStar ? themedSprite : confettiSprite;
            if (isStar)
            {
                float s = Random.Range(starSizeMin, starSizeMax);
                float aspect = 1f;
                if (themedSprite != null && themedSprite.rect.height > 0f)
                    aspect = themedSprite.rect.width / themedSprite.rect.height;
                p.rect.sizeDelta = aspect >= 1f
                    ? new Vector2(s, s / aspect)
                    : new Vector2(s * aspect, s);
            }
            else
            {
                p.rect.sizeDelta = new Vector2(
                    Random.Range(confettiSizeMin.x, confettiSizeMax.x),
                    Random.Range(confettiSizeMin.y, confettiSizeMax.y)
                );
            }

            // Spawn from different points across the button's width
            float offsetX = Random.Range(-halfWidth, halfWidth);
            float offsetY = Random.Range(-halfHeight, halfHeight);
            Vector2 localInButton = btnRect.center + new Vector2(offsetX, offsetY);
            Vector3 worldPoint = targetButton.TransformPoint(localInButton);
            p.rect.anchoredPosition = containerRect.InverseTransformPoint(worldPoint);

            p.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            p.rect.localScale = Vector3.one;

            // Bias horizontal direction outward from spawn side so particles spill left, right, and top
            float dirX = Mathf.Abs(offsetX) > halfWidth * 0.2f
                ? Mathf.Sign(offsetX)
                : (Random.value < 0.5f ? -1f : 1f);
            float vx = dirX * Random.Range(minHorizontalSpeed, maxHorizontalSpeed);
            float vy = Random.Range(minVerticalSpeed, maxVerticalSpeed);

            p.velocity = new Vector2(vx, vy);
            p.angularVelocity = Random.Range(minAngularSpeed, maxAngularSpeed);
            p.elapsed = 0f;
            p.lifetime = Random.Range(minLifetime, maxLifetime);
            p.baseColor = palette != null && palette.Length > 0
                ? palette[Random.Range(0, palette.Length)]
                : Color.white;
            p.baseColor.a = 1f;
            p.image.color = p.baseColor;
            p.active = true;
            p.rect.gameObject.SetActive(true);

            activeParticles.Add(p);
        }
    }

    void Update()
    {
        if (activeParticles.Count == 0) return;

        float dt = Time.deltaTime;
        for (int i = activeParticles.Count - 1; i >= 0; i--)
        {
            ParticleInstance p = activeParticles[i];
            p.elapsed += dt;

            if (p.elapsed >= p.lifetime)
            {
                ReleaseParticle(p, i);
                continue;
            }

            float damping = Mathf.Max(0f, 1f - drag * dt);
            p.velocity.x *= damping;
            p.velocity.y = p.velocity.y * damping - gravity * dt;

            p.rect.anchoredPosition += p.velocity * dt;
            p.rect.Rotate(0f, 0f, p.angularVelocity * dt);

            float progress = p.elapsed / p.lifetime;
            float alpha = progress < 0.35f
                ? 1f
                : 1f - Mathf.InverseLerp(0.35f, 1f, progress);

            Color c = p.baseColor;
            c.a = alpha;
            p.image.color = c;
        }
    }

    void PrewarmPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            ParticleInstance p = CreateParticleObject();
            p.rect.gameObject.SetActive(false);
            pool.Add(p);
        }
    }

    ParticleInstance AcquireParticle()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].active)
                return pool[i];
        }

        ParticleInstance created = CreateParticleObject();
        pool.Add(created);
        return created;
    }

    void ReleaseParticle(ParticleInstance p, int activeIndex)
    {
        p.active = false;
        p.rect.gameObject.SetActive(false);
        activeParticles.RemoveAt(activeIndex);
    }

    ParticleInstance CreateParticleObject()
    {
        GameObject go = new GameObject("VFX_Particle", typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(containerRect, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;

        return new ParticleInstance
        {
            rect = rt,
            image = img,
            active = false
        };
    }

    void CreateProceduralSprites()
    {
        // Solid 4x4 white sprite for rectangular confetti fallback
        confettiTexture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] solidPixels = new Color[16];
        for (int i = 0; i < solidPixels.Length; i++) solidPixels[i] = Color.white;
        confettiTexture.SetPixels(solidPixels);
        confettiTexture.Apply();
        confettiSprite = Sprite.Create(confettiTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

        // 64x64 crisp 5-point star sprite
        const int size = 64;
        starTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        starTexture.wrapMode = TextureWrapMode.Clamp;
        starTexture.filterMode = FilterMode.Bilinear;
        Color[] starPixels = new Color[size * size];
        float center = (size - 1) * 0.5f;

        const float outerRadius = 0.92f;
        const float innerRadius = 0.40f;
        const float sector = Mathf.PI / 5f;
        Vector2 tip = new Vector2(outerRadius, 0f);
        Vector2 valley = new Vector2(innerRadius * Mathf.Cos(sector), innerRadius * Mathf.Sin(sector));
        Vector2 edge = valley - tip;
        Vector2 outwardNormal = new Vector2(edge.y, -edge.x).normalized;
        float aaWidth = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x - center) / center;
                float py = (y - center) / center;
                float dist = Mathf.Sqrt(px * px + py * py);
                float angle = Mathf.Atan2(px, py);
                float localAngle = Mathf.Abs(Mathf.Repeat(angle, 2f * sector) - sector);

                Vector2 p = new Vector2(dist * Mathf.Cos(localAngle), dist * Mathf.Sin(localAngle));
                float signedDist = Vector2.Dot(p - tip, outwardNormal);
                float alpha = Mathf.Clamp01(0.5f - signedDist / aaWidth);
                starPixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        starTexture.SetPixels(starPixels);
        starTexture.Apply();
        starSprite = Sprite.Create(starTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));

        // 64x64 9-sliced thin rounded-rect outline for shockwave frame
        shockwaveTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        shockwaveTexture.wrapMode = TextureWrapMode.Clamp;
        shockwaveTexture.filterMode = FilterMode.Bilinear;
        Color[] framePixels = new Color[size * size];

        const float boxHalf = 29f;
        const float cornerRadius = 10f;
        const float borderThickness = 3.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - center) - (boxHalf - cornerRadius);
                float dy = Mathf.Abs(y - center) - (boxHalf - cornerRadius);
                float qx = Mathf.Max(dx, 0f);
                float qy = Mathf.Max(dy, 0f);
                float sdf = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - cornerRadius;

                // Thin ring right along sdf == 0 (inside [-borderThickness, 0])
                float outerAlpha = Mathf.Clamp01(0.5f - sdf);
                float innerAlpha = Mathf.Clamp01(0.5f + (sdf + borderThickness));
                float alpha = outerAlpha * innerAlpha;
                framePixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        shockwaveTexture.SetPixels(framePixels);
        shockwaveTexture.Apply();
        shockwaveSprite = Sprite.Create(
            shockwaveTexture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(16f, 16f, 16f, 16f)
        );

        CreateSuitcaseSprite();
        CreateMarkerSprite();
        CreateRoomKeySprite();
        CreateBackpackSprite();
        CreateCoffeeCupSprite();
        CreateSandwichSprite();
        CreateNameBadgeSprite();
        CreatePillowSprite();
        CreateClothesHangerSprite();
        CreateCameraSprite();
        CreateMusicNoteSprite();
        CreateCalendarSprite();
    }

    Sprite GetActiveParticleSprite()
    {
        if (customParticleSprite != null)
            return customParticleSprite;

        if (particleTheme == ParticleTheme.Suitcase)
            return suitcaseSprite != null ? suitcaseSprite : starSprite;

        if (particleTheme == ParticleTheme.WhiteboardMarker)
            return markerSprite != null ? markerSprite : starSprite;

        if (particleTheme == ParticleTheme.RoomKey)
            return roomKeySprite != null ? roomKeySprite : starSprite;

        if (particleTheme == ParticleTheme.Backpack)
            return backpackSprite != null ? backpackSprite : starSprite;

        if (particleTheme == ParticleTheme.CoffeeCup)
            return coffeeCupSprite != null ? coffeeCupSprite : starSprite;

        if (particleTheme == ParticleTheme.Sandwich)
            return sandwichSprite != null ? sandwichSprite : starSprite;

        if (particleTheme == ParticleTheme.NameBadge)
            return nameBadgeSprite != null ? nameBadgeSprite : starSprite;

        if (particleTheme == ParticleTheme.Pillow)
            return pillowSprite != null ? pillowSprite : starSprite;

        if (particleTheme == ParticleTheme.ClothesHanger)
            return hangerSprite != null ? hangerSprite : starSprite;

        if (particleTheme == ParticleTheme.Camera)
            return cameraSprite != null ? cameraSprite : starSprite;

        if (particleTheme == ParticleTheme.MusicNote)
            return musicNoteSprite != null ? musicNoteSprite : starSprite;

        if (particleTheme == ParticleTheme.Calendar)
            return calendarSprite != null ? calendarSprite : starSprite;

        return starSprite;
    }

    void CreateSuitcaseSprite()
    {
        const int size = 128;
        suitcaseTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        suitcaseTexture.wrapMode = TextureWrapMode.Clamp;
        suitcaseTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            // v = +1 top, -1 bottom
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                // Suitcase body (1.48 x 1.00 -> ~1.48:1 natural luggage ratio)
                float dBody = SdRoundBox(u, v, 0f, -0.09f, 0.74f, 0.50f, 0.13f);

                // Top arched carrying handle with hollow cutout
                float dHandleOuter = SdRoundBox(u, v, 0f, 0.48f, 0.27f, 0.16f, 0.07f);
                float dHandleInner = SdRoundBox(u, v, 0f, 0.46f, 0.155f, 0.08f, 0.03f);
                float dHandle = Mathf.Max(dHandleOuter, -dHandleInner);

                // Handle mounts connecting arch to body
                float dMountL = SdRoundBox(u, v, -0.21f, 0.42f, 0.07f, 0.05f, 0.02f);
                float dMountR = SdRoundBox(u, v, 0.21f, 0.42f, 0.07f, 0.05f, 0.02f);

                // Bottom wheels / feet
                float dWheelL = SdRoundBox(u, v, -0.49f, -0.63f, 0.10f, 0.07f, 0.04f);
                float dWheelR = SdRoundBox(u, v, 0.49f, -0.63f, 0.10f, 0.07f, 0.04f);

                float bodyA = Mathf.Clamp01(0.5f - dBody / aa);
                float handleA = Mathf.Clamp01(0.5f - Mathf.Min(dHandle, Mathf.Min(dMountL, dMountR)) / aa);
                float wheelA = Mathf.Clamp01(0.5f - Mathf.Min(dWheelL, dWheelR) / aa);

                float alpha = Mathf.Max(bodyA, Mathf.Max(handleA, wheelA));
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float shade = 0.98f;
                if (bodyA < handleA && wheelA <= handleA)
                    shade = 0.88f;
                else if (wheelA > bodyA)
                    shade = 0.62f;

                if (bodyA > 0.01f)
                {
                    // Gentle vertical shading
                    float shadeBody = 1f - 0.10f * SmoothStep(0.35f, -0.58f, v);

                    // Two vertical luggage straps
                    float dStrap = Mathf.Min(Mathf.Abs(u + 0.40f) - 0.065f, Mathf.Abs(u - 0.40f) - 0.065f);
                    float strapMask = Mathf.Clamp01(0.5f - dStrap / aa);
                    shadeBody = Mathf.Lerp(shadeBody, 0.72f, strapMask);

                    // Subtle seams along strap edges
                    float seamL = Mathf.Abs(Mathf.Abs(u + 0.40f) - 0.065f) - 0.012f;
                    float seamR = Mathf.Abs(Mathf.Abs(u - 0.40f) - 0.065f) - 0.012f;
                    float seamMask = Mathf.Clamp01(0.5f - Mathf.Min(seamL, seamR) / aa);
                    shadeBody *= 1f - 0.18f * seamMask;

                    // Bright buckles/latches
                    float dBuckleL = SdRoundBox(u, v, -0.40f, 0.16f, 0.09f, 0.06f, 0.02f);
                    float dBuckleR = SdRoundBox(u, v, 0.40f, 0.16f, 0.09f, 0.06f, 0.02f);
                    float buckleMask = Mathf.Clamp01(0.5f - Mathf.Min(dBuckleL, dBuckleR) / aa);
                    shadeBody = Mathf.Lerp(shadeBody, 1f, buckleMask);

                    // Center luggage label outline
                    float dTag = SdRoundBox(u, v, 0f, -0.09f, 0.20f, 0.14f, 0.04f);
                    float dTagIn = SdRoundBox(u, v, 0f, -0.09f, 0.15f, 0.09f, 0.02f);
                    float tagRing = Mathf.Clamp01(0.5f - dTag / aa) * (1f - Mathf.Clamp01(0.5f - dTagIn / aa));
                    shadeBody *= 1f - 0.22f * tagRing;

                    // Subtle rounded-edge contour
                    float edgeDark = SmoothStep(-0.08f, 0f, dBody);
                    shadeBody *= 1f - 0.18f * edgeDark;

                    shade = Mathf.Lerp(shade, shadeBody, bodyA);
                }

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        suitcaseTexture.SetPixels(pixels);
        suitcaseTexture.Apply();
        suitcaseSprite = Sprite.Create(suitcaseTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float SdRoundBox(float px, float py, float cx, float cy, float hx, float hy, float r)
    {
        float dx = Mathf.Abs(px - cx) - (hx - r);
        float dy = Mathf.Abs(py - cy) - (hy - r);
        float qx = Mathf.Max(dx, 0f);
        float qy = Mathf.Max(dy, 0f);
        return Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
    }

    void CreateMarkerSprite()
    {
        const int size = 128;
        markerTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        markerTexture.wrapMode = TextureWrapMode.Clamp;
        markerTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;
        float cos45 = Mathf.Sqrt(0.5f);
        float sin45 = Mathf.Sqrt(0.5f);

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                // Diagonal local coords: s along marker (tip at -s, cap at +s), t across width
                float s = u * cos45 + v * sin45;
                float t = -u * sin45 + v * cos45;

                // Main barrel, back cap, tapered collar, chisel felt nib
                float dBarrel = SdRoundBox(s, t, 0.14f, 0f, 0.44f, 0.165f, 0.025f);
                float dCap = SdRoundBox(s, t, 0.65f, 0f, 0.135f, 0.165f, 0.055f);
                float dCollar = SdTrapezoidX(s, t, -0.52f, -0.27f, 0.085f, 0.162f);

                float dNibBox = SdTrapezoidX(s, t, -0.74f, -0.49f, 0.058f, 0.068f);
                float dChiselCut = (-0.69f - s) + 0.55f * t;
                float dNib = Mathf.Max(dNibBox, dChiselCut) - 0.012f;

                float barrelA = Mathf.Clamp01(0.5f - dBarrel / aa);
                float capA = Mathf.Clamp01(0.5f - dCap / aa);
                float collarA = Mathf.Clamp01(0.5f - dCollar / aa);
                float nibA = Mathf.Clamp01(0.5f - dNib / aa);

                float alpha = Mathf.Max(Mathf.Max(barrelA, capA), Mathf.Max(collarA, nibA));
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                // Cylindrical 3D sheen across marker thickness
                float cyl = 0.96f
                    + 0.08f * Mathf.Clamp01(1f - Mathf.Abs(t - 0.055f) / 0.11f)
                    - 0.18f * SmoothStep(-0.02f, -0.165f, t);

                float shade = 0.95f;
                if (nibA > 0.01f)
                    shade = 0.44f * (0.95f + 0.12f * Mathf.Clamp01(1f - Mathf.Abs(t) / 0.06f));

                if (collarA > 0.01f)
                {
                    float shadeCollar = 0.66f * cyl;
                    float ringC = Mathf.Clamp01(0.5f - (Mathf.Abs(s + 0.30f) - 0.018f) / aa);
                    shadeCollar *= 1f - 0.25f * ringC;
                    shade = Mathf.Lerp(shade, shadeCollar, collarA);
                }

                if (capA > 0.01f)
                    shade = Mathf.Lerp(shade, 0.58f * cyl, capA);

                if (barrelA > 0.01f)
                {
                    float shadeB = cyl;
                    // Marker wrapper label band + crisp stripe
                    float band = Mathf.Clamp01(0.5f - (Mathf.Abs(s - 0.14f) - 0.20f) / aa);
                    shadeB = Mathf.Lerp(shadeB, 0.80f * cyl, band);
                    float stripe = Mathf.Clamp01(0.5f - (Mathf.Abs(s - 0.21f) - 0.045f) / aa);
                    shadeB = Mathf.Lerp(shadeB, cyl, stripe);
                    // Seam before back cap
                    float capSeam = Mathf.Clamp01(0.5f - (Mathf.Abs(s - 0.56f) - 0.018f) / aa);
                    shadeB *= 1f - 0.30f * capSeam;
                    // Subtle edge contour
                    float edgeDark = SmoothStep(-0.025f, 0f, dBarrel);
                    shadeB *= 1f - 0.16f * edgeDark;
                    shade = Mathf.Lerp(shade, shadeB, barrelA);
                }

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        markerTexture.SetPixels(pixels);
        markerTexture.Apply();
        markerSprite = Sprite.Create(markerTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float SdTrapezoidX(float s, float t, float x0, float x1, float r0, float r1)
    {
        float k = Mathf.Clamp01((s - x0) / Mathf.Max(1e-5f, x1 - x0));
        float rAt = Mathf.Lerp(r0, r1, k);
        float dx = Mathf.Max(x0 - s, s - x1);
        float dy = Mathf.Abs(t) - rAt;
        if (dx > 0f && dy > 0f)
            return Mathf.Sqrt(dx * dx + dy * dy);
        return Mathf.Max(dx, dy);
    }

    void CreateRoomKeySprite()
    {
        const int size = 128;
        roomKeyTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        roomKeyTexture.wrapMode = TextureWrapMode.Clamp;
        roomKeyTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                // ISO key card ratio (~1.58:1)
                float dCard = SdRoundBox(u, v, 0f, 0f, 0.76f, 0.48f, 0.10f);
                float alpha = Mathf.Clamp01(0.5f - dCard / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                // Gentle diagonal card gloss sheen
                float sheen = 0.98f
                    - 0.10f * SmoothStep(0.45f, -0.50f, v)
                    + 0.05f * Mathf.Clamp01(1f - Mathf.Abs((u + v * 0.7f) - 0.18f) / 0.28f);
                float shade = sheen;

                // Dark top stripe (magnetic / header band)
                float dStripe = Mathf.Max(Mathf.Abs(v - 0.25f) - 0.085f, dCard);
                float stripeM = Mathf.Clamp01(0.5f - dStripe / aa);
                shade = Mathf.Lerp(shade, 0.50f * sheen, stripeM);

                // Contactless RFID wave arcs on the right
                float rx = u - 0.42f;
                float ry = v + 0.03f;
                if (rx > 0.02f && Mathf.Abs(ry) <= rx * 0.85f)
                {
                    float rDist = Mathf.Sqrt(rx * rx + ry * ry);
                    for (int a = 0; a < 3; a++)
                    {
                        float arcR = 0.11f + a * 0.08f;
                        float dArc = Mathf.Abs(rDist - arcR) - 0.022f;
                        float arcM = Mathf.Clamp01(0.5f - dArc / aa);
                        shade = Mathf.Lerp(shade, 0.56f * sheen, arcM);
                    }
                }

                // Smart chip on middle-left with contact grid lines
                float dChip = SdRoundBox(u, v, -0.39f, -0.05f, 0.165f, 0.125f, 0.032f);
                float chipM = Mathf.Clamp01(0.5f - dChip / aa);
                if (chipM > 0f)
                {
                    float cShade = 0.76f * sheen;
                    float hLine = Mathf.Clamp01(0.5f - (Mathf.Abs(v + 0.05f) - 0.012f) / aa);
                    float vLineL = Mathf.Clamp01(0.5f - (Mathf.Abs(u + 0.45f) - 0.012f) / aa);
                    float vLineR = Mathf.Clamp01(0.5f - (Mathf.Abs(u + 0.33f) - 0.012f) / aa);
                    float gridM = Mathf.Max(hLine, Mathf.Max(vLineL, vLineR));
                    cShade *= 1f - 0.35f * gridM;
                    float cEdge = SmoothStep(-0.022f, 0f, dChip);
                    cShade *= 1f - 0.28f * cEdge;
                    shade = Mathf.Lerp(shade, cShade, chipM);
                }

                // Minimal room info lines on bottom left
                float dLine1 = SdRoundBox(u, v, -0.30f, -0.30f, 0.24f, 0.032f, 0.016f);
                float dLine2 = SdRoundBox(u, v, 0.12f, -0.30f, 0.10f, 0.032f, 0.016f);
                float lineM = Mathf.Clamp01(0.5f - Mathf.Min(dLine1, dLine2) / aa);
                shade = Mathf.Lerp(shade, 0.64f * sheen, lineM);

                // Subtle outer edge bevel
                float edgeDark = SmoothStep(-0.04f, 0f, dCard);
                shade *= 1f - 0.18f * edgeDark;

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        roomKeyTexture.SetPixels(pixels);
        roomKeyTexture.Apply();
        roomKeySprite = Sprite.Create(roomKeyTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void CreateBackpackSprite()
    {
        const int size = 128;
        backpackTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        backpackTexture.wrapMode = TextureWrapMode.Clamp;
        backpackTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                // Top carry loop (hollow arch)
                float dLoopOut = SdRoundBox(u, v, 0f, 0.61f, 0.18f, 0.16f, 0.09f);
                float dLoopIn = SdRoundBox(u, v, 0f, 0.59f, 0.085f, 0.09f, 0.045f);
                float dLoop = Mathf.Max(dLoopOut, -dLoopIn);

                // Side pockets
                float dSideL = SdRoundBox(u, v, -0.49f, -0.34f, 0.11f, 0.22f, 0.075f);
                float dSideR = SdRoundBox(u, v, 0.49f, -0.34f, 0.11f, 0.22f, 0.075f);

                // Upright dome-top body (slightly wider near bottom)
                float taper = 0.06f * SmoothStep(0.45f, -0.55f, v);
                float hxBody = 0.42f + taper;
                float rTop = v > 0.05f ? 0.34f : 0.14f;
                float dBody = SdRoundBox(u, v, 0f, -0.04f, hxBody, 0.56f, rTop);

                float loopA = Mathf.Clamp01(0.5f - dLoop / aa);
                float sideA = Mathf.Clamp01(0.5f - Mathf.Min(dSideL, dSideR) / aa);
                float bodyA = Mathf.Clamp01(0.5f - dBody / aa);

                float alpha = Mathf.Max(Mathf.Max(loopA, sideA), bodyA);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float shade = 0.72f;

                if (sideA > 0.01f)
                {
                    float sSide = 0.76f - 0.10f * SmoothStep(-0.15f, -0.55f, v);
                    float bandTop = Mathf.Clamp01(0.5f - (Mathf.Abs(v + 0.17f) - 0.025f) / aa);
                    sSide *= 1f - 0.18f * bandTop;
                    shade = Mathf.Lerp(shade, sSide, sideA);
                }

                if (bodyA > 0.01f)
                {
                    float sBody = 0.99f - 0.11f * SmoothStep(0.50f, -0.58f, v);
                    sBody *= 0.97f + 0.05f * Mathf.Clamp01(1f - Mathf.Abs(u + 0.10f) / 0.32f);

                    // Top arched zipper seam
                    if (Mathf.Abs(u) < 0.36f)
                    {
                        float arcV = 0.16f - 0.18f * (u * u);
                        float zipTopM = Mathf.Clamp01(0.5f - (Mathf.Abs(v - arcV) - 0.015f) / aa);
                        sBody *= 1f - 0.24f * zipTopM;
                    }

                    // Upper front emblem patch
                    float dPatch = SdRoundBox(u, v, 0f, 0.26f, 0.10f, 0.065f, 0.025f);
                    float patchM = Mathf.Clamp01(0.5f - dPatch / aa);
                    sBody = Mathf.Lerp(sBody, 0.70f, patchM);
                    float dPatchIn = SdRoundBox(u, v, 0f, 0.26f, 0.065f, 0.032f, 0.012f);
                    float patchInM = Mathf.Clamp01(0.5f - dPatchIn / aa);
                    sBody = Mathf.Lerp(sBody, 0.94f, patchInM);

                    // Bottom front zipper pocket with pull tab
                    float dPkt = SdRoundBox(u, v, 0f, -0.26f, 0.31f, 0.21f, 0.075f);
                    float pktM = Mathf.Clamp01(0.5f - dPkt / aa);
                    if (pktM > 0f)
                    {
                        float sPkt = 0.87f - 0.09f * SmoothStep(-0.08f, -0.46f, v);
                        float pktRim = SmoothStep(-0.035f, 0f, dPkt);
                        sPkt *= 1f - 0.22f * pktRim;
                        float dPzip = SdRoundBox(u, v, 0f, -0.15f, 0.23f, 0.018f, 0.009f);
                        float pzipM = Mathf.Clamp01(0.5f - dPzip / aa);
                        sPkt *= 1f - 0.34f * pzipM;
                        float dPull = SdRoundBox(u, v, 0.13f, -0.20f, 0.026f, 0.042f, 0.012f);
                        float pullM = Mathf.Clamp01(0.5f - dPull / aa);
                        sPkt = Mathf.Lerp(sPkt, 1f, pullM);
                        sBody = Mathf.Lerp(sBody, sPkt, pktM);
                    }

                    // Outer rim shadow
                    float edgeDark = SmoothStep(-0.045f, 0f, dBody);
                    sBody *= 1f - 0.18f * edgeDark;
                    shade = Mathf.Lerp(shade, sBody, bodyA);
                }

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        backpackTexture.SetPixels(pixels);
        backpackTexture.Apply();
        backpackSprite = Sprite.Create(backpackTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void CreateCoffeeCupSprite()
    {
        const int size = 128;
        coffeeCupTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        coffeeCupTexture.wrapMode = TextureWrapMode.Clamp;
        coffeeCupTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                float dCup = SdTrapezoidY(u, v, -0.64f, 0.34f, 0.25f, 0.39f) - 0.03f;
                float dRim = SdRoundBox(u, v, 0f, 0.37f, 0.455f, 0.075f, 0.045f);
                float dLidTop = SdTrapezoidY(u, v, 0.42f, 0.57f, 0.38f, 0.31f) - 0.025f;

                float dAll = Mathf.Min(dCup, Mathf.Min(dRim, dLidTop));
                float alpha = Mathf.Clamp01(0.5f - dAll / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float cyl = 0.96f
                    + 0.08f * Mathf.Clamp01(1f - Mathf.Abs(u + 0.12f) / 0.28f)
                    - 0.18f * SmoothStep(0.05f, 0.42f, u);

                float cupA = Mathf.Clamp01(0.5f - dCup / aa);
                float rimA = Mathf.Clamp01(0.5f - dRim / aa);
                float lidA = Mathf.Clamp01(0.5f - dLidTop / aa);

                float shade = 0.98f * cyl;

                if (cupA > 0.01f)
                {
                    float sCup = cyl;
                    float underLid = SmoothStep(0.20f, 0.32f, v);
                    sCup *= 1f - 0.18f * underLid;

                    float sleeveM = Mathf.Clamp01(0.5f - (Mathf.Abs(v + 0.09f) - 0.22f) / aa);
                    if (sleeveM > 0f)
                    {
                        float sSlv = 0.72f * cyl;
                        float seamT = Mathf.Clamp01(0.5f - (Mathf.Abs(v - 0.13f) - 0.014f) / aa);
                        float seamB = Mathf.Clamp01(0.5f - (Mathf.Abs(v + 0.31f) - 0.014f) / aa);
                        sSlv *= 1f - 0.22f * Mathf.Max(seamT, seamB);

                        float logoDist = Mathf.Sqrt(u * u + (v + 0.09f) * (v + 0.09f));
                        float logoFill = Mathf.Clamp01(0.5f - (logoDist - 0.11f) / aa);
                        float logoRing = logoFill * (1f - Mathf.Clamp01(0.5f - (logoDist - 0.075f) / aa));
                        sSlv = Mathf.Lerp(sSlv, 0.98f * cyl, 0.55f * logoFill);
                        sSlv *= 1f - 0.16f * logoRing;

                        sCup = Mathf.Lerp(sCup, sSlv, sleeveM);
                    }

                    float edgeCup = SmoothStep(-0.04f, 0f, dCup);
                    sCup *= 1f - 0.14f * edgeCup;
                    shade = sCup;
                }

                if (lidA > 0.01f)
                {
                    float sLid = 0.62f * cyl;
                    float edgeLid = SmoothStep(-0.035f, 0f, dLidTop);
                    sLid *= 1f - 0.16f * edgeLid;
                    shade = Mathf.Lerp(shade, sLid, lidA);
                }

                if (rimA > 0.01f)
                {
                    float sRim = 0.68f * cyl;
                    float rimLine = Mathf.Clamp01(0.5f - (Mathf.Abs(v - 0.43f) - 0.012f) / aa);
                    sRim *= 1f - 0.22f * rimLine;
                    float edgeRim = SmoothStep(-0.035f, 0f, dRim);
                    sRim *= 1f - 0.15f * edgeRim;
                    shade = Mathf.Lerp(shade, sRim, rimA);
                }

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        coffeeCupTexture.SetPixels(pixels);
        coffeeCupTexture.Apply();
        coffeeCupSprite = Sprite.Create(coffeeCupTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float SdTrapezoidY(float u, float v, float y0, float y1, float r0, float r1)
    {
        float k = Mathf.Clamp01((v - y0) / Mathf.Max(1e-5f, y1 - y0));
        float rAt = Mathf.Lerp(r0, r1, k);
        float dy = Mathf.Max(y0 - v, v - y1);
        float dx = Mathf.Abs(u) - rAt;
        if (dx > 0f && dy > 0f)
            return Mathf.Sqrt(dx * dx + dy * dy);
        return Mathf.Max(dx, dy);
    }

    void CreateSandwichSprite()
    {
        const int size = 128;
        sandwichTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        sandwichTexture.wrapMode = TextureWrapMode.Clamp;
        sandwichTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;
        Vector2 pTop = new Vector2(-0.02f, 0.56f);
        Vector2 pBL = new Vector2(-0.70f, 0.02f);
        Vector2 pBR = new Vector2(0.70f, 0.02f);

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                float dTop = SdTriangle(u, v, pTop, pBL, pBR) - 0.065f;
                float dBreadT = SdRoundBox(u, v, 0f, -0.02f, 0.72f, 0.085f, 0.05f);
                float wave = 0.042f * Mathf.Sin(u * 13.5f);
                float dLettuce = SdRoundBox(u, v - wave, 0f, -0.15f, 0.73f, 0.065f, 0.04f);
                float dMid = SdRoundBox(u, v, 0f, -0.27f, 0.69f, 0.065f, 0.035f);
                float dBreadB = SdRoundBox(u, v, 0f, -0.40f, 0.72f, 0.095f, 0.055f);

                float dAll = Mathf.Min(dTop, Mathf.Min(dBreadT, Mathf.Min(dLettuce, Mathf.Min(dMid, dBreadB))));
                float alpha = Mathf.Clamp01(0.5f - dAll / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float shade = 0.90f;
                float bBotA = Mathf.Clamp01(0.5f - dBreadB / aa);
                float midA = Mathf.Clamp01(0.5f - dMid / aa);
                float letA = Mathf.Clamp01(0.5f - dLettuce / aa);
                float bTopA = Mathf.Clamp01(0.5f - dBreadT / aa);
                float topA = Mathf.Clamp01(0.5f - dTop / aa);

                if (bBotA > 0.01f)
                {
                    float sBB = 0.90f - 0.14f * SmoothStep(-0.34f, -0.49f, v);
                    sBB *= 1f - 0.18f * SmoothStep(-0.04f, 0f, dBreadB);
                    shade = sBB;
                }

                if (midA > 0.01f)
                {
                    float sM = 0.62f - 0.08f * SmoothStep(-0.22f, -0.33f, v);
                    shade = Mathf.Lerp(shade, sM, midA);
                }

                if (letA > 0.01f)
                {
                    float sL = 0.76f - 0.10f * SmoothStep(-0.10f, -0.22f, v);
                    shade = Mathf.Lerp(shade, sL, letA);
                }

                if (bTopA > 0.01f)
                {
                    float sBT = 0.84f - 0.12f * SmoothStep(0.05f, -0.10f, v);
                    shade = Mathf.Lerp(shade, sBT, bTopA);
                }

                if (topA > 0.01f)
                {
                    float sT = 1f - 0.07f * SmoothStep(0.55f, 0.02f, v);
                    float crust = SmoothStep(-0.095f, -0.02f, dTop);
                    sT *= 1f - 0.24f * crust;

                    float dS1 = Mathf.Sqrt((u + 0.16f) * (u + 0.16f) + (v - 0.25f) * (v - 0.25f)) - 0.028f;
                    float dS2 = Mathf.Sqrt((u - 0.14f) * (u - 0.14f) + (v - 0.21f) * (v - 0.21f)) - 0.025f;
                    float dS3 = Mathf.Sqrt((u + 0.01f) * (u + 0.01f) + (v - 0.36f) * (v - 0.36f)) - 0.022f;
                    float dots = Mathf.Clamp01(0.5f - Mathf.Min(dS1, Mathf.Min(dS2, dS3)) / aa);
                    sT *= 1f - 0.20f * dots;

                    shade = Mathf.Lerp(shade, sT, topA);
                }

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        sandwichTexture.SetPixels(pixels);
        sandwichTexture.Apply();
        sandwichSprite = Sprite.Create(sandwichTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float SdTriangle(float px, float py, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0;
        Vector2 e1 = p2 - p1;
        Vector2 e2 = p0 - p2;
        Vector2 v0 = new Vector2(px - p0.x, py - p0.y);
        Vector2 v1 = new Vector2(px - p1.x, py - p1.y);
        Vector2 v2 = new Vector2(px - p2.x, py - p2.y);

        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(1e-6f, Vector2.Dot(e0, e0)));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(1e-6f, Vector2.Dot(e1, e1)));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(1e-6f, Vector2.Dot(e2, e2)));

        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d0 = new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x));
        Vector2 d1 = new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x));
        Vector2 d2 = new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x));

        float d = Mathf.Min(d0.x, Mathf.Min(d1.x, d2.x));
        float m = Mathf.Min(d0.y, Mathf.Min(d1.y, d2.y));
        return -Mathf.Sqrt(d) * Mathf.Sign(m);
    }

    void CreateNameBadgeSprite()
    {
        const int size = 128;
        nameBadgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        nameBadgeTexture.wrapMode = TextureWrapMode.Clamp;
        nameBadgeTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                // Top lanyard clip
                float dClipOuter = SdRoundBox(u, v, 0f, 0.56f, 0.14f, 0.16f, 0.05f);
                float dClipHole = SdRoundBox(u, v, 0f, 0.61f, 0.055f, 0.04f, 0.025f);
                float dClip = Mathf.Max(dClipOuter, -dClipHole);

                // Vertical badge body + hollow oval lanyard slot
                float dCard = SdRoundBox(u, v, 0f, -0.09f, 0.48f, 0.60f, 0.09f);
                float dSlot = SdRoundBox(u, v, 0f, 0.38f, 0.13f, 0.036f, 0.032f);
                float dCardCut = Mathf.Max(dCard, -dSlot);

                float cardA = Mathf.Clamp01(0.5f - dCardCut / aa);
                float clipA = Mathf.Clamp01(0.5f - dClip / aa);
                float alpha = Mathf.Max(cardA, clipA);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float shade = 0.66f;

                if (cardA > 0.01f)
                {
                    float sheen = 0.99f
                        - 0.09f * SmoothStep(0.50f, -0.68f, v)
                        + 0.04f * Mathf.Clamp01(1f - Mathf.Abs((u + v * 0.6f) - 0.10f) / 0.30f);
                    float sC = sheen;

                    // Dark header band
                    float dHdr = Mathf.Max(0.24f - v, dCard);
                    float hdrM = Mathf.Clamp01(0.5f - dHdr / aa);
                    sC = Mathf.Lerp(sC, 0.54f * sheen, hdrM);

                    // Circular avatar frame + person silhouette
                    float dPic = SdRoundBox(u, v, 0f, -0.03f, 0.21f, 0.21f, 0.21f);
                    float picM = Mathf.Clamp01(0.5f - dPic / aa);
                    if (picM > 0f)
                    {
                        float sP = 0.80f * sheen;
                        float dHead = Mathf.Sqrt(u * u + (v - 0.025f) * (v - 0.025f)) - 0.072f;
                        float dShld = SdRoundBox(u, v, 0f, -0.17f, 0.14f, 0.095f, 0.085f);
                        float personM = Mathf.Clamp01(0.5f - Mathf.Min(dHead, dShld) / aa);
                        sP = Mathf.Lerp(sP, 0.48f * sheen, personM);
                        sC = Mathf.Lerp(sC, sP, picM);
                    }

                    // Name / role lines
                    float dL1 = SdRoundBox(u, v, 0f, -0.37f, 0.28f, 0.036f, 0.018f);
                    float dL2 = SdRoundBox(u, v, 0f, -0.49f, 0.19f, 0.028f, 0.014f);
                    float lineM = Mathf.Clamp01(0.5f - Mathf.Min(dL1, dL2) / aa);
                    sC = Mathf.Lerp(sC, 0.56f * sheen, lineM);

                    float edgeD = SmoothStep(-0.04f, 0f, dCard);
                    sC *= 1f - 0.18f * edgeD;
                    shade = Mathf.Lerp(shade, sC, cardA);
                }

                if (clipA > 0.01f && cardA < 0.5f)
                    shade = 0.66f - 0.10f * SmoothStep(0.68f, 0.42f, v);

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        nameBadgeTexture.SetPixels(pixels);
        nameBadgeTexture.Apply();
        nameBadgeSprite = Sprite.Create(nameBadgeTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void CreatePillowSprite()
    {
        const int size = 128;
        pillowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        pillowTexture.wrapMode = TextureWrapMode.Clamp;
        pillowTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                // Softly bowed-in puffy pillow silhouette with flared corners
                float hx = 0.72f - 0.08f * Mathf.Cos(v * Mathf.PI * 0.92f) * SmoothStep(0f, 0.55f, Mathf.Abs(u));
                float hy = 0.50f - 0.075f * Mathf.Cos(u * Mathf.PI * 0.68f) * SmoothStep(0f, 0.45f, Mathf.Abs(v));
                const float r = 0.16f;
                float dx = Mathf.Abs(u) - (hx - r);
                float dy = Mathf.Abs(v) - (hy - r);
                float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                    + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;

                float alpha = Mathf.Clamp01(0.5f - d / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                // Fluffy dome shading + gentle highlight
                float rNorm = Mathf.Sqrt((u / 0.72f) * (u / 0.72f) + (v / 0.50f) * (v / 0.50f));
                float dome = 1f - 0.18f * (rNorm * rNorm) * 0.85f;
                float hlDist = Mathf.Sqrt((u + 0.16f) * (u + 0.16f) + (v - 0.12f) * (v - 0.12f));
                float shade = dome + 0.05f * Mathf.Clamp01(1f - hlDist / 0.52f);

                // Subtle pinched corner creases
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        float pu = u - sx * 0.44f;
                        float pv = v - sy * 0.28f;
                        float dirX = -sx * 0.78f;
                        float dirY = -sy * 0.62f;
                        float proj = pu * dirX + pv * dirY;
                        if (proj > 0f && proj < 0.24f)
                        {
                            float perp = Mathf.Abs(pu * (-dirY) + pv * dirX);
                            float crease = Mathf.Clamp01(0.5f - (perp - 0.013f) / aa);
                            float fade = Mathf.Sin(Mathf.PI * proj / 0.24f);
                            shade *= 1f - 0.18f * crease * fade;
                        }
                    }
                }

                // Stitched inner piping seam & outer rim shadow
                float seamM = Mathf.Clamp01(0.5f - (Mathf.Abs(d + 0.095f) - 0.015f) / aa);
                shade *= 1f - 0.18f * seamM;
                shade *= 1f - 0.18f * SmoothStep(-0.05f, 0f, d);

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        pillowTexture.SetPixels(pixels);
        pillowTexture.Apply();
        pillowSprite = Sprite.Create(pillowTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void CreateClothesHangerSprite()
    {
        const int size = 128;
        hangerTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        hangerTexture.wrapMode = TextureWrapMode.Clamp;
        hangerTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;
        const float hx = 0f;
        const float hy = 0.44f;
        const float hr = 0.145f;
        float ex1 = hx + hr * Mathf.Cos(-0.45f);
        float ey1 = hy + hr * Mathf.Sin(-0.45f);
        float ex2 = hx + hr * Mathf.Cos(3.05f);
        float ey2 = hy + hr * Mathf.Sin(3.05f);

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                // Top curved hook
                float ang = Mathf.Atan2(v - hy, u - hx);
                float dHookRing = Mathf.Abs(Mathf.Sqrt((u - hx) * (u - hx) + (v - hy) * (v - hy)) - hr);
                float dHookArc;
                if (ang >= -0.45f && ang <= 3.05f)
                {
                    dHookArc = dHookRing - 0.044f;
                }
                else
                {
                    float de1 = Mathf.Sqrt((u - ex1) * (u - ex1) + (v - ey1) * (v - ey1));
                    float de2 = Mathf.Sqrt((u - ex2) * (u - ex2) + (v - ey2) * (v - ey2));
                    dHookArc = Mathf.Min(de1, de2) - 0.044f;
                }

                float dNeck = SdSegment(u, v, ex1, ey1, 0f, 0.22f) - 0.044f;
                float dStem = SdSegment(u, v, 0f, 0.22f, 0f, 0.14f) - 0.048f;
                float dHook = Mathf.Min(dHookArc, Mathf.Min(dNeck, dStem));

                // Shoulder arms and horizontal bottom bar
                float dArmL = SdSegment(u, v, 0f, 0.14f, -0.70f, -0.32f) - 0.056f;
                float dArmR = SdSegment(u, v, 0f, 0.14f, 0.70f, -0.32f) - 0.056f;
                float dBar = SdSegment(u, v, -0.68f, -0.33f, 0.68f, -0.33f) - 0.048f;
                float dBody = Mathf.Min(dArmL, Mathf.Min(dArmR, dBar));

                float dAll = Mathf.Min(dHook, dBody);
                float alpha = Mathf.Clamp01(0.5f - dAll / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float hookA = Mathf.Clamp01(0.5f - dHook / aa);
                float bodyA = Mathf.Clamp01(0.5f - dBody / aa);

                float shade = 0.70f;
                if (bodyA > 0.01f)
                {
                    float sB = 0.98f - 0.12f * SmoothStep(0.18f, -0.38f, v);
                    float tubeHl = SmoothStep(-0.055f, -0.015f, dBody);
                    sB *= 0.84f + 0.16f * tubeHl;
                    float barA = Mathf.Clamp01(0.5f - dBar / aa) * SmoothStep(-0.24f, -0.30f, v);
                    sB = Mathf.Lerp(sB, 0.80f * sB, 0.18f * barA);
                    shade = sB;
                }
                if (hookA > 0.01f && bodyA < 0.5f)
                    shade = 0.66f + 0.14f * SmoothStep(-0.045f, -0.01f, dHook);

                shade *= 1f - 0.12f * SmoothStep(-0.02f, 0f, dAll);

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        hangerTexture.SetPixels(pixels);
        hangerTexture.Apply();
        hangerSprite = Sprite.Create(hangerTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        float pax = px - ax;
        float pay = py - ay;
        float bax = bx - ax;
        float bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-6f, bax * bax + bay * bay));
        float dx = pax - bax * h;
        float dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    void CreateCameraSprite()
    {
        const int size = 128;
        cameraTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        cameraTexture.wrapMode = TextureWrapMode.Clamp;
        cameraTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                float dBody = SdRoundBox(u, v, 0f, -0.09f, 0.72f, 0.45f, 0.12f);
                float dBump = SdTrapezoidY(u, v, 0.30f, 0.51f, 0.30f, 0.21f) - 0.03f;
                float dBtn = SdRoundBox(u, v, -0.45f, 0.40f, 0.095f, 0.06f, 0.025f);

                float dAll = Mathf.Min(dBody, Mathf.Min(dBump, dBtn));
                float alpha = Mathf.Clamp01(0.5f - dAll / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float bodyA = Mathf.Clamp01(0.5f - dBody / aa);
                float bumpA = Mathf.Clamp01(0.5f - dBump / aa);
                float btnA = Mathf.Clamp01(0.5f - dBtn / aa);

                float shade = 0.74f;
                if (btnA > 0.01f)
                    shade = 0.70f;
                if (bumpA > 0.01f)
                    shade = Mathf.Lerp(shade, 0.90f - 0.10f * SmoothStep(0.52f, 0.30f, v), bumpA);

                if (bodyA > 0.01f)
                {
                    float sB = 0.99f - 0.12f * SmoothStep(0.32f, -0.52f, v);
                    float band = Mathf.Clamp01(0.5f - (Mathf.Abs(v + 0.09f) - 0.27f) / aa);
                    sB = Mathf.Lerp(sB, 0.86f * sB, 0.12f * band);

                    float dFlash = SdRoundBox(u, v, 0.46f, 0.20f, 0.09f, 0.048f, 0.018f);
                    sB = Mathf.Lerp(sB, 1f, Mathf.Clamp01(0.5f - dFlash / aa));

                    float ld = Mathf.Sqrt(u * u + (v + 0.09f) * (v + 0.09f));
                    float outerRing = Mathf.Clamp01(0.5f - (ld - 0.31f) / aa);
                    float midRing = Mathf.Clamp01(0.5f - (ld - 0.245f) / aa);
                    float innerGlass = Mathf.Clamp01(0.5f - (ld - 0.19f) / aa);
                    if (outerRing > 0f) sB = Mathf.Lerp(sB, 0.56f, outerRing);
                    if (midRing > 0f) sB = Mathf.Lerp(sB, 0.86f, midRing);
                    if (innerGlass > 0f)
                    {
                        float gHl = Mathf.Sqrt((u + 0.05f) * (u + 0.05f) + (v + 0.04f) * (v + 0.04f));
                        float sG = 0.44f + 0.14f * Mathf.Clamp01(1f - gHl / 0.18f);
                        float glintD = Mathf.Sqrt((u + 0.075f) * (u + 0.075f) + (v + 0.025f) * (v + 0.025f)) - 0.042f;
                        sG = Mathf.Lerp(sG, 1f, Mathf.Clamp01(0.5f - glintD / aa));
                        sB = Mathf.Lerp(sB, sG, innerGlass);
                    }

                    sB *= 1f - 0.16f * SmoothStep(-0.04f, 0f, dBody);
                    shade = Mathf.Lerp(shade, sB, bodyA);
                }

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        cameraTexture.SetPixels(pixels);
        cameraTexture.Apply();
        cameraSprite = Sprite.Create(cameraTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void CreateMusicNoteSprite()
    {
        const int size = 128;
        musicNoteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        musicNoteTexture.wrapMode = TextureWrapMode.Clamp;
        musicNoteTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                float dHeadL = SdEllipseRot(u, v, -0.34f, -0.44f, 0.21f, 0.155f, 0.36f);
                float dHeadR = SdEllipseRot(u, v, 0.32f, -0.30f, 0.21f, 0.155f, 0.36f);
                float dStemL = SdSegment(u, v, -0.175f, -0.40f, -0.175f, 0.39f) - 0.052f;
                float dStemR = SdSegment(u, v, 0.485f, -0.26f, 0.485f, 0.54f) - 0.052f;
                float dBeam = SdSegment(u, v, -0.175f, 0.39f, 0.485f, 0.54f) - 0.095f;
                float dBeam2 = SdSegment(u, v, -0.175f, 0.20f, 0.485f, 0.35f) - 0.045f;

                float dAll = Mathf.Min(Mathf.Min(dHeadL, dHeadR), Mathf.Min(Mathf.Min(dStemL, dStemR), Mathf.Min(dBeam, dBeam2)));
                float alpha = Mathf.Clamp01(0.5f - dAll / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float shade = 0.99f - 0.13f * SmoothStep(0.58f, -0.58f, v);
                float glL = Mathf.Clamp01(0.5f - (Mathf.Sqrt((u + 0.40f) * (u + 0.40f) + (v + 0.40f) * (v + 0.40f)) - 0.048f) / aa);
                float glR = Mathf.Clamp01(0.5f - (Mathf.Sqrt((u - 0.26f) * (u - 0.26f) + (v + 0.26f) * (v + 0.26f)) - 0.048f) / aa);
                shade = Mathf.Min(1f, shade + 0.10f * Mathf.Max(glL, glR));
                shade *= 1f - 0.14f * SmoothStep(-0.04f, 0f, dAll);

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        musicNoteTexture.SetPixels(pixels);
        musicNoteTexture.Apply();
        musicNoteSprite = Sprite.Create(musicNoteTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float SdEllipseRot(float px, float py, float cx, float cy, float rx, float ry, float angle)
    {
        float dx = px - cx;
        float dy = py - cy;
        float ca = Mathf.Cos(angle);
        float sa = Mathf.Sin(angle);
        float lx = dx * ca + dy * sa;
        float ly = -dx * sa + dy * ca;
        float k0 = Mathf.Sqrt((lx / rx) * (lx / rx) + (ly / ry) * (ly / ry));
        if (k0 < 1e-6f)
            return -Mathf.Min(rx, ry);
        float k1 = Mathf.Sqrt((lx / (rx * rx)) * (lx / (rx * rx)) + (ly / (ry * ry)) * (ly / (ry * ry)));
        return k0 * (k0 - 1f) / k1;
    }

    void CreateCalendarSprite()
    {
        const int size = 128;
        calendarTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        calendarTexture.wrapMode = TextureWrapMode.Clamp;
        calendarTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        float aa = 2.5f / size;

        for (int y = 0; y < size; y++)
        {
            float v = (2f * y / (size - 1)) - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (2f * x / (size - 1)) - 1f;

                float dBody = SdRoundBox(u, v, 0f, -0.07f, 0.62f, 0.54f, 0.10f);
                float dRingL = SdRoundBox(u, v, -0.29f, 0.49f, 0.068f, 0.135f, 0.055f);
                float dRingR = SdRoundBox(u, v, 0.29f, 0.49f, 0.068f, 0.135f, 0.055f);
                float dRings = Mathf.Min(dRingL, dRingR);

                float dAll = Mathf.Min(dBody, dRings);
                float alpha = Mathf.Clamp01(0.5f - dAll / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float bodyA = Mathf.Clamp01(0.5f - dBody / aa);
                float ringA = Mathf.Clamp01(0.5f - dRings / aa);

                float shade = 0.72f;
                if (bodyA > 0.01f)
                {
                    float sheen = 0.99f - 0.10f * SmoothStep(0.45f, -0.60f, v);
                    float sB = sheen;

                    // Dark top header band
                    float dHdr = Mathf.Max(0.18f - v, dBody);
                    sB = Mathf.Lerp(sB, 0.56f * sheen, Mathf.Clamp01(0.5f - dHdr / aa));

                    // 3x2 date grid with highlighted middle-top event day
                    for (int col = -1; col <= 1; col++)
                    {
                        for (int row = 0; row <= 1; row++)
                        {
                            float gx = col * 0.29f;
                            float gy = -0.08f - row * 0.26f;
                            float dSq = SdRoundBox(u, v, gx, gy, 0.092f, 0.082f, 0.024f);
                            float sqM = Mathf.Clamp01(0.5f - dSq / aa);
                            float cellShade = (col == 0 && row == 0) ? 0.48f : 0.78f;
                            sB = Mathf.Lerp(sB, cellShade * sheen, sqM);
                        }
                    }

                    sB *= 1f - 0.16f * SmoothStep(-0.04f, 0f, dBody);
                    shade = sB;
                }

                if (ringA > 0.01f)
                {
                    float sR = 0.86f - 0.16f * SmoothStep(0.60f, 0.36f, v);
                    sR *= 1f - 0.18f * SmoothStep(-0.03f, 0f, dRings);
                    shade = Mathf.Lerp(shade, sR, ringA);
                }

                float c = Mathf.Clamp01(shade);
                pixels[y * size + x] = new Color(c, c, c, alpha);
            }
        }

        calendarTexture.SetPixels(pixels);
        calendarTexture.Apply();
        calendarSprite = Sprite.Create(calendarTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }
}
