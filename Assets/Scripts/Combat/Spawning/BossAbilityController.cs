using UnityEngine;

/// <summary>Telegraphed attacks used by the final encounter boss.</summary>
public sealed class BossAbilityController : MonoBehaviour
{
    private enum AbilityPhase { Cooldown, MissileWarning, MissileFlight, RamWarning, RamDash, Recovery }

    private static Material sharedMaterial;
    private static Sprite rocketSprite;

    private AbilityPhase phase;
    private float phaseTimer;
    private float cooldown;
    private Vector2 missileTarget;
    private Vector2 ramDirection;
    private Vector2 previousBossPosition;
    private bool ramHitApplied;
    private GameObject warningObject;
    private Mesh warningMesh;
    private Material warningMaterial;
    private LineRenderer warningOutline;

    private const float MissileWarningDuration = 1.4f;
    private const float MissileFlightDuration = 4.4f;
    private const float RamWarningDuration = 1.9f;
    private const float RamDashDuration = 1.05f;
    private const float RamDistance = 30f;
    private const float RamWidth = 4.8f;
    private GameObject warningFillObject;
    private Mesh warningFillMesh;
    private Material warningFillMaterial;

    public void ResetForSpawn()
    {
        ClearWarning();
        phase = AbilityPhase.Cooldown;
        phaseTimer = 0f;
        cooldown = Random.Range(3f, 4f);
        ramHitApplied = false;
    }

    /// <returns>True while a boss skill owns movement and firing for this frame.</returns>
    internal bool Tick(CombatUpdateContext context, EnemyShip enemy, float deltaTime)
    {
        if (context == null || context.Player == null || context.Player.Transform == null || enemy == null || enemy.Transform == null)
        {
            ClearWarning();
            return false;
        }

        float dt = Mathf.Max(0f, deltaTime);
        phaseTimer += dt;
        switch (phase)
        {
            case AbilityPhase.Cooldown:
                cooldown -= dt;
                if (cooldown <= 0f)
                {
                    missileTarget = context.Player.Transform.position;
                    // Skip the initial volley warning circle: each rocket carries its own filling impact telegraph
                    LaunchRocket(context, enemy, missileTarget + new Vector2(-1.6f, 0f));
                    LaunchRocket(context, enemy, missileTarget);
                    LaunchRocket(context, enemy, missileTarget + new Vector2(1.6f, 0f));
                    phaseTimer = 0f;
                    phase = AbilityPhase.MissileFlight;
                    context.LogMessage?.Invoke("Тиран выпустил ракетный залп — покиньте отмеченные зоны", "warning");
                }
                return false;

            case AbilityPhase.MissileWarning:
                PulseWarning(phaseTimer, MissileWarningDuration);
                if (phaseTimer >= MissileWarningDuration)
                {
                    ClearWarning();
                    LaunchRocket(context, enemy, missileTarget + new Vector2(-1.6f, 0f));
                    LaunchRocket(context, enemy, missileTarget);
                    LaunchRocket(context, enemy, missileTarget + new Vector2(1.6f, 0f));
                    phaseTimer = 0f;
                    phase = AbilityPhase.MissileFlight;
                }
                return true;

            case AbilityPhase.MissileFlight:
                if (phaseTimer >= 1.25f)
                {
                    ramDirection = (context.Player.Transform.position - enemy.Transform.position).normalized;
                    if (ramDirection.sqrMagnitude < 0.01f)
                        ramDirection = enemy.Transform.up;
                    CreateRamWarning(enemy.Transform.position, ramDirection);
                    phaseTimer = 0f;
                    phase = AbilityPhase.RamWarning;
                    context.LogMessage?.Invoke("Тиран готовит таран — уйдите с отмеченного курса", "warning");
                }
                return true;

            case AbilityPhase.RamWarning:
                PulseWarning(phaseTimer, RamWarningDuration);
                if (phaseTimer >= RamWarningDuration)
                {
                    ClearWarning();
                    previousBossPosition = enemy.Transform.position;
                    ramHitApplied = false;
                    phaseTimer = 0f;
                    phase = AbilityPhase.RamDash;
                }
                return true;

            case AbilityPhase.RamDash:
            {
                Vector2 nextPosition = (Vector2)enemy.Transform.position + ramDirection * (RamDistance / RamDashDuration) * dt;
                enemy.Transform.position = new Vector3(nextPosition.x, nextPosition.y, enemy.Transform.position.z);
                float angle = Mathf.Atan2(ramDirection.y, ramDirection.x) * Mathf.Rad2Deg - 90f;
                enemy.Transform.rotation = Quaternion.Euler(0f, 0f, angle);
                Vector2 playerPosition = context.Player.Transform.position;
                if (!ramHitApplied && DistanceToSegment(playerPosition, previousBossPosition, nextPosition) <= 3.1f)
                {
                    ApplyDamage(context.Player.DamageReceiver, enemy, playerPosition, ramDirection, 3800f);
                    context.CameraShake?.Invoke(ramDirection, 1.2f);
                    ramHitApplied = true;
                }
                previousBossPosition = nextPosition;
                if (phaseTimer >= RamDashDuration)
                {
                    phaseTimer = 0f;
                    phase = AbilityPhase.Recovery;
                }
                return true;
            }

            case AbilityPhase.Recovery:
                if (phaseTimer >= 0.72f)
                {
                    phase = AbilityPhase.Cooldown;
                    phaseTimer = 0f;
                    cooldown = Random.Range(5f, 7f);
                }
                return true;
        }

        return false;
    }

    private static void LaunchRocket(CombatUpdateContext context, EnemyShip enemy, Vector2 target)
    {
        GameObject rocket = new GameObject("BossSlowRocket");
        rocket.transform.position = enemy.Transform.position;
        rocket.transform.localScale = Vector3.one;
        SpriteRenderer head = rocket.AddComponent<SpriteRenderer>();
        head.sprite = GetRocketSprite();
        head.color = new Color(1f, 0.66f, 0.24f, 1f);
        head.sortingOrder = 18;
        TrailRenderer trail = rocket.AddComponent<TrailRenderer>();
        trail.time = 0.85f;
        trail.startWidth = 0.24f;
        trail.endWidth = 0.025f;
        trail.startColor = new Color(1f, 0.35f, 0.12f, 0.9f);
        trail.endColor = new Color(1f, 0.16f, 0.04f, 0f);
        trail.material = GetMaterial();
        trail.sortingOrder = 17;
        BossSlowRocket projectile = rocket.AddComponent<BossSlowRocket>();
        projectile.Initialize(target, context.Player.DamageReceiver, enemy.Transform.gameObject, 1840f);
    }

    private void CreateCircleWarning(Vector2 center, float radius)
    {
        CreateWarningObject("BossMissileImpactWarning", center, new Color(1f, 0.19f, 0.09f, 0.2f));
        int segments = 48;
        Vector3[] vertices = new Vector3[segments + 1];
        int[] triangles = new int[segments * 3];
        vertices[0] = Vector3.zero;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = (i + 1) % segments + 1;
        }
        warningMesh.vertices = vertices;
        warningMesh.triangles = triangles;
        warningMesh.RecalculateBounds();
        warningOutline.positionCount = segments + 1;
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            warningOutline.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
        }
    }

    private void CreateRamWarning(Vector2 start, Vector2 direction)
    {
        CreateWarningObject("BossRamLaneWarning", start, new Color(1f, 0.16f, 0.08f, 0.14f));
        Vector2 side = new Vector2(-direction.y, direction.x) * (RamWidth * 0.5f);
        Vector3 p0 = side;
        Vector3 p1 = -side;
        Vector3 p2 = direction * RamDistance - side;
        Vector3 p3 = direction * RamDistance + side;
        warningMesh.vertices = new[] { p0, p1, p2, p3 };
        warningMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        warningMesh.RecalculateBounds();
        warningOutline.positionCount = 5;
        warningOutline.SetPosition(0, p0);
        warningOutline.SetPosition(1, p1);
        warningOutline.SetPosition(2, p2);
        warningOutline.SetPosition(3, p3);
        warningOutline.SetPosition(4, p0);

        // Progress fill bar that grows from 0 -> RamDistance before the dash
        warningFillObject = new GameObject("BossRamFillBar");
        warningFillObject.transform.SetParent(warningObject.transform, false);
        MeshFilter mf = warningFillObject.AddComponent<MeshFilter>();
        warningFillMesh = new Mesh { name = "BossRamFillMesh" };
        warningFillMesh.vertices = new[] { p0, p1, p2, p3 };
        warningFillMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mf.sharedMesh = warningFillMesh;
        MeshRenderer mr = warningFillObject.AddComponent<MeshRenderer>();
        warningFillMaterial = new Material(GetMaterial()) { color = new Color(1f, 0.14f, 0.06f, 0.48f) };
        mr.sharedMaterial = warningFillMaterial;
        mr.sortingOrder = 2;
    }

    private void CreateWarningObject(string objectName, Vector2 position, Color color)
    {
        ClearWarning();
        warningObject = new GameObject(objectName);
        warningObject.transform.position = new Vector3(position.x, position.y, 0.15f);
        MeshFilter filter = warningObject.AddComponent<MeshFilter>();
        warningMesh = new Mesh { name = objectName + "Mesh" };
        filter.sharedMesh = warningMesh;
        MeshRenderer fill = warningObject.AddComponent<MeshRenderer>();
        warningMaterial = new Material(GetMaterial()) { color = color };
        fill.sharedMaterial = warningMaterial;
        fill.sortingOrder = 1;
        warningOutline = warningObject.AddComponent<LineRenderer>();
        warningOutline.useWorldSpace = false;
        warningOutline.loop = false;
        warningOutline.startWidth = 0.12f;
        warningOutline.endWidth = 0.12f;
        warningOutline.sharedMaterial = GetMaterial();
        warningOutline.startColor = new Color(1f, 0.65f, 0.28f, 0.9f);
        warningOutline.endColor = new Color(1f, 0.2f, 0.1f, 0.85f);
        warningOutline.sortingOrder = 3;
    }

    private void PulseWarning(float elapsed, float duration)
    {
        if (warningObject == null)
            return;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
        if (warningFillObject != null && warningFillMesh != null && phase == AbilityPhase.RamWarning)
        {
            Vector2 side = new Vector2(-ramDirection.y, ramDirection.x) * (RamWidth * 0.5f);
            float filledDist = RamDistance * t;
            warningFillMesh.vertices = new[]
            {
                (Vector3)side,
                (Vector3)(-side),
                (Vector3)(ramDirection * filledDist - side),
                (Vector3)(ramDirection * filledDist + side)
            };
            warningFillMesh.RecalculateBounds();
            if (warningFillMaterial != null)
            {
                warningFillMaterial.color = new Color(1f, Mathf.Lerp(0.28f, 0.08f, t), 0.05f, Mathf.Lerp(0.22f, 0.62f, t));
            }
        }
        else
        {
            // Circle warning fills from 0% -> 100% scale/opacity right up to launch
            float pulse = 0.85f + 0.15f * Mathf.Sin(elapsed * 8f);
            if (warningMaterial != null)
            {
                Color c = new Color(1f, Mathf.Lerp(0.28f, 0.06f, t), 0.05f, Mathf.Lerp(0.14f, 0.48f, t) * pulse);
                warningMaterial.color = c;
            }
        }
    }

    private void ClearWarning()
    {
        if (warningFillObject != null)
            Destroy(warningFillObject);
        if (warningFillMesh != null)
            Destroy(warningFillMesh);
        if (warningFillMaterial != null)
            Destroy(warningFillMaterial);
        warningFillObject = null;
        warningFillMesh = null;
        warningFillMaterial = null;
        if (warningObject != null)
            Destroy(warningObject);
        if (warningMesh != null)
            Destroy(warningMesh);
        if (warningMaterial != null)
            Destroy(warningMaterial);
        warningObject = null;
        warningMesh = null;
        warningMaterial = null;
        warningOutline = null;
    }

    private void OnDisable() => ClearWarning();

    private static void ApplyDamage(ShipDamageReceiver receiver, EnemyShip enemy, Vector2 point, Vector2 direction, float amount)
    {
        receiver?.TakeDamage(new DamageInfo
        {
            Amount = amount,
            SourceFaction = CombatFaction.Enemy,
            Source = enemy.Transform != null ? enemy.Transform.gameObject : null,
            HitPoint = point,
            Direction = direction
        });
    }

    private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float t = segment.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude) : 0f;
        return Vector2.Distance(point, start + segment * t);
    }

    private static Material GetMaterial()
    {
        if (sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            sharedMaterial = shader != null ? new Material(shader) : new Material(Shader.Find("Unlit/Color"));
        }
        return sharedMaterial;
    }

    private static Sprite GetRocketSprite()
    {
        if (rocketSprite != null)
            return rocketSprite;
        Texture2D texture = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16 * 32];
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 16; x++)
        {
            float dx = Mathf.Abs(x - 7.5f) / 7.5f;
            float dy = y / 31f;
            pixels[y * 16 + x] = dx < Mathf.Lerp(0.48f, 0.13f, dy) ? Color.white : Color.clear;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        rocketSprite = Sprite.Create(texture, new Rect(0f, 0f, 16f, 32f), new Vector2(0.5f, 0.5f), 32f);
        return rocketSprite;
    }
}

internal sealed class BossSlowRocket : MonoBehaviour
{
    private Vector2 target;
    private ShipDamageReceiver receiver;
    private GameObject source;
    private float damage;
    private float elapsed;
    private float startDistance;
    private GameObject impactWarningRoot;
    private Transform impactFillTransform;
    private Material impactFillMaterial;
    private Mesh outerMesh;
    private Mesh innerMesh;
    private Material outerMat;
    private const float Speed = 6.4f;
    private const float BlastRadius = 3.1f;

    public void Initialize(Vector2 targetPosition, ShipDamageReceiver targetReceiver, GameObject sourceObject, float hitDamage)
    {
        target = targetPosition;
        receiver = targetReceiver;
        source = sourceObject;
        damage = hitDamage;
        startDistance = Mathf.Max(0.5f, Vector2.Distance(transform.position, target));
        CreateImpactTelegraph();
    }

    private void CreateImpactTelegraph()
    {
        impactWarningRoot = new GameObject("BossRocketImpactTelegraph");
        impactWarningRoot.transform.position = new Vector3(target.x, target.y, 0.14f);

        Shader shader = Shader.Find("Sprites/Default");
        outerMat = new Material(shader != null ? shader : Shader.Find("Unlit/Color")) { color = new Color(1f, 0.18f, 0.08f, 0.16f) };
        impactFillMaterial = new Material(shader != null ? shader : Shader.Find("Unlit/Color")) { color = new Color(1f, 0.12f, 0.05f, 0.42f) };

        outerMesh = BuildDiscMesh(BlastRadius, 40);
        innerMesh = BuildDiscMesh(BlastRadius, 40);

        MeshFilter outerMf = impactWarningRoot.AddComponent<MeshFilter>();
        outerMf.sharedMesh = outerMesh;
        MeshRenderer outerMr = impactWarningRoot.AddComponent<MeshRenderer>();
        outerMr.sharedMaterial = outerMat;
        outerMr.sortingOrder = 1;

        LineRenderer outline = impactWarningRoot.AddComponent<LineRenderer>();
        outline.useWorldSpace = false;
        outline.loop = true;
        outline.positionCount = 40;
        for (int i = 0; i < 40; i++)
        {
            float a = i * Mathf.PI * 2f / 40f;
            outline.SetPosition(i, new Vector3(Mathf.Cos(a) * BlastRadius, Mathf.Sin(a) * BlastRadius, 0f));
        }
        outline.startWidth = 0.09f;
        outline.endWidth = 0.09f;
        outline.sharedMaterial = outerMat;
        outline.startColor = new Color(1f, 0.35f, 0.15f, 0.9f);
        outline.endColor = new Color(1f, 0.15f, 0.08f, 0.9f);
        outline.sortingOrder = 3;

        GameObject fillGo = new GameObject("FillDisc");
        fillGo.transform.SetParent(impactWarningRoot.transform, false);
        fillGo.transform.localScale = Vector3.zero;
        impactFillTransform = fillGo.transform;
        MeshFilter fillMf = fillGo.AddComponent<MeshFilter>();
        fillMf.sharedMesh = innerMesh;
        MeshRenderer fillMr = fillGo.AddComponent<MeshRenderer>();
        fillMr.sharedMaterial = impactFillMaterial;
        fillMr.sortingOrder = 2;
    }

    private static Mesh BuildDiscMesh(float radius, int segments)
    {
        Mesh m = new Mesh();
        Vector3[] verts = new Vector3[segments + 1];
        int[] tris = new int[segments * 3];
        verts[0] = Vector3.zero;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            tris[i * 3] = 0;
            tris[i * 3 + 1] = i + 1;
            tris[i * 3 + 2] = (i + 1) % segments + 1;
        }
        m.vertices = verts;
        m.triangles = tris;
        m.RecalculateBounds();
        return m;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        Vector2 current = transform.position;
        Vector2 delta = target - current;
        Vector2 next = Vector2.MoveTowards(current, target, Speed * Time.deltaTime);
        if (delta.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f);
        transform.position = next;

        float rem = Vector2.Distance(next, target);
        float fill01 = Mathf.Clamp01(1f - rem / startDistance);
        if (impactFillTransform != null)
        {
            impactFillTransform.localScale = Vector3.one * fill01;
        }
        if (impactFillMaterial != null)
        {
            impactFillMaterial.color = new Color(1f, Mathf.Lerp(0.28f, 0.06f, fill01), 0.05f, Mathf.Lerp(0.18f, 0.58f, fill01));
        }

        if (delta.sqrMagnitude <= 0.12f || elapsed > 7f)
        {
            Detonate(next);
        }
    }

    private void Detonate(Vector2 position)
    {
        CleanupTelegraph();
        if (receiver != null && receiver.transform != null && Vector2.Distance(receiver.transform.position, position) <= BlastRadius)
        {
            Vector2 direction = ((Vector2)receiver.transform.position - position).normalized;
            receiver.TakeDamage(new DamageInfo
            {
                Amount = damage,
                SourceFaction = CombatFaction.Enemy,
                Source = source,
                HitPoint = position,
                Direction = direction
            });
        }
        MissileExplosionVfx.Spawn(position, BlastRadius);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        CleanupTelegraph();
    }

    private void CleanupTelegraph()
    {
        if (impactWarningRoot != null) Destroy(impactWarningRoot);
        if (outerMesh != null) Destroy(outerMesh);
        if (innerMesh != null) Destroy(innerMesh);
        if (outerMat != null) Destroy(outerMat);
        if (impactFillMaterial != null) Destroy(impactFillMaterial);
        impactWarningRoot = null;
        impactFillTransform = null;
        outerMesh = null;
        innerMesh = null;
        outerMat = null;
        impactFillMaterial = null;
    }
}
