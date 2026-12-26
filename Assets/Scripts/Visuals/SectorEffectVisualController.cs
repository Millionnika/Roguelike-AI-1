using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SectorEffectVisualController : MonoBehaviour
{
    [Header("Общие настройки")]
    [SerializeField, Min(0.5f)] private float gravityVisualRadius = 12f;
    [SerializeField, Min(0.5f)] private float blackHoleRadius = 10f;
    [SerializeField, Min(1)] private int meteorCount = 96;
    [SerializeField, Min(0.1f)] private float meteorSpeed = 5.5f;
    [Tooltip("Радиус метеоритного поля вокруг центра сектора.")]
    [SerializeField, Min(0.1f)] private float meteorFieldRadius = 140f;

    [Header("Урон метеоритов")]
    [SerializeField, Min(0f)] private float meteorDamage = 24f;
    [SerializeField, Min(0.1f)] private float meteorContactRadius = 1.2f;
    [Tooltip("Дополнительный радиус контакта для игрока. Позволяет учитывать размер корпуса корабля.")]
    [SerializeField, Min(0.1f)] private float meteorPlayerContactRadius = 2.2f;
    [Tooltip("Интервал проверки контакта. Пересечение траектории учитывается за весь интервал.")]
    [SerializeField, Min(0.05f)] private float meteorDamageInterval = 0.35f;
    private float meteorDamageTimer;

    private struct MeteorMotionState
    {
        public Vector2 Direction;
        public float Speed;
        public float CurveAngularSpeedRad;
        public float WaveAmplitude;
        public float WaveFrequency;
        public float Phase;
        public float SpinSpeedDeg;
        public Transform RockChild;
    }

    private readonly List<Transform> meteorites = new List<Transform>();
    private readonly Dictionary<Transform, Vector3> meteorDamageStartPositions = new Dictionary<Transform, Vector3>();
    private readonly Dictionary<Transform, MeteorMotionState> meteorMotions = new Dictionary<Transform, MeteorMotionState>();
    private ShipDamageReceiver playerDamageReceiver;
    private ShipDamageReceiver[] cachedMeteorReceivers;
    private float nextReceiverCacheTime;
    private SectorEffectType activeEffect;
    private Vector3 fieldCenter;
    private Sprite circleSprite;
    private Sprite ringSprite;
    private Sprite streakSprite;

    public void SetPlayerDamageReceiver(ShipDamageReceiver receiver)
    {
        playerDamageReceiver = receiver;
    }

    public void Show(SectorEffectType effect, Transform parent, Vector3 origin)
    {
        ClearVisual();
        activeEffect = effect;
        if (effect == SectorEffectType.None || parent == null)
        {
            return;
        }

        transform.SetParent(parent, false);
        fieldCenter = origin + ResolveOffset(effect);
        transform.position = fieldCenter;
        name = "SectorEffectVisual_" + effect;

        switch (effect)
        {
            case SectorEffectType.GravityWell:
                BuildGravityWell(new Color(0.95f, 0.64f, 0.18f, 0.9f), gravityVisualRadius, "StarGravityWell");
                break;
            case SectorEffectType.BlackHole:
                BuildBlackHole();
                break;
            case SectorEffectType.MeteorStorm:
                BuildMeteorStorm();
                break;
            case SectorEffectType.AlliedDefense:
                // Defense zone is created by the objective controller at the station position.
                break;
        }
    }

    public void ClearVisual()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        meteorites.Clear();
        meteorDamageStartPositions.Clear();
        meteorMotions.Clear();
        meteorDamageTimer = 0f;
        activeEffect = SectorEffectType.None;
    }

private void Update()
    {
        if (activeEffect != SectorEffectType.MeteorStorm)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        float timeNow = Time.time;
        meteorDamageTimer -= deltaTime;
        for (int i = meteorites.Count - 1; i >= 0; i--)
        {
            Transform meteor = meteorites[i];
            if (meteor == null)
            {
                meteorites.RemoveAt(i);
                continue;
            }

            if (!meteorMotions.TryGetValue(meteor, out MeteorMotionState motion))
            {
                motion = CreateMeteorMotionState(meteor, i);
            }

            // Gently bend velocity along a curved orbital/gravitational arc
            float turnAngle = motion.CurveAngularSpeedRad * deltaTime;
            float cosA = Mathf.Cos(turnAngle);
            float sinA = Mathf.Sin(turnAngle);
            Vector2 dir = new Vector2(
                motion.Direction.x * cosA - motion.Direction.y * sinA,
                motion.Direction.x * sinA + motion.Direction.y * cosA).normalized;
            motion.Direction = dir;

            Vector2 perp = new Vector2(-dir.y, dir.x);
            float waveVel = Mathf.Cos(timeNow * motion.WaveFrequency + motion.Phase) * motion.WaveAmplitude;
            Vector2 stepVelocity = dir * motion.Speed + perp * waveVel;

            meteor.position += (Vector3)(stepVelocity * deltaTime);

            // Align root toward instantaneous flight path while tumbling rock core if present
            if (stepVelocity.sqrMagnitude > 0.001f)
            {
                float headingDeg = Mathf.Atan2(stepVelocity.y, stepVelocity.x) * Mathf.Rad2Deg;
                meteor.rotation = Quaternion.Euler(0f, 0f, headingDeg);
            }

            if (motion.RockChild != null)
            {
                motion.RockChild.Rotate(0f, 0f, motion.SpinSpeedDeg * deltaTime, Space.Self);
            }

            meteorMotions[meteor] = motion;

            if (Vector2.Distance(meteor.position, fieldCenter) > meteorFieldRadius * 1.48f)
            {
                motion = CreateMeteorMotionState(meteor, i);
                Vector2 entryPerp = new Vector2(-motion.Direction.y, motion.Direction.x);
                meteor.position = fieldCenter
                    - (Vector3)(motion.Direction * (meteorFieldRadius * 1.05f))
                    + (Vector3)(entryPerp * Random.Range(-meteorFieldRadius * 0.85f, meteorFieldRadius * 0.85f));
                meteorMotions[meteor] = motion;
                meteorDamageStartPositions[meteor] = meteor.position;
            }
        }

        if (meteorDamageTimer <= 0f)
        {
            ApplyMeteorContactDamage();
            meteorDamageTimer = Mathf.Max(0.05f, meteorDamageInterval);
        }
    }

private void ApplyMeteorContactDamage()
    {
        if (meteorDamage <= 0f || meteorites.Count == 0)
        {
            return;
        }

        if (cachedMeteorReceivers == null || Time.unscaledTime >= nextReceiverCacheTime)
        {
            cachedMeteorReceivers = FindObjectsByType<ShipDamageReceiver>(FindObjectsInactive.Exclude);
            nextReceiverCacheTime = Time.unscaledTime + 0.75f;
        }
        ShipDamageReceiver[] receivers = cachedMeteorReceivers;
        for (int meteorIndex = meteorites.Count - 1; meteorIndex >= 0; meteorIndex--)
        {
            Transform meteor = meteorites[meteorIndex];
            if (meteor == null)
            {
                meteorites.RemoveAt(meteorIndex);
                continue;
            }

            ShipDamageReceiver hitReceiver = FindMeteorHitReceiver(meteor, receivers);
            if (hitReceiver == null)
            {
                continue;
            }

            Vector2 direction = (hitReceiver.transform.position - meteor.position).normalized;
            hitReceiver.TakeDamage(new DamageInfo
            {
                Amount = meteorDamage,
                SourceFaction = CombatFaction.Neutral,
                Source = gameObject,
                HitPoint = hitReceiver.transform.position,
                Direction = direction.sqrMagnitude > 0.0001f ? direction : Vector2.up
            });

            ScatterMeteor(meteor);
        }

        for (int meteorIndex = 0; meteorIndex < meteorites.Count; meteorIndex++)
        {
            Transform meteor = meteorites[meteorIndex];
            if (meteor != null)
            {
                meteorDamageStartPositions[meteor] = meteor.position;
            }
        }
    }

    private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        if (segment.sqrMagnitude <= 0.0001f)
        {
            return Vector2.Distance(point, start);
        }

        float projection = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
        return Vector2.Distance(point, start + segment * projection);
    }

    private void TryDamageReceiver(ShipDamageReceiver receiver, float contactRadius)
    {
        if (receiver == null || !receiver.gameObject.activeInHierarchy)
        {
            return;
        }

        float radius = Mathf.Max(0.1f, contactRadius);
        for (int meteorIndex = 0; meteorIndex < meteorites.Count; meteorIndex++)
        {
            Transform meteor = meteorites[meteorIndex];
            if (meteor == null)
            {
                continue;
            }

            Vector3 damageStart = meteor.position;
            if (meteorDamageStartPositions.TryGetValue(meteor, out Vector3 storedStart))
            {
                damageStart = storedStart;
            }

            if (DistanceToSegment(receiver.transform.position, damageStart, meteor.position) > radius)
            {
                continue;
            }

            Vector2 direction = (receiver.transform.position - meteor.position).normalized;
            receiver.TakeDamage(new DamageInfo
            {
                Amount = meteorDamage,
                SourceFaction = CombatFaction.Neutral,
                Source = gameObject,
                HitPoint = receiver.transform.position,
                Direction = direction.sqrMagnitude > 0.0001f ? direction : Vector2.up
            });
            return;
        }
    }

private ShipDamageReceiver FindMeteorHitReceiver(Transform meteor, ShipDamageReceiver[] receivers)
    {
        if (meteor == null || receivers == null)
        {
            return null;
        }

        ShipDamageReceiver nearest = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < receivers.Length; i++)
        {
            ShipDamageReceiver receiver = receivers[i];
            if (receiver == null || !receiver.gameObject.activeInHierarchy)
            {
                continue;
            }

            float radius = receiver.Faction == CombatFaction.Player ? meteorPlayerContactRadius : meteorContactRadius;
            float directDistance = Vector2.Distance(meteor.position, receiver.transform.position);
            float pathDistance = directDistance;
            if (meteorDamageStartPositions.TryGetValue(meteor, out Vector3 start))
            {
                pathDistance = DistanceToSegment(receiver.transform.position, start, meteor.position);
            }

            float hitDistance = Mathf.Min(directDistance, pathDistance);
            if (hitDistance > Mathf.Max(0.1f, radius) || hitDistance >= nearestDistance)
            {
                continue;
            }

            nearest = receiver;
            nearestDistance = hitDistance;
        }

        return nearest;
    }

    private void ScatterMeteor(Transform meteor)
    {
        if (meteor == null)
        {
            return;
        }

        Vector3 position = meteor.position;
        meteorites.Remove(meteor);
        meteorDamageStartPositions.Remove(meteor);
        meteorMotions.Remove(meteor);
        Destroy(meteor.gameObject);

        GameObject fragmentPrefab = Resources.Load<GameObject>("VFX/Sector/MeteorFragment_Sprite");
        if (fragmentPrefab == null)
        {
            return;
        }

        int fragmentCount = Random.Range(3, 6);
        for (int i = 0; i < fragmentCount; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            GameObject fragment = Instantiate(
                fragmentPrefab,
                position + (Vector3)(direction * Random.Range(0.05f, 0.24f)),
                Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)),
                transform);
            fragment.transform.localScale = Vector3.one * Random.Range(0.12f, 0.24f);

            MeteorFragmentVfx fragmentVfx = fragment.GetComponent<MeteorFragmentVfx>();
            if (fragmentVfx != null)
            {
                fragmentVfx.Launch(direction, Random.Range(2.5f, 5.5f), fragment.transform.localScale.x);
            }
        }
    }


    private void BuildGravityWell(Color accent, float radius, string objectName)
    {
        GameObject root = new GameObject(objectName);
        root.transform.SetParent(transform, false);
        root.transform.localPosition = Vector3.zero;

        Shader gravityShader = Shader.Find("SpaceFrontier/GravityAnomaly2D");
        if (gravityShader != null)
        {
            GameObject quadGo = new GameObject("GravityAnomalyVortex");
            quadGo.transform.SetParent(root.transform, false);
            quadGo.transform.localScale = Vector3.one * (radius * 2.25f);
            SpriteRenderer sr = quadGo.AddComponent<SpriteRenderer>();
            sr.sprite = CreateUnitQuadSpriteForVortex();
            sr.sortingOrder = 2;
            Material mat = new Material(gravityShader)
            {
                name = "GravityAnomaly2D_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
            sr.sharedMaterial = mat;
        }
        else
        {
            CreateSprite(root.transform, "GravityRingInner", GetRingSprite(), new Color(0.24f, 0.80f, 1.0f, 0.48f), radius * 0.68f, 2);
            CreateSprite(root.transform, "GravityRing", GetRingSprite(), new Color(accent.r, accent.g, accent.b, 0.34f), radius, 2);
        }

        // Inward-spiraling gravity motes pulled toward the singularity center
        GameObject dustGo = new GameObject("GravityInfallParticles");
        dustGo.transform.SetParent(root.transform, false);
        ParticleSystem ps = dustGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.18f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.32f, 0.86f, 1.0f, 0.88f),
            new Color(1.0f, 0.68f, 0.24f, 0.78f));
        main.maxParticles = 110;
        var emission = ps.emission;
        emission.rateOverTime = 42f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius * 0.96f;
        shape.radiusThickness = 0.45f;
        var vol = ps.velocityOverLifetime;
        vol.enabled = true;
        vol.orbitalZ = 2.15f;
        vol.radial = -2.65f;
        var psr = dustGo.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 3;
        Shader spriteSh = Shader.Find("Sprites/Default");
        if (spriteSh != null)
        {
            Material pMat = new Material(spriteSh) { hideFlags = HideFlags.HideAndDontSave };
            pMat.mainTexture = GetCircleSprite() != null ? GetCircleSprite().texture : null;
            psr.material = pMat;
        }
        ps.Play();
    }

    private void BuildBlackHole()
    {
        GameObject root = new GameObject("BlackHole");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = Vector3.zero;
        // Stationary dramatic tilt: rings swirl inside shader while the black hole itself stays still
        root.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

        Shader vortexShader = Shader.Find("SpaceFrontier/BlackHoleVortex2D");
        if (vortexShader != null)
        {
            GameObject quadGo = new GameObject("BlackHoleVortex");
            quadGo.transform.SetParent(root.transform, false);
            quadGo.transform.localScale = Vector3.one * (blackHoleRadius * 2.45f);
            SpriteRenderer sr = quadGo.AddComponent<SpriteRenderer>();
            sr.sprite = CreateUnitQuadSpriteForVortex();
            sr.sortingOrder = 2;
            Material mat = new Material(vortexShader)
            {
                name = "BlackHoleVortex2D_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
            sr.sharedMaterial = mat;
        }
        else
        {
            CreateSprite(root.transform, "AccretionDisk", GetRingSprite(), new Color(1f, 0.45f, 0.14f, 0.8f), blackHoleRadius * 1.15f, 2);
            CreateSprite(root.transform, "EventHorizon", GetCircleSprite(), new Color(0.005f, 0.008f, 0.015f, 1f), blackHoleRadius * 0.42f, 4);
        }

        // Swirl dust particles falling into the stationary horizon
        GameObject dustGo = new GameObject("BlackHoleInfallParticles");
        dustGo.transform.SetParent(root.transform, false);
        ParticleSystem ps = dustGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.26f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.78f, 0.36f, 0.85f),
            new Color(0.55f, 0.28f, 0.95f, 0.72f));
        main.maxParticles = 140;
        var emission = ps.emission;
        emission.rateOverTime = 52f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = blackHoleRadius * 0.98f;
        shape.radiusThickness = 0.35f;
        var vol = ps.velocityOverLifetime;
        vol.enabled = true;
        vol.orbitalZ = 2.8f;
        vol.radial = -2.1f;
        var psr = dustGo.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 3;
        Shader spriteSh = Shader.Find("Sprites/Default");
        if (spriteSh != null)
        {
            Material pMat = new Material(spriteSh) { hideFlags = HideFlags.HideAndDontSave };
            pMat.mainTexture = GetCircleSprite() != null ? GetCircleSprite().texture : null;
            psr.material = pMat;
        }
        ps.Play();
    }

    private static Sprite cachedVortexQuadSprite;
    private static Sprite CreateUnitQuadSpriteForVortex()
    {
        if (cachedVortexQuadSprite != null) return cachedVortexQuadSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedVortexQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        cachedVortexQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedVortexQuadSprite;
    }

private void BuildMeteorStorm()
    {
        GameObject root = new GameObject("MeteorField");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = Vector3.zero;

        GameObject meteorPrefabA = Resources.Load<GameObject>("VFX/Sector/Meteorite_Sprite_1");
        GameObject meteorPrefabB = Resources.Load<GameObject>("VFX/Sector/Meteorite_Sprite_2");

        for (int i = 0; i < Mathf.Max(1, meteorCount); i++)
        {
            GameObject sourcePrefab = (i & 1) == 0 ? meteorPrefabA : meteorPrefabB;
            GameObject meteor = sourcePrefab != null
                ? Instantiate(sourcePrefab, transform)
                : new GameObject("Meteor_" + i);

            meteor.name = "Meteor_" + i;
            meteor.transform.position = fieldCenter + new Vector3(
                Random.Range(-meteorFieldRadius, meteorFieldRadius),
                Random.Range(-meteorFieldRadius, meteorFieldRadius),
                0f);
            meteor.transform.localScale = Vector3.one * Random.Range(0.22f, 0.42f);

            if (sourcePrefab == null)
            {
                CreateSprite(meteor.transform, "Rock", GetCircleSprite(), new Color(0.64f, 0.47f, 0.34f, 1f), 0.8f, 5);
                CreateSprite(meteor.transform, "Trail", GetStreakSprite(), new Color(1f, 0.42f, 0.15f, 0.72f), 1.8f, 4);
            }

            meteorites.Add(meteor.transform);
            meteorDamageStartPositions[meteor.transform] = meteor.transform.position;
            MeteorMotionState motion = CreateMeteorMotionState(meteor.transform, i);
            meteorMotions[meteor.transform] = motion;
            float initialDeg = Mathf.Atan2(motion.Direction.y, motion.Direction.x) * Mathf.Rad2Deg;
            meteor.transform.rotation = Quaternion.Euler(0f, 0f, initialDeg);
        }
    }

    private MeteorMotionState CreateMeteorMotionState(Transform meteor, int seedIndex)
    {
        // Combine sweeping cross-sector streams with free multi-directional arcs
        float baseDeg = (seedIndex % 3 == 0)
            ? Random.Range(-35f, 35f) + (seedIndex % 2 == 0 ? 25f : 155f)
            : Random.Range(0f, 360f);
        float rad = baseDeg * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

        Transform rockChild = meteor != null ? meteor.Find("Rock") : null;
        return new MeteorMotionState
        {
            Direction = dir,
            Speed = meteorSpeed * Random.Range(0.58f, 1.55f),
            CurveAngularSpeedRad = Random.Range(-22f, 22f) * Mathf.Deg2Rad,
            WaveAmplitude = Random.Range(0.2f, 2.3f),
            WaveFrequency = Random.Range(0.45f, 1.25f),
            Phase = Random.Range(0f, Mathf.PI * 2f),
            SpinSpeedDeg = Random.Range(-90f, 90f),
            RockChild = rockChild
        };
    }

    private Vector3 ResolveOffset(SectorEffectType effect)
    {
        switch (effect)
        {
            case SectorEffectType.BlackHole: return new Vector3(10f, 7f, 0f);
            case SectorEffectType.GravityWell: return new Vector3(-9f, 7f, 0f);
            case SectorEffectType.MeteorStorm: return Vector3.zero;
            case SectorEffectType.AlliedDefense: return new Vector3(0f, 8f, 0f);
            default: return Vector3.zero;
        }
    }

    private SpriteRenderer CreateSprite(Transform parent, string objectName, Sprite sprite, Color color, float scale, int sortingOrder)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private Sprite GetCircleSprite()
    {
        if (circleSprite != null) return circleSprite;
        circleSprite = CreateProceduralSprite("SectorCircle", false);
        return circleSprite;
    }

    private Sprite GetRingSprite()
    {
        if (ringSprite != null) return ringSprite;
        ringSprite = CreateProceduralSprite("SectorRing", true);
        return ringSprite;
    }

    private Sprite GetStreakSprite()
    {
        if (streakSprite != null) return streakSprite;
        streakSprite = CreateProceduralSprite("MeteorStreak", false);
        return streakSprite;
    }

    private static Sprite CreateProceduralSprite(string name, bool ring)
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = name;
        texture.filterMode = FilterMode.Bilinear;
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                float alpha;
                if (ring)
                {
                    alpha = Mathf.Clamp01(1f - Mathf.Abs(distance - 0.72f) / 0.08f);
                }
                else
                {
                    alpha = Mathf.Clamp01(1f - distance);
                }

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = name;
        return sprite;
    }
}

public sealed class BlackHoleRotation : MonoBehaviour
{
    [SerializeField, Min(1f)] private float rotationSpeed = 16f;

    private void Update()
    {
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
    }
}
