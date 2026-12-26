using UnityEngine;

/// <summary>
/// Видимый 2D/2.5D-щит корабля в стиле SpaceMMO / EVE Online с гексагональной сеткой,
/// френелевским контуром и направленными волнами попаданий через MaterialPropertyBlock.
/// </summary>
[DisallowMultipleComponent]
public sealed class ShipShieldVisual : MonoBehaviour
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int HitColorId = Shader.PropertyToID("_HitColor");
    private static readonly int RimPowerId = Shader.PropertyToID("_RimPower");
    private static readonly int IdleAlphaId = Shader.PropertyToID("_IdleAlpha");
    private static readonly int CenterAlphaId = Shader.PropertyToID("_CenterAlpha");
    private static readonly int HexScaleId = Shader.PropertyToID("_HexScale");
    private static readonly int ShieldFractionId = Shader.PropertyToID("_ShieldFraction");
    private static readonly int BreakFlashId = Shader.PropertyToID("_BreakFlash");
    private static readonly int PhaseOffsetId = Shader.PropertyToID("_PhaseOffset");
    private static readonly int HitDir0Id = Shader.PropertyToID("_HitDir0");
    private static readonly int HitData0Id = Shader.PropertyToID("_HitData0");
    private static readonly int HitDir1Id = Shader.PropertyToID("_HitDir1");
    private static readonly int HitData1Id = Shader.PropertyToID("_HitData1");
    private static readonly int HitDir2Id = Shader.PropertyToID("_HitDir2");
    private static readonly int HitData2Id = Shader.PropertyToID("_HitData2");

    private static Material cachedSharedMaterial;
    private static Sprite cachedUnitQuadSprite;

    [Header("References")]
    [Tooltip("SpriteRenderer щита (обычно Shield_0 или Aura).")]
    [SerializeField] private SpriteRenderer shieldRenderer;
    [Tooltip("Физический коллайдер слоя щита. Перехватывает попадания, пока прочность щита > 0.")]
    [SerializeField] private CircleCollider2D shieldCollider;
    [Tooltip("Материал SpaceMMO/EnergyShield2D (подхватывается автоматически из Resources/Materials).")]
    [SerializeField] private Material shieldMaterial;

    [Header("SpaceMMO Shield Visuals")]
    [SerializeField] private Color baseColor = new Color(0.26f, 0.88f, 1.0f, 1.0f);
    [SerializeField] private Color hitColor = new Color(0.72f, 0.95f, 1.0f, 1.0f);
    [SerializeField, Range(1f, 6f)] private float rimPower = 3.35f;
    [SerializeField, Range(0f, 0.5f)] private float idleAlpha = 0.42f;
    [SerializeField, Range(0f, 1f)] private float centerAlpha = 0.02f;
    [SerializeField, Range(2f, 30f)] private float hexScale = 6.2f;
    [SerializeField, Min(0.05f)] private float impactDuration = 0.38f;
    [SerializeField, Min(0.05f)] private float breakDuration = 0.24f;
    [SerializeField, Range(0f, 0.25f)] private float breakScaleBoost = 0.10f;
    [SerializeField, Min(0.001f)] private float impactDamageScale = 0.014f;

    private bool stationMode;
    private bool firstStateApplied;
    private float lastImpactRecordTime = -1f;

    private Material runtimeMaterial;
    private Vector3 baseShieldScale = Vector3.one;
    private float pulseOffset;
    private bool wasShieldUp = true;
    private float breakTimer;
    private float lastHitFlashObserved;

    private Vector3 hitDir0 = Vector3.forward;
    private float hitAge0 = 1f;
    private float hitStrength0;
    private Vector3 hitDir1 = Vector3.back;
    private float hitAge1 = 1f;
    private float hitStrength1;
    private Vector3 hitDir2 = Vector3.right;
    private float hitAge2 = 1f;
    private float hitStrength2;
    private int nextHitSlot;

    public void ConfigureStationStyle(bool isStation)
    {
        stationMode = isStation;
        if (isStation)
        {
            rimPower = 4.2f;
            idleAlpha = 0.24f;
            centerAlpha = 0.02f;
            hexScale = 6.2f;
        }
        else
        {
            // Match the clean transparent-center station style on all ships, brighter outer shell
            rimPower = 3.35f;
            idleAlpha = 0.42f;
            centerAlpha = 0.02f;
            hexScale = 6.2f;
        }
    }

    public void Initialize(SpriteRenderer renderer, Material material, Sprite rippleSprite, Color fallbackBaseColor, float randomPulseOffset)
    {
        if (shieldRenderer == null)
        {
            shieldRenderer = renderer;
        }

        pulseOffset = randomPulseOffset;
        if (shieldRenderer == null)
        {
            return;
        }

        float prevSpriteWorldW = shieldRenderer.sprite != null
            ? shieldRenderer.sprite.bounds.size.x * Mathf.Abs(shieldRenderer.transform.localScale.x)
            : 0f;
        float prevSpriteWorldH = shieldRenderer.sprite != null
            ? shieldRenderer.sprite.bounds.size.y * Mathf.Abs(shieldRenderer.transform.localScale.y)
            : 0f;

        Material energyMat = ResolveSharedEnergyMaterial();
        if (energyMat != null)
        {
            if (runtimeMaterial == null || runtimeMaterial.shader != energyMat.shader)
            {
                if (runtimeMaterial != null) Destroy(runtimeMaterial);
                runtimeMaterial = new Material(energyMat)
                {
                    name = "EnergyShield2D_Instance",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            shieldMaterial = runtimeMaterial;
            shieldRenderer.sharedMaterial = runtimeMaterial;
        }
        else if (material != null)
        {
            shieldMaterial = material;
            shieldRenderer.sharedMaterial = material;
        }

        // Replace hull-shaped or legacy shield textures with a clean 1x1 full-UV quad so the shader draws a true 3D-projected hex bubble
        Sprite unitQuad = GetUnitQuadSprite();
        if (unitQuad != null)
        {
            shieldRenderer.sprite = unitQuad;
        }

        if (stationMode && prevSpriteWorldW > 1f && prevSpriteWorldH > 1f)
        {
            shieldRenderer.transform.localScale = new Vector3(prevSpriteWorldW, prevSpriteWorldH, 1f);
            baseShieldScale = shieldRenderer.transform.localScale;
        }
        else
        {
            FitShieldToHullBounds();
        }
        EnsureShieldSortingAboveShip();
        EnsurePhysicalShieldCollider();

        Color colorSource = fallbackBaseColor.a > 0.001f ? fallbackBaseColor : shieldRenderer.color;
        if (colorSource.r > colorSource.b * 1.15f)
        {
            baseColor = new Color(1.0f, 0.45f, 0.16f, 1.0f);
            hitColor = new Color(1.0f, 0.78f, 0.45f, 1.0f);
        }
        else if (colorSource.g > colorSource.b * 1.25f && colorSource.g > colorSource.r * 1.25f)
        {
            baseColor = new Color(0.28f, 0.96f, 0.58f, 1.0f);
            hitColor = new Color(0.68f, 1.0f, 0.84f, 1.0f);
        }
        else
        {
            baseColor = new Color(0.22f, 0.84f, 1.0f, 1.0f);
            hitColor = new Color(0.62f, 0.92f, 1.0f, 1.0f);
        }

        shieldRenderer.color = Color.white;
        wasShieldUp = true;
        firstStateApplied = false;
        breakTimer = 0f;
        lastHitFlashObserved = 0f;
        hitAge0 = 1f;
        hitAge1 = 1f;
        hitAge2 = 1f;
        hitStrength0 = 0f;
        hitStrength1 = 0f;
        hitStrength2 = 0f;
        ApplyMaterialProperties(1f, 0f);
    }

    public void SetShieldState(float shieldPercent, float hitFlash)
    {
        if (shieldRenderer == null)
        {
            return;
        }

        float percent = Mathf.Clamp01(shieldPercent);
        if (shieldCollider != null)
        {
            shieldCollider.enabled = percent > 0.001f;
        }

        bool up = percent > 0.001f;
        if (!firstStateApplied)
        {
            firstStateApplied = true;
            wasShieldUp = up;
            breakTimer = 0f;
        }
        else if (!up)
        {
            if (wasShieldUp)
            {
                wasShieldUp = false;
                breakTimer = breakDuration;
            }
        }
        else
        {
            wasShieldUp = true;
            breakTimer = 0f;
        }

        // Fallback trigger if damage bypassed PlayImpact (e.g. continuous beam/aura ticks)
        float hit = Mathf.Clamp01(hitFlash);
        if (up && hit > 0.25f && lastHitFlashObserved <= 0.25f && hitAge0 > 0.15f && hitAge1 > 0.15f && hitAge2 > 0.15f)
        {
            Vector2 randomRim = Random.insideUnitCircle.normalized;
            if (randomRim.sqrMagnitude < 0.01f) randomRim = Vector2.up;
            RecordImpactDirection(new Vector3(randomRim.x * 0.85f, randomRim.y * 0.85f, 0.52f).normalized, 0.75f);
        }
        lastHitFlashObserved = hit;

        float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
        float invImpact = 1f / Mathf.Max(0.05f, impactDuration);
        if (hitAge0 < 1f) hitAge0 = Mathf.Min(1f, hitAge0 + dt * invImpact);
        if (hitAge1 < 1f) hitAge1 = Mathf.Min(1f, hitAge1 + dt * invImpact);
        if (hitAge2 < 1f) hitAge2 = Mathf.Min(1f, hitAge2 + dt * invImpact);
        if (breakTimer > 0f) breakTimer = Mathf.Max(0f, breakTimer - dt);

        bool show = up || breakTimer > 0f || hitAge0 < 1f || hitAge1 < 1f || hitAge2 < 1f;
        if (shieldRenderer.enabled != show)
        {
            shieldRenderer.enabled = show;
        }

        if (!show)
        {
            return;
        }

        float breakFrac = breakTimer > 0f ? Mathf.Clamp01(breakTimer / Mathf.Max(0.05f, breakDuration)) : 0f;
        float activeHit01 = Mathf.Max(
            hitAge0 < 1f ? (1f - hitAge0) * hitStrength0 : 0f,
            Mathf.Max(hitAge1 < 1f ? (1f - hitAge1) * hitStrength1 : 0f, hitAge2 < 1f ? (1f - hitAge2) * hitStrength2 : 0f));

        float scaleBoost = breakTimer > 0f
            ? (1f - breakFrac) * breakScaleBoost
            : Mathf.Clamp01(activeHit01) * 0.03f;
        shieldRenderer.transform.localScale = baseShieldScale * (1f + scaleBoost);

        ApplyMaterialProperties(percent, breakFrac);
    }

    public void PlayImpact(Vector2 worldPoint, float absorbedShieldDamage)
    {
        if (shieldRenderer == null || absorbedShieldDamage <= 0f)
        {
            return;
        }

        Vector3 localPt = shieldRenderer.transform.InverseTransformPoint(new Vector3(worldPoint.x, worldPoint.y, shieldRenderer.transform.position.z));
        // Unit quad sprite spans [-0.5 .. +0.5] in local XY
        Vector2 p = new Vector2(localPt.x * 2f, localPt.y * 2f);
        float sqr = p.sqrMagnitude;
        if (sqr > 0.96f)
        {
            p = p.normalized * 0.95f;
            sqr = p.sqrMagnitude;
        }
        float z = Mathf.Sqrt(Mathf.Max(0f, 1f - sqr));
        Vector3 hitDir = new Vector3(p.x, p.y, z).normalized;
        if (hitDir.sqrMagnitude < 0.0001f)
        {
            hitDir = Vector3.forward;
        }

        float strength = Mathf.Clamp(0.42f + absorbedShieldDamage * impactDamageScale, 0.42f, 0.95f);
        if (Time.unscaledTime - lastImpactRecordTime < 0.045f)
        {
            return;
        }
        lastImpactRecordTime = Time.unscaledTime;
        RecordImpactDirection(hitDir, strength);
    }

    private void RecordImpactDirection(Vector3 localHemisphereDir, float strength)
    {
        switch (nextHitSlot)
        {
            case 0:
                hitDir0 = localHemisphereDir;
                hitAge0 = 0f;
                hitStrength0 = strength;
                break;
            case 1:
                hitDir1 = localHemisphereDir;
                hitAge1 = 0f;
                hitStrength1 = strength;
                break;
            default:
                hitDir2 = localHemisphereDir;
                hitAge2 = 0f;
                hitStrength2 = strength;
                break;
        }
        nextHitSlot = (nextHitSlot + 1) % 3;
    }

    private void ApplyMaterialProperties(float shieldFraction, float breakFrac)
    {
        Material targetMat = runtimeMaterial != null ? runtimeMaterial : shieldRenderer.sharedMaterial;
        if (targetMat == null)
        {
            return;
        }

        targetMat.SetColor(ColorId, baseColor);
        targetMat.SetColor(HitColorId, hitColor);
        targetMat.SetFloat(RimPowerId, rimPower);
        targetMat.SetFloat(IdleAlphaId, idleAlpha);
        targetMat.SetFloat(CenterAlphaId, centerAlpha);
        targetMat.SetFloat(HexScaleId, hexScale);
        targetMat.SetFloat(ShieldFractionId, shieldFraction);
        targetMat.SetFloat(BreakFlashId, breakFrac);
        targetMat.SetFloat(PhaseOffsetId, pulseOffset);
        targetMat.SetVector(HitDir0Id, new Vector4(hitDir0.x, hitDir0.y, hitDir0.z, 0f));
        targetMat.SetVector(HitData0Id, new Vector4(hitAge0, hitStrength0, 0f, 0f));
        targetMat.SetVector(HitDir1Id, new Vector4(hitDir1.x, hitDir1.y, hitDir1.z, 0f));
        targetMat.SetVector(HitData1Id, new Vector4(hitAge1, hitStrength1, 0f, 0f));
        targetMat.SetVector(HitDir2Id, new Vector4(hitDir2.x, hitDir2.y, hitDir2.z, 0f));
        targetMat.SetVector(HitData2Id, new Vector4(hitAge2, hitStrength2, 0f, 0f));
    }

    private void EnsureShieldSortingAboveShip()
    {
        if (shieldRenderer == null)
        {
            return;
        }

        Transform search = transform;
        int maxOrder = 10;
        int targetLayerId = shieldRenderer.sortingLayerID;
        for (int depth = 0; depth < 3 && search != null; depth++)
        {
            SpriteRenderer[] renderers = search.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || sr == shieldRenderer) continue;
                string lower = sr.name.ToLowerInvariant();
                if (lower.Contains("body") || lower.Contains("hull") || lower.Contains("weapon"))
                {
                    targetLayerId = sr.sortingLayerID;
                    if (sr.sortingOrder > maxOrder) maxOrder = sr.sortingOrder;
                }
            }
            search = search.parent;
        }

        shieldRenderer.sortingLayerID = targetLayerId;
        shieldRenderer.sortingOrder = Mathf.Max(shieldRenderer.sortingOrder, maxOrder + 2);
    }

    private void FitShieldToHullBounds()
    {
        SpriteRenderer body = FindBodyRenderer();
        if (body != null && body.sprite != null)
        {
            Transform bodyParent = body.transform.parent;
            if (bodyParent != null && shieldRenderer.transform.parent != bodyParent)
            {
                shieldRenderer.transform.SetParent(bodyParent, false);
            }

            Vector3 bodyLossy = body.transform.lossyScale;
            Vector2 bodySize = body.sprite.bounds.size;
            float worldW = Mathf.Max(1.45f, bodySize.x * Mathf.Abs(bodyLossy.x) * 1.28f);
            float worldH = Mathf.Max(1.25f, bodySize.y * Mathf.Abs(bodyLossy.y) * 1.38f);

            Transform srParent = shieldRenderer.transform.parent;
            Vector3 parentLossy = srParent != null ? srParent.lossyScale : Vector3.one;

            shieldRenderer.transform.localPosition = body.transform.localPosition;
            shieldRenderer.transform.localRotation = body.transform.localRotation;
            shieldRenderer.transform.localScale = new Vector3(
                worldW / Mathf.Max(0.01f, Mathf.Abs(parentLossy.x)),
                worldH / Mathf.Max(0.01f, Mathf.Abs(parentLossy.y)),
                1f);
            baseShieldScale = shieldRenderer.transform.localScale;
        }
        else
        {
            Vector3 existingScale = shieldRenderer.transform.localScale;
            baseShieldScale = new Vector3(
                Mathf.Max(1.45f, Mathf.Abs(existingScale.x)),
                Mathf.Max(1.25f, Mathf.Abs(existingScale.y)),
                1f);
            shieldRenderer.transform.localScale = baseShieldScale;
        }
    }

    private SpriteRenderer FindBodyRenderer()
    {
        Transform search = transform;
        for (int depth = 0; depth < 3 && search != null; depth++)
        {
            SpriteRenderer[] renderers = search.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer candidate = renderers[i];
                if (candidate == null || candidate == shieldRenderer || candidate.sprite == null) continue;
                string lower = candidate.name.ToLowerInvariant();
                if (lower.Contains("body") || lower.Contains("hull"))
                {
                    return candidate;
                }
            }
            search = search.parent;
        }
        return null;
    }

    private void EnsurePhysicalShieldCollider()
    {
        if (shieldRenderer == null)
        {
            return;
        }

        string objectName = shieldRenderer.gameObject.name;
        if (objectName.IndexOf("shield", System.StringComparison.OrdinalIgnoreCase) < 0 &&
            objectName.IndexOf("aura", System.StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        if (shieldCollider == null)
        {
            shieldCollider = shieldRenderer.GetComponent<CircleCollider2D>();
        }
        if (shieldCollider == null)
        {
            shieldCollider = shieldRenderer.gameObject.AddComponent<CircleCollider2D>();
        }

        shieldCollider.isTrigger = true;
        shieldCollider.offset = Vector2.zero;
        float sx = Mathf.Abs(shieldRenderer.transform.localScale.x);
        float sy = Mathf.Abs(shieldRenderer.transform.localScale.y);
        float maxScale = Mathf.Max(0.01f, Mathf.Max(sx, sy));
        float avgScale = (sx + sy) * 0.5f;
        // Unit quad has half-extent 0.5; adjust radius against non-uniform ellipse scale
        shieldCollider.radius = Mathf.Max(0.1f, 0.46f * (avgScale / maxScale));
    }

    private static Material ResolveSharedEnergyMaterial()
    {
        if (cachedSharedMaterial != null)
        {
            return cachedSharedMaterial;
        }

        Material loaded = Resources.Load<Material>("Materials/SpaceMMO_EnergyShield2D");
        if (loaded != null)
        {
            cachedSharedMaterial = loaded;
            return cachedSharedMaterial;
        }

        Shader shader = Shader.Find("SpaceMMO/EnergyShield2D");
        if (shader != null)
        {
            cachedSharedMaterial = new Material(shader)
            {
                name = "SpaceMMO_EnergyShield2D_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        return cachedSharedMaterial;
    }

    private static Sprite GetUnitQuadSprite()
    {
        if (cachedUnitQuadSprite != null)
        {
            return cachedUnitQuadSprite;
        }

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        Color32[] pixels = new Color32[16];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color32(255, 255, 255, 255);
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        // 4 px at 4 ppu -> exact 1x1 unit square centered at (0,0) with full [0..1] UVs
        cachedUnitQuadSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
        cachedUnitQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedUnitQuadSprite;
    }

    private void OnDisable()
    {
        wasShieldUp = true;
        firstStateApplied = false;
        lastHitFlashObserved = 0f;
        breakTimer = 0f;
        hitAge0 = 1f;
        hitAge1 = 1f;
        hitAge2 = 1f;
        hitStrength0 = 0f;
        hitStrength1 = 0f;
        hitStrength2 = 0f;
        if (shieldRenderer != null)
        {
            shieldRenderer.transform.localScale = baseShieldScale;
            shieldRenderer.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
            runtimeMaterial = null;
        }
    }
}
