using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

/// <summary>
/// Drifting translucent gas nebula anomaly hiding cloaked ambush ships.
/// Zero-GC, shared procedural cloud sprite & material across all nebulae, throttled at 5 Hz.
/// When the player approaches or triggers a sector scan pulse, hidden ships decloak and ambush!
/// </summary>
[DisallowMultipleComponent]
public sealed class NebulaStealthZone : MonoBehaviour
{
    private static readonly List<NebulaStealthZone> ActiveZones = new List<NebulaStealthZone>(4);
    private static Sprite sharedCloudSprite;
    private static Material sharedCloudMaterial;

    private readonly List<EnemyShip> hiddenEnemies = new List<EnemyShip>(4);
    private readonly List<SpriteRenderer> cloudRenderers = new List<SpriteRenderer>(6);
    private readonly List<Vector3> cloudBaseOffsets = new List<Vector3>(6);
    private readonly List<float> cloudDriftSpeeds = new List<float>(6);

    private Transform playerTransform;
    private Action<string, string> onLogMessage;
    private float radius = 9.5f;
    private float revealRadius = 11.5f;
    private float nextCheckTime;
    private bool revealed;
    private float phaseOffset;

    public bool IsRevealed => revealed;
    public float RevealRadius => revealRadius;

    public static void ClearAll()
    {
        for (int i = ActiveZones.Count - 1; i >= 0; i--)
        {
            if (ActiveZones[i] != null)
            {
                Destroy(ActiveZones[i].gameObject);
            }
        }
        ActiveZones.Clear();
    }

    public static void NotifyScanPulse(Vector3 origin, float scanRadius)
    {
        float range = Mathf.Max(8f, scanRadius);
        for (int i = 0; i < ActiveZones.Count; i++)
        {
            NebulaStealthZone z = ActiveZones[i];
            if (z == null || z.revealed) continue;
            float maxDist = range + z.radius;
            if ((z.transform.position - origin).sqrMagnitude <= maxDist * maxDist)
            {
                z.RevealAmbush(true);
            }
        }
    }

    public static NebulaStealthZone Spawn(
        Transform parent,
        Vector3 worldPos,
        float zoneRadius,
        Transform playerTf,
        Action<string, string> logCallback)
    {
        GameObject go = new GameObject("NebulaStealthZone");
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        NebulaStealthZone zone = go.AddComponent<NebulaStealthZone>();
        zone.radius = Mathf.Clamp(zoneRadius, 6f, 15f);
        zone.revealRadius = zone.radius + 2.5f;
        zone.playerTransform = playerTf;
        zone.onLogMessage = logCallback;
        zone.phaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        zone.BuildClouds();
        return zone;
    }

    internal void RegisterCloakedEnemy(EnemyShip enemy)
    {
        if (enemy == null || enemy.Transform == null) return;
        hiddenEnemies.Add(enemy);
        enemy.PatrolAggroRadius = revealRadius;
        enemy.PatrolUntilAggro = true;
        enemy.PatrolCenter = transform.position;
        enemy.PatrolRadius = Mathf.Clamp(radius * 0.45f, 2.2f, 5f);
        enemy.AttackTimer = -999f;
        SetEnemyAlpha(enemy, 0.14f);
    }

    private void OnEnable()
    {
        if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
    }

    private void OnDisable()
    {
        ActiveZones.Remove(this);
    }

    private void BuildClouds()
    {
        EnsureCloudAssets();
        int puffCount = GameSettingsService.IsLowEndGraphics ? 3 : 5;
        Color[] palette =
        {
            new Color(0.28f, 0.14f, 0.52f, 0.34f),
            new Color(0.14f, 0.36f, 0.58f, 0.30f),
            new Color(0.42f, 0.16f, 0.48f, 0.28f),
            new Color(0.16f, 0.44f, 0.52f, 0.26f),
            new Color(0.22f, 0.20f, 0.46f, 0.32f)
        };

        for (int i = 0; i < puffCount; i++)
        {
            GameObject puff = new GameObject("NebulaPuff_" + i);
            puff.transform.SetParent(transform, false);
            float ang = (Mathf.PI * 2f * i) / puffCount + UnityEngine.Random.Range(-0.4f, 0.4f);
            float dist = i == 0 ? 0f : UnityEngine.Random.Range(radius * 0.22f, radius * 0.58f);
            Vector3 off = new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
            puff.transform.localPosition = off;
            float sz = i == 0 ? radius * 1.95f : UnityEngine.Random.Range(radius * 1.15f, radius * 1.65f);
            puff.transform.localScale = new Vector3(sz, sz * UnityEngine.Random.Range(0.75f, 1.15f), 1f);
            puff.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

            SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
            sr.sprite = sharedCloudSprite;
            if (sharedCloudMaterial != null) sr.sharedMaterial = sharedCloudMaterial;
            sr.color = palette[i % palette.Length];
            // Render above ships (10..12) partially so ships genuinely hide inside the swirling gas cloud!
            sr.sortingOrder = 15;
            cloudRenderers.Add(sr);
            cloudBaseOffsets.Add(off);
            cloudDriftSpeeds.Add(UnityEngine.Random.Range(0.18f, 0.42f) * (i % 2 == 0 ? 1f : -1f));
        }
    }

    private void Update()
    {
        float t = Time.time + phaseOffset;
        if (!GameSettingsService.IsLowEndGraphics)
        {
            for (int i = 0; i < cloudRenderers.Count; i++)
            {
                SpriteRenderer sr = cloudRenderers[i];
                if (sr == null) continue;
                float spd = cloudDriftSpeeds[i];
                Vector3 baseOff = cloudBaseOffsets[i];
                sr.transform.localPosition = baseOff + new Vector3(Mathf.Sin(t * spd) * 0.55f, Mathf.Cos(t * spd * 0.85f) * 0.45f, 0f);
            }
        }

        if (revealed || Time.unscaledTime < nextCheckTime) return;
        nextCheckTime = Time.unscaledTime + 0.20f;

        // Clean dead entries & keep living hidden raiders cloaked until ambush
        bool playerNear = false;
        if (playerTransform != null)
        {
            Vector3 diff = playerTransform.position - transform.position;
            playerNear = diff.sqrMagnitude <= revealRadius * revealRadius;
        }

        bool anyDamaged = false;
        for (int i = hiddenEnemies.Count - 1; i >= 0; i--)
        {
            EnemyShip e = hiddenEnemies[i];
            if (e == null || !e.IsAlive() || e.Transform == null)
            {
                hiddenEnemies.RemoveAt(i);
                continue;
            }
            if (e.Shield < e.MaxShield * 0.99f || e.Armor < e.MaxArmor * 0.99f || e.Hull < e.MaxHull * 0.99f)
            {
                anyDamaged = true;
            }
            else if (!playerNear)
            {
                e.AttackTimer = -1f; // stay hidden in ambush
            }
        }

        if (hiddenEnemies.Count == 0)
        {
            revealed = true;
            return;
        }

        if (playerNear || anyDamaged)
        {
            RevealAmbush(false);
        }
    }

    private void RevealAmbush(bool fromScan)
    {
        if (revealed) return;
        revealed = true;

        int count = 0;
        for (int i = 0; i < hiddenEnemies.Count; i++)
        {
            EnemyShip e = hiddenEnemies[i];
            if (e == null || !e.IsAlive() || e.Transform == null) continue;
            SetEnemyAlpha(e, 1f);
            e.PatrolUntilAggro = false;
            e.AttackTimer = 0.2f;
            CombatGpuVfxPool.EmitImpact(e.Transform.position, Vector2.up, new Color(0.55f, 0.35f, 1f, 1f), 1.3f);
            count++;
        }

        // Shift nebula tint slightly clearer teal so player can fight inside cleanly
        for (int i = 0; i < cloudRenderers.Count; i++)
        {
            SpriteRenderer sr = cloudRenderers[i];
            if (sr == null) continue;
            Color c = sr.color;
            c.a *= 0.62f;
            sr.color = Color.Lerp(c, new Color(0.18f, 0.52f, 0.68f, c.a), 0.38f);
        }

        if (count > 0)
        {
            SpacePointLight2D.Flash(transform.position, new Color(0.62f, 0.32f, 1f, 1f), 1.4f, radius * 1.4f, 0.35f);
            string msg = fromScan
                ? (GameSettingsService.IsRussian ? $"Скан раскрыл засаду в туманности ({count})!" : $"Scan revealed nebula ambush ({count})!")
                : (GameSettingsService.IsRussian ? $"Засада! Из туманности вышли корабли ({count})!" : $"Ambush! Hidden ships emerged ({count})!");
            onLogMessage?.Invoke(msg, "warning");
            FloatingTextService.Spawn(transform.position, GameSettingsService.IsRussian ? "ЗАСАДА!" : "AMBUSH!", new Color(0.86f, 0.45f, 1f, 1f), 1.45f);
        }
    }

    private static void SetEnemyAlpha(EnemyShip enemy, float alpha)
    {
        if (enemy == null || enemy.Transform == null) return;
        SpriteRenderer[] renderers = enemy.Transform.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null) continue;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }

    private static void EnsureCloudAssets()
    {
        if (sharedCloudSprite == null)
        {
            const int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 1f) { tex.SetPixel(x, y, Color.clear); continue; }
                float n1 = Mathf.Sin(dx * 4.2f + dy * 2.1f) * Mathf.Cos(dy * 3.8f - dx * 1.9f);
                float n2 = Mathf.Sin(dx * 8.4f - dy * 6.2f) * 0.5f;
                float wisp = Mathf.Clamp01(0.72f + n1 * 0.22f + n2 * 0.14f);
                float falloff = Mathf.Pow(1f - d, 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, falloff * wisp));
            }
            tex.Apply(false, true);
            sharedCloudSprite = Sprite.Create(tex, new Rect(0f, 0f, sz, sz), new Vector2(0.5f, 0.5f), sz);
            sharedCloudSprite.hideFlags = HideFlags.HideAndDontSave;
        }

        if (sharedCloudMaterial == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                sharedCloudMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
        }
    }
}
