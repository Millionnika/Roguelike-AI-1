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

    private const float MissileWarningDuration = 2.1f;
    private const float MissileFlightDuration = 4.4f;
    private const float RamWarningDuration = 1.8f;
    private const float RamDashDuration = 0.78f;
    private const float RamDistance = 19f;
    private const float RamWidth = 4.6f;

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
                    CreateCircleWarning(missileTarget, 3.8f);
                    phaseTimer = 0f;
                    phase = AbilityPhase.MissileWarning;
                    context.LogMessage?.Invoke("Тиран заряжает ракетный залп — покиньте отмеченные зоны", "warning");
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
                    ApplyDamage(context.Player.DamageReceiver, enemy, playerPosition, ramDirection, 360f);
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
        projectile.Initialize(target, context.Player.DamageReceiver, enemy.Transform.gameObject, 115f);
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
        CreateWarningObject("BossRamLaneWarning", start, new Color(1f, 0.22f, 0.08f, 0.17f));
        Vector2 side = new Vector2(-direction.y, direction.x) * (RamWidth * 0.5f);
        Vector2 end = start + direction * RamDistance;
        warningMesh.vertices = new[]
        {
            (Vector3)(side), (Vector3)(-side), (Vector3)(direction * RamDistance - side), (Vector3)(direction * RamDistance + side)
        };
        warningMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        warningMesh.RecalculateBounds();
        warningOutline.positionCount = 5;
        warningOutline.SetPosition(0, start + side);
        warningOutline.SetPosition(1, start - side);
        warningOutline.SetPosition(2, end - side);
        warningOutline.SetPosition(3, end + side);
        warningOutline.SetPosition(4, start + side);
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
        fill.sortingOrder = 15;
        warningOutline = warningObject.AddComponent<LineRenderer>();
        warningOutline.useWorldSpace = false;
        warningOutline.loop = false;
        warningOutline.startWidth = 0.12f;
        warningOutline.endWidth = 0.12f;
        warningOutline.sharedMaterial = GetMaterial();
        warningOutline.startColor = new Color(1f, 0.65f, 0.28f, 0.9f);
        warningOutline.endColor = new Color(1f, 0.2f, 0.1f, 0.85f);
        warningOutline.sortingOrder = 16;
    }

    private void PulseWarning(float elapsed, float duration)
    {
        if (warningObject == null)
            return;
        float pulse = 0.7f + Mathf.Abs(Mathf.Sin(elapsed * 6.5f)) * 0.3f;
        warningObject.transform.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(elapsed * 4f));
        MeshRenderer fill = warningObject.GetComponent<MeshRenderer>();
        if (fill != null && fill.sharedMaterial != null)
        {
            Color color = fill.sharedMaterial.color;
            color.a = Mathf.Lerp(0.1f, 0.32f, pulse) * Mathf.Clamp01((duration - elapsed) * 0.65f);
            fill.sharedMaterial.color = color;
        }
    }

    private void ClearWarning()
    {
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
    private const float Speed = 4.2f;
    private const float BlastRadius = 2.15f;

    public void Initialize(Vector2 targetPosition, ShipDamageReceiver targetReceiver, GameObject sourceObject, float hitDamage)
    {
        target = targetPosition;
        receiver = targetReceiver;
        source = sourceObject;
        damage = hitDamage;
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
        if (delta.sqrMagnitude <= 0.12f || elapsed > 7f)
        {
            Detonate(next);
        }
    }

    private void Detonate(Vector2 position)
    {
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
}
