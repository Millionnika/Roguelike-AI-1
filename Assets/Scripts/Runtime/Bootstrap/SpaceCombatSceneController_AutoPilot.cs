using TMPro;
using UnityEngine;
using SpaceFrontier.Player;
using UnityEngine.UI;

public partial class SpaceCombatSceneController
{
    [Header("Autopilot")]
    [SerializeField] private bool autoPilotEnabled;
    [SerializeField, Min(0f)] private float autoPilotSectorAnalysisDelay = 1.4f;
    [SerializeField, Min(0f)] private float autoPilotPostAnalysisHoldDelay = 1f;
    [SerializeField, Min(0f)] private float autoPilotPostClearPickupSearchRadius = 120f;

    private Button autoPilotButton;
    private TMP_Text autoPilotButtonLabel;
    private float autoPilotAnalysisTimer;
    private float autoPilotPostAnalysisHoldTimer;
    private bool autoPilotAnalysisLogged;
    private Vector3 autoPilotLastPosition;
    private float autoPilotStuckTimer;

    internal void BindAutoPilotButton(Transform uiRoot)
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
        autoPilotButton.onClick.AddListener(ToggleAutoPilot);

        autoPilotButtonLabel = buttonRoot.Find("Label") != null ? buttonRoot.Find("Label").GetComponent<TMP_Text>() : null;
        if (buttonRoot.GetComponent<UIButtonScaleAnimator>() == null)
        {
            buttonRoot.gameObject.AddComponent<UIButtonScaleAnimator>();
        }

        RefreshAutoPilotButton();
    }

    public void ToggleAutoPilot()
    {
        SetAutoPilotEnabled(!autoPilotEnabled);
    }

    public void SetAutoPilotEnabled(bool enabled)
    {
        autoPilotEnabled = enabled;
        if (!autoPilotEnabled)
        {
            autoPilotAnalysisTimer = 0f;
            autoPilotPostAnalysisHoldTimer = 0f;
            autoPilotAnalysisLogged = false;
            autoPilotStuckTimer = 0f;
            autoApproachCommandActive = false;
            targetingController?.ClearManualAutoApproachRequest();
            movementService?.ResetState();

            PlayerShip activePlayer = ResolveActivePlayer();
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
            movementService?.ResetState();
            timeSinceManualMoveInput = Mathf.Max(timeSinceManualMoveInput, autoApproachInputGrace);
            suppressPointerMovementUntilRelease = false;
            autoPilotRetargetDelayTimer = 0f;
            playerModuleController?.EnableAutopilotCombatModules();
            PlayerShip activePlayer = ResolveActivePlayer();
            if (activePlayer != null)
            {
                UpdateAutoPilotTarget(activePlayer);
            }
        }

        RefreshAutoPilotButton();
    }

    public void SetAutoPilotButtonVisible(bool visible)
    {
        if (autoPilotButton != null)
        {
            autoPilotButton.gameObject.SetActive(visible);
        }
    }

    private void RefreshAutoPilotButton()
    {
        if (autoPilotButtonLabel != null)
        {
            autoPilotButtonLabel.text = autoPilotEnabled && autoPilotAnalysisTimer > 0f
                ? "SCAN..."
                : autoPilotEnabled && autoPilotPostAnalysisHoldTimer > 0f
                    ? "READY..."
                    : autoPilotEnabled ? "AUTO ON" : "AUTO OFF";
        }

        Image image = autoPilotButton != null ? autoPilotButton.GetComponent<Image>() : null;
        if (image != null)
        {
            image.color = autoPilotEnabled
                ? new Color(0.16f, 0.34f, 0.18f, 0.98f)
                : new Color(0.08f, 0.16f, 0.22f, 0.98f);
        }
    }

    private void UpdateAutoPilotTarget(PlayerShip activePlayer)
    {
        if (!autoPilotEnabled || targetingController == null || activePlayer == null || activePlayer.Transform == null)
        {
            return;
        }

        if (autoPilotRetargetDelayTimer > 0f)
        {
            return;
        }

        if (autoPilotAnalysisTimer > 0f || autoPilotPostAnalysisHoldTimer > 0f)
        {
            return;
        }

        if (TrySwitchFromBaseToCloserEnemy(activePlayer))
        {
            TryActivateAutoPilotShipAbility();
            return;
        }

        if (IsLiveHostileTargetSelected())
        {
            TryActivateAutoPilotShipAbility();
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

            TryActivateAutoPilotShipAbility();
            return;
        }

        if (TrySelectNearestPostCombatPickup(activePlayer))
        {
            return;
        }

        Transform portal = ActivePortalTransform;
        if (portal != null && (!targetingController.TryGetCurrentTargetTransform(out Transform currentTarget) || currentTarget != portal))
        {
            string portalLabel = string.IsNullOrWhiteSpace(portal.name) ? portal.gameObject.name : portal.name;
            targetingController.TrySelectFromOverview(portal, portalLabel, true, false);
        }
    }

    private void TryActivateAutoPilotShipAbility()
    {
        if (!autoPilotEnabled || playerModuleController == null || targetingController == null || !IsLiveHostileTargetSelected())
        {
            return;
        }

        playerModuleController.TryActivateReadyShipAbility();
    }

    private bool IsLiveHostileTargetSelected()
    {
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

    private bool TrySelectNearestHostile(PlayerShip activePlayer, out EnemyShip bestEnemy, out EnemyBaseLair bestBase)
    {
        bestEnemy = null;
        bestBase = null;

        Vector2 playerPosition = activePlayer.Transform.position;
        float bestDistanceSqr = float.MaxValue;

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
                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    bestEnemy = enemy;
                    bestBase = null;
                }
            }
        }

        if (activeEnemyBases != null)
        {
            for (int i = 0; i < activeEnemyBases.Count; i++)
            {
                EnemyBaseLair baseLair = activeEnemyBases[i];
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
        float radius = Mathf.Max(0f, autoPilotPostClearPickupSearchRadius);
        float bestDistanceSqr = radius > 0f ? radius * radius : float.MaxValue;
        Transform bestPickup = null;

        ScrapPickupBehaviour[] scrapPickups = Object.FindObjectsByType<ScrapPickupBehaviour>(FindObjectsSortMode.None);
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

        ModulePickupBehaviour[] modulePickups = Object.FindObjectsByType<ModulePickupBehaviour>(FindObjectsSortMode.None);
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
        if (activePlayer == null || activePlayer.Transform == null || targetingController == null)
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
        autoApproachCommandActive = false;
        activePlayer.MoveCommandActive = false;
        return true;
    }

    private void BeginAutoPilotSectorAnalysis()
    {
        if (!autoPilotEnabled)
        {
            autoPilotAnalysisTimer = 0f;
            autoPilotPostAnalysisHoldTimer = 0f;
            autoPilotAnalysisLogged = false;
            RefreshAutoPilotButton();
            return;
        }

        autoPilotAnalysisTimer = Mathf.Max(0f, autoPilotSectorAnalysisDelay);
        autoPilotPostAnalysisHoldTimer = 0f;
        autoPilotAnalysisLogged = false;
        SpawnAutoPilotScanPulse(autoPilotAnalysisTimer);
        RefreshAutoPilotButton();
    }

    private void TickAutoPilotSectorAnalysis(float deltaTime)
    {
        if (!autoPilotEnabled)
        {
            return;
        }

        if (autoPilotAnalysisTimer <= 0f)
        {
            if (autoPilotPostAnalysisHoldTimer > 0f)
            {
                autoPilotPostAnalysisHoldTimer = Mathf.Max(0f, autoPilotPostAnalysisHoldTimer - Mathf.Max(0f, deltaTime));
                if (autoPilotPostAnalysisHoldTimer <= 0f)
                {
                    RefreshAutoPilotButton();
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
            autoPilotPostAnalysisHoldTimer = Mathf.Max(0f, autoPilotPostAnalysisHoldDelay);
        }

        if (autoPilotAnalysisTimer <= 0f)
        {
            RefreshAutoPilotButton();
        }
    }

    private void SpawnAutoPilotScanPulse(float duration)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (worldRoot == null || activePlayer == null || activePlayer.Transform == null)
        {
            return;
        }

        GameObject scanObject = new GameObject("AutoPilotSectorScanVfx");
        scanObject.transform.SetParent(worldRoot, true);
        SectorScanPulseVfx scan = scanObject.AddComponent<SectorScanPulseVfx>();
        scan.Initialize(
            activePlayer.Transform.position,
            new Color(0.25f, 0.85f, 1f, 0.46f),
            Mathf.Max(0.35f, duration),
            SectorPatrolAggroRadius,
            0.08f,
            41,
            scanPulseSprite);
    }

    private void TickAutoPilotStuckGuard(PlayerShip activePlayer, float deltaTime, bool combatTarget, bool inRange)
    {
        if (!autoPilotEnabled || activePlayer == null || activePlayer.Transform == null || !combatTarget || !activePlayer.MoveCommandActive)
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

        // Если корабль упёрся в базу/коллизию, не держим мёртвую точку маршрута.
        activePlayer.MoveCommandActive = false;
        activePlayer.AutopilotMoveSpeedMultiplier = inRange ? 1f : 0.82f;
        autoApproachCommandActive = false;
        autoPilotRetargetDelayTimer = 0.15f;
        autoPilotStuckTimer = 0f;
    }
}

