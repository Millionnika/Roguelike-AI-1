using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

public readonly struct EncounterCompletionContext
{
    public readonly LocationNodeType completedNodeType;
    public readonly float playerHullPercent;
    public readonly float damageTaken;
    public readonly float elapsedTime;
    public readonly int enemiesKilled;
    public readonly bool timelineFinished;
    public readonly int aliveEnemyCount;

    public EncounterCompletionContext(
        LocationNodeType completedNodeType,
        float playerHullPercent,
        float damageTaken,
        float elapsedTime,
        int enemiesKilled,
        bool timelineFinished,
        int aliveEnemyCount)
    {
        this.completedNodeType = completedNodeType;
        this.playerHullPercent = playerHullPercent;
        this.damageTaken = damageTaken;
        this.elapsedTime = elapsedTime;
        this.enemiesKilled = enemiesKilled;
        this.timelineFinished = timelineFinished;
        this.aliveEnemyCount = aliveEnemyCount;
    }
}

[DisallowMultipleComponent]
public sealed class EncounterFlowController : MonoBehaviour
{
    [Header("Пресет забега")]
    [Tooltip("Единый пресет забега. Если не назначен, используются прямые ссылки RunManager/RunMapDirector и старые fallback-настройки.")]
    [SerializeField] private RunPresetSO runPreset;

    [Header("Связи забега")]
    [Tooltip("Runtime-менеджер забега. Хранит текущую выбранную локацию и счетчик завершенных локаций.")]
    [SerializeField] private RunManager runManager;
    [Tooltip("Директор генерации следующих локаций. Если не назначен или не смог создать варианты, используется резервный список.")]
    [SerializeField] private RunMapDirector runMapDirector;
    [Tooltip("Директор темпа забега. Получает результаты завершенных локаций и влияет на будущие веса выбора.")]
    [SerializeField] private RunEventDirector runEventDirector;

    [Header("UI локаций")]
    [Tooltip("Presenter панели выбора следующей локации.")]
    [SerializeField] private EncounterChoicePresenter encounterChoicePresenter;
    [Tooltip("Presenter визуальной карты сектора. Используется, если в пресете включен режим Sector Map.")]
    [SerializeField] private SectorMapPresenter sectorMapPresenter;
    [Tooltip("Presenter панели небоёвой локации.")]
    [SerializeField] private NonCombatEncounterPresenter nonCombatEncounterPresenter;
    [Tooltip("Presenter панели выбора награды после завершения локации.")]
    [SerializeField] private RewardChoicePresenter rewardChoicePresenter;
    [Tooltip("Контроллер применения наград к ресурсам и параметрам игрока.")]
    [SerializeField] private RunRewardController runRewardController;
    [Tooltip("Контроллер логики карты сектора 5x5.")]
    [SerializeField] private SectorMapController sectorMapController;
    [Tooltip("Контроллер автоматического варпа к выбранному сектору.")]
    [SerializeField] private SectorWarpController sectorWarpController;

    [Header("Резервные варианты")]
    [Tooltip("Резервный список следующих локаций. Используется, если RunMapDirector отсутствует или не смог сгенерировать варианты.")]
    [SerializeField] private List<EncounterSO> fallbackNextEncounters = new List<EncounterSO>();

    [Header("Небоевые локации")]
    [Tooltip("Доля максимального корпуса, восстанавливаемая в Repair-локации. 0.2 означает 20%.")]
    [SerializeField, Range(0f, 1f)] private float repairHullPercent = 0.2f;
    [Tooltip("Доля максимального корпуса, восстанавливаемая в Rest-локации. 0.1 означает 10%.")]
    [SerializeField, Range(0f, 1f)] private float restHullPercent = 0.1f;

    private readonly List<EncounterSO> activeChoices = new List<EncounterSO>();
    private readonly List<RewardSO> activeRewardChoices = new List<RewardSO>();
    private bool encounterCompleted;
    private bool awaitingRewardSelection;
    private EncounterSO activeNonCombatEncounter;
    private Action<EncounterSO> startCombatEncounter;
    private Action onSectorTravelStarted;
    private Func<float> getPlayerHullPercent;
    private Func<PlayerShip> getPlayerShip;
    private Action<float> restorePlayerHull;
    private Action<string, string> logMessage;

    public bool IsEncounterChoiceVisible => encounterChoicePresenter != null && encounterChoicePresenter.IsVisible;
    public bool IsSectorMapVisible => sectorMapPresenter != null && sectorMapPresenter.IsVisible;
    public bool IsSectorMapPreviewVisible => sectorMapPresenter != null && sectorMapPresenter.IsVisible && sectorMapPresenter.IsReadOnlyPreview;

    public bool ToggleSectorMapPreview()
    {
        EnsureSectorMapControllerReference();
        EnsureSectorMapPresenterReference();
        if (sectorMapController == null || sectorMapPresenter == null || sectorMapController.Nodes == null || sectorMapController.Nodes.Count == 0)
        {
            return false;
        }

        if (sectorMapPresenter.IsVisible)
        {
            if (sectorMapPresenter.IsReadOnlyPreview)
            {
                sectorMapPresenter.Hide();
                return true;
            }
            // Don't interrupt active sector jump selection!
            return false;
        }

        IReadOnlyList<SectorMapNode> reachableNodes = sectorMapController.GetReachableNextNodes();
        sectorMapPresenter.ShowReadOnly(sectorMapController.Nodes, reachableNodes);
        return true;
    }
    public bool IsSectorWarpInProgress => sectorWarpController != null && sectorWarpController.IsWarping;
    public bool IsNonCombatVisible => nonCombatEncounterPresenter != null && nonCombatEncounterPresenter.IsVisible;
    public bool IsRewardChoiceVisible => rewardChoicePresenter != null && rewardChoicePresenter.IsVisible;
    public bool HasPendingPortalUi =>
        IsSectorMapVisible || IsEncounterChoiceVisible || IsRewardChoiceVisible || IsNonCombatVisible || IsSectorWarpInProgress;
    public RunManager RunManager => runManager;
    public SectorEffectType CurrentSectorEffect => sectorMapController != null && sectorMapController.CurrentNode != null
        ? sectorMapController.CurrentNode.sectorEffect
        : SectorEffectType.None;
    public RunPresetSO RunPreset => ActiveRunPreset;

    private RunPresetSO ActiveRunPreset
    {
        get
        {
            if (runPreset != null)
            {
                return runPreset;
            }

            EnsureRunMapDirectorReference();
            return runMapDirector != null ? runMapDirector.RunPreset : null;
        }
    }

    private void Awake()
    {
        EnsureReferences();
    }

    private void OnValidate()
    {
        repairHullPercent = Mathf.Clamp01(repairHullPercent);
        restHullPercent = Mathf.Clamp01(restHullPercent);
    }

    public void Initialize(
        Action<EncounterSO> startCombatCallback,
        Action onSectorTravelStartedCallback,
        Func<float> playerHullPercentReader,
        Func<PlayerShip> playerShipReader,
        Action<float> restoreHullCallback,
        Action<string, string> logCallback)
    {
        startCombatEncounter = startCombatCallback;
        onSectorTravelStarted = onSectorTravelStartedCallback;
        getPlayerHullPercent = playerHullPercentReader;
        getPlayerShip = playerShipReader;
        restorePlayerHull = restoreHullCallback;
        logMessage = logCallback;
        EnsureReferences();
    }

    public void ImportFallbackEncounters(IReadOnlyList<EncounterSO> encounters)
    {
        if (encounters == null)
        {
            return;
        }

        fallbackNextEncounters ??= new List<EncounterSO>();
        for (int i = 0; i < encounters.Count; i++)
        {
            EncounterSO encounter = encounters[i];
            if (encounter != null && !fallbackNextEncounters.Contains(encounter))
            {
                fallbackNextEncounters.Add(encounter);
            }
        }
    }

    public void StartRun()
    {
        EnsureRunManagerReference();
        if (runManager == null)
        {
            return;
        }

        runManager.StartRun();
        RunPresetSO activePreset = ActiveRunPreset;
        bool sectorMapReady = TryInitializeSectorMapForRun(activePreset);
        if (sectorMapReady && sectorMapController != null && sectorMapController.CurrentEncounter != null)
        {
            runManager.SelectEncounter(sectorMapController.CurrentEncounter);
            return;
        }

        if (runManager.CurrentEncounter == null && activePreset != null && activePreset.startingEncounter != null)
        {
            runManager.SelectEncounter(activePreset.startingEncounter);
        }
    }

    public void ResetEncounterCompletionState()
    {
        encounterCompleted = false;
        activeNonCombatEncounter = null;
        HideChoices();
        HideSectorMap();
        HideNonCombat();
        HideRewardChoices();
    }

    public WaveTimelineSO GetActiveTimeline(WaveTimelineSO fallbackTimeline)
    {
        EnsureRunManagerReference();
        if (runManager != null &&
            runManager.CurrentEncounter != null &&
            runManager.CurrentEncounter.waveTimeline != null)
        {
            return runManager.CurrentEncounter.waveTimeline;
        }

        RunPresetSO activePreset = ActiveRunPreset;
        if (activePreset != null &&
            activePreset.startingEncounter != null &&
            activePreset.startingEncounter.waveTimeline != null)
        {
            return activePreset.startingEncounter.waveTimeline;
        }

        return fallbackTimeline;
    }

    public void TryCompleteCombatEncounter(EncounterCompletionContext context)
    {
        if (!context.timelineFinished || context.aliveEnemyCount > 0)
        {
            return;
        }

        if (encounterCompleted)
        {
            ReopenPendingEncounterSelection();
            return;
        }

        EnsureRunManagerReference();
        EncounterSO completedEncounter = runManager != null ? runManager.CurrentEncounter : null;
        encounterCompleted = true;
        MetaProgressionService.RecordCombatSectorCleared();
        if (context.completedNodeType == LocationNodeType.Boss)
        {
            MetaProgressionService.RecordBossDefeated();
        }

        EncounterResult result = new EncounterResult(
            context.completedNodeType,
            context.playerHullPercent,
            context.damageTaken,
            context.elapsedTime,
            context.enemiesKilled);

        CompleteEncounterResult(result);
        Log("Локация завершена.", "warning");
        ShowRewardsOrChoices(completedEncounter);
    }

    public bool TryHandleChoicePointer(Vector2 screenPosition)
    {
        return encounterChoicePresenter != null && encounterChoicePresenter.TrySelectAt(screenPosition);
    }

    public bool TrySelectChoiceIndex(int index)
    {
        return encounterChoicePresenter != null && encounterChoicePresenter.SelectByIndex(index);
    }

    public bool TryHandleNonCombatPointer(Vector2 screenPosition)
    {
        return nonCombatEncounterPresenter != null && nonCombatEncounterPresenter.TryActivateAt(screenPosition);
    }

    public bool TryHandleRewardChoicePointer(Vector2 screenPosition)
    {
        return rewardChoicePresenter != null && rewardChoicePresenter.TrySelectAt(screenPosition);
    }

    public bool TrySelectRewardChoiceIndex(int index)
    {
        return rewardChoicePresenter != null && rewardChoicePresenter.SelectByIndex(index);
    }

    public void CompleteActiveNonCombatEncounter()
    {
        EncounterSO encounter = activeNonCombatEncounter;
        if (encounter == null)
        {
            HideNonCombat();
            ShowRewardsOrChoices(null);
            return;
        }

        ApplyNonCombatPlaceholderEffect(encounter);
        EncounterResult result = new EncounterResult(
            encounter.nodeType,
            getPlayerHullPercent != null ? getPlayerHullPercent() : 0f,
            0f,
            0f,
            0);

        CompleteEncounterResult(result);
        Log("Локация завершена: " + GetNodeTypeDisplayName(encounter.nodeType), "warning");
        activeNonCombatEncounter = null;
        HideNonCombat();
        ShowRewardsOrChoices(encounter);
    }

    public void HideChoices()
    {
        encounterChoicePresenter?.Hide();
        activeChoices.Clear();
    }

    public void HideSectorMap()
    {
        sectorMapPresenter?.Hide();
    }

    public void HideNonCombat()
    {
        nonCombatEncounterPresenter?.Hide();
        activeNonCombatEncounter = null;
    }

    public void HideRewardChoices()
    {
        rewardChoicePresenter?.Hide();
        activeRewardChoices.Clear();
        awaitingRewardSelection = false;
    }

    public void SelectEncounter(EncounterSO encounter)
    {
        if (encounter == null)
        {
            return;
        }

        EnsureRunManagerReference();
        runManager?.SelectEncounter(encounter);

        HideChoices();
        HideRewardChoices();
        if (ShouldHandleAsNonCombatPlaceholder(encounter))
        {
            ShowNonCombatEncounter(encounter);
            return;
        }

        startCombatEncounter?.Invoke(encounter);
    }

    public bool StartBossTestTravel()
    {
        EnsureReferences();
        SectorMapNode finishNode = sectorMapController != null ? sectorMapController.GetFinishNode() : null;
        if (finishNode == null || finishNode.encounter == null || !sectorMapController.SelectNodeForTesting(finishNode))
        {
            Debug.LogWarning("EncounterFlowController: не удалось найти финальную босс-локацию для тестового портала.", this);
            return false;
        }

        HideSectorMap();
        EnsureRunManagerReference();
        runManager?.SelectEncounter(finishNode.encounter);
        onSectorTravelStarted?.Invoke();

        PlayerShip playerShip = getPlayerShip != null ? getPlayerShip() : null;
        EnsureSectorWarpControllerReference();
        if (sectorWarpController == null || playerShip == null)
        {
            SelectEncounter(finishNode.encounter);
            return true;
        }

        bool started = sectorWarpController.StartWarp(
            playerShip,
            finishNode.WorldPosition,
            () => SelectEncounter(finishNode.encounter));
        if (!started && runManager != null && runManager.CurrentEncounter != finishNode.encounter)
        {
            SelectEncounter(finishNode.encounter);
        }

        return true;
    }

    public void SelectReward(RewardSO reward)
    {
        if (!awaitingRewardSelection || reward == null)
        {
            return;
        }

        EnsureReferences();
        runRewardController?.ApplyReward(reward);
        HideRewardChoices();
        ShowNextEncounterSelection();
    }

    public void ReopenPendingEncounterSelection()
    {
        if (awaitingRewardSelection && activeRewardChoices.Count > 0 && rewardChoicePresenter != null)
        {
            rewardChoicePresenter.Show(activeRewardChoices, SelectReward);
            return;
        }

        ShowNextEncounterSelection();
    }

    private void ShowRewardsOrChoices(EncounterSO completedEncounter)
    {
        if (TryShowRewardChoices(completedEncounter))
        {
            return;
        }

        ShowNextEncounterSelection();
    }

    private bool TryShowRewardChoices(EncounterSO completedEncounter)
    {
        HideRewardChoices();
        if (completedEncounter == null || completedEncounter.rewardTable == null)
        {
            return false;
        }

        EnsureReferences();
        if (rewardChoicePresenter == null)
        {
            Debug.LogWarning("EncounterFlowController: у локации назначена таблица наград, но RewardChoicePresenter не найден.", this);
            return false;
        }

        List<RewardSO> generatedChoices = completedEncounter.rewardTable.GenerateChoices();
        if (generatedChoices == null || generatedChoices.Count == 0)
        {
            Debug.LogWarning("EncounterFlowController: таблица наград пуста или не смогла создать варианты. Переход к выбору следующей локации.", this);
            return false;
        }

        activeRewardChoices.Clear();
        for (int i = 0; i < generatedChoices.Count && activeRewardChoices.Count < 3; i++)
        {
            RewardSO reward = generatedChoices[i];
            if (reward != null)
            {
                activeRewardChoices.Add(reward);
            }
        }

        if (activeRewardChoices.Count == 0)
        {
            return false;
        }

        awaitingRewardSelection = true;
        rewardChoicePresenter.Show(activeRewardChoices, SelectReward);
        return true;
    }

    private void ShowNextEncounterSelection()
    {
        if (sectorMapController != null && sectorMapController.CurrentNode != null && sectorMapController.CurrentNode.isFinish)
        {
            HideSectorMap();
            HideChoices();
            return;
        }

        if (TryShowSectorMap())
        {
            return;
        }

        ShowChoices();
    }

    private void ShowChoices()
    {
        EnsureReferences();
        activeChoices.Clear();

        if (!TryGenerateRunMapChoices(activeChoices) && fallbackNextEncounters != null)
        {
            for (int i = 0; i < fallbackNextEncounters.Count && activeChoices.Count < 3; i++)
            {
                EncounterSO encounter = fallbackNextEncounters[i];
                if (encounter != null)
                {
                    activeChoices.Add(encounter);
                }
            }
        }

        if (activeChoices.Count == 0)
        {
            Debug.LogWarning("EncounterFlowController: не настроены варианты следующих локаций. Заполните fallback-список или RunMapDirector.", this);
            return;
        }

        encounterChoicePresenter?.ShowChoices(activeChoices, SelectEncounter);
    }

    private bool TryShowSectorMap()
    {
        RunPresetSO activePreset = ActiveRunPreset;
        if (!ShouldUseSectorMap(activePreset))
        {
            HideSectorMap();
            return false;
        }

        EnsureSectorMapControllerReference();
        EnsureSectorMapPresenterReference();
        if (sectorMapController == null || sectorMapPresenter == null)
        {
            Debug.LogWarning("EncounterFlowController: карта сектора включена в пресете, но SectorMapController или SectorMapPresenter не найден. Используется старый выбор локаций.", this);
            return false;
        }

        sectorMapController.MarkCurrentCompleted();

        // Проверка финиша: если текущий узел — финиш, не показываем карту
        if (sectorMapController.CurrentNode != null && sectorMapController.CurrentNode.isFinish)
        {
            Debug.Log("EncounterFlowController: финиш сектора достигнут. Забег пройден.");
            Log("Финиш сектора достигнут. Забег пройден.", "warning");
            return false;
        }

        if (!sectorMapController.HasAvailableNextNodes())
        {
            Debug.Log("EncounterFlowController: доступные узлы карты сектора закончились. Используется старый выбор локаций.", this);
            return false;
        }

        HideChoices();
        IReadOnlyList<SectorMapNode> reachableNodes = sectorMapController.GetReachableNextNodes();
        sectorMapPresenter.Show(sectorMapController.Nodes, reachableNodes, OnSectorNodeSelected);
        return true;
    }

    private void OnSectorNodeSelected(SectorMapNode node)
    {
        if (sectorMapController == null || node == null)
        {
            return;
        }

        bool selected = sectorMapController.SelectNode(node);
        if (!selected)
        {
            return;
        }

        // Always warp to the ACTUAL resolved current node (handles random Wormhole destinations cleanly!).
        SectorMapNode resolvedNode = sectorMapController.CurrentNode != null ? sectorMapController.CurrentNode : node;
        bool wasWormhole = node.isWormhole && resolvedNode != node;
        if (wasWormhole)
        {
            Log(GameSettingsService.IsRussian
                ? "Кротовая нора перенесла вас в случайный сектор!"
                : "Wormhole warped you to a random sector!", "warning");
        }
        HideSectorMap();
        StartSectorTravelOrImmediate(resolvedNode);
    }

    public bool IsCurrentSectorWormhole()
    {
        return sectorMapController != null &&
               sectorMapController.CurrentNode != null &&
               sectorMapController.CurrentNode.isWormhole;
    }

    public bool TryJumpRandomWormhole()
    {
        EnsureReferences();
        if (sectorMapController == null || !sectorMapController.TryJumpRandomWormhole(out SectorMapNode dest) || dest == null || dest.encounter == null)
        {
            return false;
        }

        Log(GameSettingsService.IsRussian
            ? "Кротовая нора перенесла вас в случайный сектор!"
            : "Wormhole warped you to a random sector!", "warning");
        HideSectorMap();
        StartSectorTravelOrImmediate(dest);
        return true;
    }

    private void StartSectorTravelOrImmediate(SectorMapNode node)
    {
        if (node == null || node.encounter == null)
        {
            return;
        }

        EnsureSectorWarpControllerReference();
        PlayerShip playerShip = getPlayerShip != null ? getPlayerShip() : null;
        if (sectorWarpController == null || playerShip == null)
        {
            Debug.LogWarning("EncounterFlowController: не найден SectorWarpController или корабль игрока. Локация стартует без перелета.", this);
            SelectEncounter(node.encounter);
            return;
        }

        onSectorTravelStarted?.Invoke();
        bool started = sectorWarpController.StartWarp(playerShip, node.WorldPosition, () => SelectEncounter(node.encounter));
        if (!started)
        {
            SelectEncounter(node.encounter);
        }
    }

    private void ShowNonCombatEncounter(EncounterSO encounter)
    {
        if (encounter == null)
        {
            return;
        }

        EnsureReferences();
        activeNonCombatEncounter = encounter;
        nonCombatEncounterPresenter?.Show(encounter, BuildNonCombatDescription(encounter), CompleteActiveNonCombatEncounter);
    }

    private bool TryGenerateRunMapChoices(List<EncounterSO> results)
    {
        EnsureRunManagerReference();
        EnsureRunMapDirectorReference();
        if (runMapDirector == null)
        {
            return false;
        }

        int completedEncounterCount = runManager != null ? runManager.CompletedEncounterCount : 0;
        bool generated = runMapDirector.TryGenerateNextChoices(completedEncounterCount, results);
        if (!generated)
        {
            Debug.LogWarning("EncounterFlowController: RunMapDirector не смог сгенерировать варианты. Используется резервный список.", this);
        }

        return generated;
    }

    private void CompleteEncounterResult(EncounterResult result)
    {
        EnsureRunManagerReference();
        runManager?.CompleteCurrentEncounter(result);

        EnsureRunEventDirectorReference();
        runEventDirector?.OnEncounterCompleted(result);
    }

    private void ApplyNonCombatPlaceholderEffect(EncounterSO encounter)
    {
        if (encounter == null)
        {
            return;
        }

        switch (encounter.nodeType)
        {
            case LocationNodeType.Repair:
                // TODO: заменить бесплатный ремонт системой цены и ресурсов.
                restorePlayerHull?.Invoke(repairHullPercent);
                Log("Ремонт: корпус частично восстановлен.", "warning");
                break;
            case LocationNodeType.Rest:
                restorePlayerHull?.Invoke(restHullPercent);
                Log("Отдых: корпус немного восстановлен.", "warning");
                break;
            case LocationNodeType.Resource:
                Debug.Log("EncounterFlowController: ресурсная локация завершена. Экономика будет добавлена позже.", this);
                Log("Ресурсы собраны. Полная награда будет подключена позже.", "warning");
                break;
            case LocationNodeType.Shop:
                Debug.Log("EncounterFlowController: магазин открыт как временная заглушка.", this);
                Log("Магазин пока работает как заглушка.", "warning");
                break;
            case LocationNodeType.Event:
                Debug.Log("EncounterFlowController: событие показано как временная заглушка.", this);
                Log("Событие обработано как заглушка.", "warning");
                break;
        }
    }

    private string BuildNonCombatDescription(EncounterSO encounter)
    {
        string description = encounter != null ? encounter.shortDescription : string.Empty;
        if (string.IsNullOrWhiteSpace(description))
        {
            description = "Временная небоевая локация. Полная механика будет добавлена позже.";
        }

        switch (encounter.nodeType)
        {
            case LocationNodeType.Repair:
                return description + "\n\nДействие: восстановить корпус на " + Mathf.RoundToInt(repairHullPercent * 100f) + "%.";
            case LocationNodeType.Rest:
                return description + "\n\nДействие: восстановить корпус на " + Mathf.RoundToInt(restHullPercent * 100f) + "%.";
            case LocationNodeType.Resource:
                return description + "\n\nРесурсная награда будет подключена позже.";
            case LocationNodeType.Shop:
                return description + "\n\nИнвентарь магазина будет подключен позже.";
            case LocationNodeType.Event:
                return description + "\n\nВарианты события будут подключены позже.";
            default:
                return description;
        }
    }

    private static bool ShouldHandleAsNonCombatPlaceholder(EncounterSO encounter)
    {
        return encounter != null &&
               encounter.waveTimeline == null &&
               IsNonCombatNode(encounter.nodeType);
    }

    private static bool IsNonCombatNode(LocationNodeType nodeType)
    {
        return nodeType == LocationNodeType.Shop ||
               nodeType == LocationNodeType.Repair ||
               nodeType == LocationNodeType.Event ||
               nodeType == LocationNodeType.Rest ||
               nodeType == LocationNodeType.Resource;
    }

    private static string GetNodeTypeDisplayName(LocationNodeType nodeType)
    {
        switch (nodeType)
        {
            case LocationNodeType.Combat:
                return "Бой";
            case LocationNodeType.Elite:
                return "Элита";
            case LocationNodeType.Shop:
                return "Магазин";
            case LocationNodeType.Repair:
                return "Ремонт";
            case LocationNodeType.Event:
                return "Событие";
            case LocationNodeType.Rest:
                return "Отдых";
            case LocationNodeType.Resource:
                return "Ресурсы";
            case LocationNodeType.Boss:
                return "Босс";
            default:
                return nodeType.ToString();
        }
    }

    private void EnsureReferences()
    {
        EnsureRunManagerReference();
        EnsureRunMapDirectorReference();
        EnsureRunEventDirectorReference();
        EnsureEncounterChoicePresenterReference();
        EnsureSectorMapPresenterReference();
        EnsureNonCombatPresenterReference();
        EnsureRewardChoicePresenterReference();
        EnsureRunRewardControllerReference();
        EnsureSectorMapControllerReference();
        EnsureSectorWarpControllerReference();
    }

    private void EnsureRunManagerReference()
    {
        if (runManager != null)
        {
            return;
        }

        runManager = FindAnyObjectByType<RunManager>(FindObjectsInactive.Include);
        if (runManager != null)
        {
            return;
        }

        GameObject runManagerObject = new GameObject("RunManager");
        runManager = runManagerObject.AddComponent<RunManager>();
    }

    private void EnsureRunMapDirectorReference()
    {
        if (runMapDirector == null)
        {
            runMapDirector = FindAnyObjectByType<RunMapDirector>(FindObjectsInactive.Include);
        }
    }

    private void EnsureRunEventDirectorReference()
    {
        if (runEventDirector == null)
        {
            runEventDirector = FindAnyObjectByType<RunEventDirector>(FindObjectsInactive.Include);
        }
    }

    private void EnsureEncounterChoicePresenterReference()
    {
        if (encounterChoicePresenter == null)
        {
            encounterChoicePresenter = FindAnyObjectByType<EncounterChoicePresenter>(FindObjectsInactive.Include);
        }
    }

    private void EnsureNonCombatPresenterReference()
    {
        if (nonCombatEncounterPresenter == null)
        {
            nonCombatEncounterPresenter = FindAnyObjectByType<NonCombatEncounterPresenter>(FindObjectsInactive.Include);
        }
    }

    private void EnsureSectorMapPresenterReference()
    {
        if (sectorMapPresenter != null)
        {
            return;
        }

        sectorMapPresenter = FindAnyObjectByType<SectorMapPresenter>(FindObjectsInactive.Include);
        if (sectorMapPresenter == null)
        {
            sectorMapPresenter = gameObject.AddComponent<SectorMapPresenter>();
        }
    }

    private void EnsureRewardChoicePresenterReference()
    {
        if (rewardChoicePresenter == null)
        {
            rewardChoicePresenter = FindAnyObjectByType<RewardChoicePresenter>(FindObjectsInactive.Include);
        }
    }

    private void EnsureRunRewardControllerReference()
    {
        if (runRewardController == null)
        {
            runRewardController = FindAnyObjectByType<RunRewardController>(FindObjectsInactive.Include);
        }
    }

    private void EnsureSectorMapControllerReference()
    {
        if (sectorMapController != null)
        {
            return;
        }

        sectorMapController = FindAnyObjectByType<SectorMapController>(FindObjectsInactive.Include);
        if (sectorMapController == null)
        {
            sectorMapController = gameObject.AddComponent<SectorMapController>();
        }
    }

    private void EnsureSectorWarpControllerReference()
    {
        if (sectorWarpController != null)
        {
            return;
        }

        sectorWarpController = FindAnyObjectByType<SectorWarpController>(FindObjectsInactive.Include);
        if (sectorWarpController == null)
        {
            sectorWarpController = gameObject.AddComponent<SectorWarpController>();
        }
    }

    private bool TryInitializeSectorMapForRun(RunPresetSO activePreset)
    {
        if (!ShouldUseSectorMap(activePreset))
        {
            HideSectorMap();
            return false;
        }

        EnsureSectorMapControllerReference();
        if (sectorMapController == null)
        {
            Debug.LogWarning("EncounterFlowController: карта сектора включена, но SectorMapController не найден. Используется старый старт локации.", this);
            return false;
        }

        sectorMapController.Initialize(activePreset.sectorMapConfig, activePreset, forceRegenerate: true);
        if (sectorMapController.CurrentEncounter == null)
        {
            Debug.LogWarning("EncounterFlowController: карта сектора не смогла выбрать стартовый узел. Используется старый старт локации.", this);
            return false;
        }

        return true;
    }

    private static bool ShouldUseSectorMap(RunPresetSO preset)
    {
        return preset != null && preset.useSectorMap && preset.sectorMapConfig != null;
    }

    public bool TryGetCurrentSectorWorldPosition(out Vector3 position)
    {
        position = Vector3.zero;
        if (sectorMapController == null || sectorMapController.CurrentNode == null)
        {
            return false;
        }

        position = sectorMapController.CurrentNode.WorldPosition;
        return true;
    }

    public bool IsCurrentSectorHome()
    {
        return sectorMapController != null &&
               sectorMapController.CurrentNode != null &&
               sectorMapController.CurrentNode.isHome;
    }

    public bool IsCurrentSectorFinish()
    {
        return sectorMapController != null &&
               sectorMapController.CurrentNode != null &&
               sectorMapController.CurrentNode.isFinish;
    }

    public bool ReturnHomeFromFinalSector()
    {
        EnsureReferences();
        if (!IsCurrentSectorFinish() || sectorMapController == null)
        {
            return false;
        }

        SectorMapNode homeNode = sectorMapController.GetHomeNode();
        if (homeNode == null || !sectorMapController.SelectHomeNodeForReturn(homeNode))
        {
            Debug.LogWarning("EncounterFlowController: не удалось найти домашний сектор для возврата после босса.", this);
            return false;
        }

        HideSectorMap();
        HideChoices();
        HideRewardChoices();
        HideNonCombat();
        EnsureRunManagerReference();
        runManager?.SelectEncounter(homeNode.encounter);
        onSectorTravelStarted?.Invoke();
        // Fast instant return home after defeating the final boss (no tedious warp wait!)
        SelectEncounter(homeNode.encounter);
        return true;
    }

    private void Log(string message, string kind)
    {
        logMessage?.Invoke(message, kind);
    }
}
