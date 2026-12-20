using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

/// <summary>
/// Автоматические боевые заклинания (как в The Spell Brigade) и сочные VFX взрывов/волн.
/// </summary>
public sealed class CombatSpellAndVfxController : MonoBehaviour
{
    private float lightningTimer = 2.2f;
    private float novaTimer = 3.8f;

    private readonly List<TransientRing> activeRings = new List<TransientRing>();
    private readonly List<TransientBolt> activeBolts = new List<TransientBolt>();
    private readonly List<TransientSpark> activeSparks = new List<TransientSpark>();
    private readonly List<TransientDebris> activeDebris = new List<TransientDebris>();

    private static Material sharedLineMaterial;
    private static Sprite softRingSprite;
    private static Sprite softSparkSprite;
    private static Sprite debrisShardSprite;

    private SpaceCombatSceneController sceneController;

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

        if (player == null || player.Transform == null || !player.IsAlive() || enemies == null || enemies.Count == 0)
        {
            return;
        }

        lightningTimer -= deltaTime;
        if (lightningTimer <= 0f)
        {
            if (HasChainLightningWeapon() && TryCastChainLightning(player, enemies))
            {
                lightningTimer = 2.6f;
            }
            else
            {
                lightningTimer = 0.8f;
            }
        }

        novaTimer -= deltaTime;
        if (novaTimer <= 0f)
        {
            if (TryCastPlasmaNova(player, enemies))
            {
                novaTimer = 4.8f;
            }
            else
            {
                novaTimer = 0.7f;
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

    private bool TryCastChainLightning(PlayerShip player, IReadOnlyList<EnemyShip> enemies)
    {
        Vector3 origin = player.Transform.position;
        List<EnemyShip> hitTargets = new List<EnemyShip>(4);
        Vector3 currentPos = origin;

        for (int hop = 0; hop < 4; hop++)
        {
            EnemyShip best = null;
            float bestDistSqr = (hop == 0 ? 11f : 7.5f);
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
            SpawnLightningBolt(currentPos, nextPos, new Color(0.38f, 0.92f, 1f, 1f));
            SpawnExplosion(nextPos, new Color(0.42f, 0.95f, 1f, 1f), 0.45f, 4);

            float dmg = (36f + player.Level * 8f) * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier();
            ApplySpellDamage(best, dmg, (nextPos - currentPos).normalized);
            currentPos = nextPos;
        }

        return hitTargets.Count > 0;
    }

    private bool TryCastPlasmaNova(PlayerShip player, IReadOnlyList<EnemyShip> enemies)
    {
        Vector3 origin = player.Transform.position;
        const float novaRadius = 5.8f;
        float radiusSqr = novaRadius * novaRadius;
        bool hitAny = false;
        float dmg = (48f + player.Level * 10f) * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier();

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
            SpawnRing(origin, 0.6f, novaRadius * 1.9f, 0.38f, new Color(0.32f, 0.92f, 1f, 0.85f));
            SpawnRing(origin, 0.4f, novaRadius * 1.4f, 0.30f, new Color(1f, 0.78f, 0.35f, 0.7f));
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
        SpawnRing(worldPos, 0.2f * scale, 2.4f * scale, 0.32f, color);

        Sprite sparkSp = GetSoftSparkSprite();
        for (int i = 0; i < sparkCount; i++)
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
        int debrisCount = sparkCount >= 8 ? 6 : 0;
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
            dSr.sortingOrder = 15;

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

    private void SpawnRing(Vector3 worldPos, float startScale, float endScale, float duration, Color color)
    {
        GameObject go = new GameObject("VfxShockwave");
        go.transform.position = worldPos;
        go.transform.localScale = new Vector3(startScale, startScale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSoftRingSprite();
        sr.color = color;
        sr.sortingOrder = 16;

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

    private void SpawnLightningBolt(Vector3 start, Vector3 end, Color color)
    {
        GameObject go = new GameObject("VfxChainLightning");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 6;
        lr.startWidth = 0.14f;
        lr.endWidth = 0.08f;
        lr.sortingOrder = 19;
        if (sharedLineMaterial == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null) sharedLineMaterial = new Material(sh);
        }
        lr.sharedMaterial = sharedLineMaterial;
        lr.startColor = color;
        lr.endColor = Color.white;

        Vector3 dir = end - start;
        Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            Vector3 p = Vector3.Lerp(start, end, t);
            if (i > 0 && i < 5)
            {
                p += perp * Random.Range(-0.35f, 0.35f);
            }
            lr.SetPosition(i, p);
        }

        activeBolts.Add(new TransientBolt
        {
            Line = lr,
            Timer = 0f,
            Duration = 0.24f,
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
            Color c = b.BaseColor;
            c.a *= (1f - t);
            b.Line.startColor = c;
            b.Line.endColor = new Color(1f, 1f, 1f, c.a);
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
        const int sz = 48;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(sz * 0.5f, sz * 0.5f);
        float maxR = sz * 0.46f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / maxR;
                float a = d > 1f ? 0f : Mathf.Exp(-Mathf.Pow((d - 0.76f) * 6.5f, 2f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        softRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 24f);
        return softRingSprite;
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
}
