using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

public partial class SpaceCombatSceneController
{
    private bool TryActivateShipAbility(ModuleState module)
    {
        if (module == null || module.ShipAbility == ShipAbilityType.None)
        {
            return false;
        }

        switch (module.ShipAbility)
        {
            case ShipAbilityType.TeleportBehindTarget:
                return TryActivateTeleportBehindTarget(module);
            case ShipAbilityType.RepairAura:
                return TryActivateRepairAura(module);
            case ShipAbilityType.EmpPulse:
                return TryActivateEmpPulse(module);
            case ShipAbilityType.StasisField:
                return TryActivateStasisField(module);
            case ShipAbilityType.HeavyRam:
                return TryActivateHeavyRam(module);
            default:
                return false;
        }
    }

    private bool TryActivateRepairAura(ModuleState module)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return false;
        }

        ShipDataSO shipData = CurrentEquipmentState != null ? CurrentEquipmentState.ShipData : null;

        float capacitorCost = Mathf.Max(0f, module != null ? module.CapPerShot : 0f);
        if (capacitorCost > 0f && !activePlayer.ConsumeCapacitor(capacitorCost))
        {
            LogMessage("Недостаточно энергии для ремонта", "warning");
            return false;
        }

        float radius = ResolveRepairAuraRadius(shipData);
        float shieldFraction = shipData != null ? shipData.repairAuraShieldFraction : 0.025f;
        float armorFraction = shipData != null ? shipData.repairAuraArmorFraction : 0.018f;
        float hullFraction = shipData != null ? shipData.repairAuraHullFraction : 0.012f;
        float capacitorFraction = shipData != null ? shipData.repairAuraCapacitorFraction : 0.01f;
        float shieldAmount = Mathf.Max(1f, activePlayer.MaxShield * Mathf.Max(0f, shieldFraction));
        float armorAmount = Mathf.Max(1f, activePlayer.MaxArmor * Mathf.Max(0f, armorFraction));
        float hullAmount = Mathf.Max(1f, activePlayer.MaxHull * Mathf.Max(0f, hullFraction));
        float capacitorAmount = Mathf.Max(1f, activePlayer.MaxCapacitor * Mathf.Max(0f, capacitorFraction));

        activePlayer.Shield = Mathf.Min(activePlayer.MaxShield, activePlayer.Shield + shieldAmount);
        activePlayer.Armor = Mathf.Min(activePlayer.MaxArmor, activePlayer.Armor + armorAmount);
        activePlayer.Hull = Mathf.Min(activePlayer.MaxHull, activePlayer.Hull + hullAmount);
        activePlayer.Capacitor = Mathf.Min(activePlayer.MaxCapacitor, activePlayer.Capacitor + capacitorAmount);
        activePlayer.HitFlashTimer = Mathf.Max(activePlayer.HitFlashTimer, 0.12f);

        // Heal allied companion drones and allied stations inside the flat healing wave radius
        Vector3 waveCenter = activePlayer.Transform.position;
        float radiusSq = radius * radius;
        CompanionDrone[] drones = FindObjectsByType<CompanionDrone>(FindObjectsSortMode.None);
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i] == null) continue;
            if ((drones[i].transform.position - waveCenter).sqrMagnitude <= radiusSq)
            {
                drones[i].HealFraction(
                    Mathf.Max(0.28f, shieldFraction * 8f),
                    Mathf.Max(0.24f, armorFraction * 8f),
                    Mathf.Max(0.20f, hullFraction * 8f));
            }
        }
        AlliedRepairBase[] bases = FindObjectsByType<AlliedRepairBase>(FindObjectsSortMode.None);
        for (int i = 0; i < bases.Length; i++)
        {
            if (bases[i] == null) continue;
            if ((bases[i].transform.position - waveCenter).sqrMagnitude <= radiusSq)
            {
                bases[i].HealFraction(Mathf.Max(0.06f, shieldFraction * 2f), Mathf.Max(0.05f, armorFraction * 2f), Mathf.Max(0.04f, hullFraction * 2f));
            }
        }

        SpawnRepairAuraPulse(waveCenter, radius, shipData, activePlayer.Transform);
        return true;
    }

    private float ResolveRepairAuraRadius(ShipDataSO shipData)
    {
        float radiusMul = 1f;
        PlayerShip p = ResolveActivePlayer();
        if (p != null && p.Stats != null) radiusMul = Mathf.Max(0.5f, p.Stats.BonusSkillRadiusMultiplier);

        float baseRadius = 7.5f;
        if (shipData != null && shipData.repairAuraRadius > 0f)
        {
            // Keep tactical heal ring clean & readable (+15% extra reach as requested)
            baseRadius = Mathf.Clamp(shipData.repairAuraRadius, 5.5f, 9.5f);
        }
        return Mathf.Clamp(baseRadius * 1.265f * radiusMul, 7.0f, 17.5f);
    }

    private static Sprite cachedHealQuadSprite;
    private static Sprite GetHealQuadSprite()
    {
        if (cachedHealQuadSprite != null) return cachedHealQuadSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedHealQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        cachedHealQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedHealQuadSprite;
    }

    private void SpawnRepairAuraPulse(Vector3 position, float radius, ShipDataSO shipData, Transform followTransform)
    {
        if (worldRoot == null)
        {
            return;
        }

        Color pulseColor = new Color(0.14f, 0.96f, 0.44f, 0.92f);
        // Flat green healing wave with '+' crosses strictly BELOW ships & projectiles (sortingOrder = -2)
        GameObject waveGo = new GameObject("HealWaveVfx", typeof(SpriteRenderer));
        waveGo.transform.SetParent(worldRoot, true);
        waveGo.transform.position = new Vector3(position.x, position.y, 0f);
        waveGo.transform.localScale = Vector3.one * Mathf.Max(2f, radius) * 2f;

        SpriteRenderer sr = waveGo.GetComponent<SpriteRenderer>();
        sr.sprite = GetHealQuadSprite();
        sr.color = Color.white;
        sr.sortingOrder = -2;

        Shader waveShader = Shader.Find("SpaceFrontier/HealWave2D");
        if (waveShader != null)
        {
            Material mat = new Material(waveShader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetColor("_Color", pulseColor);
            mat.SetFloat("_Progress", 0f);
            sr.sharedMaterial = mat;
            HealWaveAnimator anim = waveGo.AddComponent<HealWaveAnimator>();
            anim.Init(mat, 1.05f, shipData != null && shipData.repairAuraFollowOwner ? followTransform : null);
        }
        else
        {
            Destroy(waveGo);
        }
        float sweepR = Mathf.Clamp(radius * 0.72f, 4.5f, 11f);
        Vector3 waveOrigin = waveGo.transform.position;
        for (int hi = 0; hi < 2; hi++)
        {
            float ha = hi * Mathf.PI;
            SpacePointLight2D.FlashSweep(
                waveOrigin + new Vector3(Mathf.Cos(ha) * 1.2f, Mathf.Sin(ha) * 1.2f, 0f),
                waveOrigin + new Vector3(Mathf.Cos(ha) * sweepR, Mathf.Sin(ha) * sweepR, 0f),
                pulseColor,
                0.95f,
                7.2f,
                0.85f);
        }
    }

    private sealed class HealWaveAnimator : MonoBehaviour
    {
        private Material mat;
        private float duration;
        private float elapsed;
        private Transform follow;
        private static readonly int ProgressProp = Shader.PropertyToID("_Progress");

        public void Init(Material material, float dur, Transform followTarget)
        {
            mat = material;
            duration = Mathf.Max(0.1f, dur);
            follow = followTarget;
        }

        private void Update()
        {
            if (follow != null)
            {
                transform.position = new Vector3(follow.position.x, follow.position.y, 0f);
            }
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (mat != null)
            {
                mat.SetFloat(ProgressProp, 1f - (1f - t) * (1f - t));
            }
            if (t >= 1f)
            {
                if (mat != null) Destroy(mat);
                Destroy(gameObject);
            }
        }
    }

    private bool TryActivateTeleportBehindTarget(ModuleState module)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        ShipDataSO shipData = CurrentEquipmentState != null ? CurrentEquipmentState.ShipData : null;
        if (activePlayer == null || activePlayer.Transform == null || shipData == null)
        {
            return false;
        }

        if (!TryResolveShipAbilityTarget(out Transform targetTransform))
        {
            LogMessage("Нет цели для телепорта", "warning");
            return false;
        }

        float capacitorCost = Mathf.Max(0f, module.CapPerShot);
        if (capacitorCost > 0f && !activePlayer.ConsumeCapacitor(capacitorCost))
        {
            LogMessage("Недостаточно энергии для телепорта", "warning");
            return false;
        }

        if (!TryGetPrimaryWeaponEnvelope(out float weaponRange, out _))
        {
            weaponRange = 6f;
        }

        float targetRadius = ResolveTargetRadius(targetTransform);
        Vector2 targetPosition = targetTransform.position;
        Vector2 backward = -(Vector2)targetTransform.up;
        if (backward.sqrMagnitude <= 0.0001f)
        {
            backward = ((Vector2)activePlayer.Transform.position - targetPosition).normalized;
        }

        if (backward.sqrMagnitude <= 0.0001f)
        {
            backward = Vector2.up;
        }

        backward.Normalize();
        float desiredDistance = (targetRadius +
            Mathf.Max(2f, weaponRange * Mathf.Clamp(shipData.shipAbilityRangeFactor, 0.5f, 1.1f)) +
            Mathf.Max(0f, shipData.shipAbilitySafetyOffset)) * 1.8f;
        Vector2 destination = targetPosition + backward * desiredDistance;

        Vector3 originPosition = activePlayer.Transform.position;
        Vector3 destination3 = new Vector3(destination.x, destination.y, activePlayer.Transform.position.z);
        Vector2 toTarget = targetPosition - destination;
        Vector2 faceDir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : (Vector2)activePlayer.Transform.up;

        // Animated phase-out -> warp -> phase-in instead of abrupt instant snap
        ShipTeleportAnimator teleAnim = activePlayer.Transform.GetComponent<ShipTeleportAnimator>();
        if (teleAnim == null) teleAnim = activePlayer.Transform.gameObject.AddComponent<ShipTeleportAnimator>();
        teleAnim.Play(
            activePlayer,
            originPosition,
            destination3,
            faceDir,
            () =>
            {
                SpawnTeleportPulse(originPosition, 0.55f, 4.4f);
                SpawnTeleportTrail(originPosition, destination3);
            },
            () =>
            {
                SpawnTeleportPulse(destination3, 0.65f, 4.8f);
                PulseTeleportVisual(activePlayer);
            });

        activePlayer.Velocity = Vector2.zero;
        activePlayer.MoveCommandActive = false;
        autoApproachCommandActive = false;
        targetingController?.ClearManualAutoApproachRequest();
        LogMessage("Телепорт за цель", "info");
        return true;
    }

    private sealed class ShipTeleportAnimator : MonoBehaviour
    {
        private PlayerShip ship;
        private Vector3 startPos;
        private Vector3 endPos;
        private Vector2 finalFaceDir;
        private Vector3 baseScale;
        private float elapsed;
        private System.Action onStart;
        private System.Action onArrive;
        private const float GlideDuration = 0.44f;

        public void Play(PlayerShip targetShip, Vector3 from, Vector3 to, Vector2 faceDir, System.Action startCb, System.Action arriveCb)
        {
            ship = targetShip;
            startPos = from;
            endPos = to;
            finalFaceDir = faceDir;
            baseScale = transform.localScale;
            elapsed = 0f;
            onStart = startCb;
            onArrive = arriveCb;
            if (ship != null)
            {
                ship.SuppressMovementRotation = true;
                ship.ThrusterPulse = Mathf.Max(ship.ThrusterPulse, 1.4f);
            }
            if (finalFaceDir.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(finalFaceDir.y, finalFaceDir.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
            onStart?.Invoke();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / GlideDuration);
            // Smooth cubic ease-in-out glide so the camera tracks the warp cleanly with zero whiplash
            float ease = t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
            transform.position = Vector3.Lerp(startPos, endPos, ease);

            float stretch = Mathf.Sin(t * Mathf.PI); // 0 -> 1 -> 0 mid-warp
            transform.localScale = new Vector3(
                baseScale.x * Mathf.Lerp(1f, 0.42f, stretch),
                baseScale.y * Mathf.Lerp(1f, 1.95f, stretch),
                baseScale.z);

            if (ship != null)
            {
                ship.ThrusterPulse = Mathf.Max(ship.ThrusterPulse, 1.3f * (1f - t));
            }

            if (t >= 1f)
            {
                transform.position = endPos;
                transform.localScale = baseScale;
                if (ship != null) ship.SuppressMovementRotation = false;
                onArrive?.Invoke();
                Destroy(this);
            }
        }

        private void OnDestroy()
        {
            if (ship != null) ship.SuppressMovementRotation = false;
            if (baseScale.sqrMagnitude > 0.001f) transform.localScale = baseScale;
        }
    }

    private void SpawnTeleportPulse(Vector3 position, float startScale, float endScale)
    {
        if (worldRoot == null || circleSprite == null)
        {
            return;
        }

        GameObject pulseObject = new GameObject("TeleportPulseVfx");
        pulseObject.transform.SetParent(worldRoot, true);
        pulseObject.transform.position = new Vector3(position.x, position.y, 0f);
        TeleportPulseVfx pulse = pulseObject.AddComponent<TeleportPulseVfx>();
        pulse.Initialize(
            circleSprite,
            new Color(0.32f, 0.92f, 1f, 0.58f),
            0.34f,
            startScale,
            endScale,
            42);
    }

    private void SpawnTeleportTrail(Vector3 from, Vector3 to)
    {
        if (worldRoot == null)
        {
            return;
        }

        GameObject trailObject = new GameObject("TeleportTrailVfx");
        trailObject.transform.SetParent(worldRoot, true);
        TeleportTrailVfx trail = trailObject.AddComponent<TeleportTrailVfx>();
        trail.Initialize(
            from,
            to,
            new Color(0.22f, 0.95f, 1f, 0.88f),
            0.26f,
            0.28f,
            43);
    }

    private bool TryResolveShipAbilityTarget(out Transform targetTransform)
    {
        targetTransform = null;
        if (targetingController != null &&
            targetingController.TargetAllowsWeaponFire &&
            targetingController.TryGetCurrentTargetTransform(out Transform currentTarget) &&
            currentTarget != null)
        {
            targetTransform = currentTarget;
            return true;
        }

        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return false;
        }

        Vector2 playerPosition = activePlayer.Transform.position;
        float bestDistanceSqr = float.PositiveInfinity;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
            {
                continue;
            }

            float distanceSqr = ((Vector2)enemy.Transform.position - playerPosition).sqrMagnitude;
            if (distanceSqr >= bestDistanceSqr)
            {
                continue;
            }

            bestDistanceSqr = distanceSqr;
            targetTransform = enemy.Transform;
            targetingController?.TrySelectFromOverview(enemy, false);
        }

        if (targetTransform != null)
        {
            return true;
        }

        for (int i = 0; i < activeEnemyBases.Count; i++)
        {
            EnemyBaseLair baseLair = activeEnemyBases[i];
            if (baseLair == null || !baseLair.IsAlive)
            {
                continue;
            }

            float distanceSqr = ((Vector2)baseLair.transform.position - playerPosition).sqrMagnitude;
            if (distanceSqr >= bestDistanceSqr)
            {
                continue;
            }

            bestDistanceSqr = distanceSqr;
            targetTransform = baseLair.transform;
            targetingController?.TrySelectFromOverview(baseLair, false);
        }

        return targetTransform != null;
    }

    private static void PulseTeleportVisual(PlayerShip activePlayer)
    {
        if (activePlayer == null)
        {
            return;
        }

        activePlayer.HitFlashTimer = Mathf.Max(activePlayer.HitFlashTimer, 0.18f);
        activePlayer.ThrusterPulse = Mathf.Max(activePlayer.ThrusterPulse, 1f);
    }

    private bool TryActivateEmpPulse(ModuleState module)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return false;
        }

        float capacitorCost = Mathf.Max(0f, module != null ? module.CapPerShot : 0f);
        if (capacitorCost > 0f && !activePlayer.ConsumeCapacitor(capacitorCost))
        {
            LogMessage("Недостаточно энергии для ЭМИ-импульса", "warning");
            return false;
        }

        float skillRadiusMul = activePlayer.Stats != null ? Mathf.Max(0.5f, activePlayer.Stats.BonusSkillRadiusMultiplier) : 1f;
        float skillPowerMul = activePlayer.Stats != null ? Mathf.Max(0.5f, activePlayer.Stats.BonusSkillPowerMultiplier) : 1f;
        Vector3 center = activePlayer.Transform.position;
        float radius = 19.0f * skillRadiusMul;
        float stunDuration = 2.6f * Mathf.Lerp(1f, skillPowerMul, 0.45f);
        float shieldDamage = 75f * Mathf.Max(1f, (activePlayer.DamageMultiplier + activePlayer.Level * 0.14f)) * skillPowerMul;
        int affectedCount = 0;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
            {
                continue;
            }

            Vector2 offset = (Vector2)enemy.Transform.position - (Vector2)center;
            if (offset.sqrMagnitude > radius * radius)
            {
                continue;
            }

            enemy.StunTimer = Mathf.Max(enemy.StunTimer, enemy.IsBoss ? stunDuration * 0.55f : stunDuration);
            enemy.SlowTimer = Mathf.Max(enemy.SlowTimer, stunDuration + 1.2f);
            enemy.SlowMultiplier = Mathf.Min(enemy.SlowMultiplier, 0.5f);
            enemy.Shield = Mathf.Max(0f, enemy.Shield - shieldDamage * 1.4f);
            enemy.HitFlashTimer = Mathf.Max(enemy.HitFlashTimer, 0.25f);
            ApplyAbilityDamageToEnemy(enemy, activePlayer.Transform.gameObject, shieldDamage * 0.45f, offset.normalized);
            affectedCount++;
        }

        SpawnExpandingRingVfx(center, radius, new Color(0.18f, 0.92f, 1f, 0.95f), 0.55f, 0.24f);
        GetComponent<CombatSpellAndVfxController>()?.SpawnExplosion(center, new Color(0.28f, 0.92f, 1f, 0.9f), 1.35f, 12);
        combatCameraController?.AddExplosionShake(Vector2.up, 0.45f);
        activePlayer.HitFlashTimer = Mathf.Max(activePlayer.HitFlashTimer, 0.14f);
        LogMessage($"ЭМИ-импульс: оглушено целей {affectedCount}", "info");
        return true;
    }

    private bool TryActivateStasisField(ModuleState module)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return false;
        }

        float capacitorCost = Mathf.Max(0f, module != null ? module.CapPerShot : 0f);
        if (capacitorCost > 0f && !activePlayer.ConsumeCapacitor(capacitorCost))
        {
            LogMessage("Недостаточно энергии для стазис-поля", "warning");
            return false;
        }

        float skillRadiusMul = activePlayer.Stats != null ? Mathf.Max(0.5f, activePlayer.Stats.BonusSkillRadiusMultiplier) : 1f;
        float skillPowerMul = activePlayer.Stats != null ? Mathf.Max(0.5f, activePlayer.Stats.BonusSkillPowerMultiplier) : 1f;
        Vector3 center = activePlayer.Transform.position;
        float activateRange = 26f * skillRadiusMul;
        if (TryResolveShipAbilityTarget(out Transform targetTransform) && targetTransform != null)
        {
            float distToTarget = Vector2.Distance(center, targetTransform.position);
            if (distToTarget <= activateRange)
            {
                center = targetTransform.position;
            }
        }

        float radius = 11.5f * skillRadiusMul;
        float slowDuration = 5.0f * Mathf.Lerp(1f, skillPowerMul, 0.4f);
        float crushDamage = 65f * Mathf.Max(1f, (activePlayer.DamageMultiplier + activePlayer.Level * 0.14f)) * skillPowerMul;
        int affectedCount = 0;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
            {
                continue;
            }

            Vector2 offset = (Vector2)enemy.Transform.position - (Vector2)center;
            if (offset.sqrMagnitude > radius * radius)
            {
                continue;
            }

            enemy.SlowTimer = Mathf.Max(enemy.SlowTimer, enemy.IsBoss ? slowDuration * 0.65f : slowDuration);
            enemy.SlowMultiplier = Mathf.Min(enemy.SlowMultiplier, 0.32f);
            enemy.Velocity *= 0.25f;
            enemy.HitFlashTimer = Mathf.Max(enemy.HitFlashTimer, 0.2f);
            ApplyAbilityDamageToEnemy(enemy, activePlayer.Transform.gameObject, crushDamage, -offset.normalized);
            affectedCount++;
        }

        SpawnStasisFieldZoneVfx(center, radius, new Color(0.58f, 0.36f, 1f, 0.75f), slowDuration);
        GetComponent<CombatSpellAndVfxController>()?.SpawnExplosion(center, new Color(0.58f, 0.46f, 1f, 0.85f), 1.2f, 10);
        LogMessage($"Стазис-поле: замедлено целей {affectedCount}", "info");
        return true;
    }

    private bool TryActivateHeavyRam(ModuleState module)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return false;
        }

        float capacitorCost = Mathf.Max(0f, module != null ? module.CapPerShot : 0f);
        if (capacitorCost > 0f && !activePlayer.ConsumeCapacitor(capacitorCost))
        {
            LogMessage("Недостаточно энергии для форсаж-тарана", "warning");
            return false;
        }

        Vector2 startPos = activePlayer.Transform.position;
        Vector2 dashDir = activePlayer.Transform.up;
        float dashDistance = 6.2f;
        if (TryResolveShipAbilityTarget(out Transform targetTransform) && targetTransform != null)
        {
            Vector2 toTarget = (Vector2)targetTransform.position - startPos;
            if (toTarget.sqrMagnitude > 0.25f)
            {
                dashDir = toTarget.normalized;
                dashDistance = Mathf.Clamp(toTarget.magnitude * 0.92f, 3.6f, 8.2f);
            }
        }

        Vector2 endPos = startPos + dashDir * dashDistance;
        float dashAngle = Mathf.Atan2(dashDir.y, dashDir.x) * Mathf.Rad2Deg - 90f;
        Quaternion dashRot = Quaternion.Euler(0f, 0f, dashAngle);
        activePlayer.Shield = Mathf.Min(activePlayer.MaxShield, activePlayer.Shield + activePlayer.MaxShield * 0.12f);
        activePlayer.MoveCommandActive = false;

        // Animated forward ram dash (locks rotation cleanly nose-first so the ship NEVER flips backwards!)
        HeavyRamAnimator ramAnim = activePlayer.Transform.GetComponent<HeavyRamAnimator>();
        if (ramAnim == null) ramAnim = activePlayer.Transform.gameObject.AddComponent<HeavyRamAnimator>();
        ramAnim.Play(activePlayer, startPos, new Vector3(endPos.x, endPos.y, activePlayer.Transform.position.z), dashRot, dashDir, () =>
        {
            float skillRadiusMul = activePlayer.Stats != null ? Mathf.Max(0.5f, activePlayer.Stats.BonusSkillRadiusMultiplier) : 1f;
            float skillPowerMul = activePlayer.Stats != null ? Mathf.Max(0.5f, activePlayer.Stats.BonusSkillPowerMultiplier) : 1f;
            float impactRadius = 5.4f * skillRadiusMul;
            float ramDamage = 135f * Mathf.Max(1f, (activePlayer.DamageMultiplier + activePlayer.Level * 0.14f)) * skillPowerMul;
            int hitCount = 0;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyShip enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive() || enemy.Transform == null) continue;
                Vector2 enemyPos = enemy.Transform.position;
                float segDist = DistancePointToSegment(enemyPos, startPos, endPos);
                float endDist = Vector2.Distance(enemyPos, endPos);
                if (segDist > 2.6f && endDist > impactRadius) continue;

                Vector2 knockDir = (enemyPos - endPos).sqrMagnitude > 0.04f ? (enemyPos - endPos).normalized : dashDir;
                enemy.Velocity += knockDir * (enemy.IsBoss ? 4.5f : 11.5f);
                enemy.StunTimer = Mathf.Max(enemy.StunTimer, enemy.IsBoss ? 0.8f : 1.75f);
                enemy.HitFlashTimer = Mathf.Max(enemy.HitFlashTimer, 0.25f);
                ApplyAbilityDamageToEnemy(enemy, activePlayer.Transform.gameObject, ramDamage, knockDir);
                hitCount++;
            }

            SpawnTeleportTrail(startPos, endPos);
            SpawnSkillPulse(endPos, impactRadius, new Color(1f, 0.56f, 0.18f, 0.9f), 0.48f, null);
            GetComponent<CombatSpellAndVfxController>()?.SpawnExplosion(endPos, new Color(1f, 0.58f, 0.2f, 0.95f), 1.45f, 14);
            combatCameraController?.AddExplosionShake(dashDir, 0.65f);
            LogMessage($"Форсаж-таран: протаранено целей {hitCount}", "info");
        });

        return true;
    }

    private sealed class HeavyRamAnimator : MonoBehaviour
    {
        private PlayerShip ship;
        private Vector3 startPos;
        private Vector3 endPos;
        private Quaternion dashRot;
        private Vector2 dashDir;
        private float elapsed;
        private System.Action onImpact;
        private const float Duration = 0.22f;

        public void Play(PlayerShip targetShip, Vector3 from, Vector3 to, Quaternion rot, Vector2 dir, System.Action impactCb)
        {
            ship = targetShip;
            startPos = from;
            endPos = to;
            dashRot = rot;
            dashDir = dir;
            elapsed = 0f;
            onImpact = impactCb;
            if (ship != null)
            {
                ship.SuppressMovementRotation = true;
                ship.ThrusterPulse = 1.5f;
            }
            transform.rotation = dashRot;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            transform.position = Vector3.Lerp(startPos, endPos, ease);
            transform.rotation = dashRot;
            if (ship != null)
            {
                ship.Velocity = dashDir * (ship.Speed * 1.4f);
                ship.ThrusterPulse = 1.5f;
            }
            if (t >= 1f)
            {
                onImpact?.Invoke();
                if (ship != null) ship.SuppressMovementRotation = false;
                Destroy(this);
            }
        }

        private void OnDestroy()
        {
            if (ship != null) ship.SuppressMovementRotation = false;
        }
    }

    private void SpawnSkillPulse(Vector3 position, float radius, Color color, float duration, Transform followTransform)
    {
        if (worldRoot == null)
        {
            return;
        }

        GameObject pulseObject = new GameObject("ShipSkillPulseVfx");
        pulseObject.transform.SetParent(worldRoot, true);
        SectorScanPulseVfx pulse = pulseObject.AddComponent<SectorScanPulseVfx>();
        pulse.Initialize(
            position,
            color,
            duration,
            Mathf.Max(2f, radius),
            0.1f,
            44,
            scanPulseSprite,
            followTransform);
    }

    private static void ApplyAbilityDamageToEnemy(EnemyShip enemy, GameObject source, float amount, Vector2 direction)
    {
        if (enemy == null || enemy.Transform == null || amount <= 0f)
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
                Source = source,
                HitPoint = enemy.Transform.position,
                Direction = direction
            });
        }
    }

    private static float DistancePointToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSqr = ab.sqrMagnitude;
        if (lenSqr <= 0.0001f)
        {
            return Vector2.Distance(point, a);
        }

        float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lenSqr);
        Vector2 proj = a + ab * t;
        return Vector2.Distance(point, proj);
    }

    private static void SpawnExpandingRingVfx(Vector3 center, float maxRadius, Color color, float duration, float lineWidth)
    {
        GameObject go = new GameObject("EmpShockwaveRing");
        go.transform.position = new Vector3(center.x, center.y, 0.05f);
        RingPulseVfx2D fx = go.AddComponent<RingPulseVfx2D>();
        fx.Init(maxRadius, color, duration, lineWidth, false);
    }

    private static void SpawnStasisFieldZoneVfx(Vector3 center, float radius, Color color, float duration)
    {
        GameObject go = new GameObject("StasisFieldZoneVfx");
        go.transform.position = new Vector3(center.x, center.y, 0.08f);
        RingPulseVfx2D fx = go.AddComponent<RingPulseVfx2D>();
        fx.Init(radius, color, duration, 0.16f, true);
    }
}

internal sealed class RingPulseVfx2D : MonoBehaviour
{
    private LineRenderer lr;
    private MeshRenderer fillMr;
    private Material mat;
    private Material fillMat;
    private static Mesh cachedDiscMesh;
    private static Shader cachedDefaultShader;
    private Color baseColor;
    private float targetRadius;
    private float duration;
    private float elapsed;
    private bool sustainZone;

    private const int Segments = 48;

    public void Init(float radius, Color color, float dur, float width, bool sustain)
    {
        targetRadius = Mathf.Max(0.5f, radius);
        baseColor = color;
        duration = Mathf.Max(0.15f, dur);
        sustainZone = sustain;

        if (cachedDefaultShader == null) cachedDefaultShader = Shader.Find("Sprites/Default");
        mat = new Material(cachedDefaultShader) { color = color };
        lr = gameObject.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = Segments;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.sharedMaterial = mat;
        // Strictly BELOW ships (10+) and projectiles (14+) so skill zones never cover hulls!
        lr.sortingOrder = 2;
        for (int i = 0; i < Segments; i++)
        {
            float a = i * Mathf.PI * 2f / Segments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
        }

        if (cachedDiscMesh == null)
        {
            cachedDiscMesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            Vector3[] verts = new Vector3[Segments + 1];
            int[] tris = new int[Segments * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                verts[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = (i + 1) % Segments + 1;
            }
            cachedDiscMesh.vertices = verts;
            cachedDiscMesh.triangles = tris;
            cachedDiscMesh.RecalculateBounds();
        }
        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(transform, false);
        fillGo.AddComponent<MeshFilter>().sharedMesh = cachedDiscMesh;
        fillMat = new Material(cachedDefaultShader) { color = new Color(color.r, color.g, color.b, sustain ? 0.22f : 0.14f) };
        fillMr = fillGo.AddComponent<MeshRenderer>();
        fillMr.sharedMaterial = fillMat;
        fillMr.sortingOrder = 1;

        transform.localScale = Vector3.one * (sustain ? targetRadius : 0.5f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        if (sustainZone)
        {
            float pulse = 1f + 0.03f * Mathf.Sin(elapsed * 5f);
            transform.localScale = Vector3.one * (targetRadius * pulse);
            float fade = t > 0.78f ? Mathf.InverseLerp(1f, 0.78f, t) : 1f;
            if (lr != null) { Color c = baseColor; c.a *= fade; lr.startColor = c; lr.endColor = c; }
            if (fillMat != null) fillMat.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.22f * fade * (0.82f + 0.18f * Mathf.Sin(elapsed * 6f)));
        }
        else
        {
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.5f, targetRadius, ease);
            float fade = 1f - t;
            if (lr != null) { Color c = baseColor; c.a = fade; lr.startColor = c; lr.endColor = c; }
            if (fillMat != null) fillMat.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.16f * fade);
        }

        if (t >= 1f)
        {
            ReleaseMaterials();
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        ReleaseMaterials();
    }

    private void ReleaseMaterials()
    {
        if (mat != null) { Destroy(mat); mat = null; }
        if (fillMat != null) { Destroy(fillMat); fillMat = null; }
    }
}
