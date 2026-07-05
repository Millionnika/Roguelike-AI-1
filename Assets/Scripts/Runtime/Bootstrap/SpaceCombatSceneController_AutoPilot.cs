using SpaceFrontier.Player;
using UnityEngine;

public partial class SpaceCombatSceneController
{
    [Header("Autopilot")]
    [SerializeField] private AutoPilotController.Settings autoPilotSettings = new AutoPilotController.Settings();

    private AutoPilotController autoPilotController;

    private AutoPilotController AutoPilot => autoPilotController ??= new AutoPilotController(this, autoPilotSettings);
    private bool autoPilotEnabled => AutoPilot.IsEnabled;
    private float autoPilotAnalysisTimer => AutoPilot.AnalysisTimer;
    private float autoPilotPostAnalysisHoldTimer => AutoPilot.PostAnalysisHoldTimer;

    internal void BindAutoPilotButton(Transform uiRoot)
    {
        AutoPilot.BindButton(uiRoot);
    }

    public void ToggleAutoPilot()
    {
        AutoPilot.Toggle();
    }

    public void SetAutoPilotEnabled(bool enabled)
    {
        AutoPilot.SetEnabled(enabled);
    }

    public void SetAutoPilotButtonVisible(bool visible)
    {
        AutoPilot.SetButtonVisible(visible);
    }

    private void RefreshAutoPilotButton()
    {
        autoPilotController?.RefreshVisuals();
    }

    private void UpdateAutoPilotTarget(PlayerShip activePlayer)
    {
        AutoPilot.UpdateTarget(activePlayer);
    }

    private void BeginAutoPilotSectorAnalysis()
    {
        AutoPilot.BeginSectorAnalysis();
    }

    private void TickAutoPilotSectorAnalysis(float deltaTime)
    {
        AutoPilot.TickSectorAnalysis(deltaTime);
    }

    private void TickAutoPilotStuckGuard(PlayerShip activePlayer, float deltaTime, bool combatTarget, bool inRange)
    {
        AutoPilot.TickStuckGuard(activePlayer, deltaTime, combatTarget, inRange);
    }
}
