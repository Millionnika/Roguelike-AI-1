using UnityEngine;

public sealed class ShipDeathExplosionVfx : MonoBehaviour
{
    private const int TextureSize = 32;
    private const int FragmentCount = 12;
    private const int SmokePuffCount = 9;
    private const float StandardLifetime = 0.82f;
    private const float EpicLifetime = 4.2f;
    private static Sprite cachedParticleSprite;

    private readonly SpriteRenderer[] fragments = new SpriteRenderer[FragmentCount];
    private readonly Vector3[] velocities = new Vector3[FragmentCount];
    private readonly float[] angularSpeeds = new float[FragmentCount];
    private readonly SpriteRenderer[] shipPartFragments = new SpriteRenderer[12];
    private readonly Vector3[] shipPartVelocities = new Vector3[12];
    private readonly float[] shipPartAngularSpeeds = new float[12];
    private readonly SpriteRenderer[] smokePuffs = new SpriteRenderer[SmokePuffCount];
    private readonly Vector3[] smokeVelocities = new Vector3[SmokePuffCount];
    private readonly float[] smokeScales = new float[SmokePuffCount];

    private SpriteRenderer flashRenderer;
    private SpriteRenderer outerFlareRenderer;
    private LineRenderer shockwaveRing;
    private SpacePointLight2D flashLight;
    private float flashLightBaseIntensity;
    private static Material sharedAdditiveExplosionMat;
    private static Material sharedExplosion3DMat;
    private static Material sharedSmoke3DMat;

    private static Material GetExplosion3DMaterial()
    {
        if (sharedExplosion3DMat != null) return sharedExplosion3DMat;
        Shader sh = Shader.Find("SpaceFrontier/ExplosionSphere3D");
        if (sh != null) sharedExplosion3DMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        return sharedExplosion3DMat;
    }

    private static Material GetSmoke3DMaterial()
    {
        if (sharedSmoke3DMat != null) return sharedSmoke3DMat;
        Shader sh = Shader.Find("SpaceFrontier/SmokeCloud3D");
        if (sh != null) sharedSmoke3DMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        return sharedSmoke3DMat;
    }
    private float elapsed;
    private float radius;
    private float lifetime;
    private bool epicExplosion;
    private int shipPartCount;

    public static void Spawn(Vector3 position, float visualRadius)
    {
        SpawnInternal(position, visualRadius, null);
    }

    public static void Spawn(Transform sourceTransform, float visualRadius)
    {
        if (sourceTransform == null)
        {
            Spawn(Vector3.zero, visualRadius);
            return;
        }

        SpawnInternal(sourceTransform.position, visualRadius, sourceTransform);
    }

    private static void SpawnInternal(Vector3 position, float visualRadius, Transform sourceTransform)
    {
        GameObject effectObject = new GameObject("ShipDeathExplosionVfx");
        effectObject.transform.position = new Vector3(position.x, position.y, -0.6f);
        ShipDeathExplosionVfx effect = effectObject.AddComponent<ShipDeathExplosionVfx>();
        effect.Initialize(visualRadius, sourceTransform);
    }

    private void Initialize(float visualRadius, Transform sourceTransform)
    {
        ShipDestructionParts authoredParts = sourceTransform != null
            ? sourceTransform.GetComponent<ShipDestructionParts>()
            : null;
        epicExplosion = authoredParts != null && authoredParts.parts != null && authoredParts.parts.Count > 0;
        lifetime = epicExplosion ? EpicLifetime : StandardLifetime;
        radius = epicExplosion
            ? Mathf.Clamp(visualRadius * 1.35f, 1.5f, 4.6f)
            : Mathf.Clamp(visualRadius, 0.45f, 2.4f);
        Sprite sprite = GetParticleSprite();
        Material addMat = GetAdditiveMaterial();
        Material expl3DMat = GetExplosion3DMaterial();
        Material smoke3DMat = GetSmoke3DMaterial();

        // 3D volumetric rotating fireball core
        GameObject flashObject = new GameObject("Flash");
        flashObject.transform.SetParent(transform, false);
        flashRenderer = flashObject.AddComponent<SpriteRenderer>();
        flashRenderer.sprite = sprite;
        if (expl3DMat != null) flashRenderer.sharedMaterial = expl3DMat;
        else if (addMat != null) flashRenderer.sharedMaterial = addMat;
        flashRenderer.color = new Color(1f, 1f, 1f, 0.55f);
        flashRenderer.sortingOrder = 5198;
        flashObject.transform.localScale = Vector3.one * radius * 2.15f;

        // Intense additive outer plasma blast halo
        GameObject flareObject = new GameObject("OuterFlare");
        flareObject.transform.SetParent(transform, false);
        outerFlareRenderer = flareObject.AddComponent<SpriteRenderer>();
        outerFlareRenderer.sprite = sprite;
        if (addMat != null) outerFlareRenderer.sharedMaterial = addMat;
        outerFlareRenderer.color = new Color(1f, 0.42f, 0.06f, 0.38f);
        outerFlareRenderer.sortingOrder = 5196;
        flareObject.transform.localScale = Vector3.one * radius * 2.85f;

        // Expanding shockwave ring for clear kinetic impact animation
        GameObject ringGo = new GameObject("ShockwaveRing");
        ringGo.transform.SetParent(transform, false);
        shockwaveRing = ringGo.AddComponent<LineRenderer>();
        shockwaveRing.useWorldSpace = false;
        shockwaveRing.loop = true;
        shockwaveRing.positionCount = 32;
        shockwaveRing.startWidth = Mathf.Clamp(radius * 0.16f, 0.10f, 0.34f);
        shockwaveRing.endWidth = shockwaveRing.startWidth;
        shockwaveRing.sortingOrder = 5203;
        if (addMat != null) shockwaveRing.sharedMaterial = addMat;
        shockwaveRing.startColor = new Color(1f, 0.72f, 0.25f, 0.95f);
        shockwaveRing.endColor = new Color(1f, 0.45f, 0.10f, 0.95f);
        for (int s = 0; s < 32; s++)
        {
            float a = s * Mathf.PI * 2f / 32f;
            shockwaveRing.SetPosition(s, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (radius * 0.35f));
        }

        // Warp-style shockwave glint bursts sweeping outward (2 opposite rays keep FPS high in horde kills).
        Color blastCol = new Color(1f, 0.56f, 0.14f, 1f);
        CombatGpuVfxPool.EmitExplosion(transform.position, blastCol, Mathf.Clamp(radius * 0.95f, 0.85f, 2.8f), epicExplosion);
        float sweepDist = Mathf.Clamp(radius * 3.6f, 3.2f, 8.5f);
        float sweepDur = epicExplosion ? 0.55f : 0.32f;
        float ba = Random.Range(0f, Mathf.PI);
        Vector3 bDir = new Vector3(Mathf.Cos(ba), Mathf.Sin(ba), 0f) * sweepDist;
        float sweepRad = Mathf.Clamp(radius * 4.4f, 5.5f, 9.5f);
        float sweepInt = epicExplosion ? 1.75f : 1.35f;
        SpacePointLight2D.FlashSweep(transform.position, transform.position + bDir, blastCol, sweepInt, sweepRad, sweepDur);
        SpacePointLight2D.FlashSweep(transform.position, transform.position - bDir, blastCol, sweepInt, sweepRad, sweepDur);

        // Focused warm orange core flash (tighter radius so it never flattens distant hulls)
        flashLightBaseIntensity = epicExplosion ? 1.85f : 1.35f;
        flashLight = SpacePointLight2D.CreateChild(
            transform,
            "ExplosionPointLight",
            Vector3.zero,
            blastCol,
            flashLightBaseIntensity,
            Mathf.Clamp(radius * 4.8f, 5.5f, 10.5f));

        CreateShipPartFragments(sourceTransform);
        SpawnPhysicalSmoke();

        for (int i = 0; i < FragmentCount; i++)
        {
            float angle = i * Mathf.PI * 2f / FragmentCount + Random.Range(-0.12f, 0.12f);
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

            GameObject fragmentObject = new GameObject("Fragment_" + i);
            fragmentObject.transform.SetParent(transform, false);
            fragmentObject.transform.localPosition = direction * radius * 0.12f;
            fragmentObject.transform.localScale = Vector3.one * Random.Range(radius * 0.16f, radius * 0.32f);

            SpriteRenderer fragment = fragmentObject.AddComponent<SpriteRenderer>();
            fragment.sprite = sprite;
            fragment.color = Color.Lerp(
                new Color(1f, 0.36f, 0.04f, 0.95f),
                new Color(1f, 0.72f, 0.12f, 0.92f),
                Random.value * 0.55f);
            fragment.sortingOrder = 5202;

            fragments[i] = fragment;
            velocities[i] = direction * (epicExplosion
                ? Random.Range(radius * 0.55f, radius * 1.15f)
                : Random.Range(radius * 2.2f, radius * 4.2f));
            angularSpeeds[i] = epicExplosion ? Random.Range(-150f, 150f) : Random.Range(-360f, 360f);
        }

        for (int i = 0; i < SmokePuffCount; i++)
        {
            GameObject smokeObject = new GameObject("SmokePuff_" + i);
            smokeObject.transform.SetParent(transform, false);
            smokeObject.transform.localPosition = new Vector3(
                Random.Range(-radius, radius) * 0.35f,
                Random.Range(-radius, radius) * 0.35f,
                0f);
            smokeObject.transform.localScale = Vector3.one * Random.Range(radius * 0.32f, radius * 0.66f);

            SpriteRenderer smoke = smokeObject.AddComponent<SpriteRenderer>();
            smoke.sprite = sprite;
            if (smoke3DMat != null) smoke.sharedMaterial = smoke3DMat;
            // 3D-lit billowing soot smoke with ember under-glow
            smoke.color = new Color(1f, 1f, 1f, Random.Range(0.72f, 0.92f));
            smoke.sortingOrder = 5198;

            smokePuffs[i] = smoke;
            smokeVelocities[i] = new Vector3(
                Random.Range(-radius, radius) * 0.55f,
                Random.Range(-radius, radius) * 0.55f,
                0f);
            smokeScales[i] = smokeObject.transform.localScale.x;
        }
    }

    private void CreateShipPartFragments(Transform sourceTransform)
    {
        if (sourceTransform == null)
        {
            return;
        }

        ShipDestructionParts authoredParts = sourceTransform.GetComponent<ShipDestructionParts>();
        if (authoredParts != null && authoredParts.parts != null && authoredParts.parts.Count > 0)
        {
            for (int i = 0; i < authoredParts.parts.Count && shipPartCount < shipPartFragments.Length; i++)
            {
                ShipDestructionPart authoredPart = authoredParts.parts[i];
                if (authoredPart == null || authoredPart.sprite == null)
                {
                    continue;
                }

                GameObject partObject = new GameObject("ShipPart_" + shipPartCount);
                partObject.transform.SetParent(transform, false);
                partObject.transform.position = sourceTransform.TransformPoint(authoredPart.localPosition);
                partObject.transform.rotation = sourceTransform.rotation;
                partObject.transform.localScale = sourceTransform.lossyScale * Mathf.Max(0.01f, authoredPart.localScale);

                SpriteRenderer part = partObject.AddComponent<SpriteRenderer>();
                part.sprite = authoredPart.sprite;
                part.sortingOrder = 5202;

                Vector2 offset = Random.insideUnitCircle;
                if (offset.sqrMagnitude <= 0.0001f)
                {
                    offset = Vector2.right;
                }

                shipPartFragments[shipPartCount] = part;
                shipPartVelocities[shipPartCount] = new Vector3(offset.x, offset.y, 0f) *
                                                     (epicExplosion
                                                         ? Random.Range(radius * 0.45f, radius * 1.05f)
                                                         : Random.Range(radius * 1.2f, radius * 2.8f));
                shipPartAngularSpeeds[shipPartCount] = epicExplosion
                    ? Random.Range(-125f, 125f)
                    : Random.Range(-260f, 260f);
                shipPartCount++;
            }

            return;
        }

        SpriteRenderer[] sourceRenderers = sourceTransform.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < sourceRenderers.Length && shipPartCount < shipPartFragments.Length; i++)
        {
            SpriteRenderer source = sourceRenderers[i];
            if (!IsShipPartRenderer(source))
            {
                continue;
            }

            GameObject partObject = new GameObject("ShipPart_" + shipPartCount);
            partObject.transform.SetParent(transform, false);
            partObject.transform.localPosition = source.transform.position - transform.position;
            partObject.transform.localRotation = source.transform.rotation;
            partObject.transform.localScale = source.transform.lossyScale * Random.Range(0.86f, 1.04f);

            SpriteRenderer part = partObject.AddComponent<SpriteRenderer>();
            part.sprite = source.sprite;
            part.color = source.color;
            part.flipX = source.flipX;
            part.flipY = source.flipY;
            part.drawMode = source.drawMode;
            part.size = source.size;
            part.sortingLayerID = source.sortingLayerID;
            part.sortingOrder = 5202 + source.sortingOrder;
            part.sharedMaterial = source.sharedMaterial;

            Vector2 offset = Random.insideUnitCircle;
            if (offset.sqrMagnitude <= 0.0001f)
            {
                offset = Vector2.right;
            }

            shipPartFragments[shipPartCount] = part;
            shipPartVelocities[shipPartCount] = new Vector3(offset.x, offset.y, 0f) *
                                                 Random.Range(radius * 1.2f, radius * 2.8f);
            shipPartAngularSpeeds[shipPartCount] = Random.Range(-260f, 260f);
            shipPartCount++;
        }
    }

    private static bool IsShipPartRenderer(SpriteRenderer renderer)
    {
        if (renderer == null || renderer.sprite == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
        {
            return false;
        }

        string name = renderer.name;
        return name.IndexOf("aura", System.StringComparison.OrdinalIgnoreCase) < 0 &&
               name.IndexOf("shield", System.StringComparison.OrdinalIgnoreCase) < 0 &&
               name.IndexOf("thruster", System.StringComparison.OrdinalIgnoreCase) < 0 &&
               name.IndexOf("engine_fire", System.StringComparison.OrdinalIgnoreCase) < 0 &&
               name.IndexOf("target", System.StringComparison.OrdinalIgnoreCase) < 0;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        float alpha = 1f - t;

        if (flashRenderer != null)
        {
            Color color = flashRenderer.color;
            if (epicExplosion)
            {
                float pulse = GetEpicFlashPulse(elapsed);
                flashRenderer.transform.localScale = Vector3.one * radius * (1.65f + Mathf.Min(elapsed, 3.2f) * 0.45f);
                color.a = Mathf.Clamp01(pulse * 1.0f);
            }
            else
            {
                float ft = Mathf.Clamp01(t * 1.75f);
                flashRenderer.transform.localScale = Vector3.one * Mathf.Lerp(radius * 1.65f, radius * 3.1f, ft);
                color.a = Mathf.Lerp(1f, 0f, ft * ft);
            }
            flashRenderer.color = color;
        }

        if (outerFlareRenderer != null)
        {
            Color flareCol = outerFlareRenderer.color;
            if (epicExplosion)
            {
                float pulse = GetEpicFlashPulse(elapsed);
                outerFlareRenderer.transform.localScale = Vector3.one * radius * (2.65f + Mathf.Min(elapsed, 3.2f) * 0.72f);
                flareCol.a = Mathf.Clamp01(pulse * 0.92f);
            }
            else
            {
                outerFlareRenderer.transform.localScale = Vector3.one * Mathf.Lerp(radius * 2.55f, radius * 4.2f, t);
                flareCol.a = Mathf.Lerp(0.92f, 0f, Mathf.Pow(t, 0.75f));
            }
            outerFlareRenderer.color = flareCol;
        }

        if (shockwaveRing != null)
        {
            float rt = Mathf.Clamp01(t * (epicExplosion ? 2.4f : 1.35f));
            float ease = 1f - (1f - rt) * (1f - rt);
            float ringRad = Mathf.Lerp(radius * 0.35f, radius * 3.65f, ease);
            for (int s = 0; s < shockwaveRing.positionCount; s++)
            {
                float a = s * Mathf.PI * 2f / shockwaveRing.positionCount;
                shockwaveRing.SetPosition(s, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * ringRad);
            }
            float w = Mathf.Lerp(Mathf.Clamp(radius * 0.22f, 0.12f, 0.38f), 0.01f, rt);
            shockwaveRing.startWidth = w;
            shockwaveRing.endWidth = w;
            Color sc = new Color(1f, Mathf.Lerp(0.82f, 0.32f, rt), 0.15f, Mathf.Lerp(0.95f, 0f, rt));
            shockwaveRing.startColor = sc;
            shockwaveRing.endColor = sc;
        }

        if (flashLight != null)
        {
            float lightAlpha = flashRenderer != null ? flashRenderer.color.a : 0f;
            flashLight.intensity = flashLightBaseIntensity * lightAlpha;
        }

        for (int i = 0; i < fragments.Length; i++)
        {
            SpriteRenderer fragment = fragments[i];
            if (fragment == null)
            {
                continue;
            }

            Transform fragmentTransform = fragment.transform;
            fragmentTransform.localPosition += velocities[i] * Time.deltaTime;
            fragmentTransform.Rotate(0f, 0f, angularSpeeds[i] * Time.deltaTime);

            Color color = fragment.color;
            color.a = alpha;
            fragment.color = color;
        }

        for (int i = 0; i < shipPartCount; i++)
        {
            SpriteRenderer part = shipPartFragments[i];
            if (part == null)
            {
                continue;
            }

            part.transform.localPosition += shipPartVelocities[i] * Time.deltaTime;
            part.transform.Rotate(0f, 0f, shipPartAngularSpeeds[i] * Time.deltaTime);

            Color color = part.color;
            color.a = alpha;
            part.color = color;
        }

        for (int i = 0; i < smokePuffs.Length; i++)
        {
            SpriteRenderer smoke = smokePuffs[i];
            if (smoke == null)
            {
                continue;
            }

            smoke.transform.localPosition += smokeVelocities[i] * Time.deltaTime;
            float smokeProgress = Mathf.Clamp01(t * 1.15f);
            float pulse = Mathf.Sin(smokeProgress * Mathf.PI) * 0.35f;
            float scale = smokeScales[i] * (1f + smokeProgress * 1.4f + pulse);
            smoke.transform.localScale = Vector3.one * scale;

            Color smokeColor = smoke.color;
            smokeColor.a = Mathf.Lerp(smokeColor.a, 0f, smokeProgress);
            smoke.color = smokeColor;
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private static float GetEpicFlashPulse(float time)
    {
        float first = Mathf.Exp(-Mathf.Abs(time - 0.04f) * 7f);
        float second = Mathf.Exp(-Mathf.Pow((time - 0.86f) / 0.2f, 2f)) * 0.72f;
        float third = Mathf.Exp(-Mathf.Pow((time - 1.72f) / 0.24f, 2f)) * 0.52f;
        float fourth = Mathf.Exp(-Mathf.Pow((time - 2.62f) / 0.28f, 2f)) * 0.34f;
        return Mathf.Clamp01(Mathf.Max(Mathf.Max(first, second), Mathf.Max(third, fourth)));
    }

    private static Sprite GetParticleSprite()
    {
        if (cachedParticleSprite != null)
        {
            return cachedParticleSprite;
        }

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[TextureSize * TextureSize];
        float center = (TextureSize - 1f) * 0.5f;
        float outerRadius = center - 1f;

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float normalized = Mathf.Sqrt(dx * dx + dy * dy) / outerRadius;
                float alpha = normalized <= 1f ? Mathf.SmoothStep(1f, 0f, normalized) : 0f;
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);

        cachedParticleSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f),
            TextureSize);

        return cachedParticleSprite;
    }


    private static Material GetAdditiveMaterial()
    {
        if (sharedAdditiveExplosionMat == null)
        {
            Shader shader = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                sharedAdditiveExplosionMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                if (sharedAdditiveExplosionMat.HasProperty("_Intensity"))
                {
                    sharedAdditiveExplosionMat.SetFloat("_Intensity", 0.88f);
                }
            }
        }
        return sharedAdditiveExplosionMat;
    }

    private void SpawnPhysicalSmoke()
    {
        GameObject smokePrefab = Resources.Load<GameObject>("VFX/Combat/Ship_Destruction_Smoke");
        if (smokePrefab == null)
        {
            return;
        }

        GameObject smoke = Instantiate(smokePrefab, transform.position, Quaternion.identity);
        smoke.transform.localScale = Vector3.one * Mathf.Clamp(radius * 0.9f, 0.75f, 2.4f);
    }
}
