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

        SpawnRepairAuraPulse(activePlayer.Transform.position, radius, shipData, activePlayer.Transform);
        return true;
    }

    private float ResolveRepairAuraRadius(ShipDataSO shipData)
    {
        if (shipData != null && shipData.repairAuraRadius > 0f)
        {
            return Mathf.Max(2f, shipData.repairAuraRadius);
        }

        float weaponRange = 0f;
        ShipEquipmentState state = CurrentEquipmentState;
        if (state != null && state.InstalledWeapons != null)
        {
            for (int i = 0; i < state.InstalledWeapons.Count; i++)
            {
                WeaponDataSO weapon = state.InstalledWeapons[i];
                if (weapon == null)
                {
                    continue;
                }

                float baseRange = weapon.maxRange > 0f
                    ? weapon.maxRange
                    : (weapon.projectileMaxDistance > 0f ? weapon.projectileMaxDistance : 6f);
                weaponRange = Mathf.Max(weaponRange, baseRange);
            }
        }

        return Mathf.Max(2f, weaponRange > 0f ? weaponRange : 6f);
    }

    private void SpawnRepairAuraPulse(Vector3 position, float radius, ShipDataSO shipData, Transform followTransform)
    {
        if (worldRoot == null)
        {
            return;
        }

        GameObject pulseObject = new GameObject("RepairAuraPulseVfx");
        pulseObject.transform.SetParent(worldRoot, true);
        SectorScanPulseVfx pulse = pulseObject.AddComponent<SectorScanPulseVfx>();
        Sprite pulseSprite = shipData != null && shipData.repairAuraPulseSprite != null
            ? shipData.repairAuraPulseSprite
            : scanPulseSprite;
        Color pulseColor = shipData != null ? shipData.repairAuraPulseColor : new Color(0.18f, 1f, 0.42f, 0.72f);
        pulse.Initialize(
            position,
            pulseColor,
            0.72f,
            Mathf.Max(2f, radius),
            0.08f,
            44,
            pulseSprite,
            shipData != null && shipData.repairAuraFollowOwner ? followTransform : null);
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
        float desiredDistance = targetRadius +
            Mathf.Max(2f, weaponRange * Mathf.Clamp(shipData.shipAbilityRangeFactor, 0.5f, 1.1f)) +
            Mathf.Max(0f, shipData.shipAbilitySafetyOffset);
        Vector2 destination = targetPosition + backward * desiredDistance;

        Vector3 originPosition = activePlayer.Transform.position;
        SpawnTeleportPulse(originPosition, 0.55f, 4.2f);
        activePlayer.Transform.position = new Vector3(destination.x, destination.y, activePlayer.Transform.position.z);
        SpawnTeleportTrail(originPosition, activePlayer.Transform.position);
        SpawnTeleportPulse(activePlayer.Transform.position, 0.72f, 4.8f);
        Vector2 toTarget = targetPosition - destination;
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            activePlayer.Transform.up = toTarget.normalized;
        }

        activePlayer.Velocity = Vector2.zero;
        activePlayer.MoveCommandActive = false;
        autoApproachCommandActive = false;
        targetingController?.ClearManualAutoApproachRequest();
        PulseTeleportVisual(activePlayer);
        LogMessage("AeXia: телепорт за цель", "info");
        return true;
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
}
