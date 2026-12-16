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
    Sprite shockwaveSprite;
    Texture2D confettiTexture;
    Texture2D starTexture;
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
        if (shockwaveSprite != null) Destroy(shockwaveSprite);
        if (confettiTexture != null) Destroy(confettiTexture);
        if (starTexture != null) Destroy(starTexture);
        if (shockwaveTexture != null) Destroy(shockwaveTexture);
    }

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

        int count = Random.Range(minParticleCount, maxParticleCount + 1);
        for (int i = 0; i < count; i++)
        {
            ParticleInstance p = AcquireParticle();
            bool isStar = Random.value <= starRatio;

            p.image.sprite = isStar ? starSprite : confettiSprite;
            if (isStar)
            {
                float s = Random.Range(starSizeMin, starSizeMax);
                p.rect.sizeDelta = new Vector2(s, s);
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
    }
}
