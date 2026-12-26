using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SpaceFrontier.Player;

[Serializable]
internal sealed class AutoPilotController
{
    [Serializable]
    internal sealed class Settings
    {
        [SerializeField, Min(0f)] private float sectorAnalysisDelay = 1.4f;
        [SerializeField, Min(0f)] private float postAnalysisHoldDelay = 1f;
        [SerializeField, Min(0f)] private float postClearPickupSearchRadius = 120f;

        internal float SectorAnalysisDelay => sectorAnalysisDelay;
        internal float PostAnalysisHoldDelay => postAnalysisHoldDelay;
        internal float PostClearPickupSearchRadius => postClearPickupSearchRadius;
    }

    private readonly SpaceCombatSceneController owner;
    private readonly Settings settings;

    private Button autoPilotButton;
    private Image autoPilotButtonImage;
    private Outline autoPilotButtonOutline;
    private UIRectBorder autoPilotButtonBorder;
    private TMP_Text autoPilotButtonLabel;
    private float autoPilotAnalysisTimer;
    private float autoPilotPostAnalysisHoldTimer;
    private bool autoPilotAnalysisLogged;
    private Vector3 autoPilotLastPosition;
    private float autoPilotStuckTimer;
    private float autoPilotSwitchCooldown;
    private const float MinTargetHoldSeconds = 1.6f;
    private const float NewTargetCommitSeconds = 0.9f;

    internal AutoPilotController(SpaceCombatSceneController owner, Settings settings)
    {
        this.owner = owner;
        this.settings = settings ?? new Settings();
    }

    internal bool IsEnabled { get; private set; }
    internal float AnalysisTimer => autoPilotAnalysisTimer;
    internal float PostAnalysisHoldTimer => autoPilotPostAnalysisHoldTimer;

    internal void BindButton(Transform uiRoot)
    {
        Transform buttonRoot = uiRoot != null ? uiRoot.Find("AutoPilotButton") : null;
        if (buttonRoot == null)
        {
            return;
        }

        autoPilotButton = buttonRoot.GetComponent<Button>();
        if (autoPilotButton == null)
        {
            autoPilotButton = buttonRoot.gameObject.AddComponent<Button>();
        }

        autoPilotButton.onClick.RemoveAllListeners();
        autoPilotButton.onClick.AddListener(Toggle);

        if (buttonRoot is RectTransform apRect)
        {
            apRect.anchorMin = new Vector2(0.5f, 0f);
            apRect.anchorMax = new Vector2(0.5f, 0f);
            apRect.pivot = new Vector2(0.5f, 0f);
            apRect.sizeDelta = new Vector2(52f, 52f);
            apRect.anchoredPosition = new Vector2(-12f, 72f);
        }

        autoPilotButtonImage = buttonRoot.GetComponent<Image>();
        autoPilotButtonBorder = MenuTheme.EnsureBorder(buttonRoot.gameObject, MenuTheme.DangerButtonOutline, 1.4f);
        autoPilotButtonOutline = buttonRoot.GetComponent<Outline>();
        foreach (Outline ol in buttonRoot.GetComponentsInChildren<Outline>(true))
        {
            if (ol != null) ol.enabled = false;
        }
        Transform labelRoot = buttonRoot.Find("Label");
        autoPilotButtonLabel = labelRoot != null ? labelRoot.GetComponent<TMP_Text>() : null;
        if (autoPilotButtonLabel != null)
        {
            autoPilotButtonLabel.fontSize = 13f;
            MenuTheme.ApplyTextStyle(autoPilotButtonLabel);
        }
        MenuTheme.EnsureButtonAnimator(buttonRoot.gameObject);

        RefreshButton();
    }

    internal void Toggle()
    {
        SetEnabled(!IsEnabled);
    }

    internal void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
        if (!IsEnabled)
        {
            autoPilotAnalysisTimer = 0f;
            autoPilotPostAnalysisHoldTimer = 0f;
            autoPilotAnalysisLogged = false;
            autoPilotStuckTimer = 0f;
            owner.AutoApproachCommandActive = false;
            owner.TargetingControllerRuntime?.ClearManualAutoApproachRequest();
            owner.MovementServiceRuntime?.ResetState();

            PlayerShip activePlayer = owner.ResolveActivePlayerForAutoPilot();
            if (activePlayer != null)
            {
                activePlayer.SuppressMovementRotation = false;
                activePlayer.AutopilotMoveSpeedMultiplier = 1f;
                activePlayer.MoveCommandActive = false;
                activePlayer.MoveCommandTarget = activePlayer.Transform != null ? activePlayer.Transform.position : Vector3.zero;
                activePlayer.Velocity = Vector2.zero;
            }
        }
        else
        {
            owner.MovementServiceRuntime?.ResetState();
            owner.TimeSinceManualMoveInputRuntime = Mathf.Max(owner.TimeSinceManualMoveInputRuntime, owner.AutoApproachInputGraceRuntime);
            owner.SuppressPointerMovementUntilReleaseRuntime = false;
            owner.AutoPilotRetargetDelayTimerRuntime = 0f;
            owner.PlayerModuleControllerRuntime?.EnableAutopilotCombatModules();

            PlayerShip activePlayer = owner.ResolveActivePlayerForAutoPilot();
            if (activePlayer != null)
            {
                UpdateTarget(activePlayer);
            }
        }

        RefreshButton();
    }

    internal void SetButtonVisible(bool visible)
    {
        if (autoPilotButton != null)
        {
            autoPilotButton.gameObject.SetActive(visible);
        }
    }

    internal void RefreshVisuals()
    {
        RefreshButton();
    }

    internal void RefreshForPlayer(PlayerShip currentPlayer)
    {
        if (!IsEnabled)
        {
            return;
        }

        owner.AutoApproachCommandActive = false;
        owner.MovementServiceRuntime?.ResetState();
        owner.PlayerModuleControllerRuntime?.EnableAutopilotCombatModules();
        owner.TargetingControllerRuntime?.ClearManualAutoApproachRequest();
        if (currentPlayer != null)
        {
            UpdateTarget(currentPlayer);
        }
    }

    internal void UpdateTarget(PlayerShip activePlayer)
    {
        TargetingController targetingController = owner.TargetingControllerRuntime;
        if (!IsEnabled || targetingController == null || activePlayer == null || activePlayer.Transform == null)
        {
            return;
        }

        if (owner.AutoPilotRetargetDelayTimerRuntime > 0f)
        {
            return;
        }

        if (owner.EventPriorityLocked && owner.ActiveEventTargetTransform != null)
        {
            Transform evTf = owner.ActiveEventTargetTransform;
            float dist = Vector2.Distance(activePlayer.Transform.position, evTf.position);
            if (dist > 4.5f)
            {
                activePlayer.MoveCommandActive = true;
                activePlayer.MoveCommandTarget = evTf.position;
                owner.AutoApproachCommandActive = true;
            }
        }

        if (targetingController.HasPriorityTargetLock)
        {
            TryActivateShipAbility();
            return;
        }

        if (autoPilotAnalysisTimer > 0f || autoPilotPostAnalysisHoldTimer > 0f)
        {
            return;
        }

        if (TrySwitchFromBaseToCloserEnemy(activePlayer))
        {
            TryActivateShipAbility();
            return;
        }

        if (IsLiveHostileTargetSelected())
        {
            // Switch promptly if the current target is OUT of weapon range and a closer hostile exists,
            // or after MinTargetHoldSeconds if another target is clearly closer (< ~69% distance).
            if (targetingController.TryGetPlayerTargetPosition(out Vector3 currentTargetPos) &&
                TrySelectNearestHostile(activePlayer, out EnemyShip closerEnemy, out EnemyBaseLair closerBase))
            {
                Transform curTf = targetingController.TargetEnemy != null
                    ? targetingController.TargetEnemy.Transform
                    : (targetingController.TargetBase != null ? targetingController.TargetBase.transform : null);
                Transform bestTf = closerEnemy != null ? closerEnemy.Transform : (closerBase != null ? closerBase.transform : null);
                if (bestTf != null && bestTf != curTf)
                {
                    Vector2 pPos = activePlayer.Transform.position;
                    float curDistSqr = ((Vector2)currentTargetPos - pPos).sqrMagnitude;
                    float bestDistSqr = ((Vector2)bestTf.position - pPos).sqrMagnitude;
                    bool curInRange = curTf != null && targetingController.IsTargetInsideWeaponEnvelope(curTf);
                    bool bestInRange = targetingController.IsTargetInsideWeaponEnvelope(bestTf);

                    bool urgentSwap = (!curInRange && bestInRange && autoPilotSwitchCooldown <= 0.35f)
                        || (!curInRange && !bestInRange && bestDistSqr < curDistSqr * 0.56f && autoPilotSwitchCooldown <= 0f)
                        || (curInRange && bestInRange && bestDistSqr < curDistSqr * 0.48f && autoPilotSwitchCooldown <= 0f);

                    if (urgentSwap)
                    {
                        if (closerEnemy != null) targetingController.TrySelectFromOverview(closerEnemy, false);
                        else if (closerBase != null) targetingController.TrySelectFromOverview(closerBase, false);
                        autoPilotSwitchCooldown = urgentSwap && !curInRange && bestInRange ? 0.6f : MinTargetHoldSeconds;
                    }
                }
            }
            TryActivateShipAbility();
            return;
        }

        if (TrySelectNearestHostile(activePlayer, out EnemyShip enemy, out EnemyBaseLair baseLair))
        {
            if (enemy != null)
            {
                targetingController.TrySelectFromOverview(enemy, false);
            }
            else if (baseLair != null)
            {
                targetingController.TrySelectFromOverview(baseLair, false);
            }

            autoPilotSwitchCooldown = NewTargetCommitSeconds;
            TryActivateShipAbility();
            return;
        }

        if (TrySelectNearestPostCombatPickup(activePlayer))
        {
            return;
        }

        Transform portal = owner.ActivePortalTransform;
        if (portal != null && (!targetingController.TryGetCurrentTargetTransform(out Transform currentTarget) || currentTarget != portal))
        {
            string portalLabel = string.IsNullOrWhiteSpace(portal.name) ? portal.gameObject.name : portal.name;
            targetingController.TrySelectFromOverview(portal, portalLabel, true, false);
        }
    }

    internal void BeginSectorAnalysis()
    {
        if (!IsEnabled)
        {
            autoPilotAnalysisTimer = 0f;
            autoPilotPostAnalysisHoldTimer = 0f;
            autoPilotAnalysisLogged = false;
            RefreshButton();
            return;
        }

        autoPilotAnalysisTimer = Mathf.Max(0f, settings.SectorAnalysisDelay);
        autoPilotPostAnalysisHoldTimer = 0f;
        autoPilotAnalysisLogged = false;
        SpawnScanPulse(autoPilotAnalysisTimer);
        RefreshButton();
    }

    internal void TickSectorAnalysis(float deltaTime)
    {
        if (!IsEnabled)
        {
            return;
        }

        if (autoPilotSwitchCooldown > 0f)
        {
            autoPilotSwitchCooldown = Mathf.Max(0f, autoPilotSwitchCooldown - Mathf.Max(0f, deltaTime));
        }

        if (autoPilotAnalysisTimer <= 0f)
        {
            if (autoPilotPostAnalysisHoldTimer > 0f)
            {
                autoPilotPostAnalysisHoldTimer = Mathf.Max(0f, autoPilotPostAnalysisHoldTimer - Mathf.Max(0f, deltaTime));
                if (autoPilotPostAnalysisHoldTimer <= 0f)
                {
                    RefreshButton();
                }
            }

            return;
        }

        if (!autoPilotAnalysisLogged)
        {
            autoPilotAnalysisLogged = true;
        }

        autoPilotAnalysisTimer = Mathf.Max(0f, autoPilotAnalysisTimer - Mathf.Max(0f, deltaTime));
        if (autoPilotAnalysisTimer <= 0f)
        {
            autoPilotPostAnalysisHoldTimer = Mathf.Max(0f, settings.PostAnalysisHoldDelay);
            RefreshButton();
        }
    }

    internal void TickStuckGuard(PlayerShip activePlayer, float deltaTime, bool combatTarget, bool inRange)
    {
        if (!IsEnabled || activePlayer == null || activePlayer.Transform == null || !combatTarget || !activePlayer.MoveCommandActive)
        {
            autoPilotStuckTimer = 0f;
            autoPilotLastPosition = activePlayer != null && activePlayer.Transform != null ? activePlayer.Transform.position : Vector3.zero;
            return;
        }

        float moved = Vector3.Distance(activePlayer.Transform.position, autoPilotLastPosition);
        autoPilotLastPosition = activePlayer.Transform.position;
        if (moved > 0.035f)
        {
            autoPilotStuckTimer = 0f;
            return;
        }

        autoPilotStuckTimer += Mathf.Max(0f, deltaTime);
        if (autoPilotStuckTimer < 1.15f)
        {
            return;
        }

        // Р•СЃР»Рё РєРѕСЂР°Р±Р»СЊ СѓРїС‘СЂСЃСЏ РІ РєРѕР»Р»РёР·РёСЋ, СЃР±СЂР°СЃС‹РІР°РµРј РјС‘СЂС‚РІСѓСЋ С‚РѕС‡РєСѓ РјР°СЂС€СЂСѓС‚Р°.
        activePlayer.MoveCommandActive = false;
        activePlayer.AutopilotMoveSpeedMultiplier = inRange ? 1f : 0.82f;
        owner.AutoApproachCommandActive = false;
        owner.AutoPilotRetargetDelayTimerRuntime = 0.15f;
        autoPilotStuckTimer = 0f;
    }

    private void RefreshButton()
    {
        if (autoPilotButtonLabel != null)
        {
            autoPilotButtonLabel.text = IsEnabled && autoPilotAnalysisTimer > 0f
                ? "SCAN..."
                : IsEnabled && autoPilotPostAnalysisHoldTimer > 0f
                    ? "READY..."
                    : IsEnabled ? "AUTO\nON" : "AUTO\nOFF";
        }

        if (autoPilotButtonImage == null && autoPilotButton != null)
        {
            autoPilotButtonImage = autoPilotButton.GetComponent<Image>();
        }

        if (autoPilotButtonImage != null)
        {
            autoPilotButtonImage.color = IsEnabled
                ? new Color(0.08f, 0.36f, 0.24f, 0.98f)
                : MenuTheme.DangerButtonBg;
        }

        Color statusBorder = IsEnabled
            ? new Color(0.18f, 0.90f, 0.46f, 1f)
            : new Color(0.95f, 0.26f, 0.26f, 1f);

        if (autoPilotButtonBorder != null)
        {
            autoPilotButtonBorder.color = statusBorder;
            autoPilotButtonBorder.SetAllDirty();
        }
        if (autoPilotButtonOutline != null)
        {
            autoPilotButtonOutline.enabled = false;
        }

        if (autoPilotButtonLabel != null)
        {
            autoPilotButtonLabel.color = IsEnabled
                ? new Color(0.72f, 1f, 0.78f, 1f)
                : new Color(1f, 0.80f, 0.80f, 1f);
        }
    }

    private void TryActivateShipAbility()
    {
        if (!IsEnabled || owner.PlayerModuleControllerRuntime == null || owner.TargetingControllerRuntime == null || !IsLiveHostileTargetSelected())
        {
            return;
        }

        owner.PlayerModuleControllerRuntime.TryActivateReadyShipAbility();
    }

    private bool IsLiveHostileTargetSelected()
    {
        TargetingController targetingController = owner.TargetingControllerRuntime;
        if (targetingController == null)
        {
            return false;
        }

        if (targetingController.TargetEnemy != null && targetingController.TargetEnemy.IsAlive())
        {
            return true;
        }

        if (targetingController.TargetBase != null && targetingController.TargetBase.IsAlive)
        {
            return true;
        }

        return false;
    }

    private bool IsBlockedByAlliedStation(Vector2 from, Vector2 to)
    {
        AlliedRepairBase[] stations = UnityEngine.Object.FindObjectsByType<AlliedRepairBase>(FindObjectsSortMode.None);
        if (stations == null || stations.Length == 0) return false;
        Vector2 ab = to - from;
        float len = ab.magnitude;
        if (len < 1f) return false;
        Vector2 dir = ab / len;
        for (int i = 0; i < stations.Length; i++)
        {
            AlliedRepairBase st = stations[i];
            if (st == null || !st.IsAlive) continue;
            Vector2 c = st.transform.position;
            float proj = Vector2.Dot(c - from, dir);
            if (proj <= 0.5f || proj >= len - 0.5f) continue;
            float perp = Vector2.Distance(c, from + dir * proj);
            if (perp < 4.5f) return true;
        }
        return false;
    }

    private bool TrySelectNearestHostile(PlayerShip activePlayer, out EnemyShip bestEnemy, out EnemyBaseLair bestBase)
    {
        bestEnemy = null;
        bestBase = null;

        Vector2 playerPosition = activePlayer.Transform.position;
        float bestDistanceSqr = float.MaxValue;
        IReadOnlyList<EnemyShip> enemies = owner.ActiveEnemies;
        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyShip enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
                {
                    continue;
                }

                float distanceSqr = ((Vector2)enemy.Transform.position - playerPosition).sqrMagnitude;
                if (owner.TargetingControllerRuntime != null && owner.TargetingControllerRuntime.IsTargetInsideWeaponEnvelope(enemy.Transform))
                {
                    distanceSqr *= 0.80f; // Favor targets already inside firing range!
                }
                if (IsBlockedByAlliedStation(playerPosition, enemy.Transform.position))
                {
                    distanceSqr *= 1.45f; // Gentle tie-breaker (~1.2x dist), never skips a nearby threat!
                }
                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    bestEnemy = enemy;
                    bestBase = null;
                }
            }
        }

        IReadOnlyList<EnemyBaseLair> bases = owner.ActiveEnemyBases;
        if (bases != null)
        {
            for (int i = 0; i < bases.Count; i++)
            {
                EnemyBaseLair baseLair = bases[i];
                if (baseLair == null || !baseLair.IsAlive)
                {
                    continue;
                }

                float distanceSqr = ((Vector2)baseLair.transform.position - playerPosition).sqrMagnitude;
                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    bestEnemy = null;
                    bestBase = baseLair;
                }
            }
        }

        return bestEnemy != null || bestBase != null;
    }

    private bool TrySelectNearestPostCombatPickup(PlayerShip activePlayer)
    {
        TargetingController targetingController = owner.TargetingControllerRuntime;
        if (activePlayer == null || activePlayer.Transform == null || targetingController == null)
        {
            return false;
        }

        Transform bestPickup = FindNearestPickup(activePlayer.Transform.position);
        if (bestPickup == null)
        {
            return false;
        }

        if (targetingController.TryGetCurrentTargetTransform(out Transform currentTarget) && currentTarget == bestPickup)
        {
            return true;
        }

        string label = string.IsNullOrWhiteSpace(bestPickup.name) ? "Loot" : bestPickup.name;
        return targetingController.TrySelectFromOverview(bestPickup, label, true, false);
    }

    private Transform FindNearestPickup(Vector3 playerPosition)
    {
        float radius = Mathf.Max(0f, settings.PostClearPickupSearchRadius);
        float bestDistanceSqr = radius > 0f ? radius * radius : float.MaxValue;
        Transform bestPickup = null;

        ScrapPickupBehaviour[] scrapPickups = UnityEngine.Object.FindObjectsByType<ScrapPickupBehaviour>(FindObjectsSortMode.None);
        for (int i = 0; i < scrapPickups.Length; i++)
        {
            Transform pickupTransform = scrapPickups[i] != null ? scrapPickups[i].transform : null;
            if (pickupTransform == null || !pickupTransform.gameObject.activeInHierarchy)
            {
                continue;
            }

            float distanceSqr = ((Vector2)pickupTransform.position - (Vector2)playerPosition).sqrMagnitude;
            if (distanceSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distanceSqr;
                bestPickup = pickupTransform;
            }
        }

        ModulePickupBehaviour[] modulePickups = UnityEngine.Object.FindObjectsByType<ModulePickupBehaviour>(FindObjectsSortMode.None);
        for (int i = 0; i < modulePickups.Length; i++)
        {
            Transform pickupTransform = modulePickups[i] != null ? modulePickups[i].transform : null;
            if (pickupTransform == null || !pickupTransform.gameObject.activeInHierarchy)
            {
                continue;
            }

            float distanceSqr = ((Vector2)pickupTransform.position - (Vector2)playerPosition).sqrMagnitude;
            if (distanceSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distanceSqr;
                bestPickup = pickupTransform;
            }
        }

        return bestPickup;
    }

    private bool TrySwitchFromBaseToCloserEnemy(PlayerShip activePlayer)
    {
        TargetingController targetingController = owner.TargetingControllerRuntime;
        IReadOnlyList<EnemyShip> enemies = owner.ActiveEnemies;
        if (activePlayer == null || activePlayer.Transform == null || targetingController == null || targetingController.HasPriorityTargetLock)
        {
            return false;
        }

        EnemyBaseLair currentBase = targetingController.TargetBase;
        if (currentBase == null || !currentBase.IsAlive || enemies == null)
        {
            return false;
        }

        float currentBaseDistanceSqr = ((Vector2)currentBase.transform.position - (Vector2)activePlayer.Transform.position).sqrMagnitude;
        EnemyShip bestEnemy = null;
        float bestEnemyDistanceSqr = float.MaxValue;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
            {
                continue;
            }

            float distanceSqr = ((Vector2)enemy.Transform.position - (Vector2)activePlayer.Transform.position).sqrMagnitude;
            if (distanceSqr < bestEnemyDistanceSqr)
            {
                bestEnemyDistanceSqr = distanceSqr;
                bestEnemy = enemy;
            }
        }

        if (bestEnemy == null || bestEnemyDistanceSqr >= currentBaseDistanceSqr * 0.92f)
        {
            return false;
        }

        targetingController.TrySelectFromOverview(bestEnemy, false);
        owner.AutoApproachCommandActive = false;
        activePlayer.MoveCommandActive = false;
        return true;
    }

    private void SpawnScanPulse(float duration)
    {
        PlayerShip activePlayer = owner.ResolveActivePlayerForAutoPilot();
        if (owner.WorldRootRuntime == null || activePlayer == null || activePlayer.Transform == null)
        {
            return;
        }

        GameObject scanObject = new GameObject("AutoPilotSectorScanVfx");
        scanObject.transform.SetParent(owner.WorldRootRuntime, true);
        SectorScanPulseVfx scan = scanObject.AddComponent<SectorScanPulseVfx>();
        scan.Initialize(
            activePlayer.Transform.position,
            new Color(0.25f, 0.85f, 1f, 0.46f),
            Mathf.Max(0.35f, duration),
            owner.ScanPulseRadiusRuntime,
            0.08f,
            41,
            owner.ScanPulseSpriteRuntime);
    }
}
