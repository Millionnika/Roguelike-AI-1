using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

/// <summary>
/// Автоматические боевые заклинания и сочные VFX взрывов/волн.
/// </summary>
public sealed class CombatSpellAndVfxController : MonoBehaviour
{
    public enum SpellId
    {
        ChainLightning = 0,
        PlasmaNova = 1,
        OrbitBlades = 2,
        MeteorStrike = 3,
        ArcaneBarrage = 4
    }

    public struct SpellUiSnapshot
    {
        public SpellId Id;
        public string Name;
        public int Rank;
        public float Cooldown01;
        public Color Accent;
    }

    private float lightningTimer = 1.6f;
    private float novaTimer = 2.6f;
    private float meteorTimer = 3.2f;
    private float barrageTimer = 1.9f;
    private float orbitAngle;
    private float orbitTickTimer;

    private readonly int[] spellRanks = new int[5];
    private readonly List<TransientRing> activeRings = new List<TransientRing>();
    private readonly List<TransientBolt> activeBolts = new List<TransientBolt>();
    private readonly List<TransientSpark> activeSparks = new List<TransientSpark>();
    private readonly List<TransientDebris> activeDebris = new List<TransientDebris>();
    private readonly List<MeteorTelegraph> activeMeteors = new List<MeteorTelegraph>();
    private readonly List<ArcaneBoltProjectile> activeArcaneBolts = new List<ArcaneBoltProjectile>();
    private readonly List<SpriteRenderer> orbitBladeRenderers = new List<SpriteRenderer>();

    private static Material sharedLineMaterial;
    private static Material sharedExplosionAdditiveMat;
    private static Sprite softRingSprite;
    private static Sprite softSparkSprite;
    private static Sprite debrisShardSprite;
    private static Sprite orbBladeSprite;

    private SpaceCombatSceneController sceneController;

    private struct MeteorTelegraph
    {
        public SpriteRenderer RingRenderer;
        public Vector3 TargetPosition;
        public float Timer;
        public float Delay;
        public float Radius;
        public float Damage;
    }

    private struct ArcaneBoltProjectile
    {
        public SpriteRenderer Renderer;
        public Vector3 Velocity;
        public float Timer;
        public float Duration;
        public float Damage;
        public HashSet<EnemyShip> HitEnemies;
    }

    public void ResetForRun(bool arcaneSurvivalMode)
    {
        for (int i = 0; i < spellRanks.Length; i++)
        {
            spellRanks[i] = 0;
        }

        if (arcaneSurvivalMode)
        {
            spellRanks[(int)SpellId.PlasmaNova] = 1;
            spellRanks[(int)SpellId.OrbitBlades] = 1;
            spellRanks[(int)SpellId.ChainLightning] = 1;
            lightningTimer = 0.8f;
            novaTimer = 1.4f;
            meteorTimer = 2.5f;
            barrageTimer = 1.5f;
        }
        else
        {
            spellRanks[(int)SpellId.PlasmaNova] = 1;
            lightningTimer = 2.2f;
            novaTimer = 3.8f;
        }

        ClearTransientSpellObjects();
    }

    public int GetSpellRank(SpellId id)
    {
        int idx = (int)id;
        return idx >= 0 && idx < spellRanks.Length ? spellRanks[idx] : 0;
    }

    public void UpgradeSpell(SpellId id)
    {
        int idx = (int)id;
        if (idx >= 0 && idx < spellRanks.Length)
        {
            spellRanks[idx] = Mathf.Clamp(spellRanks[idx] + 1, 1, 5);
        }
    }

    public void RemoveSpell(SpellId id)
    {
        int idx = (int)id;
        if (idx >= 0 && idx < spellRanks.Length)
        {
            spellRanks[idx] = 0;
        }
    }

    public static string GetSpellDisplayName(SpellId id, bool isRu)
    {
        switch (id)
        {
            case SpellId.ChainLightning: return isRu ? "Цепная молния" : "Chain Lightning";
            case SpellId.PlasmaNova: return isRu ? "Плазменная нова" : "Plasma Nova";
            case SpellId.OrbitBlades: return isRu ? "Орбитальные спутники" : "Orbital Satellites";
            case SpellId.MeteorStrike: return isRu ? "Метеорный удар" : "Meteor Strike";
            case SpellId.ArcaneBarrage: return isRu ? "Веерный залп" : "Arcane Barrage";
            default: return id.ToString();
        }
    }

    public static Color GetSpellAccent(SpellId id)
    {
        switch (id)
        {
            case SpellId.ChainLightning: return new Color(0.76f, 0.36f, 1f, 1f);
            case SpellId.PlasmaNova: return new Color(1f, 0.68f, 0.24f, 1f);
            case SpellId.OrbitBlades: return new Color(0.34f, 1f, 0.62f, 1f);
            case SpellId.MeteorStrike: return new Color(1f, 0.34f, 0.28f, 1f);
            case SpellId.ArcaneBarrage: return new Color(0.84f, 0.42f, 1f, 1f);
            default: return Color.white;
        }
    }

    public void CollectSpellUiSnapshots(List<SpellUiSnapshot> output, bool isRu)
    {
        if (output == null) return;
        output.Clear();
        for (int i = 0; i < spellRanks.Length; i++)
        {
            if (spellRanks[i] <= 0) continue;
            SpellId id = (SpellId)i;
            float cd = 0f;
            switch (id)
            {
                case SpellId.ChainLightning:
                    cd = Mathf.Clamp01(lightningTimer / Mathf.Max(0.5f, 2.2f - spellRanks[i] * 0.22f));
                    break;
                case SpellId.PlasmaNova:
                    cd = Mathf.Clamp01(novaTimer / Mathf.Max(0.8f, 4.2f - spellRanks[i] * 0.42f));
                    break;
                case SpellId.MeteorStrike:
                    cd = Mathf.Clamp01(meteorTimer / Mathf.Max(0.8f, 3.8f - spellRanks[i] * 0.35f));
                    break;
                case SpellId.ArcaneBarrage:
                    cd = Mathf.Clamp01(barrageTimer / Mathf.Max(0.5f, 2.4f - spellRanks[i] * 0.22f));
                    break;
                case SpellId.OrbitBlades:
                    cd = 0f;
                    break;
            }

            output.Add(new SpellUiSnapshot
            {
                Id = id,
                Name = GetSpellDisplayName(id, isRu),
                Rank = spellRanks[i],
                Cooldown01 = cd,
                Accent = GetSpellAccent(id)
            });
        }
    }

    private struct TransientRing
    {
        public SpriteRenderer Renderer;
        public float Timer;
        public float Duration;
        public float StartScale;
        public float EndScale;
        public Color BaseColor;
    }

    private struct TransientBolt
    {
        public LineRenderer Line;
        public float Timer;
        public float Duration;
        public Color BaseColor;
    }

    private struct TransientSpark
    {
        public SpriteRenderer Renderer;
        public Vector3 Velocity;
        public float Timer;
        public float Duration;
        public Color BaseColor;
    }

    private struct TransientDebris
    {
        public SpriteRenderer Renderer;
        public Vector3 Velocity;
        public float AngularSpeed;
        public float Timer;
        public float Duration;
        public Color BaseColor;
    }

    internal void Tick(SpaceCombatSceneController ctrl, PlayerShip player, IReadOnlyList<EnemyShip> enemies, float deltaTime)
    {
        sceneController = ctrl;
        UpdateTransientEffects(deltaTime);
        UpdateActiveMeteors(enemies, deltaTime);
        UpdateActiveArcaneBolts(enemies, deltaTime);

        if (player == null || player.Transform == null || !player.IsAlive())
        {
            HideOrbitBlades();
            return;
        }

        UpdateOrbitBlades(player, enemies, deltaTime);

        if (enemies == null || enemies.Count == 0)
        {
            return;
        }

        // Respect weapon OFF toggle: if all weapons are manually disabled, cease automatic lightning/nova damage too
        bool anyWeaponEnabled = true;
        var moduleCtrl = sceneController != null ? sceneController.PlayerModuleControllerRuntime : null;
        if (moduleCtrl != null && moduleCtrl.Modules != null)
        {
            anyWeaponEnabled = false;
            var mods = moduleCtrl.Modules;
            for (int w = 0; w < mods.Count; w++)
            {
                if (mods[w] != null && mods[w].Type == ModuleType.Weapon && mods[w].Active) { anyWeaponEnabled = true; break; }
            }
        }
        if (!anyWeaponEnabled)
        {
            return;
        }

        bool lightningActive = spellRanks[(int)SpellId.ChainLightning] > 0 || HasChainLightningWeapon();
        int lightningRank = Mathf.Max(1, spellRanks[(int)SpellId.ChainLightning]);
        if (lightningActive)
        {
            lightningTimer -= deltaTime;
            if (lightningTimer <= 0f)
            {
                if (TryCastChainLightning(player, enemies, lightningRank))
                {
                    lightningTimer = Mathf.Max(0.9f, 2.2f - (lightningRank - 1) * 0.24f);
                }
                else
                {
                    lightningTimer = 0.45f;
                }
            }
        }

        int novaRank = Mathf.Max(1, spellRanks[(int)SpellId.PlasmaNova]);
        novaTimer -= deltaTime;
        if (novaTimer <= 0f)
        {
            if (TryCastPlasmaNova(player, enemies, novaRank))
            {
                novaTimer = Mathf.Max(1.8f, 4.2f - (novaRank - 1) * 0.42f);
            }
            else
            {
                novaTimer = 0.55f;
            }
        }

        int meteorRank = spellRanks[(int)SpellId.MeteorStrike];
        if (meteorRank > 0)
        {
            meteorTimer -= deltaTime;
            if (meteorTimer <= 0f)
            {
                if (TryCastMeteorStrike(player, enemies, meteorRank))
                {
                    meteorTimer = Mathf.Max(1.5f, 3.8f - (meteorRank - 1) * 0.38f);
                }
                else
                {
                    meteorTimer = 0.6f;
                }
            }
        }

        int barrageRank = spellRanks[(int)SpellId.ArcaneBarrage];
        if (barrageRank > 0)
        {
            barrageTimer -= deltaTime;
            if (barrageTimer <= 0f)
            {
                if (TryCastArcaneBarrage(player, enemies, barrageRank))
                {
                    barrageTimer = Mathf.Max(0.8f, 2.4f - (barrageRank - 1) * 0.24f);
                }
                else
                {
                    barrageTimer = 0.4f;
                }
            }
        }
    }

    private void ClearTransientSpellObjects()
    {
        for (int i = 0; i < orbitBladeRenderers.Count; i++)
        {
            if (orbitBladeRenderers[i] != null) Destroy(orbitBladeRenderers[i].gameObject);
        }
        orbitBladeRenderers.Clear();

        for (int i = 0; i < activeMeteors.Count; i++)
        {
            if (activeMeteors[i].RingRenderer != null) Destroy(activeMeteors[i].RingRenderer.gameObject);
        }
        activeMeteors.Clear();

        for (int i = 0; i < activeArcaneBolts.Count; i++)
        {
            if (activeArcaneBolts[i].Renderer != null) Destroy(activeArcaneBolts[i].Renderer.gameObject);
        }
        activeArcaneBolts.Clear();
    }

    private void HideOrbitBlades()
    {
        for (int i = 0; i < orbitBladeRenderers.Count; i++)
        {
            if (orbitBladeRenderers[i] != null) orbitBladeRenderers[i].gameObject.SetActive(false);
        }
    }

    private void UpdateOrbitBlades(PlayerShip player, IReadOnlyList<EnemyShip> enemies, float deltaTime)
    {
        int rank = spellRanks[(int)SpellId.OrbitBlades];
        if (rank <= 0)
        {
            HideOrbitBlades();
            return;
        }

        int count = Mathf.Clamp(1 + rank, 2, 7);
        while (orbitBladeRenderers.Count < count)
        {
            GameObject orb = new GameObject($"SpellOrbitSatellite_{orbitBladeRenderers.Count + 1}");
            SpriteRenderer sr = orb.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrbBladeSprite();
            sr.color = Color.white;
            sr.sortingOrder = 19;
            orb.transform.localScale = Vector3.one * 0.92f;
            SpaceVolumetricMaterialUtility.ApplyToRenderer(sr, VolumetricSpritePreset.Ship);
            orbitBladeRenderers.Add(sr);
        }

        orbitAngle += deltaTime * (125f + rank * 16f);
        float hullClearance = player.BodyRenderer != null && player.BodyRenderer.sprite != null
            ? Mathf.Max(player.BodyRenderer.sprite.bounds.extents.x, player.BodyRenderer.sprite.bounds.extents.y) * Mathf.Max(player.BodyRenderer.transform.lossyScale.x, player.BodyRenderer.transform.lossyScale.y)
            : 2.0f;
        float radius = Mathf.Max(5.8f, hullClearance + 3.4f) + (rank - 1) * 0.45f;
        Vector3 center = player.Transform.position;

        orbitTickTimer -= deltaTime;
        bool checkDamage = orbitTickTimer <= 0f;
        if (checkDamage)
        {
            orbitTickTimer = 0.24f;
        }

        float dmg = (26f + rank * 12f + player.Level * 5f) * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier() * player.DamageMultiplier;
        for (int i = 0; i < orbitBladeRenderers.Count; i++)
        {
            SpriteRenderer sr = orbitBladeRenderers[i];
            if (sr == null) continue;
            bool active = i < count;
            sr.gameObject.SetActive(active);
            if (!active) continue;

            float deg = orbitAngle + i * (360f / count);
            float rad = deg * Mathf.Deg2Rad;
            Vector3 orbPos = center + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * radius;
            sr.transform.position = orbPos;
            // Face tangent orbit direction with smooth subtle spin
            sr.transform.rotation = Quaternion.Euler(0f, 0f, deg + 90f);

            if (checkDamage && enemies != null)
            {
                for (int eIdx = enemies.Count - 1; eIdx >= 0; eIdx--)
                {
                    EnemyShip enemy = enemies[eIdx];
                    if (enemy == null || !enemy.IsAlive() || enemy.Transform == null) continue;
                    if ((enemy.Transform.position - orbPos).sqrMagnitude <= 1.35f * 1.35f)
                    {
                        ApplySpellDamage(enemy, dmg, (enemy.Transform.position - center).normalized);
                        SpawnExplosion(enemy.Transform.position, new Color(0.28f, 0.94f, 1f, 0.9f), 0.35f, 3);
                    }
                }
            }
        }
    }

    private bool TryCastMeteorStrike(PlayerShip player, IReadOnlyList<EnemyShip> enemies, int rank)
    {
        Vector3 origin = player.Transform.position;
        int strikeCount = 1 + (rank / 2);
        List<Vector3> targets = new List<Vector3>(strikeCount);

        for (int i = 0; i < enemies.Count && targets.Count < strikeCount; i++)
        {
            EnemyShip e = enemies[UnityEngine.Random.Range(0, enemies.Count)];
            if (e == null || !e.IsAlive() || e.Transform == null) continue;
            if ((e.Transform.position - origin).sqrMagnitude > 18f * 18f) continue;

            bool tooClose = false;
            for (int t = 0; t < targets.Count; t++)
            {
                if ((targets[t] - e.Transform.position).sqrMagnitude < 3.2f * 3.2f) { tooClose = true; break; }
            }
            if (!tooClose) targets.Add(e.Transform.position);
        }

        if (targets.Count == 0) return false;

        float radius = 3.2f + rank * 0.45f;
        float dmg = (62f + rank * 24f + player.Level * 9f) * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier() * player.DamageMultiplier;

        for (int i = 0; i < targets.Count; i++)
        {
            GameObject ringGo = new GameObject("SpellMeteorTelegraph");
            ringGo.transform.position = targets[i];
            ringGo.transform.localScale = Vector3.one * (radius * 1.4f);
            SpriteRenderer sr = ringGo.AddComponent<SpriteRenderer>();
            sr.sprite = GetSoftRingSprite();
            sr.color = new Color(1f, 0.35f, 0.25f, 0.90f);
            if (GetAdditiveMaterial() != null) sr.sharedMaterial = GetAdditiveMaterial();
            sr.sortingOrder = 2;

            activeMeteors.Add(new MeteorTelegraph
            {
                RingRenderer = sr,
                TargetPosition = targets[i],
                Timer = 0f,
                Delay = 0.42f,
                Radius = radius,
                Damage = dmg
            });
        }
        return true;
    }

    private void UpdateActiveMeteors(IReadOnlyList<EnemyShip> enemies, float dt)
    {
        for (int i = activeMeteors.Count - 1; i >= 0; i--)
        {
            MeteorTelegraph m = activeMeteors[i];
            m.Timer += dt;
            float p = Mathf.Clamp01(m.Timer / m.Delay);
            if (m.RingRenderer != null)
            {
                float s = Mathf.Lerp(m.Radius * 1.8f, m.Radius * 0.9f, p);
                m.RingRenderer.transform.localScale = Vector3.one * s;
                m.RingRenderer.color = Color.Lerp(new Color(1f, 0.35f, 0.25f, 0.55f), new Color(1f, 0.86f, 0.3f, 0.98f), p);
            }

            if (p >= 1f)
            {
                if (m.RingRenderer != null) Destroy(m.RingRenderer.gameObject);
                MissileExplosionVfx.Spawn(m.TargetPosition, m.Radius);
                SpawnExplosion(m.TargetPosition, new Color(1f, 0.58f, 0.22f, 1f), m.Radius * 0.45f, 8);

                if (enemies != null)
                {
                    float rSqr = m.Radius * m.Radius;
                    for (int e = enemies.Count - 1; e >= 0; e--)
                    {
                        EnemyShip enemy = enemies[e];
                        if (enemy == null || !enemy.IsAlive() || enemy.Transform == null) continue;
                        Vector3 diff = enemy.Transform.position - m.TargetPosition;
                        if (diff.sqrMagnitude <= rSqr)
                        {
                            ApplySpellDamage(enemy, m.Damage, diff.normalized);
                        }
                    }
                }
                activeMeteors.RemoveAt(i);
            }
            else
            {
                activeMeteors[i] = m;
            }
        }
    }

    private bool TryCastArcaneBarrage(PlayerShip player, IReadOnlyList<EnemyShip> enemies, int rank)
    {
        Vector3 origin = player.Transform.position;
        EnemyShip nearest = null;
        float bestSqr = 17f * 17f;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip e = enemies[i];
            if (e == null || !e.IsAlive() || e.Transform == null) continue;
            float d = (e.Transform.position - origin).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; nearest = e; }
        }
        if (nearest == null) return false;

        Vector3 baseDir = (nearest.Transform.position - origin).normalized;
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
        int boltCount = Mathf.Clamp(3 + rank * 2, 3, 13);
        float spread = Mathf.Min(75f, 24f + rank * 8f);
        float dmg = (30f + rank * 11f + player.Level * 6f) * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier() * player.DamageMultiplier;

        Sprite boltSprite = GetArcaneBoltSprite();
        Material addMat = GetAdditiveMaterial();
        CombatGpuVfxPool.EmitMuzzle(origin, baseDir, new Color(0.86f, 0.40f, 1f, 1f), 1.35f);
        for (int i = 0; i < boltCount; i++)
        {
            float t = boltCount <= 1 ? 0.5f : (float)i / (boltCount - 1);
            float ang = (baseAngle + Mathf.Lerp(-spread * 0.5f, spread * 0.5f, t)) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);

            GameObject go = new GameObject("SpellArcaneBolt");
            go.transform.position = origin + dir * 0.65f;
            go.transform.localScale = new Vector3(1.05f, 0.44f, 1f);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.right, dir);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = boltSprite;
            sr.color = new Color(0.95f, 0.56f, 1f, 1f);
            if (addMat != null) sr.sharedMaterial = addMat;
            sr.sortingOrder = 5202;

            activeArcaneBolts.Add(new ArcaneBoltProjectile
            {
                Renderer = sr,
                Velocity = dir * 16.5f,
                Timer = 0f,
                Duration = 1.05f,
                Damage = dmg,
                HitEnemies = new HashSet<EnemyShip>()
            });
        }
        return true;
    }

    private void UpdateActiveArcaneBolts(IReadOnlyList<EnemyShip> enemies, float dt)
    {
        for (int i = activeArcaneBolts.Count - 1; i >= 0; i--)
        {
            ArcaneBoltProjectile b = activeArcaneBolts[i];
            if (b.Renderer == null) { activeArcaneBolts.RemoveAt(i); continue; }
            b.Timer += dt;
            b.Renderer.transform.position += b.Velocity * dt;
            Vector3 pos = b.Renderer.transform.position;

            if (enemies != null)
            {
                for (int e = enemies.Count - 1; e >= 0; e--)
                {
                    EnemyShip enemy = enemies[e];
                    if (enemy == null || !enemy.IsAlive() || enemy.Transform == null || b.HitEnemies.Contains(enemy)) continue;
                    if ((enemy.Transform.position - pos).sqrMagnitude <= 1.0f)
                    {
                        b.HitEnemies.Add(enemy);
                        ApplySpellDamage(enemy, b.Damage, b.Velocity.normalized);
                        SpawnExplosion(pos, new Color(0.86f, 0.42f, 1f, 0.95f), 0.3f, 3);
                    }
                }
            }

            if (b.Timer >= b.Duration)
            {
                Destroy(b.Renderer.gameObject);
                activeArcaneBolts.RemoveAt(i);
            }
            else
            {
                activeArcaneBolts[i] = b;
            }
        }
    }

    private bool HasChainLightningWeapon()
    {
        if (sceneController == null || sceneController.CurrentEquipmentState == null || sceneController.CurrentEquipmentState.InstalledWeapons == null)
        {
            return false;
        }

        var weapons = sceneController.CurrentEquipmentState.InstalledWeapons;
        for (int i = 0; i < weapons.Count; i++)
        {
            WeaponDataSO w = weapons[i];
            if (w != null && (w.name.Contains("ChainLightning") || w.name.Contains("Дуговой")))
            {
                return true;
            }
        }
        return false;
    }

    private bool TryCastChainLightning(PlayerShip player, IReadOnlyList<EnemyShip> enemies, int rank)
    {
        Vector3 origin = player.Transform.position;
        int maxHops = 3 + rank * 2 + (player != null ? Mathf.Max(0, player.BonusChainTargets) : 0);
        List<EnemyShip> hitTargets = new List<EnemyShip>(maxHops);
        Vector3 currentPos = origin;

        for (int hop = 0; hop < maxHops; hop++)
        {
            EnemyShip best = null;
            float bestDistSqr = (hop == 0 ? 12.5f : 8.5f);
            bestDistSqr *= bestDistSqr;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyShip e = enemies[i];
                if (e == null || !e.IsAlive() || e.Transform == null || hitTargets.Contains(e))
                {
                    continue;
                }

                float dSqr = (e.Transform.position - currentPos).sqrMagnitude;
                if (dSqr < bestDistSqr)
                {
                    bestDistSqr = dSqr;
                    best = e;
                }
            }

            if (best == null)
            {
                break;
            }

            hitTargets.Add(best);
            Vector3 nextPos = best.Transform.position;
            // Distinct Royal-Violet + Gold-White Storm Arc (completely separate identity from cyan Tesla Cannon!).
            Color stormOuter = new Color(0.72f, 0.28f, 1.0f, 1f);
            Color stormCore = new Color(1.0f, 0.88f, 0.42f, 1f);
            SpawnLightningBolt(currentPos, nextPos, stormOuter, stormCore, true);
            CombatGpuVfxPool.EmitImpact(nextPos, (currentPos - nextPos).normalized, stormOuter, 1.35f);
            CombatGpuVfxPool.EmitExplosion(nextPos, Color.Lerp(stormOuter, stormCore, 0.45f), 0.58f, false);
            SpacePointLight2D.FlashSweep(currentPos, nextPos, stormOuter, 1.55f, 7.5f, 0.26f);

            float dmg = (36f + rank * 14f + player.Level * 8f) * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier() * player.DamageMultiplier;
            ApplySpellDamage(best, dmg, (nextPos - currentPos).normalized);
            currentPos = nextPos;
        }

        return hitTargets.Count > 0;
    }

    private bool TryCastPlasmaNova(PlayerShip player, IReadOnlyList<EnemyShip> enemies, int rank)
    {
        Vector3 origin = player.Transform.position;
        float novaRadius = 5.4f + (rank - 1) * 0.9f;
        float radiusSqr = novaRadius * novaRadius;
        bool hitAny = false;
        float dmg = (48f + rank * 16f + player.Level * 10f) * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier() * player.DamageMultiplier;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip e = enemies[i];
            if (e == null || !e.IsAlive() || e.Transform == null)
            {
                continue;
            }

            Vector3 diff = e.Transform.position - origin;
            if (diff.sqrMagnitude <= radiusSqr)
            {
                hitAny = true;
                ApplySpellDamage(e, dmg, diff.normalized);
                SpawnExplosion(e.Transform.position, new Color(0.95f, 0.65f, 0.25f, 1f), 0.35f, 3);
            }
        }

        if (hitAny)
        {
            SpawnRing(origin, 0.6f, novaRadius * 2.0f, 0.42f, new Color(1f, 0.58f, 0.16f, 0.95f));
            SpawnRing(origin, 0.4f, novaRadius * 1.45f, 0.30f, new Color(0.32f, 0.94f, 1f, 0.88f));
            CombatGpuVfxPool.EmitExplosion(origin, new Color(1f, 0.62f, 0.18f, 1f), Mathf.Clamp(novaRadius * 0.24f, 1.0f, 1.8f), true);
            SpacePointLight2D.Flash(origin, new Color(1f, 0.64f, 0.22f, 1f), 1.8f, novaRadius * 2.0f, 0.36f);
        }

        return hitAny;
    }

    private void ApplySpellDamage(EnemyShip enemy, float amount, Vector2 direction)
    {
        if (enemy == null || enemy.Transform == null)
        {
            return;
        }

        IDamageable damageable = enemy.Transform.GetComponentInParent<IDamageable>();
        if (damageable == null)
        {
            damageable = enemy.Transform.GetComponentInChildren<IDamageable>();
        }

        if (damageable != null)
        {
            damageable.TakeDamage(new DamageInfo
            {
                Amount = amount,
                SourceFaction = CombatFaction.Player,
                Source = gameObject,
                HitPoint = enemy.Transform.position,
                Direction = direction
            });
        }
    }

    public void SpawnExplosion(Vector3 worldPos, Color color, float scale = 1f, int sparkCount = 10)
    {
        // Zero-alloc GPU ParticleSystem explosion (core flash + fiery puffs + stretched sparks + dark smoke + shock ring)!
        bool isEpic = sparkCount >= 18 || scale >= 1.75f;
        CombatGpuVfxPool.EmitExplosion(worldPos, color, scale, isEpic);

        Color warmCore = Color.Lerp(color, new Color(1f, 0.56f, 0.08f, 0.90f), 0.65f);
        float bSweep = Mathf.Clamp(3.0f * scale, 2.5f, 6.2f);
        float bAng = Random.Range(0f, Mathf.PI);
        Vector3 bOff = new Vector3(Mathf.Cos(bAng) * bSweep, Mathf.Sin(bAng) * bSweep, 0f);
        float bRad = Mathf.Clamp(4.5f * scale, 3.8f, 7.2f);
        SpacePointLight2D.FlashSweep(worldPos, worldPos + bOff, warmCore, isEpic ? 1.65f : 1.30f, bRad, isEpic ? 0.34f : 0.22f);
        SpacePointLight2D.FlashSweep(worldPos, worldPos - bOff, warmCore, isEpic ? 1.65f : 1.30f, bRad, isEpic ? 0.34f : 0.22f);
    }

    private void SpawnLegacyExplosionSparksUnused(Vector3 worldPos, Color color, float scale, int sparkCount)
    {
        if (activeSparks.Count >= 55)
        {
            return;
        }
        int allowedSparks = Mathf.Min(sparkCount, 55 - activeSparks.Count);

        Sprite sparkSp = GetSoftSparkSprite();
        for (int i = 0; i < allowedSparks; i++)
        {
            GameObject go = new GameObject("VfxSpark");
            go.transform.position = worldPos;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float speed = Random.Range(2.8f, 7.5f) * scale;
            Vector3 vel = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f);
            float sz = Random.Range(0.14f, 0.32f) * scale;
            go.transform.localScale = new Vector3(sz, sz, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sparkSp;
            sr.color = color;
            sr.sortingOrder = 18;

            activeSparks.Add(new TransientSpark
            {
                Renderer = sr,
                Velocity = vel,
                Timer = 0f,
                Duration = Random.Range(0.22f, 0.42f),
                BaseColor = color
            });
        }

        // Разлетающиеся вращающиеся детали (обломки корпуса) при взрыве корабля
        int debrisCount = sparkCount >= 8 && activeDebris.Count < 24 ? Mathf.Min(6, 24 - activeDebris.Count) : 0;
        Sprite shardSp = GetDebrisShardSprite();
        for (int i = 0; i < debrisCount; i++)
        {
            GameObject dGo = new GameObject("VfxDebris");
            dGo.transform.position = worldPos;
            dGo.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            float angle = (i * (360f / debrisCount) + Random.Range(-22f, 22f)) * Mathf.Deg2Rad;
            float speed = Random.Range(1.8f, 4.6f) * scale;
            float sz = Random.Range(0.22f, 0.44f) * scale;
            dGo.transform.localScale = new Vector3(sz, sz * 0.6f, 1f);

            SpriteRenderer dSr = dGo.AddComponent<SpriteRenderer>();
            dSr.sprite = shardSp;
            Color metalCol = new Color(0.42f, 0.48f, 0.56f, 0.95f);
            dSr.color = metalCol;
            dSr.sortingOrder = 4;

            activeDebris.Add(new TransientDebris
            {
                Renderer = dSr,
                Velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f),
                AngularSpeed = Random.Range(-320f, 320f),
                Timer = 0f,
                Duration = Random.Range(0.55f, 0.95f),
                BaseColor = metalCol
            });
        }
    }

    private Material GetAdditiveMaterial()
    {
        if (sharedExplosionAdditiveMat == null)
        {
            Shader addSh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (addSh == null) addSh = Shader.Find("Sprites/Default");
            if (addSh != null)
            {
                sharedExplosionAdditiveMat = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
                if (addSh.name.Contains("AdditiveGlow2D")) sharedExplosionAdditiveMat.SetFloat("_Intensity", 1.55f);
            }
        }
        return sharedExplosionAdditiveMat;
    }

    private void SpawnRing(Vector3 worldPos, float startScale, float endScale, float duration, Color color)
    {
        GameObject go = new GameObject("VfxShockwave");
        go.transform.position = worldPos;
        go.transform.localScale = new Vector3(startScale, startScale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSoftRingSprite();
        sr.color = color;
        if (GetAdditiveMaterial() != null) sr.sharedMaterial = GetAdditiveMaterial();
        sr.sortingOrder = 2; // Strictly BELOW ships (10+) and projectiles (14+)!

        activeRings.Add(new TransientRing
        {
            Renderer = sr,
            Timer = 0f,
            Duration = duration,
            StartScale = startScale,
            EndScale = endScale,
            BaseColor = color
        });
    }

    private void SpawnLightningBolt(Vector3 start, Vector3 end, Color outerColor, Color coreColor, bool allowFork)
    {
        Material addMat = GetAdditiveMaterial();
        Vector3 dir = end - start;
        float dist = dir.magnitude;
        Vector3 perp = dist > 0.001f ? new Vector3(-dir.y, dir.x, 0f) / dist : Vector3.up;

        // Layer 1: wide crackling royal-violet additive plasma aura
        const int segs = 12;
        Vector3[] pts = new Vector3[segs];
        for (int i = 0; i < segs; i++)
        {
            float t = i / (float)(segs - 1);
            Vector3 p = Vector3.Lerp(start, end, t);
            if (i > 0 && i < segs - 1)
            {
                float env = Mathf.Sin(t * Mathf.PI);
                p += perp * Random.Range(-0.55f, 0.55f) * env * Mathf.Clamp(dist * 0.14f, 0.45f, 1.35f);
            }
            pts[i] = p;
        }

        CreateBoltLine("VfxStormArcHalo", pts, outerColor, 0.54f, 0.28f, 5204, addMat, 0.30f);
        // Layer 2: razor-sharp white-gold incandescent core
        CreateBoltLine("VfxStormArcCore", pts, Color.Lerp(coreColor, Color.white, 0.45f), 0.14f, 0.06f, 5206, addMat, 0.26f);

        // Layer 3: secondary crackling fork branch (skipped on Low-End)
        if (allowFork && !GameSettingsService.IsLowEndGraphics)
        {
            int branchIdx = Random.Range(3, segs - 3);
            Vector3 bStart = pts[branchIdx];
            Vector3 bDir = (dir.normalized * 0.6f + perp * (Random.value < 0.5f ? 1f : -1f) * 0.8f).normalized;
            float bLen = Random.Range(1.4f, 2.8f);
            Vector3 bPerp = new Vector3(-bDir.y, bDir.x, 0f);
            Vector3[] forkPts = new Vector3[5];
            for (int f = 0; f < 5; f++)
            {
                float ft = f / 4f;
                Vector3 fp = bStart + bDir * (bLen * ft);
                if (f > 0 && f < 4) fp += bPerp * Random.Range(-0.32f, 0.32f);
                forkPts[f] = fp;
            }
            CreateBoltLine("VfxStormArcFork", forkPts, Color.Lerp(outerColor, coreColor, 0.3f), 0.12f, 0.02f, 5205, addMat, 0.20f);
        }
    }

    private void CreateBoltLine(string objName, Vector3[] pts, Color color, float startW, float endW, int sortingOrder, Material mat, float duration)
    {
        GameObject go = new GameObject(objName);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = pts.Length;
        lr.SetPositions(pts);
        lr.startWidth = startW;
        lr.endWidth = endW;
        lr.numCornerVertices = 2;
        lr.numCapVertices = 2;
        lr.sortingOrder = sortingOrder;
        if (mat != null) lr.sharedMaterial = mat;
        lr.startColor = color;
        lr.endColor = Color.Lerp(color, Color.white, 0.35f);

        activeBolts.Add(new TransientBolt
        {
            Line = lr,
            Timer = 0f,
            Duration = duration,
            BaseColor = color
        });
    }

    private void UpdateTransientEffects(float dt)
    {
        for (int i = activeRings.Count - 1; i >= 0; i--)
        {
            TransientRing r = activeRings[i];
            if (r.Renderer == null) { activeRings.RemoveAt(i); continue; }
            r.Timer += dt;
            float t = Mathf.Clamp01(r.Timer / r.Duration);
            float sc = Mathf.Lerp(r.StartScale, r.EndScale, 1f - (1f - t) * (1f - t));
            r.Renderer.transform.localScale = new Vector3(sc, sc, 1f);
            Color c = r.BaseColor;
            c.a *= (1f - t);
            r.Renderer.color = c;
            if (t >= 1f)
            {
                Destroy(r.Renderer.gameObject);
                activeRings.RemoveAt(i);
            }
            else
            {
                activeRings[i] = r;
            }
        }

        for (int i = activeBolts.Count - 1; i >= 0; i--)
        {
            TransientBolt b = activeBolts[i];
            if (b.Line == null) { activeBolts.RemoveAt(i); continue; }
            b.Timer += dt;
            float t = Mathf.Clamp01(b.Timer / b.Duration);
            // Crisp electric flicker pulse as the arc fades out
            float flicker = 0.72f + 0.28f * Mathf.Sin((b.Timer * 85f) + i * 1.7f);
            Color c = b.BaseColor;
            c.a *= (1f - t * t) * flicker;
            b.Line.startColor = c;
            b.Line.endColor = new Color(1f, 0.94f, 0.72f, c.a);
            float wScale = 1f - t * 0.55f;
            b.Line.widthMultiplier = Mathf.Max(0.25f, wScale);
            if (t >= 1f)
            {
                Destroy(b.Line.gameObject);
                activeBolts.RemoveAt(i);
            }
            else
            {
                activeBolts[i] = b;
            }
        }

        for (int i = activeSparks.Count - 1; i >= 0; i--)
        {
            TransientSpark s = activeSparks[i];
            if (s.Renderer == null) { activeSparks.RemoveAt(i); continue; }
            s.Timer += dt;
            float t = Mathf.Clamp01(s.Timer / s.Duration);
            s.Renderer.transform.position += s.Velocity * (dt * (1f - t * 0.6f));
            Color c = s.BaseColor;
            c.a *= (1f - t);
            s.Renderer.color = c;
            if (t >= 1f)
            {
                Destroy(s.Renderer.gameObject);
                activeSparks.RemoveAt(i);
            }
            else
            {
                activeSparks[i] = s;
            }
        }

        for (int i = activeDebris.Count - 1; i >= 0; i--)
        {
            TransientDebris d = activeDebris[i];
            if (d.Renderer == null) { activeDebris.RemoveAt(i); continue; }
            d.Timer += dt;
            float t = Mathf.Clamp01(d.Timer / d.Duration);
            d.Renderer.transform.position += d.Velocity * (dt * (1f - t * 0.7f));
            d.Renderer.transform.Rotate(0f, 0f, d.AngularSpeed * dt);
            Color c = d.BaseColor;
            c.a *= (1f - t * t);
            d.Renderer.color = c;
            if (t >= 1f)
            {
                Destroy(d.Renderer.gameObject);
                activeDebris.RemoveAt(i);
            }
            else
            {
                activeDebris[i] = d;
            }
        }
    }

    private static Sprite GetSoftRingSprite()
    {
        if (softRingSprite != null) return softRingSprite;
        const int sz = 256;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = (sz - 1f) * 0.5f;
        float maxR = sz * 0.47f;
        Color32[] px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float dy = y - half;
            for (int x = 0; x < sz; x++)
            {
                float dx = x - half;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / maxR;
                float a = d > 1f ? 0f : Mathf.Exp(-Mathf.Pow((d - 0.84f) * 14.5f, 2f));
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        softRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 128f);
        softRingSprite.hideFlags = HideFlags.HideAndDontSave;
        return softRingSprite;
    }

    private static Sprite arcaneBoltSprite;

    /// <summary>Procedural 64x24 luminous plasma-dart sprite pointing +X for Arcane Barrage.</summary>
    private static Sprite GetArcaneBoltSprite()
    {
        if (arcaneBoltSprite != null) return arcaneBoltSprite;
        const int w = 64, h = 24;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f) / h * 2f - 1f; // -1..+1
            float ay = Mathf.Abs(ny);
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w; // 0 (tail) -> 1 (tip)
                // Tapered diamond-spear envelope: sharp nose at u=0.82, long fading plasma tail to u=0
                float halfWidth = u >= 0.78f
                    ? Mathf.Clamp01((1f - u) / 0.22f) * 0.85f
                    : Mathf.Pow(Mathf.Clamp01(u / 0.78f), 0.72f) * 0.85f;
                float edge = Mathf.Clamp01(1f - ay / Mathf.Max(0.05f, halfWidth));
                float halo = Mathf.Exp(-ay * ay * 3.8f) * Mathf.Clamp01(u * 1.45f) * Mathf.Clamp01((1.03f - u) * 5f);
                float core = Mathf.Clamp01(edge * edge * 1.35f) * Mathf.SmoothStep(0.18f, 0.88f, u) * Mathf.Clamp01((1.0f - u) * 9f);
                float a = Mathf.Clamp01(core * 1.0f + halo * 0.78f);
                Color outerCol = new Color(0.66f, 0.22f, 1.0f, 1f);
                Color coreCol = new Color(1.0f, 0.94f, 1.0f, 1f);
                Color col = Color.Lerp(outerCol, coreCol, Mathf.Clamp01(core * 1.25f));
                col.a = a;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply(false, true);
        arcaneBoltSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.72f, 0.5f), 40f);
        arcaneBoltSprite.hideFlags = HideFlags.HideAndDontSave;
        return arcaneBoltSprite;
    }

    private static Sprite GetSoftSparkSprite()
    {
        if (softSparkSprite != null) return softSparkSprite;
        const int sz = 16;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(sz * 0.5f, sz * 0.5f);
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / (sz * 0.45f);
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        softSparkSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 16f);
        return softSparkSprite;
    }

    private static Sprite GetDebrisShardSprite()
    {
        if (debrisShardSprite != null) return debrisShardSprite;
        const int sz = 16;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                bool inside = (x >= 2 && x <= 13 && y >= 4 && y <= 11 && (x + y) > 7 && (x + y) < 22);
                if (!inside) { tex.SetPixel(x, y, Color.clear); continue; }
                bool rim = (x == 2 || x == 13 || y == 4 || y == 11);
                tex.SetPixel(x, y, rim ? new Color(0.9f, 0.55f, 0.25f, 0.95f) : new Color(0.75f, 0.82f, 0.9f, 1f));
            }
        }
        tex.Apply();
        debrisShardSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 16f);
        return debrisShardSprite;
    }

    private static Sprite GetOrbBladeSprite()
    {
        if (orbBladeSprite != null) return orbBladeSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Vector2 c = new Vector2((sz - 1) * 0.5f, (sz - 1) * 0.5f);
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                Vector2 d = (new Vector2(x, y) - c) / half;
                float r = d.magnitude;
                if (r > 0.98f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                // Metallic sci-fi tactical satellite pod + twin side radiator wings + cyan reactor eye + emitter ring
                float absX = Mathf.Abs(d.x);
                float absY = Mathf.Abs(d.y);
                bool wingBody = absX <= 0.72f && absY <= 0.20f && (absX > 0.34f);
                bool wingFrame = absX <= 0.76f && absY <= 0.25f && (absX > 0.32f);
                bool centerPod = r <= 0.42f;
                bool emitterRing = Mathf.Abs(r - 0.80f) <= 0.055f;

                if (r <= 0.19f)
                {
                    // Bright glowing plasma reactor core
                    float glow = 1f - r / 0.19f;
                    Color core = Color.Lerp(new Color(0.18f, 0.88f, 1.0f, 1f), new Color(0.92f, 1f, 1f, 1f), glow);
                    tex.SetPixel(x, y, core);
                }
                else if (centerPod)
                {
                    // Armored steel satellite casing
                    float rim = smoothStep(0.34f, 0.42f, r);
                    Color steel = Color.Lerp(new Color(0.54f, 0.64f, 0.76f, 1f), new Color(0.18f, 0.26f, 0.36f, 1f), rim);
                    tex.SetPixel(x, y, steel);
                }
                else if (wingBody)
                {
                    bool solarStripe = (Mathf.FloorToInt((absX * 16f)) % 2) == 0;
                    tex.SetPixel(x, y, solarStripe ? new Color(0.24f, 0.54f, 0.78f, 1f) : new Color(0.45f, 0.68f, 0.84f, 1f));
                }
                else if (wingFrame)
                {
                    tex.SetPixel(x, y, new Color(0.22f, 0.28f, 0.36f, 1f));
                }
                else if (emitterRing)
                {
                    float arc = Mathf.Abs(Mathf.Sin(Mathf.Atan2(d.y, d.x) * 2f));
                    float a = Mathf.Clamp01(0.45f + 0.55f * arc) * 0.85f;
                    tex.SetPixel(x, y, new Color(0.35f, 0.96f, 1f, a));
                }
                else
                {
                    // Subtle soft glow halo around pod
                    float halo = r < 0.65f ? Mathf.Pow(1f - r / 0.65f, 2.2f) * 0.32f : 0f;
                    tex.SetPixel(x, y, halo > 0.01f ? new Color(0.25f, 0.88f, 1f, halo) : Color.clear);
                }
            }
        }
        tex.Apply();
        orbBladeSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
        return orbBladeSprite;
    }

    private static float smoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
        return t * t * (3f - 2f * t);
    }
}
