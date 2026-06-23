using TMPro;
using UnityEngine;
using SpaceFrontier.Player;
using UnityEngine.UI;

public partial class SpaceCombatSceneController
{
    [Header("Autopilot")]
    [SerializeField] private bool autoPilotEnabled;

    private Button autoPilotButton;
    private TMP_Text autoPilotButtonLabel;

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
            autoApproachCommandActive = false;
            targetingController?.ClearManualAutoApproachRequest();
            movementService?.ResetState();

            PlayerShip activePlayer = ResolveActivePlayer();
            if (activePlayer != null)
            {
                activePlayer.MoveCommandActive = false;
                activePlayer.MoveCommandTarget = activePlayer.Transform != null ? activePlayer.Transform.position : Vector3.zero;
                activePlayer.Velocity = Vector2.zero;
            }
        }
        else
        {
            movementService?.ResetState();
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
            autoPilotButtonLabel.text = autoPilotEnabled ? "AUTO ON" : "AUTO OFF";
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

        if (IsLiveHostileTargetSelected())
        {
            TryActivateAutoPilotShipAbility();
            return;
        }

        if (TrySelectNearestHostile(activePlayer, out EnemyShip enemy, out EnemyBaseLair baseLair))
        {
            if (enemy != null)
            {
                targetingController.TrySelectFromOverview(enemy, true);
            }
            else if (baseLair != null)
            {
                targetingController.TrySelectFromOverview(baseLair, true);
            }

            TryActivateAutoPilotShipAbility();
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
}
