using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CombatHudPresenter : MonoBehaviour
{
    [Header("Ссылки боевого HUD")]
    [Tooltip("Дополнительный слайдер корпуса игрока. Используется для совместимости со сценой и показывает процент корпуса.")]
    [SerializeField] private Slider healthBar;
    [Tooltip("Текст очков. Сохраняет текущее поведение: показывает опыт игрока.")]
    [SerializeField] private TMP_Text scoreText;
    [Tooltip("Текст текущей волны. Показывает номер волны из боевой сессии.")]
    [SerializeField] private TMP_Text waveText;
    [Tooltip("Контроллер UI экипировки. Если не назначен, будет найден или создан на панели экипировки.")]
    [SerializeField] private EquipmentUIController equipmentUiController;
    [Tooltip("Префаб слота экипировки для runtime-панели оружия и модулей.")]
    [SerializeField] private SlotUI slotUiPrefab;

    private readonly List<OverviewRowView> overviewRows = new List<OverviewRowView>();
    private readonly List<OverviewRowEntry> overviewEntries = new List<OverviewRowEntry>();

    private SpaceCombatSceneController sceneController;
    private ISpaceCombatUiFactory uiFactory;
    private Func<string, string> localize;
    private Font uiFont;
    private Sprite squareSprite;

    private TMP_Text overviewTitleText;
    private TMP_Text enemyHeaderText;
    private TMP_Text playerStatusTitleText;
    private TMP_Text statusText;
    private TMP_Text targetNameText;
    private TMP_Text targetDistanceText;
    private TMP_Text targetDisplayText;
    private TMP_Text capacitorText;
    private TMP_Text levelText;
    private TMP_Text experienceText;
    private TMP_Text shipText;
    private TMP_Text scrapText;
    private TMP_Text objectiveText;
    private Image targetPanel;
    private Image targetShieldFill;
    private Image targetArmorFill;
    private Image targetHullFill;
    private Image playerShieldFill;
    private Image playerArmorFill;
    private Image playerHullFill;
    private Image playerExperienceFill;
    private Image capacitorFill;
    private readonly List<Image> capacitorSegments = new List<Image>();
    private TMP_Text targetShieldValueText;
    private TMP_Text targetArmorValueText;
    private TMP_Text targetHullValueText;
    private TMP_Text playerShieldValueText;
    private TMP_Text playerArmorValueText;
    private TMP_Text playerHullValueText;
    private TMP_Text playerExperienceValueText;
    private TMP_Text playerLevelBadgeText;
    private TMP_Text capacitorValueText;
    private RectTransform overviewPanelRect;
    private RectTransform overviewRowsRoot;
    private RectTransform overviewEventsBox;
    private TMP_Text overviewEventsHeaderText;
    private TMP_Text overviewEventsBodyText;
    private Button overviewEventLockButton;
    private Image overviewEventLockIcon;
    private bool? lastOverviewEventActive;
    private ScrollRect overviewScrollRect;
    private SpaceCombatSceneController cachedSceneCtrl;
    private GameObject droneIconRoot;
    private TMP_Text droneIconText;
    private Button overviewCollapseButton;
    private Button overviewRestoreButton;
    private TMP_Text overviewRestoreLabel;
    private bool overviewHidden;

    private struct AnimatedBarState
    {
        public bool Initialized;
        public float Current;
        public float Trail;
        public float HoldTimer;
        public Image TrailImage;
    }

    private AnimatedBarState shieldBarState;
    private AnimatedBarState armorBarState;
    private AnimatedBarState hullBarState;
    private float xpBarDisplay;
    private float capBarDisplay = 1f;
    private bool xpCapInitialized;
    private float playerStatusBarMaxWidth = 176f;

    private enum OverviewFilterMode
    {
        All = 0,
        Hostiles = 1,
        Friendly = 2
    }

    private OverviewFilterMode overviewFilterMode = OverviewFilterMode.All;
    private readonly Button[] overviewFilterButtons = new Button[3];
    private readonly Image[] overviewFilterImages = new Image[3];
    private readonly TMP_Text[] overviewFilterLabels = new TMP_Text[3];
    private float nextOverviewRefreshTime;
    private int lastOverviewEnemyCount = -1;
    private Transform lastOverviewTarget;
    private OverviewFilterMode lastOverviewFilter = OverviewFilterMode.All;
    private bool lastOverviewEventLocked;
    private string lastOverviewEventText;
    private int lastLevelValue = -1;
    private int lastXpValue = -1;
    private int lastXpNext = -1;
    private int lastWaveValue = -1;
    private float nextTargetTextRefreshTime;
    private readonly Dictionary<int, int> overviewRowVisualKey = new Dictionary<int, int>();

    private static void SetTextIfChanged(TMP_Text label, string value)
    {
        if (label != null && !string.Equals(label.text, value, StringComparison.Ordinal))
        {
            label.text = value;
        }
    }

    public void SetSurvivalModeHud(bool survivalActive)
    {
        Transform uiRoot = overviewPanelRect != null ? overviewPanelRect.parent : (equipmentUiController != null ? equipmentUiController.transform.parent : null);
        if (uiRoot == null)
        {
            return;
        }

        if (overviewPanelRect != null)
        {
            overviewPanelRect.gameObject.SetActive(!survivalActive && !overviewHidden);
        }

        if (overviewRestoreButton != null)
        {
            overviewRestoreButton.gameObject.SetActive(!survivalActive && overviewHidden);
        }

        Transform minimap = uiRoot.Find("MinimapPanel");
        if (minimap != null)
        {
            minimap.gameObject.SetActive(!survivalActive);
        }

        Transform gateHint = uiRoot.Find("GateHint");
        if (gateHint != null && survivalActive)
        {
            gateHint.gameObject.SetActive(false);
        }

        Transform baseBtn = uiRoot.Find("AlliedBaseInteractButton");
        if (baseBtn != null && survivalActive)
        {
            baseBtn.gameObject.SetActive(false);
        }
    }

    public EquipmentUIController EquipmentUiController => equipmentUiController;
    public TMP_Text StatusText => statusText;

    internal void Initialize(
        SpaceCombatSceneController controller,
        ISpaceCombatUiFactory combatUiFactory,
        Font combatUiFont,
        Sprite combatSquareSprite,
        SlotUI slotPrefab,
        Slider fallbackHealthBar,
        TMP_Text fallbackScoreText,
        TMP_Text fallbackWaveText,
        EquipmentUIController fallbackEquipmentUiController,
        Func<string, string> localizeCallback)
    {
        sceneController = controller;
        uiFactory = combatUiFactory;
        uiFont = combatUiFont;
        squareSprite = combatSquareSprite;
        localize = localizeCallback;

        if (slotPrefab != null) slotUiPrefab = slotPrefab;
        if (fallbackHealthBar != null) healthBar = fallbackHealthBar;
        if (fallbackScoreText != null) scoreText = fallbackScoreText;
        if (fallbackWaveText != null) waveText = fallbackWaveText;
        if (fallbackEquipmentUiController != null) equipmentUiController = fallbackEquipmentUiController;
    }

    internal void BindOrBuild(Transform uiRoot)
    {
        if (uiRoot == null)
        {
            Debug.LogWarning("CombatHudPresenter: РєРѕСЂРЅРµРІРѕР№ РѕР±СЉРµРєС‚ UI РЅРµ РЅР°Р·РЅР°С‡РµРЅ.");
            return;
        }

        bool hasAuthoredHud =
            uiRoot.Find("OverviewPanel") != null ||
            uiRoot.Find("PlayerStatus") != null ||
            uiRoot.Find("EquipmentPanel") != null ||
            uiRoot.Find("CombatLog") != null ||
            uiRoot.Find("ModulePanel") != null;

        if (hasAuthoredHud)
        {
            BindOverviewPanel(uiRoot);
            BindPlayerStatusPanel(uiRoot);
            CreateDroneRespawnIcon(uiRoot);
            BindEquipmentPanel(uiRoot);
            EnsureObjectiveTextFallback();
            statusText = FindText(uiRoot, "StatusLabel");
            return;
        }

        CreateRightOverviewPanel(uiRoot);
        CreatePlayerStatusHud(uiRoot);
        CreateDroneRespawnIcon(uiRoot);
        if (uiRoot.Find("EquipmentPanel") == null)
        {
            CreateEquipmentHud(uiRoot);
        }
        statusText = FindText(uiRoot, "StatusLabel");
    }

    internal void Tick(CombatHudContext context)
    {
        if (context.Player == null)
        {
            return;
        }

        if (capacitorText != null)
        {
            capacitorText.text = Localize("capacitor") + Mathf.RoundToInt(context.Player.CapacitorPercent * 100f) + "%";
        }
        if (capacitorValueText != null)
        {
            capacitorValueText.text = FormatBarValue(context.Player.Capacitor, context.Player.MaxCapacitor);
        }

        EnemyShip targetEnemy = context.TargetingController != null ? context.TargetingController.TargetEnemy : null;
        EnemyBaseLair targetBase = context.TargetingController != null ? context.TargetingController.TargetBase : null;
        string targetDisplayName = Localize("target_none_name");
        if (targetEnemy != null && targetEnemy.IsAlive())
        {
            targetDisplayName = string.IsNullOrWhiteSpace(targetEnemy.Type) ? targetEnemy.Id : targetEnemy.Type;
        }
        else if (targetBase != null && targetBase.IsAlive)
        {
            targetDisplayName = targetBase.name;
        }

        if (targetDisplayText != null) targetDisplayText.text = Localize("target_label") + targetDisplayName;
        if (shipText != null) shipText.text = Localize("ship_label") + context.ShipName;
        if (scrapText != null) scrapText.text = Localize("scrap") + Mathf.Max(0, context.Scrap);
        if (objectiveText != null)
        {
            bool showObjective = context.HasObjective && !string.IsNullOrWhiteSpace(context.ObjectiveProgressText);
            objectiveText.gameObject.SetActive(false);
            if (overviewEventsBox != null)
            {
                // Completed events disappear cleanly from the Overview panel!
                overviewEventsBox.gameObject.SetActive(showObjective);
                if (showObjective)
                {
                    if (overviewEventsHeaderText != null)
                    {
                        SetTextIfChanged(overviewEventsHeaderText, GameSettingsService.IsRussian ? "★ АКТИВНОЕ СОБЫТИЕ" : "★ ACTIVE EVENT");
                    }
                    if (overviewEventsBodyText != null && !string.Equals(lastOverviewEventText, context.ObjectiveProgressText, StringComparison.Ordinal))
                    {
                        lastOverviewEventText = context.ObjectiveProgressText;
                        overviewEventsBodyText.text = context.ObjectiveProgressText;
                        overviewEventsBodyText.color = new Color(1f, 0.90f, 0.48f, 1f);
                    }
                    if (cachedSceneCtrl == null) cachedSceneCtrl = FindAnyObjectByType<SpaceCombatSceneController>();
                    bool evLocked = cachedSceneCtrl != null && cachedSceneCtrl.EventPriorityLocked;
                    if (lastOverviewEventLocked != evLocked || lastOverviewEventActive != showObjective)
                    {
                        lastOverviewEventLocked = evLocked;
                        if (overviewEventLockIcon != null)
                        {
                            overviewEventLockIcon.sprite = GetLockIconSprite(evLocked);
                            overviewEventLockIcon.color = evLocked ? new Color(0.76f, 1f, 0.80f, 1f) : new Color(0.75f, 0.84f, 0.94f, 0.92f);
                        }
                        Image lockBg = overviewEventLockButton != null ? overviewEventLockButton.GetComponent<Image>() : null;
                        if (lockBg != null)
                        {
                            lockBg.color = evLocked ? new Color(0.10f, 0.48f, 0.24f, 1f) : new Color(0.12f, 0.16f, 0.22f, 0.95f);
                        }
                    }
                }
                if (lastOverviewEventActive != showObjective)
                {
                    lastOverviewEventActive = showObjective;
                    Image evBg = overviewEventsBox.GetComponent<Image>();
                    if (evBg != null) evBg.color = new Color(0.18f, 0.12f, 0.03f, 0.96f);
                    MenuTheme.EnsureBorder(overviewEventsBox.gameObject, new Color(1f, 0.74f, 0.18f, 0.95f), 1.6f);
                }
            }
        }
        if (lastLevelValue != context.Player.Level)
        {
            lastLevelValue = context.Player.Level;
            SetTextIfChanged(levelText, Localize("level_label") + context.Player.Level);
        }
        if (lastXpValue != context.Player.Experience || lastXpNext != context.Player.ExperienceToNext)
        {
            lastXpValue = context.Player.Experience;
            lastXpNext = context.Player.ExperienceToNext;
            SetTextIfChanged(experienceText, Localize("xp_label") + context.Player.Experience + " / " + context.Player.ExperienceToNext);
            SetTextIfChanged(scoreText, context.Player.Experience.ToString());
        }

        UpdateTargetPanel(context.Player, targetEnemy, targetBase, context.TargetingController);
        UpdatePlayerBars(context.Player);
        UpdateDroneRespawnIcon();

        int curEnemyCount = context.Enemies != null ? context.Enemies.Count : 0;
        Transform curTargetTf = null;
        if (context.TargetingController != null) context.TargetingController.TryGetCurrentTargetTransform(out curTargetTf);
        bool forceOverviewRefresh = curEnemyCount != lastOverviewEnemyCount ||
                                    curTargetTf != lastOverviewTarget ||
                                    overviewFilterMode != lastOverviewFilter;
        if (forceOverviewRefresh || Time.unscaledTime >= nextOverviewRefreshTime)
        {
            lastOverviewEnemyCount = curEnemyCount;
            lastOverviewTarget = curTargetTf;
            lastOverviewFilter = overviewFilterMode;
            nextOverviewRefreshTime = Time.unscaledTime + (GameSettingsService.IsLowEndGraphics ? 0.42f : 0.16f);
            UpdateOverviewRows(context.Player, context.Enemies, context.EnemyBases, context.AlliedBases, context.PortalTransform, context.TargetingController);
        }

        UpdateStatus(context);

        if (lastIsRussian != GameSettingsService.IsRussian)
        {
            nextOverviewRefreshTime = 0f;
            RefreshLocalizedTexts();
        }

        if (equipmentUiController != null)
        {
            equipmentUiController.RefreshCooldowns(context.EquipmentState);
        }

        if (healthBar != null) healthBar.value = context.Player.HullPercent;
        if (lastWaveValue != context.CurrentWave)
        {
            lastWaveValue = context.CurrentWave;
            SetTextIfChanged(waveText, context.CurrentWave.ToString());
        }
    }

    internal void RefreshLocalizedTexts()
    {
        bool isRu = GameSettingsService.IsRussian;
        lastIsRussian = isRu;
        if (overviewTitleText != null) overviewTitleText.text = Localize("overview");
        if (enemyHeaderText != null) enemyHeaderText.text = Localize("enemy_header");
        if (playerStatusTitleText != null) playerStatusTitleText.text = Localize("ship_status");

        Transform statusPanel = playerStatusTitleText != null ? playerStatusTitleText.transform.parent : null;
        if (statusPanel != null)
        {
            SetChildText(statusPanel, "ShieldLabel", isRu ? "Щит" : "Shield");
            SetChildText(statusPanel, "ArmorLabel", isRu ? "Броня" : "Armor");
            SetChildText(statusPanel, "HullLabel", isRu ? "Корпус" : "Hull");
            SetChildText(statusPanel, "XPLabel", isRu ? "Опыт" : "XP");
            SetChildText(statusPanel, "CapLabel", isRu ? "Заряд" : "Cap");
        }

        string[] filterNames = isRu ? new[] { "ВСЕ", "ВРАГ", "СОЮЗ" } : new[] { "ALL", "ENEMY", "ALLY" };
        for (int i = 0; i < overviewFilterLabels.Length && i < filterNames.Length; i++)
        {
            if (overviewFilterLabels[i] != null) overviewFilterLabels[i].text = filterNames[i];
        }
    }

    private static void SetChildText(Transform parent, string childName, string value)
    {
        Transform child = parent != null ? parent.Find(childName) : null;
        if (child != null && child.GetComponent<TMP_Text>() is TMP_Text txt)
        {
            txt.text = value;
        }
    }

    internal void UpdateModuleVisual(ModuleState module)
    {
        if (module == null || module.SlotImage == null)
        {
            return;
        }

        if (module.Type == ModuleType.Empty)
        {
            module.SlotImage.color = new Color(0.05f, 0.1f, 0.14f, 0.92f);
            Outline emptyOutline = module.SlotImage.GetComponent<Outline>();
            if (emptyOutline != null)
            {
                emptyOutline.effectColor = new Color(0.56f, 0.18f, 0.18f, 1f);
            }
            if (module.SlotTitle != null)
            {
                module.SlotTitle.text = string.Empty;
            }

            if (module.SlotKey != null)
            {
                module.SlotKey.text = string.Empty;
            }

            if (module.SlotIcon != null)
            {
                module.SlotIcon.sprite = null;
                module.SlotIcon.enabled = false;
                module.SlotIcon.raycastTarget = false;
            }

            if (module.CooldownOverlay != null)
            {
                module.CooldownOverlay.gameObject.SetActive(false);
                module.CooldownOverlay.raycastTarget = false;
            }

            if (module.CooldownText != null)
            {
                module.CooldownText.gameObject.SetActive(false);
                module.CooldownText.text = string.Empty;
                module.CooldownText.raycastTarget = false;
            }

            module.LastVisualName = string.Empty;
            module.LastVisualIcon = null;
            module.LastVisualActive = false;
            module.LastVisualOnCooldown = false;
            module.LastVisualCooldownSeconds = -1;
            module.LastVisualCooldownFill = 0f;
            module.LastVisualShowArmedState = false;
            return;
        }

        bool onCooldown = module.CooldownRemaining > 0f;
        bool isAttackToggle = module.Icon == null && module.Type != ModuleType.Empty;
        bool showArmedState = (module.Active || isAttackToggle) && !onCooldown;
        int cooldownSeconds = onCooldown ? Mathf.CeilToInt(module.CooldownRemaining) : -1;
        float duration = Mathf.Max(0.01f, module.CooldownDuration);
        float cooldownFill = onCooldown ? Mathf.Clamp01(module.CooldownRemaining / duration) : 0f;
        float readyProgress = onCooldown ? Mathf.Clamp01(1f - cooldownFill) : 1f;

        bool needsRefresh = module.LastVisualActive != module.Active ||
                            module.LastVisualOnCooldown != onCooldown ||
                            module.LastVisualShowArmedState != showArmedState ||
                            module.LastVisualCooldownSeconds != cooldownSeconds ||
                            Mathf.Abs(module.LastVisualCooldownFill - cooldownFill) > 0.02f ||
                            !string.Equals(module.LastVisualName, module.Name, System.StringComparison.Ordinal) ||
                            module.LastVisualIcon != module.Icon;

        if (!needsRefresh)
        {
            return;
        }

        module.LastVisualName = module.Name;
        module.LastVisualIcon = module.Icon;
        module.LastVisualActive = module.Active;
        module.LastVisualOnCooldown = onCooldown;
        module.LastVisualShowArmedState = showArmedState;
        module.LastVisualCooldownSeconds = cooldownSeconds;
        module.LastVisualCooldownFill = cooldownFill;

        // From faint dim gray at start of cooldown to bright luminous emerald when charged/ready
        module.SlotImage.color = onCooldown
            ? Color.Lerp(new Color(0.08f, 0.09f, 0.11f, 0.96f), new Color(0.11f, 0.24f, 0.20f, 0.98f), readyProgress)
            : showArmedState
                ? new Color(0.08f, 0.42f, 0.28f, 1f)
                : new Color(0.06f, 0.12f, 0.17f, 0.96f);
        Outline slotOutline = module.SlotImage.GetComponent<Outline>();
        if (slotOutline != null)
        {
            slotOutline.effectColor = onCooldown
                ? Color.Lerp(new Color(0.32f, 0.35f, 0.40f, 0.95f), new Color(0.24f, 0.88f, 0.56f, 1f), readyProgress)
                : (module.Active
                    ? new Color(0.16f, 0.94f, 0.48f, 1f)
                    : new Color(0.86f, 0.22f, 0.22f, 1f));
        }

        if (module.SlotTitle != null)
        {
            module.SlotTitle.text = module.Name;
        }

        if (module.CooldownOverlay != null)
        {
            module.CooldownOverlay.gameObject.SetActive(onCooldown);
            if (onCooldown)
            {
                module.CooldownOverlay.sprite = MenuTheme.GetOrCreateSquareSprite(module.CooldownOverlay.sprite);
                module.CooldownOverlay.type = Image.Type.Filled;
                module.CooldownOverlay.fillMethod = Image.FillMethod.Vertical;
                module.CooldownOverlay.fillOrigin = (int)Image.OriginVertical.Bottom;
                module.CooldownOverlay.fillAmount = readyProgress;
                module.CooldownOverlay.color = Color.Lerp(
                    new Color(0.28f, 0.30f, 0.34f, 0.65f),
                    new Color(0.18f, 0.86f, 0.56f, 0.82f),
                    readyProgress);
            }
            module.CooldownOverlay.raycastTarget = false;
            module.CooldownOverlay.transform.SetAsFirstSibling();
        }

        if (module.SlotIcon != null)
        {
            Sprite resolvedIcon = module.Icon != null ? module.Icon : (isAttackToggle ? GetOrCreateAutoAttackSprite() : null);
            module.SlotIcon.sprite = resolvedIcon;
            module.SlotIcon.enabled = resolvedIcon != null;
            if (resolvedIcon != null)
            {
                Color readyCol = module.Icon != null
                    ? Color.white
                    : (module.Active ? new Color(0.55f, 1f, 0.72f, 1f) : new Color(1f, 0.45f, 0.45f, 0.92f));
                Color dimGrayCol = new Color(0.42f, 0.44f, 0.48f, 0.74f);
                module.SlotIcon.color = onCooldown
                    ? Color.Lerp(dimGrayCol, readyCol, readyProgress * 0.82f)
                    : readyCol;
            }
            else
            {
                module.SlotIcon.color = new Color(1f, 1f, 1f, 0f);
            }
            module.SlotIcon.raycastTarget = false;
            if (module.SlotIcon.transform.parent != null)
            {
                int targetIdx = module.CooldownOverlay != null ? 1 : 0;
                module.SlotIcon.transform.SetSiblingIndex(Mathf.Min(targetIdx, module.SlotIcon.transform.parent.childCount - 1));
            }
        }

        if (module.CooldownText != null)
        {
            bool showStateText = onCooldown || showArmedState;
            module.CooldownText.gameObject.SetActive(showStateText);
            if (onCooldown)
            {
                module.CooldownText.text = cooldownSeconds.ToString();
                module.CooldownText.fontSize = 13f;
                module.CooldownText.alignment = TextAlignmentOptions.Center;
                module.CooldownText.color = new Color(1f, 0.9f, 0.55f, 1f);
            }
            else if (showArmedState)
            {
                module.CooldownText.text = module.Active ? "ON" : "OFF";
                module.CooldownText.fontSize = 9.5f;
                module.CooldownText.alignment = TextAlignmentOptions.BottomRight;
                module.CooldownText.color = module.Active
                    ? new Color(0.72f, 1f, 0.78f, 0.95f)
                    : new Color(1f, 0.62f, 0.62f, 0.95f);
            }
            module.CooldownText.raycastTarget = false;
            Transform textTransform = module.CooldownText.transform;
            if (textTransform.parent != null && textTransform.GetSiblingIndex() != textTransform.parent.childCount - 1)
            {
                textTransform.SetAsLastSibling();
            }
        }
    }

    public bool TrySelectTargetFromOverview(Vector2 screenPosition, TargetingController targetingController, bool engageAutoApproach)
    {
        if (targetingController == null)
        {
            return false;
        }

        for (int i = 0; i < overviewRows.Count; i++)
        {
            OverviewRowView row = overviewRows[i];
            if (row.RootTransform == null || !row.RootTransform.gameObject.activeSelf || row.RootText == null)
            {
                continue;
            }

            if (RectTransformUtility.RectangleContainsScreenPoint(row.RootTransform, screenPosition, null))
            {
                if (row.LockButtonRect != null &&
                    row.LockButtonRect.gameObject.activeSelf &&
                    RectTransformUtility.RectangleContainsScreenPoint(row.LockButtonRect, screenPosition, null))
                {
                    if (targetingController.IsPriorityLockedTarget(row.TargetTransform))
                    {
                        targetingController.ClearPriorityTargetLock();
                        return true;
                    }

                    bool locked = TrySelectOverviewRowTarget(row, targetingController, false);
                    if (locked)
                    {
                        targetingController.TryLockCurrentTarget();
                    }

                    return locked;
                }

                if (targetingController.HasPriorityTargetLock)
                {
                    targetingController.ClearPriorityTargetLock();
                }

                return TrySelectOverviewRowTarget(row, targetingController, engageAutoApproach);
            }
        }

        return false;
    }

    private static bool TrySelectOverviewRowTarget(OverviewRowView row, TargetingController targetingController, bool engageAutoApproach)
    {
        if (row == null || targetingController == null)
        {
            return false;
        }

        if (row.Kind == OverviewRowKind.Enemy)
        {
            EnemyShip enemy = row.Enemy;
            return enemy != null && enemy.IsAlive() && targetingController.TrySelectFromOverview(enemy, engageAutoApproach);
        }

        if (row.Kind == OverviewRowKind.AlliedBase)
        {
            AlliedRepairBase alliedBase = row.AlliedBase;
            return alliedBase != null && targetingController.TrySelectFromOverview(alliedBase, engageAutoApproach);
        }

        if (row.Kind == OverviewRowKind.Base)
        {
            EnemyBaseLair baseLair = row.BaseLair;
            return baseLair != null && baseLair.IsAlive && targetingController.TrySelectFromOverview(baseLair, engageAutoApproach);
        }

        if (row.Kind == OverviewRowKind.Portal)
        {
            return row.TargetTransform != null &&
                   row.TargetTransform.gameObject.activeInHierarchy &&
                   targetingController.TrySelectFromOverview(row.TargetTransform, row.DisplayName, engageAutoApproach, false);
        }

        return false;
    }

    public bool IsOverviewBlocked(Vector2 screenPosition)
    {
        return overviewPanelRect != null && RectTransformUtility.RectangleContainsScreenPoint(overviewPanelRect, screenPosition, null);
    }

    private void UpdateTargetPanel(PlayerShip player, EnemyShip targetEnemy, EnemyBaseLair targetBase, TargetingController targetingController)
    {
        bool hasEnemyTarget = targetEnemy != null && targetEnemy.IsAlive();
        bool hasBaseTarget = targetBase != null && targetBase.IsAlive;
        bool hasGenericTarget = !hasEnemyTarget && !hasBaseTarget && targetingController != null && targetingController.TryGetCurrentTargetTransform(out _);
        AlliedRepairBase targetAlliedBase = null;
        if (!hasEnemyTarget && !hasBaseTarget && targetingController != null && targetingController.TryGetCurrentTargetTransform(out Transform genericTargetTransform))
        {
            targetAlliedBase = genericTargetTransform != null ? genericTargetTransform.GetComponentInParent<AlliedRepairBase>() : null;
        }
        if (targetAlliedBase != null)
        {
            hasGenericTarget = false;
        }
        if (targetPanel != null)
        {
            bool showTarget = hasEnemyTarget || hasBaseTarget || hasGenericTarget || targetAlliedBase != null;
            if (targetPanel.gameObject.activeSelf != showTarget) targetPanel.gameObject.SetActive(showTarget);
        }

        if (hasEnemyTarget)
        {
            if (targetNameText != null)
            {
                string targetName = string.IsNullOrWhiteSpace(targetEnemy.Type) ? targetEnemy.Id : targetEnemy.Type;
                string rolePrefix = targetEnemy.IsElite ? "ELITE  " : string.Empty;
                if (targetEnemy.IsKamikazeVariant)
                {
                    rolePrefix += "KAMIKAZE  ";
                }
                SetTextIfChanged(targetNameText, rolePrefix + SpaceCombatLocalizationService.TranslateDisplayName(targetName, GameSettingsService.IsRussian));
            }
            if (targetDistanceText != null && player.Transform != null && targetEnemy.Transform != null && Time.unscaledTime >= nextTargetTextRefreshTime)
            {
                nextTargetTextRefreshTime = Time.unscaledTime + 0.12f;
                SetTextIfChanged(targetDistanceText, Localize("distance") + Vector3.Distance(player.Transform.position, targetEnemy.Transform.position).ToString("0.0") + " km");
            }

            SetFillWidth(targetShieldFill, targetEnemy.ShieldPercent, 252f);
            SetFillWidth(targetArmorFill, targetEnemy.ArmorPercent, 252f);
            SetFillWidth(targetHullFill, targetEnemy.HullPercent, 252f);
            SetTextIfChanged(targetShieldValueText, FormatBarValue(targetEnemy.Shield, targetEnemy.MaxShield));
            SetTextIfChanged(targetArmorValueText, FormatBarValue(targetEnemy.Armor, targetEnemy.MaxArmor));
            SetTextIfChanged(targetHullValueText, FormatBarValue(targetEnemy.Hull, targetEnemy.MaxHull));
            return;
        }

        if (!hasBaseTarget)
        {
            if (targetAlliedBase != null)
            {
                ShipDurabilityState alliedState = targetAlliedBase.CurrentDurability;
                if (targetNameText != null) targetNameText.text = SpaceCombatLocalizationService.TranslateDisplayName(targetAlliedBase.name, GameSettingsService.IsRussian) + "  ALLY";
                if (targetDistanceText != null && player.Transform != null)
                {
                    targetDistanceText.text = Localize("distance") + Vector3.Distance(player.Transform.position, targetAlliedBase.transform.position).ToString("0.0") + " km";
                }

                float alliedShieldPercent = alliedState.MaxShield <= 0f ? 0f : alliedState.Shield / Mathf.Max(0.01f, alliedState.MaxShield);
                float alliedArmorPercent = alliedState.MaxArmor <= 0f ? 0f : alliedState.Armor / Mathf.Max(0.01f, alliedState.MaxArmor);
                float alliedHullPercent = alliedState.MaxHull <= 0f ? 0f : alliedState.Hull / Mathf.Max(0.01f, alliedState.MaxHull);
                SetFillWidth(targetShieldFill, alliedShieldPercent, 252f);
                SetFillWidth(targetArmorFill, alliedArmorPercent, 252f);
                SetFillWidth(targetHullFill, alliedHullPercent, 252f);
                if (targetShieldValueText != null) targetShieldValueText.text = FormatBarValue(alliedState.Shield, alliedState.MaxShield);
                if (targetArmorValueText != null) targetArmorValueText.text = FormatBarValue(alliedState.Armor, alliedState.MaxArmor);
                if (targetHullValueText != null) targetHullValueText.text = FormatBarValue(alliedState.Hull, alliedState.MaxHull);
                return;
            }

            if (!hasGenericTarget)
            {
                return;
            }

            if (targetNameText != null)
            {
                string label = targetingController != null && !string.IsNullOrWhiteSpace(targetingController.CurrentTargetLabel)
                    ? targetingController.CurrentTargetLabel
                    : Localize("target_none_name");
                targetNameText.text = label;
            }

            if (targetDistanceText != null && player.Transform != null && targetingController.TryGetCurrentTargetTransform(out Transform genericTarget))
            {
                targetDistanceText.text = Localize("distance") + Vector3.Distance(player.Transform.position, genericTarget.position).ToString("0.0") + " km";
            }

            SetFillWidth(targetShieldFill, 0f, 252f);
            SetFillWidth(targetArmorFill, 0f, 252f);
            SetFillWidth(targetHullFill, 0f, 252f);
            if (targetShieldValueText != null) targetShieldValueText.text = "0 / 0";
            if (targetArmorValueText != null) targetArmorValueText.text = "0 / 0";
            if (targetHullValueText != null) targetHullValueText.text = "0 / 0";
            return;
        }

        ShipDurabilityState state = targetBase.CurrentDurability;
        if (targetNameText != null) targetNameText.text = SpaceCombatLocalizationService.TranslateDisplayName(targetBase.name, GameSettingsService.IsRussian) + "  BASE";
        if (targetDistanceText != null && player.Transform != null)
        {
            targetDistanceText.text = Localize("distance") + Vector3.Distance(player.Transform.position, targetBase.transform.position).ToString("0.0") + " km";
        }

        float shieldPercent = state.MaxShield <= 0f ? 0f : state.Shield / Mathf.Max(0.01f, state.MaxShield);
        float armorPercent = state.MaxArmor <= 0f ? 0f : state.Armor / Mathf.Max(0.01f, state.MaxArmor);
        float hullPercent = state.MaxHull <= 0f ? 0f : state.Hull / Mathf.Max(0.01f, state.MaxHull);
        SetFillWidth(targetShieldFill, shieldPercent, 252f);
        SetFillWidth(targetArmorFill, armorPercent, 252f);
        SetFillWidth(targetHullFill, hullPercent, 252f);
        if (targetShieldValueText != null) targetShieldValueText.text = FormatBarValue(state.Shield, state.MaxShield);
        if (targetArmorValueText != null) targetArmorValueText.text = FormatBarValue(state.Armor, state.MaxArmor);
        if (targetHullValueText != null) targetHullValueText.text = FormatBarValue(state.Hull, state.MaxHull);
    }

    private void UpdatePlayerBars(PlayerShip player)
    {
        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        UpdateAnimatedHealthBar(ref shieldBarState, playerShieldFill, player.ShieldPercent, playerStatusBarMaxWidth, dt);
        UpdateAnimatedHealthBar(ref armorBarState, playerArmorFill, player.ArmorPercent, playerStatusBarMaxWidth, dt);
        UpdateAnimatedHealthBar(ref hullBarState, playerHullFill, player.HullPercent, playerStatusBarMaxWidth, dt);

        float experiencePercent = player.ExperienceToNext <= 0 ? 0f : Mathf.Clamp01(player.Experience / (float)player.ExperienceToNext);
        float capPercent = Mathf.Clamp01(player.CapacitorPercent);
        if (!xpCapInitialized)
        {
            xpBarDisplay = experiencePercent;
            capBarDisplay = capPercent;
            xpCapInitialized = true;
        }
        else
        {
            xpBarDisplay = Mathf.MoveTowards(xpBarDisplay, experiencePercent, dt * 3.5f);
            capBarDisplay = Mathf.Lerp(capBarDisplay, capPercent, 1f - Mathf.Exp(-14f * dt));
        }

        SetFillWidth(playerExperienceFill, xpBarDisplay, playerStatusBarMaxWidth);
        SetFillHeight(capacitorFill, capBarDisplay, 64f);
        UpdateCapacitorSegments(capBarDisplay);

        if (playerShieldValueText != null) playerShieldValueText.text = FormatBarValue(player.Shield, player.MaxShield);
        if (playerArmorValueText != null) playerArmorValueText.text = FormatBarValue(player.Armor, player.MaxArmor);
        if (playerHullValueText != null) playerHullValueText.text = FormatBarValue(player.Hull, player.MaxHull);
        if (playerExperienceValueText != null) playerExperienceValueText.text = player.Experience + " / " + player.ExperienceToNext;
        if (playerLevelBadgeText != null)
        {
            playerLevelBadgeText.text = (GameSettingsService.IsRussian ? "УР. " : "LVL ") + player.Level;
        }
    }

    private void UpdateAnimatedHealthBar(ref AnimatedBarState state, Image fillImage, float targetPercent, float maxWidth, float dt)
    {
        targetPercent = Mathf.Clamp01(targetPercent);
        if (!state.Initialized)
        {
            state.Initialized = true;
            state.Current = targetPercent;
            state.Trail = targetPercent;
            state.HoldTimer = 0f;
        }
        else
        {
            if (targetPercent < state.Current - 0.002f)
            {
                state.HoldTimer = 0.18f;
            }

            state.Current = Mathf.Lerp(state.Current, targetPercent, 1f - Mathf.Exp(-16f * dt));

            if (targetPercent >= state.Trail)
            {
                state.Trail = Mathf.MoveTowards(state.Trail, targetPercent, dt * 2.5f);
                state.HoldTimer = 0f;
            }
            else if (state.HoldTimer > 0f)
            {
                state.HoldTimer = Mathf.Max(0f, state.HoldTimer - dt);
            }
            else
            {
                state.Trail = Mathf.MoveTowards(state.Trail, state.Current, dt * 0.9f);
            }
        }

        SetFillWidth(fillImage, state.Current, maxWidth);
        if (state.TrailImage != null)
        {
            SetFillWidth(state.TrailImage, Mathf.Max(state.Current, state.Trail), maxWidth);
        }
    }

    private void UpdateOverviewRows(
        PlayerShip player,
        IReadOnlyList<EnemyShip> enemies,
        IReadOnlyList<EnemyBaseLair> enemyBases,
        IReadOnlyList<AlliedRepairBase> alliedBases,
        Transform portalTransform,
        TargetingController targetingController)
    {
        if (player == null || player.Transform == null)
        {
            return;
        }

        overviewEntries.Clear();
        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyShip enemy = enemies[i];
                if (enemy == null || enemy.Transform == null)
                {
                    continue;
                }

                overviewEntries.Add(new OverviewRowEntry
                {
                    Kind = OverviewRowKind.Enemy,
                    Enemy = enemy,
                    TargetTransform = enemy.Transform,
                    DisplayName = string.IsNullOrWhiteSpace(enemy.Type) ? enemy.Id : enemy.Type,
                    Distance = Vector3.Distance(player.Transform.position, enemy.Transform.position)
                });
            }
        }

        if (enemyBases != null)
        {
            for (int i = 0; i < enemyBases.Count; i++)
            {
                EnemyBaseLair baseLair = enemyBases[i];
                if (baseLair == null || !baseLair.IsAlive)
                {
                    continue;
                }

                overviewEntries.Add(new OverviewRowEntry
                {
                    Kind = OverviewRowKind.Base,
                    BaseLair = baseLair,
                    TargetTransform = baseLair.transform,
                    DisplayName = baseLair.name,
                    Distance = Vector3.Distance(player.Transform.position, baseLair.transform.position)
                });
            }
        }

        if (alliedBases != null)
        {
            for (int i = 0; i < alliedBases.Count; i++)
            {
                AlliedRepairBase alliedBase = alliedBases[i];
                if (alliedBase == null)
                {
                    continue;
                }

                overviewEntries.Add(new OverviewRowEntry
                {
                    Kind = OverviewRowKind.AlliedBase,
                    AlliedBase = alliedBase,
                    TargetTransform = alliedBase.transform,
                    DisplayName = alliedBase.name,
                    Distance = Vector3.Distance(player.Transform.position, alliedBase.transform.position)
                });
            }
        }

        if (portalTransform != null && portalTransform.gameObject.activeInHierarchy)
        {
            overviewEntries.Add(new OverviewRowEntry
            {
                Kind = OverviewRowKind.Portal,
                TargetTransform = portalTransform,
                DisplayName = portalTransform.name,
                Distance = Vector3.Distance(player.Transform.position, portalTransform.position)
            });
        }

        if (overviewFilterMode != OverviewFilterMode.All)
        {
            for (int i = overviewEntries.Count - 1; i >= 0; i--)
            {
                OverviewRowKind kind = overviewEntries[i].Kind;
                bool keep = overviewFilterMode == OverviewFilterMode.Hostiles
                    ? (kind == OverviewRowKind.Enemy || kind == OverviewRowKind.Base)
                    : (kind == OverviewRowKind.AlliedBase || kind == OverviewRowKind.Portal);
                if (!keep)
                {
                    overviewEntries.RemoveAt(i);
                }
            }
        }

        overviewEntries.Sort(CompareOverviewEntries);
        EnsureOverviewRowCount(overviewEntries.Count);

        for (int i = 0; i < overviewRows.Count; i++)
        {
            bool active = i < overviewEntries.Count;
            if (overviewRows[i].RootTransform != null && overviewRows[i].RootTransform.gameObject.activeSelf != active)
            {
                overviewRows[i].RootTransform.gameObject.SetActive(active);
            }
            if (!active)
            {
                overviewRows[i].Kind = OverviewRowKind.Empty;
                overviewRows[i].Enemy = null;
                overviewRows[i].BaseLair = null;
                overviewRows[i].AlliedBase = null;
                overviewRows[i].TargetTransform = null;
                overviewRows[i].DisplayName = string.Empty;
                if (overviewRows[i].LockButtonRect != null && overviewRows[i].LockButtonRect.gameObject.activeSelf)
                {
                    overviewRows[i].LockButtonRect.gameObject.SetActive(false);
                }
                continue;
            }

            OverviewRowEntry entry = overviewEntries[i];
            overviewRows[i].Kind = entry.Kind;
            overviewRows[i].Enemy = entry.Enemy;
            overviewRows[i].BaseLair = entry.BaseLair;
            overviewRows[i].AlliedBase = entry.AlliedBase;
            overviewRows[i].TargetTransform = entry.TargetTransform;
            overviewRows[i].DisplayName = SpaceCombatLocalizationService.TranslateDisplayName(GetCompactOverviewDisplayName(entry), GameSettingsService.IsRussian);
            if (overviewRows[i].RootText != null)
            {
                string rowText = string.Format("{0,-7}  {1,-11}  {2,4:0.0}km", overviewRows[i].DisplayName, GetOverviewTypeLabel(entry), entry.Distance);
                SetTextIfChanged(overviewRows[i].RootText, rowText);
            }

            float shieldPercent = 0f;
            float armorPercent = 0f;
            float hullPercent = 0f;
            if (entry.Kind == OverviewRowKind.Enemy)
            {
                shieldPercent = entry.Enemy.ShieldPercent;
                armorPercent = entry.Enemy.ArmorPercent;
                hullPercent = entry.Enemy.HullPercent;
            }
            else if (entry.BaseLair != null)
            {
                ShipDurabilityState state = entry.BaseLair.CurrentDurability;
                shieldPercent = state.MaxShield <= 0f ? 0f : state.Shield / Mathf.Max(0.01f, state.MaxShield);
                armorPercent = state.MaxArmor <= 0f ? 0f : state.Armor / Mathf.Max(0.01f, state.MaxArmor);
                hullPercent = state.MaxHull <= 0f ? 0f : state.Hull / Mathf.Max(0.01f, state.MaxHull);
            }
            else if (entry.AlliedBase != null)
            {
                ShipDurabilityState state = entry.AlliedBase.CurrentDurability;
                shieldPercent = state.MaxShield <= 0f ? 0f : state.Shield / Mathf.Max(0.01f, state.MaxShield);
                armorPercent = state.MaxArmor <= 0f ? 0f : state.Armor / Mathf.Max(0.01f, state.MaxArmor);
                hullPercent = state.MaxHull <= 0f ? 0f : state.Hull / Mathf.Max(0.01f, state.MaxHull);
            }

            SetFillWidth(overviewRows[i].ShieldFill, shieldPercent, 110f);
            SetFillWidth(overviewRows[i].ArmorFill, armorPercent, 110f);
        if (overviewRows[i].ArmorFill != null) overviewRows[i].ArmorFill.color = new Color(0.84f, 0.56f, 0.08f, 1f);
            SetFillWidth(overviewRows[i].HullFill, hullPercent, 110f);

            Image background = overviewRows[i].RootTransform != null ? overviewRows[i].RootTransform.GetComponent<Image>() : null;
            bool selected = false;
            if (background != null)
            {
                bool genericSelected = false;
                if (targetingController != null && entry.TargetTransform != null && targetingController.TryGetCurrentTargetTransform(out Transform currentTarget))
                {
                    genericSelected = currentTarget == entry.TargetTransform;
                }

                selected =
                    (entry.Kind == OverviewRowKind.Enemy && targetingController != null && entry.Enemy == targetingController.TargetEnemy) ||
                    (entry.Kind == OverviewRowKind.Base && targetingController != null && entry.BaseLair == targetingController.TargetBase) ||
                    ((entry.Kind == OverviewRowKind.AlliedBase || entry.Kind == OverviewRowKind.Portal) && genericSelected);

                bool locked = targetingController != null && targetingController.IsPriorityLockedTarget(entry.TargetTransform);
                int visualKey = ((int)entry.Kind << 3) | (selected ? 2 : 0) | (locked ? 1 : 0) | ((i & 1) << 2);
                bool styleChanged = !overviewRowVisualKey.TryGetValue(i, out int prevKey) || prevKey != visualKey;
                if (styleChanged)
                {
                    overviewRowVisualKey[i] = visualKey;
                    Color baseRowCol = GetOverviewRowColor(entry);
                    if (!selected && i % 2 == 1)
                    {
                        baseRowCol = new Color(baseRowCol.r + 0.015f, baseRowCol.g + 0.022f, baseRowCol.b + 0.03f, baseRowCol.a);
                    }
                    background.color = selected
                        ? (locked ? new Color(0.08f, 0.36f, 0.24f, 0.98f) : new Color(0.10f, 0.28f, 0.42f, 0.98f))
                        : baseRowCol;

                    Color rowBorderCol = selected
                        ? (locked ? new Color(0.28f, 0.92f, 0.54f, 0.95f) : MenuTheme.AccentFrameOutline)
                        : new Color(0.14f, 0.28f, 0.40f, 0.55f);
                    MenuTheme.EnsureBorder(background.gameObject, rowBorderCol, selected ? 1.25f : 0.85f);

                    if (overviewRows[i].RootText != null)
                    {
                        MenuTheme.ApplyTextStyle(overviewRows[i].RootText);
                    }
                }

                if (overviewRows[i].LockButtonRect != null)
                {
                    bool showLockButton = entry.Kind == OverviewRowKind.Enemy || entry.Kind == OverviewRowKind.Base;
                    overviewRows[i].LockButtonRect.gameObject.SetActive(showLockButton);
                    if (showLockButton)
                    {
                        Image lockBackground = overviewRows[i].LockButtonRect.GetComponent<Image>();
                        if (lockBackground != null)
                        {
                            lockBackground.color = locked
                                ? new Color(0.1f, 0.46f, 0.22f, 1f)
                                : new Color(0.1f, 0.16f, 0.22f, 0.96f);
                        }

                        Transform lockIconTf = overviewRows[i].LockButtonRect.Find("LockIcon");
                        Image lockIconImg = lockIconTf != null ? lockIconTf.GetComponent<Image>() : null;
                        if (lockIconImg == null)
                        {
                            GameObject iconGo = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
                            iconGo.transform.SetParent(overviewRows[i].LockButtonRect, false);
                            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                            iconRt.anchorMin = Vector2.zero;
                            iconRt.anchorMax = Vector2.one;
                            iconRt.offsetMin = new Vector2(4f, 4f);
                            iconRt.offsetMax = new Vector2(-4f, -4f);
                            lockIconImg = iconGo.GetComponent<Image>();
                            lockIconImg.preserveAspect = true;
                            lockIconImg.raycastTarget = false;
                        }
                        lockIconImg.sprite = GetLockIconSprite(locked);
                        lockIconImg.color = locked ? new Color(0.82f, 1f, 0.84f, 1f) : new Color(0.68f, 0.80f, 0.92f, 0.9f);

                        if (overviewRows[i].LockButtonText != null)
                        {
                            overviewRows[i].LockButtonText.gameObject.SetActive(false);
                        }
                    }
                }
            }

            if (overviewRows[i].RootText != null)
            {
                overviewRows[i].RootText.color = GetOverviewRowTextColor(entry, selected);
            }
        }

    }

    private static int CompareOverviewEntries(OverviewRowEntry left, OverviewRowEntry right)
    {
        int leftPriority = GetOverviewKindPriority(left.Kind);
        int rightPriority = GetOverviewKindPriority(right.Kind);
        if (leftPriority != rightPriority)
        {
            return leftPriority.CompareTo(rightPriority);
        }

        return left.Distance.CompareTo(right.Distance);
    }

    private static int GetOverviewKindPriority(OverviewRowKind kind)
    {
        switch (kind)
        {
            case OverviewRowKind.AlliedBase:
                return 0;
            case OverviewRowKind.Base:
                return 1;
            case OverviewRowKind.Portal:
                return 2;
            case OverviewRowKind.Enemy:
                return 3;
            default:
                return 4;
        }
    }

    private static string GetOverviewTypeLabel(OverviewRowEntry entry)
    {
        OverviewRowKind kind = entry != null ? entry.Kind : OverviewRowKind.Empty;
        if (kind == OverviewRowKind.Enemy && entry.Enemy != null)
        {
            if (entry.Enemy.IsElite && entry.Enemy.IsKamikazeVariant)
            {
                return "ELITE-K";
            }
            if (entry.Enemy.IsKamikazeVariant)
            {
                return "KAMIKAZE";
            }
            bool ru = GameSettingsService.IsRussian;
            if (entry.Enemy.IsKamikaze)
            {
                return ru ? "КАМИК." : "KAMIKAZE";
            }
            return entry.Enemy.IsElite ? (ru ? "ЭЛИТА" : "ELITE") : (ru ? "ВРАГ" : "ENEMY");
        }

        bool isRu = GameSettingsService.IsRussian;
        switch (kind)
        {
            case OverviewRowKind.AlliedBase:
                return isRu ? "СОЮЗ" : "ALLY";
            case OverviewRowKind.Base:
                return isRu ? "БАЗА" : "BASE";
            case OverviewRowKind.Portal:
                return isRu ? "ПОРТАЛ" : "PORTAL";
            case OverviewRowKind.Enemy:
                return isRu ? "ВРАГ" : "ENEMY";
            default:
                return string.Empty;
        }
    }

    private static string GetCompactOverviewDisplayName(OverviewRowEntry entry)
    {
        if (entry == null || string.IsNullOrWhiteSpace(entry.DisplayName))
        {
            return string.Empty;
        }

        if (entry.Kind == OverviewRowKind.Enemy)
        {
            bool isRu = GameSettingsService.IsRussian;
            string raw = entry.DisplayName;
            if (raw.StartsWith("E", StringComparison.OrdinalIgnoreCase) && raw.Length <= 4)
            {
                string[] ruNames = { "Корсар", "Перехватчик", "Рейдер", "Фрегат", "Охотник" };
                string[] enNames = { "Corsair", "Interceptor", "Raider", "Frigate", "Hunter" };
                int idx = Mathf.Abs(entry.Enemy != null ? entry.Enemy.GetHashCode() : raw.GetHashCode()) % ruNames.Length;
                raw = isRu ? ruNames[idx] : enNames[idx];
            }
            return entry.Enemy != null && entry.Enemy.IsElite ? (isRu ? "ЭЛИТА " : "ELITE ") + raw : raw;
        }

        if (entry.Kind == OverviewRowKind.Base && entry.DisplayName.IndexOf("PirateLair", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return GameSettingsService.IsRussian ? "Пиратский форт" : "Pirate Fort";
        }

        string compactName = entry.DisplayName;
        int prefabIndex = compactName.IndexOf("_Prefab", StringComparison.Ordinal);
        if (prefabIndex >= 0)
        {
            compactName = compactName.Substring(0, prefabIndex);
        }

        int sectorIndex = compactName.IndexOf("_Sector", StringComparison.Ordinal);
        if (sectorIndex >= 0)
        {
            compactName = compactName.Substring(0, sectorIndex);
        }

        compactName = compactName.Replace("_", string.Empty);
        if (entry.Kind == OverviewRowKind.AlliedBase && compactName.EndsWith("Base", StringComparison.Ordinal))
        {
            compactName = compactName.Substring(0, compactName.Length - 4);
        }

        if (compactName.Length > 12)
        {
            compactName = compactName.Substring(0, 11) + "...";
        }

        return compactName;
    }

    private static Color GetOverviewRowColor(OverviewRowEntry entry)
    {
        OverviewRowKind kind = entry != null ? entry.Kind : OverviewRowKind.Empty;
        if (kind == OverviewRowKind.Enemy && entry.Enemy != null && entry.Enemy.IsElite)
        {
            return new Color(0.28f, 0.18f, 0.05f, 0.98f);
        }

        switch (kind)
        {
            case OverviewRowKind.AlliedBase:
                return new Color(0.06f, 0.16f, 0.24f, 0.96f);
            case OverviewRowKind.Base:
                return new Color(0.17f, 0.1f, 0.08f, 0.96f);
            case OverviewRowKind.Portal:
                return new Color(0.06f, 0.15f, 0.16f, 0.96f);
            case OverviewRowKind.Enemy:
                return new Color(0.16f, 0.08f, 0.08f, 0.96f);
            default:
                return new Color(0.06f, 0.11f, 0.16f, 0.95f);
        }
    }

    private static Color GetOverviewRowTextColor(OverviewRowEntry entry, bool selected)
    {
        if (selected)
        {
            return new Color(0.97f, 0.99f, 1f, 1f);
        }

        OverviewRowKind kind = entry != null ? entry.Kind : OverviewRowKind.Empty;
        if (kind == OverviewRowKind.Enemy && entry.Enemy != null && entry.Enemy.IsElite)
        {
            return new Color(1f, 0.83f, 0.34f, 1f);
        }

        switch (kind)
        {
            case OverviewRowKind.AlliedBase:
                return new Color(0.62f, 0.85f, 1f, 1f);
            case OverviewRowKind.Base:
                return new Color(1f, 0.78f, 0.54f, 1f);
            case OverviewRowKind.Portal:
                return new Color(0.58f, 1f, 0.84f, 1f);
            case OverviewRowKind.Enemy:
                return new Color(1f, 0.74f, 0.74f, 1f);
            default:
                return new Color(0.85f, 0.92f, 1f, 1f);
        }
    }

    private void EnsureOverviewRowCount(int count)
    {
        if (overviewRowsRoot == null || count <= overviewRows.Count)
        {
            return;
        }

        for (int i = overviewRows.Count; i < count; i++)
        {
            overviewRows.Add(CreateOverviewRow(overviewRowsRoot, i));
        }
    }

    private void BindOverviewRowViews(Transform rowsRoot)
    {
        overviewRows.Clear();
        overviewRowsRoot = rowsRoot != null ? rowsRoot.GetComponent<RectTransform>() : null;
        if (rowsRoot == null)
        {
            return;
        }

        List<Transform> rowTransforms = new List<Transform>();
        CollectOverviewRows(rowsRoot, rowTransforms);
        rowTransforms.Sort(CompareOverviewRowTransforms);

        for (int i = 0; i < rowTransforms.Count; i++)
        {
            Transform rowTransform = rowTransforms[i];
            if (rowTransform == null)
            {
                continue;
            }

            RectTransform rowRect = rowTransform.GetComponent<RectTransform>();
            if (rowRect == null)
            {
                continue;
            }

            EnsureOverviewRowLayout(rowTransform);
            RectTransform lockButtonRect = EnsureOverviewLockButton(rowTransform);
            AdjustOverviewBarPosition(FindIndexedFill(rowTransform, "BarBg", 0), 2f);
            AdjustOverviewBarPosition(FindIndexedFill(rowTransform, "BarBg", 1), 2f);
            AdjustOverviewBarPosition(FindIndexedFill(rowTransform, "BarBg", 2), 2f);
            TMP_Text rowTxt = FindText(rowTransform, "RowText");
            if (rowTxt != null)
            {
                rowTxt.enableAutoSizing = true;
                rowTxt.fontSizeMin = 9.5f;
                rowTxt.fontSizeMax = 12f;
                rowTxt.overflowMode = TextOverflowModes.Ellipsis;
                SetAnchoredRect(rowTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(38f, -4f), new Vector2(-8f, -18f));
            }
            OverviewRowView overviewRow = new OverviewRowView
            {
                RootTransform = rowRect,
                RootText = rowTxt,
                ShieldFill = FindIndexedFill(rowTransform, "BarBg", 0),
                ArmorFill = FindIndexedFill(rowTransform, "BarBg", 1),
                HullFill = FindIndexedFill(rowTransform, "BarBg", 2),
                LockButtonRect = lockButtonRect,
                LockButtonText = FindText(lockButtonRect, "Label")
            };
            overviewRows.Add(overviewRow);
            BindOverviewNavigationTrigger(rowTransform, overviewRow);
        }
    }

    private void BindOverviewNavigationTrigger(Transform rowTransform, OverviewRowView row)
    {
        if (rowTransform == null || row == null)
        {
            return;
        }

        EventTrigger trigger = rowTransform.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = rowTransform.gameObject.AddComponent<EventTrigger>();
        }

        EventTrigger.Entry clickEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
        clickEntry.callback.AddListener(eventData =>
        {
            if (row.Kind != OverviewRowKind.AlliedBase && row.Kind != OverviewRowKind.Portal)
            {
                return;
            }

            PointerEventData pointerEvent = eventData as PointerEventData;
            if (pointerEvent != null && sceneController != null)
            {
                sceneController.HandleOverviewPointerClick(pointerEvent.position, pointerEvent.clickCount >= 2);
            }
        });
        trigger.triggers.Add(clickEntry);
    }

    private static void CollectOverviewRows(Transform root, List<Transform> results)
    {
        if (root == null || results == null)
        {
            return;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child == null)
            {
                continue;
            }

            if (child.name.StartsWith("EnemyRow_", StringComparison.Ordinal))
            {
                results.Add(child);
            }

            CollectOverviewRows(child, results);
        }
    }

    private static int CompareOverviewRowTransforms(Transform left, Transform right)
    {
        return ExtractOverviewRowIndex(left).CompareTo(ExtractOverviewRowIndex(right));
    }

    private static int ExtractOverviewRowIndex(Transform rowTransform)
    {
        if (rowTransform == null || string.IsNullOrWhiteSpace(rowTransform.name))
        {
            return int.MaxValue;
        }

        const string prefix = "EnemyRow_";
        if (!rowTransform.name.StartsWith(prefix, StringComparison.Ordinal))
        {
            return int.MaxValue;
        }

        string suffix = rowTransform.name.Substring(prefix.Length);
        return int.TryParse(suffix, out int index) ? index : int.MaxValue;
    }

    private void EnsureOverviewScrollBinding(Transform panel)
    {
        overviewScrollRect = panel != null ? panel.GetComponentInChildren<ScrollRect>(true) : null;
        Transform rowsTransform = FindDescendant(panel, "EnemyRows");
        if (rowsTransform == null)
        {
            return;
        }

        RectTransform rowsRect = rowsTransform.GetComponent<RectTransform>();
        if (rowsRect == null)
        {
            return;
        }

        RectTransform viewport = FindDescendant(panel, "EnemyViewport") as RectTransform;
        if (overviewScrollRect == null)
        {
            if (viewport == null)
            {
                viewport = new GameObject("EnemyViewport", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
                viewport.SetParent(panel, false);
                viewport.anchorMin = rowsRect.anchorMin;
                viewport.anchorMax = rowsRect.anchorMax;
                viewport.pivot = rowsRect.pivot;
                viewport.sizeDelta = rowsRect.sizeDelta;
                viewport.anchoredPosition = rowsRect.anchoredPosition;

                Image createdViewportImage = viewport.GetComponent<Image>();
                createdViewportImage.color = new Color(0f, 0f, 0f, 0.01f);
                Mask viewportMask = viewport.GetComponent<Mask>();
                viewportMask.showMaskGraphic = false;
            }

            rowsRect.SetParent(viewport, false);
            rowsRect.anchorMin = new Vector2(0f, 1f);
            rowsRect.anchorMax = new Vector2(1f, 1f);
            rowsRect.pivot = new Vector2(0.5f, 1f);
            rowsRect.anchoredPosition = Vector2.zero;
            rowsRect.sizeDelta = new Vector2(0f, rowsRect.sizeDelta.y);

            overviewScrollRect = panel.gameObject.GetComponent<ScrollRect>();
            if (overviewScrollRect == null)
            {
                overviewScrollRect = panel.gameObject.AddComponent<ScrollRect>();
            }

        }

        if (overviewScrollRect != null)
        {
            overviewScrollRect.horizontal = false;
            overviewScrollRect.vertical = true;
            overviewScrollRect.viewport = viewport;
            overviewScrollRect.content = rowsRect;
            overviewScrollRect.movementType = ScrollRect.MovementType.Clamped;
            overviewScrollRect.inertia = true;
            overviewScrollRect.decelerationRate = 0.135f;
            overviewScrollRect.scrollSensitivity = 34f;
        EnsureOverviewEventsSection(panel.transform, viewport);
        }

        Image viewportImage = viewport.GetComponent<Image>();
        if (viewportImage != null)
        {
            viewportImage.raycastTarget = true;
        }

        EnsureOverviewRowsContentLayout(rowsRect);
        EnsureOverviewEventsSection(panel, viewport);
    }

    private void EnsureOverviewEventsSection(Transform panel, RectTransform viewport)
    {
        if (panel == null) return;

        Transform existing = panel.Find("OverviewEventsBox");
        if (existing == null)
        {
            RectTransform evRect = MenuTheme.CreateFrame(
                panel,
                "OverviewEventsBox",
                new Color(0.12f, 0.09f, 0.03f, 0.94f),
                new Color(1f, 0.74f, 0.18f, 0.9f),
                null);
            evRect.anchorMin = new Vector2(0f, 1f);
            evRect.anchorMax = new Vector2(1f, 1f);
            evRect.pivot = new Vector2(0.5f, 1f);
            evRect.sizeDelta = new Vector2(-18f, 64f);
            evRect.anchoredPosition = new Vector2(0f, -174f);
            overviewEventsBox = evRect;

            overviewEventsHeaderText = MenuTheme.CreateText(
                "Header",
                evRect,
                GameSettingsService.IsRussian ? "СОБЫТИЯ СЕКТОРА" : "SECTOR EVENTS",
                11,
                FontStyles.Bold,
                new Color(1f, 0.78f, 0.24f, 1f));
            MenuTheme.SetAnchoredRect(overviewEventsHeaderText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -20f), new Vector2(-8f, -3f));

            overviewEventsBodyText = MenuTheme.CreateText(
                "Body",
                evRect,
                GameSettingsService.IsRussian ? "Особых активных задач сейчас нет." : "No active sector event right now.",
                11,
                FontStyles.Normal,
                new Color(0.95f, 0.90f, 0.74f, 0.96f));
            overviewEventsBodyText.textWrappingMode = TextWrappingModes.Normal;
            overviewEventsBodyText.overflowMode = TextOverflowModes.Ellipsis;
            MenuTheme.SetAnchoredRect(overviewEventsBodyText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(36f, 4f), new Vector2(-8f, -21f));

            // Priority lock button identical to Overview target rows (toggles autopilot priority on the active event!)
            GameObject lockGo = new GameObject("EventLockButton", typeof(RectTransform), typeof(Image), typeof(Button));
            lockGo.transform.SetParent(evRect, false);
            RectTransform lockRt = lockGo.GetComponent<RectTransform>();
            lockRt.anchorMin = new Vector2(0f, 0.5f);
            lockRt.anchorMax = new Vector2(0f, 0.5f);
            lockRt.pivot = new Vector2(0f, 0.5f);
            lockRt.sizeDelta = new Vector2(24f, 24f);
            lockRt.anchoredPosition = new Vector2(6f, -6f);
            Image lbg = lockGo.GetComponent<Image>();
            lbg.color = new Color(0.12f, 0.16f, 0.22f, 0.95f);
            overviewEventLockButton = lockGo.GetComponent<Button>();
            overviewEventLockButton.onClick.AddListener(() =>
            {
                SpaceCombatSceneController sc = FindAnyObjectByType<SpaceCombatSceneController>();
                sc?.ToggleEventPriorityLock();
            });
            GameObject iconGo = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(lockGo.transform, false);
            MenuTheme.Stretch(iconGo.GetComponent<RectTransform>(), new Vector2(3f, 3f), new Vector2(-3f, -3f));
            overviewEventLockIcon = iconGo.GetComponent<Image>();
            overviewEventLockIcon.sprite = GetLockIconSprite(false);
            overviewEventLockIcon.preserveAspect = true;
            overviewEventLockIcon.raycastTarget = false;
        }
        else
        {
            overviewEventsBox = existing as RectTransform;
            overviewEventsHeaderText = FindText(existing, "Header");
            overviewEventsBodyText = FindText(existing, "Body");
            Transform lb = existing.Find("EventLockButton");
            overviewEventLockButton = lb != null ? lb.GetComponent<Button>() : null;
            overviewEventLockIcon = lb != null ? lb.Find("LockIcon")?.GetComponent<Image>() : null;
        }

        // Shift EnemyHeader + EnemyViewport down cleanly below the highlighted Events block and stretch down to ScrapBadge
        if (enemyHeaderText != null)
        {
            RectTransform hRt = enemyHeaderText.rectTransform;
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.sizeDelta = new Vector2(-20f, 20f);
            hRt.anchoredPosition = new Vector2(0f, -246f);
        }

        if (viewport != null)
        {
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.offsetMin = new Vector2(9f, 44f);
            viewport.offsetMax = new Vector2(-9f, -268f);

            Mask oldMask = viewport.GetComponent<Mask>();
            if (oldMask != null) oldMask.enabled = false;
            if (viewport.GetComponent<RectMask2D>() == null)
            {
                viewport.gameObject.AddComponent<RectMask2D>();
            }
            Image vpImg = viewport.GetComponent<Image>();
            if (vpImg != null)
            {
                vpImg.color = new Color(0f, 0f, 0f, 0.01f);
                vpImg.raycastTarget = true;
            }
        }
    }

    private void EnsureOverviewRowsContentLayout(RectTransform rowsRect)
    {
        if (rowsRect == null)
        {
            return;
        }

        VerticalLayoutGroup verticalLayout = rowsRect.GetComponent<VerticalLayoutGroup>();
        if (verticalLayout == null)
        {
            verticalLayout = rowsRect.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        verticalLayout.padding = new RectOffset(0, 0, 0, 0);
        verticalLayout.spacing = 4f;
        verticalLayout.childAlignment = TextAnchor.UpperLeft;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = false;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = false;

        ContentSizeFitter fitter = rowsRect.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = rowsRect.gameObject.AddComponent<ContentSizeFitter>();
        }

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static void EnsureOverviewRowLayout(Transform rowTransform)
    {
        if (rowTransform == null)
        {
            return;
        }

        LayoutElement layout = rowTransform.GetComponent<LayoutElement>();
        if (layout == null)
        {
            layout = rowTransform.gameObject.AddComponent<LayoutElement>();
        }

        layout.preferredHeight = 44f;
        layout.minHeight = 44f;
        layout.flexibleHeight = 0f;
    }

    private RectTransform EnsureOverviewLockButton(Transform rowTransform)
    {
        RectTransform existing = FindRect(rowTransform, "LockButton");
        if (existing != null)
        {
            existing.anchorMin = new Vector2(0f, 0.5f);
            existing.anchorMax = new Vector2(0f, 0.5f);
            existing.pivot = new Vector2(0f, 0.5f);
            existing.sizeDelta = new Vector2(26f, 26f);
            existing.anchoredPosition = new Vector2(6f, 0f);
            return existing;
        }

        Image lockButton = CreateImage("LockButton", rowTransform, new Color(0.1f, 0.16f, 0.22f, 0.96f));
        RectTransform lockRect = lockButton.rectTransform;
        lockRect.anchorMin = new Vector2(0f, 0.5f);
        lockRect.anchorMax = new Vector2(0f, 0.5f);
        lockRect.pivot = new Vector2(0f, 0.5f);
        lockRect.sizeDelta = new Vector2(26f, 26f);
        lockRect.anchoredPosition = new Vector2(6f, 0f);
        AddOutline(lockButton.gameObject, new Color(0.16f, 0.3f, 0.42f, 1f));

        TMP_Text lockText = CreateText("Label", lockButton.transform, "TAG", 10, FontStyle.Bold, new Color(0.74f, 0.86f, 1f, 1f));
        lockText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(lockText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return lockRect;
    }

    private void UpdateStatus(CombatHudContext context)
    {
        if (statusText == null)
        {
            return;
        }

        string nextStatus = !context.GameStarted
            ? Localize("status_menu")
            : context.GameOver
                ? Localize("status_gameover")
                : context.LevelUpPending
                    ? Localize("status_levelup")
                    : context.UseVirtualJoystick ? Localize("status_play_mobile") : Localize("status_play_desktop");
        SetTextIfChanged(statusText, nextStatus);
    }

    private void BindOverviewPanel(Transform uiRoot)
    {
        Transform panel = uiRoot.Find("OverviewPanel");
        if (panel == null)
        {
            return;
        }

        overviewPanelRect = panel.GetComponent<RectTransform>();
        overviewTitleText = FindText(panel, "Title");
        Transform target = panel.Find("TargetPanel");
        targetPanel = FindImage(panel, "TargetPanel");
        targetNameText = FindText(target, "TargetName");
        targetDistanceText = FindText(target, "TargetDistance");
        targetShieldFill = FindIndexedFill(target, "BarBackground", 0);
        targetArmorFill = FindIndexedFill(target, "BarBackground", 1);
        if (targetArmorFill != null) targetArmorFill.color = new Color(0.84f, 0.56f, 0.08f, 1f);
        targetHullFill = FindIndexedFill(target, "BarBackground", 2);
        targetShieldValueText = FindIndexedText(target, "Value", 0);
        targetArmorValueText = FindIndexedText(target, "Value", 1);
        targetHullValueText = FindIndexedText(target, "Value", 2);
        enemyHeaderText = FindText(panel, "EnemyHeader");
        capacitorText = FindText(panel, "CapText");
        targetDisplayText = FindText(panel, "TargetDisplay");
        shipText = FindText(panel, "ShipText");
        scrapText = FindText(panel, "ScrapText");
        objectiveText = FindText(panel, "ObjectiveText");
        levelText = FindText(panel, "LevelText");
        experienceText = FindText(panel, "ExperienceText");

        Transform rowsRoot = FindDescendant(panel, "EnemyRows");
        BindOverviewRowViews(rowsRoot);
        EnsureOverviewScrollBinding(panel);
        ApplyOverviewStyleAndToggle(uiRoot, panel);
    }

    private void ApplyOverviewStyleAndToggle(Transform uiRoot, Transform panel)
    {
        if (panel == null)
        {
            return;
        }

        Image panelBg = panel.GetComponent<Image>();
        if (panelBg != null)
        {
            panelBg.color = MenuTheme.WindowBg;
        }
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.WindowOutline, 1.4f);

        if (scrapText != null)
        {
            Transform badgeTf = panel.Find("ScrapBadge");
            if (badgeTf == null)
            {
                RectTransform badgeRt = MenuTheme.CreateFrame(panel, "ScrapBadge", new Color(0.07f, 0.10f, 0.14f, 0.96f), MenuTheme.GoldAccentColor);
                MenuTheme.SetAnchoredRect(badgeRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(8f, 8f), new Vector2(-8f, 36f));

                Sprite scrapIcon = ScrapVisualConfig.GetIconSprite();
                if (scrapIcon != null)
                {
                    Image iconImg = MenuTheme.CreateImage("ScrapIcon", badgeRt, Color.white);
                    iconImg.sprite = scrapIcon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    MenuTheme.SetAnchoredRect(iconImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, -10f), new Vector2(26f, 10f));
                }

                scrapText.transform.SetParent(badgeRt, false);
                MenuTheme.Stretch(scrapText.rectTransform, new Vector2(scrapIcon != null ? 28f : 10f, 2f), new Vector2(-8f, -2f));
                badgeTf = badgeRt;
            }
            scrapText.alignment = TextAlignmentOptions.Center;
            scrapText.fontSize = 14f;
            scrapText.color = MenuTheme.GoldAccentColor;
            MenuTheme.ApplyTextStyle(scrapText);
        }

        if (targetPanel != null)
        {
            targetPanel.color = MenuTheme.PrimaryFrameBg;
            MenuTheme.EnsureBorder(targetPanel.gameObject, MenuTheme.AccentFrameOutline, 1.3f);
        }

        TMP_Text[] overviewTexts = panel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < overviewTexts.Length; i++)
        {
            if (overviewTexts[i] != null)
            {
                bool isHeader = overviewTexts[i].fontSize >= 16f && (overviewTexts[i].fontStyle & FontStyles.Bold) != 0;
                MenuTheme.ApplyTextStyle(overviewTexts[i], isHeader);
            }
        }

        EnsureOverviewToggleButtons(uiRoot, panel);
        EnsureOverviewFilterTabs(panel);
    }

    private void EnsureOverviewFilterTabs(Transform panel)
    {
        if (panel == null)
        {
            return;
        }

        Transform tabsRoot = panel.Find("OverviewTabs");
        if (tabsRoot == null)
        {
            GameObject tabsGo = new GameObject("OverviewTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabsGo.transform.SetParent(panel, false);
            RectTransform tabsRect = tabsGo.GetComponent<RectTransform>();
            tabsRect.anchorMin = new Vector2(1f, 1f);
            tabsRect.anchorMax = new Vector2(1f, 1f);
            tabsRect.pivot = new Vector2(1f, 1f);
            tabsRect.sizeDelta = new Vector2(142f, 22f);
            tabsRect.anchoredPosition = new Vector2(-42f, -9f);

            HorizontalLayoutGroup hlg = tabsGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 3f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            bool isRu = GameSettingsService.IsRussian;
            string[] names = { isRu ? "ВСЕ" : "ALL", isRu ? "ВРАГ" : "HOST", isRu ? "СОЮЗ" : "ALLY" };
            for (int i = 0; i < 3; i++)
            {
                int capturedMode = i;
                GameObject btnGo = new GameObject("Tab_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(tabsGo.transform, false);
                Image img = btnGo.GetComponent<Image>();
                img.color = MenuTheme.ButtonBg;
                Button btn = btnGo.GetComponent<Button>();
                MenuTheme.ConfigureButtonStyle(btn, img);
                MenuTheme.EnsureButtonAnimator(btnGo);
                btn.onClick.AddListener(() => SetOverviewFilter((OverviewFilterMode)capturedMode));

                TMP_Text lbl = MenuTheme.CreateText("Label", btnGo.transform, names[i], 10, FontStyles.Bold, MenuTheme.BodyTextColor);
                lbl.alignment = TextAlignmentOptions.Center;
                MenuTheme.Stretch(lbl.rectTransform);

                overviewFilterButtons[i] = btn;
                overviewFilterImages[i] = img;
                overviewFilterLabels[i] = lbl;
            }
        }

        RefreshOverviewFilterTabsVisual();
    }

    private void SetOverviewFilter(OverviewFilterMode mode)
    {
        overviewFilterMode = mode;
        RefreshOverviewFilterTabsVisual();
    }

    private void RefreshOverviewFilterTabsVisual()
    {
        for (int i = 0; i < 3; i++)
        {
            bool active = (int)overviewFilterMode == i;
            if (overviewFilterImages[i] != null)
            {
                overviewFilterImages[i].color = active ? MenuTheme.ButtonActiveBg : MenuTheme.ButtonBg;
                MenuTheme.EnsureBorder(overviewFilterImages[i].gameObject, active ? MenuTheme.AccentFrameOutline : MenuTheme.StatsFrameOutline, 1.0f);
            }
            if (overviewFilterLabels[i] != null)
            {
                overviewFilterLabels[i].color = active ? Color.white : MenuTheme.MutedTextColor;
            }
        }
    }

    private void EnsureOverviewToggleButtons(Transform uiRoot, Transform panel)
    {
        if (panel != null && overviewCollapseButton == null)
        {
            Transform existingCollapse = panel.Find("OverviewCollapseBtn");
            if (existingCollapse != null)
            {
                overviewCollapseButton = existingCollapse.GetComponent<Button>();
            }
            else
            {
                UiButtonView collapseView = MenuTheme.CreateButton(
                    panel,
                    "OverviewCollapseBtn",
                    "-",
                    new Vector2(1f, 1f),
                    new Vector2(-20f, -20f),
                    new Vector2(28f, 22f),
                    MenuTheme.GetOrCreateSquareSprite(squareSprite),
                    false,
                    14);
                overviewCollapseButton = collapseView.Rect.GetComponent<Button>();
            }

            if (overviewCollapseButton != null)
            {
                overviewCollapseButton.onClick.RemoveAllListeners();
                overviewCollapseButton.onClick.AddListener(ToggleOverviewVisibility);
            }
        }

        if (uiRoot != null && overviewRestoreButton == null)
        {
            string restoreCaption = GameSettingsService.IsRussian ? "ОБЗОР +" : "OVERVIEW +";
            Transform existingRestore = uiRoot.Find("OverviewRestoreButton");
            if (existingRestore != null)
            {
                overviewRestoreButton = existingRestore.GetComponent<Button>();
                overviewRestoreLabel = existingRestore.Find("Label")?.GetComponent<TMP_Text>();
            }
            else
            {
                UiButtonView restoreView = MenuTheme.CreateButton(
                    uiRoot,
                    "OverviewRestoreButton",
                    restoreCaption,
                    new Vector2(1f, 1f),
                    new Vector2(-62f, -22f),
                    new Vector2(104f, 28f),
                    MenuTheme.GetOrCreateSquareSprite(squareSprite),
                    false,
                    12);
                overviewRestoreButton = restoreView.Rect.GetComponent<Button>();
                overviewRestoreLabel = restoreView.Label;
            }

            if (overviewRestoreLabel != null)
            {
                overviewRestoreLabel.text = restoreCaption;
            }
            if (overviewRestoreButton != null)
            {
                overviewRestoreButton.onClick.RemoveAllListeners();
                overviewRestoreButton.onClick.AddListener(ToggleOverviewVisibility);
                overviewRestoreButton.gameObject.SetActive(overviewHidden);
            }
        }
    }

    public void ToggleOverviewVisibility()
    {
        overviewHidden = !overviewHidden;
        if (overviewPanelRect != null)
        {
            overviewPanelRect.gameObject.SetActive(!overviewHidden);
        }
        if (overviewRestoreButton != null)
        {
            overviewRestoreButton.gameObject.SetActive(overviewHidden);
            if (overviewHidden)
            {
                overviewRestoreButton.transform.SetAsLastSibling();
            }
        }
    }

    private void BindPlayerStatusPanel(Transform uiRoot)
    {
        Transform panel = uiRoot.Find("PlayerStatus");
        if (panel == null)
        {
            return;
        }

        playerStatusTitleText = FindText(panel, "Label");
        playerShieldFill = FindImage(panel, "ShieldBg/ShieldFill");
        playerArmorFill = FindImage(panel, "ArmorBg/ArmorFill");
        playerHullFill = FindImage(panel, "HullBg/HullFill");
        playerExperienceFill = FindImage(panel, "XPBg/XPFill");
        playerShieldValueText = FindText(panel, "ShieldBg/Value");
        playerArmorValueText = FindText(panel, "ArmorBg/Value");
        playerHullValueText = FindText(panel, "HullBg/Value");
        playerExperienceValueText = FindText(panel, "XPBg/Value");
        playerLevelBadgeText = FindText(panel, "LevelBadge");
        capacitorFill = FindImage(panel, "CapacitorFill");
        capacitorValueText = FindText(panel, "CapValue");
        ApplyBottomPlayerStatusLayout(panel);
    }

    private void ApplyBottomPlayerStatusLayout(Transform panel)
    {
        if (panel == null)
        {
            return;
        }

        bool isRu = GameSettingsService.IsRussian;
        RectTransform rect = panel as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(342f, 148f);
            rect.anchoredPosition = new Vector2(-224f, 14f);
        }

        Image panelBg = panel.GetComponent<Image>();
        if (panelBg != null)
        {
            panelBg.color = MenuTheme.WindowBg;
        }
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.PrimaryFrameOutline, 1.4f);

        if (playerStatusTitleText != null)
        {
            playerStatusTitleText.text = isRu ? "СОСТОЯНИЕ КОРАБЛЯ" : "SHIP STATUS";
            playerStatusTitleText.fontSize = 14f;
            playerStatusTitleText.color = MenuTheme.TitleColor;
            MenuTheme.SetAnchoredRect(playerStatusTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -8f), new Vector2(-80f, -26f));
        }

        if (playerLevelBadgeText != null)
        {
            playerLevelBadgeText.fontSize = 12.5f;
            playerLevelBadgeText.color = MenuTheme.GoldAccentColor;
            MenuTheme.SetAnchoredRect(playerLevelBadgeText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-86f, -8f), new Vector2(-12f, -26f));
        }

        playerStatusBarMaxWidth = 176f;
        if (playerArmorFill != null) playerArmorFill.color = new Color(0.84f, 0.56f, 0.08f, 1f);
        if (targetArmorFill != null) targetArmorFill.color = new Color(0.84f, 0.56f, 0.08f, 1f);
        ConfigureStatusBarRow(panel, "ShieldLabel", "ShieldBg", isRu ? "Щит" : "Shield", -38f, playerShieldFill, ref shieldBarState);
        ConfigureStatusBarRow(panel, "ArmorLabel", "ArmorBg", isRu ? "Броня" : "Armor", -64f, playerArmorFill, ref armorBarState);
        ConfigureStatusBarRow(panel, "HullLabel", "HullBg", isRu ? "Корпус" : "Hull", -90f, playerHullFill, ref hullBarState);
        ConfigureSimpleBarRow(panel, "XPLabel", "XPBg", isRu ? "Опыт" : "XP", -116f);

        // Правая колонка: вертикальный индикатор энергии (рамка-фон + заполнение)
        Transform capBgTf = panel.Find("CapBg");
        if (capBgTf == null)
        {
            Image capBg = MenuTheme.CreateImage("CapBg", panel, new Color(0.06f, 0.11f, 0.16f, 0.95f), squareSprite);
            capBg.raycastTarget = false;
            capBgTf = capBg.transform;
        }
        if (capBgTf is RectTransform capBgRect)
        {
            capBgRect.anchorMin = new Vector2(1f, 0f);
            capBgRect.anchorMax = new Vector2(1f, 0f);
            capBgRect.pivot = new Vector2(0.5f, 0.5f);
            capBgRect.sizeDelta = new Vector2(64f, 64f);
            capBgRect.anchoredPosition = new Vector2(-46f, 60f);
            Image bgImg = capBgTf.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = GetOrCreateRingSprite();
                bgImg.color = new Color(0.06f, 0.11f, 0.16f, 0.92f);
            }
            Outline oldBgOut = capBgTf.GetComponent<Outline>();
            if (oldBgOut != null) oldBgOut.enabled = false;
            Transform oldBorder = capBgTf.Find("UIRectBorder");
            if (oldBorder != null) oldBorder.gameObject.SetActive(false);
        }

        if (capacitorFill != null)
        {
            RectTransform capRect = capacitorFill.rectTransform;
            capRect.anchorMin = new Vector2(1f, 0f);
            capRect.anchorMax = new Vector2(1f, 0f);
            capRect.pivot = new Vector2(0.5f, 0f);
            capRect.sizeDelta = new Vector2(24f, 62f);
            capRect.anchoredPosition = new Vector2(-42f, 29f);
            capacitorFill.transform.SetSiblingIndex(capBgTf.GetSiblingIndex() + 1);
            capacitorFill.color = Color.clear;
            Outline oldCapOut = capacitorFill.GetComponent<Outline>();
            if (oldCapOut != null) oldCapOut.enabled = false;
            BuildCapacitorSegments(capBgTf);
        }

        if (capacitorValueText != null)
        {
            capacitorValueText.fontSize = 11f;
            capacitorValueText.color = MenuTheme.GoldAccentColor;
            capacitorValueText.alignment = TextAlignmentOptions.Center;
            MenuTheme.SetAnchoredRect(capacitorValueText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-84f, 6f), new Vector2(-4f, 24f));
        }

        Transform capLabel = panel.Find("CapLabel");
        if (capLabel != null && capLabel.GetComponent<RectTransform>() is RectTransform capLabelRect)
        {
            MenuTheme.SetAnchoredRect(capLabelRect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-84f, 96f), new Vector2(-8f, 112f));
            if (capLabel.GetComponent<TMP_Text>() is TMP_Text cl)
            {
                cl.text = isRu ? "Заряд" : "Cap";
                cl.fontSize = 11f;
                cl.color = MenuTheme.GoldAccentColor;
                cl.alignment = TextAlignmentOptions.Center;
            }
        }

        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null)
            {
                bool isHeader = texts[i].fontSize >= 14f && (texts[i].fontStyle & FontStyles.Bold) != 0;
                MenuTheme.ApplyTextStyle(texts[i], isHeader);
            }
        }

        ApplyBarValueReadability(playerShieldValueText, false);
        ApplyBarValueReadability(playerArmorValueText, true);
        ApplyBarValueReadability(playerHullValueText, false);
        ApplyBarValueReadability(playerExperienceValueText, false);
        ApplyBarValueReadability(targetShieldValueText, false);
        ApplyBarValueReadability(targetArmorValueText, true);
        ApplyBarValueReadability(targetHullValueText, false);
    }

    private static Sprite cachedSoftPillSprite;

    private static Sprite GetSoftPillSprite()
    {
        if (cachedSoftPillSprite != null) return cachedSoftPillSprite;
        const int w = 64;
        const int h = 24;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < h; y++)
        {
            float ny = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
            float vy = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((ny - 0.52f) / 0.48f));
            for (int x = 0; x < w; x++)
            {
                float nx = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                float vx = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((nx - 0.58f) / 0.42f));
                float a = vx * vy;
                tex.SetPixel(x, y, new Color(0.01f, 0.02f, 0.04f, a));
            }
        }
        tex.Apply(false, true);
        cachedSoftPillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);
        cachedSoftPillSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedSoftPillSprite;
    }

    private static void ApplyBarValueReadability(TMP_Text valueText, bool strongBackdrop)
    {
        if (valueText == null)
        {
            return;
        }

        valueText.fontSize = 11.5f;
        valueText.fontStyle = FontStyles.Bold;
        valueText.color = Color.white;
        valueText.outlineWidth = strongBackdrop ? 0.30f : 0.24f;
        valueText.outlineColor = new Color(0.02f, 0.02f, 0.04f, 1.0f);

        Shadow sh = valueText.GetComponent<Shadow>();
        if (sh == null) sh = valueText.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, strongBackdrop ? 0.96f : 0.88f);
        sh.effectDistance = new Vector2(1.1f, -1.1f);

        // Soft feathered dark pill strictly behind the digits so text never blends into bright yellow/blue bars!
        Transform parent = valueText.transform.parent;
        if (parent != null)
        {
            Transform existingBg = parent.Find("ValueSoftBg");
            Image bgImg;
            if (existingBg != null)
            {
                bgImg = existingBg.GetComponent<Image>();
            }
            else
            {
                GameObject bgGo = new GameObject("ValueSoftBg", typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(parent, false);
                bgImg = bgGo.GetComponent<Image>();
            }
            if (bgImg != null)
            {
                bgImg.sprite = GetSoftPillSprite();
                bgImg.color = new Color(0.01f, 0.02f, 0.04f, strongBackdrop ? 0.58f : 0.38f);
                bgImg.raycastTarget = false;
                RectTransform bgRt = bgImg.rectTransform;
                bgRt.anchorMin = new Vector2(0.5f, 0.5f);
                bgRt.anchorMax = new Vector2(0.5f, 0.5f);
                bgRt.pivot = new Vector2(0.5f, 0.5f);
                bgRt.anchoredPosition = Vector2.zero;
                bgRt.sizeDelta = new Vector2(strongBackdrop ? 114f : 104f, 18f);
                // Place strictly right behind valueText (and above bar fills!)
                int textIdx = valueText.transform.GetSiblingIndex();
                int bgIdx = bgRt.GetSiblingIndex();
                bgRt.SetSiblingIndex(bgIdx > textIdx ? textIdx : Mathf.Max(0, textIdx - 1));
            }
        }
    }

    private void ConfigureStatusBarRow(
        Transform panel,
        string labelName,
        string bgName,
        string localizedLabel,
        float topY,
        Image fillImage,
        ref AnimatedBarState state)
    {
        ConfigureSimpleBarRow(panel, labelName, bgName, localizedLabel, topY);
        Transform bgTf = panel.Find(bgName);
        if (bgTf == null || fillImage == null)
        {
            return;
        }

        if (state.TrailImage == null)
        {
            Transform existingTrail = bgTf.Find("DamageTrail");
            if (existingTrail != null)
            {
                state.TrailImage = existingTrail.GetComponent<Image>();
            }
            else
            {
                Image trail = MenuTheme.CreateImage("DamageTrail", bgTf, new Color(1f, 0.90f, 0.65f, 0.85f), squareSprite);
                trail.raycastTarget = false;
                RectTransform trailRect = trail.rectTransform;
                trailRect.anchorMin = new Vector2(0f, 0f);
                trailRect.anchorMax = new Vector2(0f, 1f);
                trailRect.pivot = new Vector2(0f, 0.5f);
                trailRect.sizeDelta = new Vector2(playerStatusBarMaxWidth, 0f);
                trailRect.anchoredPosition = Vector2.zero;
                trail.transform.SetSiblingIndex(0);
                state.TrailImage = trail;
            }
        }
    }

    private void ConfigureSimpleBarRow(Transform panel, string labelName, string bgName, string localizedLabel, float topY)
    {
        Transform labelTf = panel.Find(labelName);
        if (labelTf != null)
        {
            if (labelTf.GetComponent<TMP_Text>() is TMP_Text lbl)
            {
                lbl.text = localizedLabel;
                lbl.fontSize = 12.5f;
                lbl.color = MenuTheme.BodyTextColor;
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
            }
            if (labelTf.GetComponent<RectTransform>() is RectTransform lr)
            {
                MenuTheme.SetAnchoredRect(lr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, topY), new Vector2(74f, topY - 16f));
            }
        }

        Transform bgTf = panel.Find(bgName);
        if (bgTf != null && bgTf is RectTransform bgRect)
        {
            bgRect.anchorMin = new Vector2(0f, 1f);
            bgRect.anchorMax = new Vector2(0f, 1f);
            bgRect.pivot = new Vector2(0f, 1f);
            bgRect.sizeDelta = new Vector2(playerStatusBarMaxWidth, 14f);
            bgRect.anchoredPosition = new Vector2(76f, topY - 1f);
            MenuTheme.EnsureBorder(bgTf.gameObject, new Color(0.20f, 0.40f, 0.56f, 0.7f), 1f);
        }
    }

    private void BindEquipmentPanel(Transform uiRoot)
    {
        Transform authoredPanel = uiRoot.Find("EquipmentPanel");
        Transform runtimePanel = uiRoot.Find("EquipmentPanelRuntime");
        if (authoredPanel == null)
        {
            if (runtimePanel != null) runtimePanel.gameObject.SetActive(false);
            return;
        }

        authoredPanel.gameObject.SetActive(true);
        if (runtimePanel != null) runtimePanel.gameObject.SetActive(false);

        ApplyBottomEquipmentAndModulesLayout(uiRoot, authoredPanel);

        DisableDuplicateEquipmentPanels(uiRoot, authoredPanel);
        EquipmentUIController runtimeController = authoredPanel.GetComponent<EquipmentUIController>();
        if (runtimeController == null)
        {
            runtimeController = authoredPanel.gameObject.AddComponent<EquipmentUIController>();
        }
        else
        {
            runtimeController.enabled = true;
        }

        Transform weaponsRow = authoredPanel.Find("WeaponsRow");
        Transform modulesRow = authoredPanel.Find("ModulesRow");
        if (modulesRow != null)
        {
            modulesRow.gameObject.SetActive(false);
        }
        runtimeController.Configure(
            sceneController,
            slotUiPrefab,
            weaponsRow != null ? weaponsRow.GetComponent<RectTransform>() : null,
            null,
            true);
        equipmentUiController = runtimeController;
    }

    private static void ApplyBottomEquipmentAndModulesLayout(Transform uiRoot, Transform equipmentPanel)
    {
        if (equipmentPanel != null)
        {
            RectTransform eqRect = equipmentPanel.GetComponent<RectTransform>();
            if (eqRect != null)
            {
                eqRect.anchorMin = new Vector2(0.5f, 0f);
                eqRect.anchorMax = new Vector2(0.5f, 0f);
                eqRect.pivot = new Vector2(0.5f, 0f);
                eqRect.anchoredPosition = new Vector2(235f, 78f);
                eqRect.sizeDelta = new Vector2(eqRect.sizeDelta.x, 60f);
            }

            Transform weaponsRow = equipmentPanel.Find("WeaponsRow");
            if (weaponsRow != null)
            {
                if (weaponsRow is RectTransform wr)
                {
                    wr.sizeDelta = new Vector2(wr.sizeDelta.x, 48f);
                }
                HorizontalLayoutGroup hlg = weaponsRow.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.spacing = 6f;
                    hlg.padding = new RectOffset(8, 8, 4, 4);
                    hlg.childControlWidth = false;
                    hlg.childControlHeight = false;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = false;
                    hlg.childAlignment = TextAnchor.MiddleCenter;
                    hlg.reverseArrangement = false;
                }
                ContentSizeFitter wrFit = weaponsRow.GetComponent<ContentSizeFitter>();
                if (wrFit == null) wrFit = weaponsRow.gameObject.AddComponent<ContentSizeFitter>();
                wrFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                wrFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }

            // Shrink-wrap EquipmentPanel cleanly using its existing LayoutGroup (avoids conflicting Vertical+Horizontal!).
            LayoutGroup existingGroup = equipmentPanel.GetComponent<LayoutGroup>();
            if (existingGroup != null)
            {
                existingGroup.padding = new RectOffset(8, 8, 4, 4);
                existingGroup.childAlignment = TextAnchor.MiddleCenter;
            }
            if (existingGroup is HorizontalOrVerticalLayoutGroup hvGroup)
            {
                hvGroup.spacing = 4f;
                hvGroup.childControlWidth = false;
                hvGroup.childControlHeight = false;
                hvGroup.childForceExpandWidth = false;
                hvGroup.childForceExpandHeight = false;
            }

            ContentSizeFitter eqFit = equipmentPanel.GetComponent<ContentSizeFitter>();
            if (eqFit == null) eqFit = equipmentPanel.gameObject.AddComponent<ContentSizeFitter>();
            eqFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            eqFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            Image eqBg = equipmentPanel.GetComponent<Image>();
            if (eqBg != null)
            {
                eqBg.color = new Color(0.03f, 0.08f, 0.14f, 0.78f);
            }
            MenuTheme.EnsureBorder(equipmentPanel.gameObject, new Color(0.24f, 0.84f, 1f, 0.58f), 1.0f);
        }

        Transform modulePanel = uiRoot != null ? uiRoot.Find("ModulePanel") : null;
        if (modulePanel != null)
        {
            RectTransform modRect = modulePanel.GetComponent<RectTransform>();
            if (modRect != null)
            {
                modRect.anchorMin = new Vector2(0.5f, 0f);
                modRect.anchorMax = new Vector2(0.5f, 0f);
                modRect.pivot = new Vector2(0.5f, 0f);
                modRect.anchoredPosition = new Vector2(235f, 14f);
            }

            Image modBg = modulePanel.GetComponent<Image>();
            if (modBg != null)
            {
                modBg.color = MenuTheme.WindowBg;
                MenuTheme.EnsureBorder(modulePanel.gameObject, MenuTheme.PrimaryFrameOutline, 1.3f);
            }

            TMP_Text[] modTexts = modulePanel.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < modTexts.Length; i++)
            {
                if (modTexts[i] != null) MenuTheme.ApplyTextStyle(modTexts[i]);
            }
        }
    }

    private void EnsureObjectiveTextFallback()
    {
        if (objectiveText != null || overviewPanelRect == null || uiFactory == null)
        {
            return;
        }

        objectiveText = CreateText("ObjectiveText", overviewPanelRect, string.Empty, 14, FontStyle.Normal, new Color(0.92f, 0.95f, 1f));
        objectiveText.textWrappingMode = TextWrappingModes.Normal;
        objectiveText.alignment = TextAlignmentOptions.Left;
        SetAnchoredRect(objectiveText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, -88f), new Vector2(-10f, -52f));
        objectiveText.gameObject.SetActive(false);
    }

    private void CreateRightOverviewPanel(Transform parent)
    {
        Image panel = CreateImage("OverviewPanel", parent, new Color(0.04f, 0.08f, 0.11f, 0.94f));
        RectTransform rect = panel.rectTransform;
        overviewPanelRect = rect;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(290f, -40f);
        rect.anchoredPosition = new Vector2(-10f, 0f);
        AddOutline(panel.gameObject, new Color(0.12f, 0.28f, 0.4f, 1f));

        overviewTitleText = CreateText("Title", panel.transform, "OVERVIEW", 20, FontStyle.Bold, new Color(0.52f, 0.8f, 1f));
        RectTransform titleRect = overviewTitleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(-20f, 38f);
        titleRect.anchoredPosition = new Vector2(0f, -12f);

        targetPanel = CreateImage("TargetPanel", panel.transform, new Color(0.06f, 0.13f, 0.18f, 0.95f));
        RectTransform targetRect = targetPanel.rectTransform;
        targetRect.anchorMin = new Vector2(0f, 1f);
        targetRect.anchorMax = new Vector2(1f, 1f);
        targetRect.pivot = new Vector2(0.5f, 1f);
        targetRect.sizeDelta = new Vector2(-18f, 114f);
        targetRect.anchoredPosition = new Vector2(0f, -54f);
        AddOutline(targetPanel.gameObject, new Color(0.25f, 0.55f, 0.7f, 1f));

        targetNameText = CreateText("TargetName", targetPanel.transform, "-", 16, FontStyle.Bold, new Color(1f, 0.88f, 0.45f));
        targetNameText.enableAutoSizing = true;
        targetNameText.fontSizeMin = 10f;
        targetNameText.fontSizeMax = 16f;
        targetNameText.overflowMode = TextOverflowModes.Ellipsis;
        SetAnchoredRect(targetNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -8f), new Vector2(-8f, -30f));
        targetDistanceText = CreateText("TargetDistance", targetPanel.transform, "-", 13, FontStyle.Normal, new Color(0.6f, 0.82f, 1f));
        SetAnchoredRect(targetDistanceText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -34f), new Vector2(-8f, -52f));

        targetShieldFill = CreateBar(targetPanel.transform, new Vector2(8f, -62f), new Color(0.23f, 0.62f, 1f));
        targetArmorFill = CreateBar(targetPanel.transform, new Vector2(8f, -78f), new Color(0.84f, 0.56f, 0.08f));
        targetHullFill = CreateBar(targetPanel.transform, new Vector2(8f, -94f), new Color(0.86f, 0.31f, 0.31f));
        targetShieldValueText = CreateBarValueText(targetShieldFill);
        targetArmorValueText = CreateBarValueText(targetArmorFill);
        targetHullValueText = CreateBarValueText(targetHullFill);

        enemyHeaderText = CreateText("EnemyHeader", panel.transform, "ID          ТИП        ДИСТ.      СТАТУС", 12, FontStyle.Bold, new Color(0.52f, 0.68f, 0.8f));
        SetAnchoredRect(enemyHeaderText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -176f), new Vector2(-10f, -196f));

        RectTransform viewport = new GameObject("EnemyViewport", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
        viewport.SetParent(panel.transform, false);
        viewport.anchorMin = new Vector2(0f, 1f);
        viewport.anchorMax = new Vector2(1f, 1f);
        viewport.pivot = new Vector2(0.5f, 1f);
        viewport.sizeDelta = new Vector2(-18f, 430f);
        viewport.anchoredPosition = new Vector2(0f, -204f);
        Image viewportImage = viewport.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        overviewRowsRoot = new GameObject("EnemyRows", typeof(RectTransform)).GetComponent<RectTransform>();
        overviewRowsRoot.SetParent(viewport, false);
        overviewRowsRoot.anchorMin = new Vector2(0f, 1f);
        overviewRowsRoot.anchorMax = new Vector2(1f, 1f);
        overviewRowsRoot.pivot = new Vector2(0.5f, 1f);
        overviewRowsRoot.anchoredPosition = Vector2.zero;
        overviewRowsRoot.sizeDelta = new Vector2(0f, 430f);
        EnsureOverviewRowsContentLayout(overviewRowsRoot);

        overviewScrollRect = panel.gameObject.GetComponent<ScrollRect>();
        if (overviewScrollRect == null)
        {
            overviewScrollRect = panel.gameObject.AddComponent<ScrollRect>();
        }
        overviewScrollRect.horizontal = false;
        overviewScrollRect.vertical = true;
        overviewScrollRect.viewport = viewport;
        overviewScrollRect.content = overviewRowsRoot;
        overviewScrollRect.movementType = ScrollRect.MovementType.Clamped;
        overviewScrollRect.inertia = true;
        overviewScrollRect.decelerationRate = 0.135f;
        overviewScrollRect.scrollSensitivity = 34f;
        EnsureOverviewEventsSection(panel.transform, viewport);

        overviewRows.Clear();

        capacitorText = CreateText("CapText", panel.transform, "Энергия: 100%", 15, FontStyle.Normal, new Color(0.88f, 0.92f, 1f));
        SetAnchoredRect(capacitorText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 78f), new Vector2(-10f, 102f));
        capacitorText.gameObject.SetActive(false);
        targetDisplayText = CreateText("TargetDisplay", panel.transform, "Цель: нет", 15, FontStyle.Normal, new Color(0.88f, 0.92f, 1f));
        SetAnchoredRect(targetDisplayText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 52f), new Vector2(-10f, 76f));
        targetDisplayText.gameObject.SetActive(false);
        shipText = CreateText("ShipText", panel.transform, "Корабль: нет", 15, FontStyle.Normal, new Color(0.88f, 0.92f, 1f));
        SetAnchoredRect(shipText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 26f), new Vector2(-10f, 50f));
        shipText.gameObject.SetActive(false);
        scrapText = CreateText("ScrapText", panel.transform, "Лом: 0", 15, FontStyle.Bold, new Color(1f, 0.78f, 0.18f, 1f));
        SetAnchoredRect(scrapText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 0f), new Vector2(-10f, 24f));
        scrapText.gameObject.SetActive(true);
        levelText = CreateText("LevelText", panel.transform, "Уровень: 1", 15, FontStyle.Normal, new Color(0.88f, 0.92f, 1f));
        SetAnchoredRect(levelText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, -24f), new Vector2(-10f, 0f));
        levelText.gameObject.SetActive(false);
        experienceText = CreateText("ExperienceText", panel.transform, "XP: 0 / 100", 15, FontStyle.Normal, new Color(0.88f, 0.92f, 1f));
        SetAnchoredRect(experienceText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, -48f), new Vector2(-10f, -24f));
        experienceText.gameObject.SetActive(false);
        objectiveText = CreateText("ObjectiveText", panel.transform, string.Empty, 14, FontStyle.Normal, new Color(0.92f, 0.95f, 1f));
        objectiveText.textWrappingMode = TextWrappingModes.Normal;
        objectiveText.alignment = TextAlignmentOptions.Left;
        SetAnchoredRect(objectiveText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, -88f), new Vector2(-10f, -52f));
        objectiveText.gameObject.SetActive(false);
        ApplyOverviewStyleAndToggle(parent, panel.transform);
    }

    private void CreatePlayerStatusHud(Transform parent)
    {
        Image panel = CreateImage("PlayerStatus", parent, new Color(0.03f, 0.07f, 0.1f, 0.86f));
        RectTransform rect = panel.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(320f, 142f);
        rect.anchoredPosition = new Vector2(-120f, 16f);
        AddOutline(panel.gameObject, new Color(0.15f, 0.32f, 0.44f, 1f));

        playerStatusTitleText = CreateText("Label", panel.transform, "SHIP STATUS", 16, FontStyle.Bold, new Color(0.85f, 0.92f, 1f));
        SetAnchoredRect(playerStatusTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -8f), new Vector2(-12f, -28f));
        playerLevelBadgeText = CreateText("LevelBadge", panel.transform, "LVL 1", 13, FontStyle.Bold, new Color(1f, 0.9f, 0.42f));
        playerLevelBadgeText.alignment = TextAlignmentOptions.Right;
        SetAnchoredRect(playerLevelBadgeText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-94f, -8f), new Vector2(-12f, -28f));

        playerShieldFill = CreateLabeledBar(panel.transform, "Shield", new Vector2(12f, -40f), new Color(0.23f, 0.62f, 1f));
        playerArmorFill = CreateLabeledBar(panel.transform, "Armor", new Vector2(12f, -64f), new Color(0.84f, 0.56f, 0.08f));
        playerHullFill = CreateLabeledBar(panel.transform, "Hull", new Vector2(12f, -88f), new Color(0.86f, 0.31f, 0.31f));
        playerExperienceFill = CreateLabeledBar(panel.transform, "XP", new Vector2(12f, -112f), new Color(0.58f, 0.42f, 1f));
        playerShieldValueText = CreateBarValueText(playerShieldFill);
        playerArmorValueText = CreateBarValueText(playerArmorFill);
        playerHullValueText = CreateBarValueText(playerHullFill);
        playerExperienceValueText = CreateBarValueText(playerExperienceFill);

        TMP_Text capacitorLabel = CreateText("CapLabel", panel.transform, "Cap", 13, FontStyle.Bold, new Color(0.95f, 0.9f, 0.6f));
        SetAnchoredRect(capacitorLabel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-86f, 18f), new Vector2(-50f, 34f));
        capacitorFill = CreateImage("CapacitorFill", panel.transform, new Color(0.95f, 0.85f, 0.35f, 1f));
        RectTransform capRect = capacitorFill.rectTransform;
        capRect.anchorMin = new Vector2(1f, 0f);
        capRect.anchorMax = new Vector2(1f, 0f);
        capRect.pivot = new Vector2(0f, 0.5f);
        capRect.sizeDelta = new Vector2(30f, 60f);
        capRect.anchoredPosition = new Vector2(-44f, 46f);
        AddOutline(capacitorFill.gameObject, new Color(0.96f, 0.82f, 0.32f, 1f));

        capacitorValueText = CreateText("CapValue", panel.transform, string.Empty, 10, FontStyle.Bold, new Color(1f, 0.95f, 0.68f));
        capacitorValueText.alignment = TextAlignmentOptions.Center;
        capacitorValueText.textWrappingMode = TextWrappingModes.NoWrap;
        SetAnchoredRect(capacitorValueText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-94f, 0f), new Vector2(-10f, 16f));
    }

    private void CreateDroneRespawnIcon(Transform parent)
    {
        if (droneIconRoot != null)
        {
            return;
        }

        // Авторенная иконка в сцене (InspectorUI/DroneRespawnIcon) в приоритете:
        // визуал и позицию владелец редактирует вручную, код только включает её и пишет таймер.
        Transform authored = parent != null ? parent.Find("DroneRespawnIcon") : null;
        if (authored != null)
        {
            droneIconRoot = authored.gameObject;
            Transform timer = authored.Find("Timer");
            droneIconText = timer != null ? timer.GetComponent<TMP_Text>() : null;
            StyleAndPositionDroneIcon(authored as RectTransform, authored.GetComponent<Image>(), droneIconText);
            droneIconRoot.SetActive(false);
            return;
        }

        if (uiFactory == null)
        {
            return;
        }

        Image icon = CreateImage("DroneRespawnIcon", parent, MenuTheme.WindowBg);
        droneIconText = CreateText("Timer", icon.transform, string.Empty, 12, FontStyle.Bold, MenuTheme.AccentFrameOutline);
        droneIconText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(droneIconText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        StyleAndPositionDroneIcon(icon.rectTransform, icon, droneIconText);

        droneIconRoot = icon.gameObject;
        icon.gameObject.SetActive(false);
    }

    private static void StyleAndPositionDroneIcon(RectTransform rect, Image bg, TMP_Text label)
    {
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(104f, 22f);
            rect.anchoredPosition = new Vector2(235f, 124f);
        }

        if (bg != null)
        {
            bg.color = MenuTheme.WindowBg;
            MenuTheme.EnsureBorder(bg.gameObject, MenuTheme.AccentFrameOutline, 1.2f);
        }

        if (label != null)
        {
            label.fontSize = 11f;
            label.color = MenuTheme.AccentFrameOutline;
            MenuTheme.ApplyTextStyle(label);
        }
    }

    private static Sprite cachedAutoAttackSprite;
    private bool lastIsRussian;

    private static Sprite GetOrCreateAutoAttackSprite()
    {
        if (cachedAutoAttackSprite != null) return cachedAutoAttackSprite;
        const int s = 48;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) - s * 0.5f;
                float dy = (y + 0.5f) - s * 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float outerRing = Mathf.Clamp01(1.6f - Mathf.Abs(d - 15f));
                float innerRing = Mathf.Clamp01(1.3f - Mathf.Abs(d - 7.5f)) * 0.5f;
                float dot = Mathf.Clamp01(2.5f - d);
                bool h = Mathf.Abs(dy) < 1.3f && Mathf.Abs(dx) >= 5f && Mathf.Abs(dx) <= 20f;
                bool v = Mathf.Abs(dx) < 1.3f && Mathf.Abs(dy) >= 5f && Mathf.Abs(dy) <= 20f;
                float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(outerRing, innerRing), Mathf.Max(dot, (h || v) ? 0.95f : 0f)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        cachedAutoAttackSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 48f);
        return cachedAutoAttackSprite;
    }

    private static Sprite cachedCapCellSprite;
    private static Sprite cachedCapRingSprite;

    private static Sprite GetOrCreateCapCellSprite()
    {
        if (cachedCapCellSprite != null) return cachedCapCellSprite;
        const int w = 16;
        const int h = 24;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < h; y++)
        {
            float vy = (float)y / (h - 1);
            float halfW = Mathf.Lerp(0.28f, 0.45f, vy) * w;
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) - w * 0.5f);
                float ax = Mathf.Clamp01((halfW - dx) * 1.4f);
                float ay = Mathf.Clamp01(Mathf.Min(y + 0.5f, h - 0.5f - y) * 0.7f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, ax * ay));
            }
        }
        tex.Apply();
        cachedCapCellSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return cachedCapCellSprite;
    }

    private static Sprite GetOrCreateRingSprite()
    {
        if (cachedCapRingSprite != null) return cachedCapRingSprite;
        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float c = s * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                float outer = Mathf.Clamp01((31f - d) * 1.2f);
                float inner = d < 14f ? 0.85f : 1f;
                float ringLine = Mathf.Exp(-Mathf.Pow((d - 14.5f) * 0.9f, 2f)) * 0.5f;
                float a = outer * (0.72f * inner + ringLine * 0.28f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }
        }
        tex.Apply();
        cachedCapRingSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        return cachedCapRingSprite;
    }

    private void BuildCapacitorSegments(Transform capBgTf)
    {
        if (capBgTf == null)
        {
            return;
        }

        Transform existing = capBgTf.Find("CapSegments");
        if (existing != null)
        {
            Destroy(existing.gameObject);
        }

        GameObject rootGo = new GameObject("CapSegments", typeof(RectTransform));
        rootGo.transform.SetParent(capBgTf, false);
        RectTransform rootRect = rootGo.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(rootRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        capacitorSegments.Clear();
        Sprite cellSprite = GetOrCreateCapCellSprite();
        const int segmentCount = 16;
        const float radius = 22f;
        for (int i = 0; i < segmentCount; i++)
        {
            GameObject segGo = new GameObject("Seg_" + i, typeof(RectTransform), typeof(Image));
            segGo.transform.SetParent(rootRect, false);
            Image segImg = segGo.GetComponent<Image>();
            segImg.sprite = cellSprite;
            segImg.raycastTarget = false;
            segImg.color = new Color(0.95f, 0.85f, 0.35f, 0.92f);

            float angleDeg = -i * (360f / segmentCount);
            float rad = (90f + angleDeg) * Mathf.Deg2Rad;
            RectTransform r = segImg.rectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(6.5f, 11f);
            r.anchoredPosition = new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
            r.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            capacitorSegments.Add(segImg);
        }
    }

    private void UpdateCapacitorSegments(float capPercent)
    {
        if (capacitorSegments.Count == 0)
        {
            return;
        }

        float litCount = Mathf.Clamp01(capPercent) * capacitorSegments.Count;
        Color activeColor = capPercent > 0.35f
            ? new Color(1f, 0.84f, 0.28f, 0.96f)
            : new Color(1f, 0.38f, 0.20f, 0.96f);
        Color inactiveColor = new Color(0.10f, 0.16f, 0.22f, 0.52f);

        for (int i = 0; i < capacitorSegments.Count; i++)
        {
            Image seg = capacitorSegments[i];
            if (seg == null) continue;
            bool isActive = (i + 0.35f) <= litCount;
            seg.color = isActive ? activeColor : inactiveColor;
        }
    }

    private void UpdateDroneRespawnIcon()
    {
        if (droneIconRoot != null && droneIconRoot.activeSelf)
        {
            droneIconRoot.SetActive(false);
        }
    }

    private void CreateEquipmentHud(Transform parent)
    {
        RectTransform panel = new GameObject("EquipmentPanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
        panel.SetParent(parent, false);
        panel.anchorMin = new Vector2(0.5f, 0f);
        panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(-120f, 145f);
        panel.sizeDelta = new Vector2(420f, 130f);

        Image panelBackground = panel.GetComponent<Image>();
        panelBackground.color = new Color(0.03f, 0.07f, 0.1f, 0.86f);
        AddOutline(panelBackground.gameObject, new Color(0.15f, 0.32f, 0.44f, 1f));

        VerticalLayoutGroup verticalLayout = panel.GetComponent<VerticalLayoutGroup>();
        verticalLayout.padding = new RectOffset(10, 10, 8, 8);
        verticalLayout.spacing = 8f;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = false;
        verticalLayout.childForceExpandWidth = false;
        verticalLayout.childForceExpandHeight = false;

        RectTransform weaponsRow = CreateEquipmentRow(panel, "WeaponsRow");
        RectTransform modulesRow = CreateEquipmentRow(panel, "ModulesRow");

        EquipmentUIController runtimeController = panel.gameObject.AddComponent<EquipmentUIController>();
        runtimeController.Configure(sceneController, slotUiPrefab, weaponsRow, modulesRow);
        equipmentUiController = runtimeController;
        ApplyBottomEquipmentAndModulesLayout(parent, panel);
    }

    private OverviewRowView CreateOverviewRow(Transform parent, int index)
    {
        Image rowBackground = CreateImage("EnemyRow_" + index, parent, new Color(0.06f, 0.11f, 0.16f, 0.95f));
        RectTransform rowRect = rowBackground.rectTransform;
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.sizeDelta = new Vector2(0f, 44f);
        rowBackground.gameObject.AddComponent<Button>();
        AddOutline(rowBackground.gameObject, new Color(0.12f, 0.24f, 0.34f, 1f));
        EnsureOverviewRowLayout(rowBackground.transform);

        TMP_Text text = CreateText("RowText", rowBackground.transform, string.Empty, 12, FontStyle.Bold, new Color(0.85f, 0.92f, 1f));
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        SetAnchoredRect(text.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(38f, -4f), new Vector2(-8f, -18f));

        Image lockButton = CreateImage("LockButton", rowBackground.transform, new Color(0.1f, 0.16f, 0.22f, 0.96f));
        RectTransform lockRect = lockButton.rectTransform;
        lockRect.anchorMin = new Vector2(0f, 0.5f);
        lockRect.anchorMax = new Vector2(0f, 0.5f);
        lockRect.pivot = new Vector2(0f, 0.5f);
        lockRect.sizeDelta = new Vector2(26f, 26f);
        lockRect.anchoredPosition = new Vector2(6f, 0f);
        AddOutline(lockButton.gameObject, new Color(0.16f, 0.3f, 0.42f, 1f));

        TMP_Text lockText = CreateText("Label", lockButton.transform, "TAG", 10, FontStyle.Bold, new Color(0.74f, 0.86f, 1f, 1f));
        lockText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(lockText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        return new OverviewRowView
        {
            RootTransform = rowRect,
            RootText = text,
            ShieldFill = CreateMiniBar(rowBackground.transform, new Vector2(132f, -22f), new Color(0.23f, 0.62f, 1f)),
            ArmorFill = CreateMiniBar(rowBackground.transform, new Vector2(132f, -30f), new Color(0.84f, 0.56f, 0.08f)),
            HullFill = CreateMiniBar(rowBackground.transform, new Vector2(132f, -38f), new Color(0.86f, 0.31f, 0.31f)),
            LockButtonRect = lockRect,
            LockButtonText = lockText
        };
    }

    private Image CreateMiniBar(Transform parent, Vector2 anchoredPosition, Color fillColor)
    {
        Image background = CreateImage("BarBg", parent, new Color(0.12f, 0.17f, 0.2f, 1f));
        RectTransform bgRect = background.rectTransform;
        bgRect.anchorMin = new Vector2(0f, 1f);
        bgRect.anchorMax = new Vector2(0f, 1f);
        bgRect.pivot = new Vector2(0f, 1f);
        bgRect.sizeDelta = new Vector2(110f, 6f);
        bgRect.anchoredPosition = anchoredPosition;

        Image fill = CreateImage("Fill", background.transform, fillColor);
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.sizeDelta = new Vector2(110f, 0f);
        fillRect.anchoredPosition = Vector2.zero;
        return fill;
    }

    private static void AdjustOverviewBarPosition(Image fill, float yOffset)
    {
        if (fill == null || fill.transform.parent == null)
        {
            return;
        }

        RectTransform backgroundRect = fill.transform.parent as RectTransform;
        if (backgroundRect != null)
        {
            backgroundRect.anchoredPosition += new Vector2(0f, yOffset);
        }
    }

    private static RectTransform CreateEquipmentRow(Transform parent, string objectName)
    {
        RectTransform row = new GameObject(objectName, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
        row.SetParent(parent, false);
        row.anchorMin = new Vector2(0f, 0.5f);
        row.anchorMax = new Vector2(1f, 0.5f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(0f, 52f);

        HorizontalLayoutGroup horizontalLayout = row.GetComponent<HorizontalLayoutGroup>();
        horizontalLayout.spacing = 10f;
        horizontalLayout.childAlignment = TextAnchor.MiddleLeft;
        horizontalLayout.childControlWidth = true;
        horizontalLayout.childControlHeight = true;
        horizontalLayout.childForceExpandWidth = false;
        horizontalLayout.childForceExpandHeight = false;

        ContentSizeFitter fitter = row.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return row;
    }

    private static void DisableDuplicateEquipmentPanels(Transform uiRoot, Transform activePanel)
    {
        EquipmentUIController[] controllers = uiRoot.GetComponentsInChildren<EquipmentUIController>(true);
        for (int i = 0; i < controllers.Length; i++)
        {
            EquipmentUIController controller = controllers[i];
            if (controller == null || controller.transform == activePanel)
            {
                continue;
            }

            controller.enabled = false;
            controller.gameObject.SetActive(false);
        }
    }





    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        if (uiFactory != null) return uiFactory.CreateImage(objectName, parent, squareSprite, color);
        return MenuTheme.CreateImage(objectName, parent, color, squareSprite != null ? squareSprite : MenuTheme.GetOrCreateSquareSprite());
    }

    private TMP_Text CreateText(string objectName, Transform parent, string content, int fontSize, FontStyle fontStyle, Color color)
    {
        if (uiFactory != null) return uiFactory.CreateText(objectName, parent, uiFont, content, fontSize, fontStyle, color);
        return MenuTheme.CreateText(objectName, parent, content, fontSize, fontStyle == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal, color);
    }

    private void AddOutline(GameObject target, Color color)
    {
        if (uiFactory != null) uiFactory.AddOutline(target, color);
        else MenuTheme.EnsureBorder(target, color, 1.2f);
    }

    private Image CreateBar(Transform parent, Vector2 anchoredPosition, Color fillColor)
    {
        return uiFactory.CreateBar(parent, squareSprite, anchoredPosition, fillColor);
    }

    private Image CreateLabeledBar(Transform parent, string label, Vector2 anchoredPosition, Color fillColor)
    {
        return uiFactory.CreateLabeledBar(parent, squareSprite, uiFont, label, anchoredPosition, fillColor);
    }

    private TMP_Text CreateBarValueText(Image fillImage)
    {
        Transform parent = fillImage != null ? fillImage.transform.parent : null;
        if (parent == null)
        {
            return null;
        }

        TMP_Text valueText = CreateText("Value", parent, string.Empty, 10, FontStyle.Bold, Color.white);
        valueText.alignment = TextAlignmentOptions.Center;
        valueText.textWrappingMode = TextWrappingModes.NoWrap;
        valueText.raycastTarget = false;
        SetAnchoredRect(valueText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return valueText;
    }

    private static Image FindImage(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<Image>() : null;
    }

    private static TMP_Text FindText(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private static RectTransform FindRect(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<RectTransform>() : null;
    }

    private static Transform FindDescendant(Transform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        if (root.name == name)
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform result = FindDescendant(root.GetChild(i), name);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private static Image FindIndexedFill(Transform root, string backgroundName, int index)
    {
        Transform background = FindIndexedChild(root, backgroundName, index);
        Transform fill = background != null ? background.Find("Fill") : null;
        return fill != null ? fill.GetComponent<Image>() : null;
    }

    private static TMP_Text FindIndexedText(Transform root, string childName, int index)
    {
        Transform child = FindIndexedChild(root, childName, index);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private static Transform FindIndexedChild(Transform root, string childName, int index)
    {
        if (root == null)
        {
            return null;
        }

        int matchIndex = 0;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name != childName)
            {
                continue;
            }

            if (matchIndex == index)
            {
                return child;
            }
            matchIndex++;
        }

        return null;
    }

    private void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null) return;
        if (uiFactory != null)
        {
            uiFactory.SetAnchoredRect(rect, anchorMin, anchorMax, offsetMin, offsetMax);
        }
        else
        {
            MenuTheme.SetAnchoredRect(rect, anchorMin, anchorMax, offsetMin, offsetMax);
        }
    }

    private void SetFillWidth(Image image, float percent, float maxWidth)
    {
        if (image == null) return;
        float targetW = Mathf.Max(0f, maxWidth * Mathf.Clamp01(percent));
        if (Mathf.Abs(image.rectTransform.sizeDelta.x - targetW) < 0.35f) return;
        if (uiFactory != null)
        {
            uiFactory.SetFillWidth(image.rectTransform, percent, maxWidth);
        }
        else
        {
            Vector2 sd = image.rectTransform.sizeDelta;
            sd.x = targetW;
            image.rectTransform.sizeDelta = sd;
        }
    }

    private void SetFillHeight(Image image, float percent, float maxHeight)
    {
        if (image == null) return;
        if (uiFactory != null)
        {
            uiFactory.SetFillHeight(image.rectTransform, percent, maxHeight);
        }
        else
        {
            Vector2 sd = image.rectTransform.sizeDelta;
            sd.y = Mathf.Max(0f, maxHeight * Mathf.Clamp01(percent));
            image.rectTransform.sizeDelta = sd;
        }
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }

    private static string FormatBarValue(float current, float max)
    {
        return Mathf.RoundToInt(Mathf.Max(0f, current)) + " / " + Mathf.RoundToInt(Mathf.Max(0f, max));
    }

    private static Sprite lockedIconSprite;
    private static Sprite unlockedIconSprite;

    private static Sprite GetLockIconSprite(bool locked)
    {
        if (locked && lockedIconSprite != null) return lockedIconSprite;
        if (!locked && unlockedIconSprite != null) return unlockedIconSprite;

        const int sz = 24;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                bool body = x >= 5 && x <= 18 && y >= 3 && y <= 12;
                bool keyhole = x >= 11 && x <= 12 && y >= 6 && y <= 9;
                float dx = x - 11.5f;
                float dy = y - 13f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool shackleArc = y >= 13 && r >= 4.2f && r <= 6.2f;
                bool shackleLeft = (x >= 6 && x <= 7) && y >= 12 && y <= 14;
                bool shackleRight = (x >= 16 && x <= 17) && (locked ? (y >= 12 && y <= 14) : (y >= 16 && y <= 17));
                bool on = (body && !keyhole) || shackleArc || shackleLeft || shackleRight;
                tex.SetPixel(x, y, on ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 24f);
        if (locked) lockedIconSprite = sp;
        else unlockedIconSprite = sp;
        return sp;
    }

    private sealed class OverviewRowView
    {
        public RectTransform RootTransform;
        public TMP_Text RootText;
        public Image ShieldFill;
        public Image ArmorFill;
        public Image HullFill;
        public RectTransform LockButtonRect;
        public TMP_Text LockButtonText;
        public OverviewRowKind Kind;
        public EnemyShip Enemy;
        public EnemyBaseLair BaseLair;
        public AlliedRepairBase AlliedBase;
        public Transform TargetTransform;
        public string DisplayName;
    }

    private sealed class OverviewRowEntry
    {
        public OverviewRowKind Kind;
        public EnemyShip Enemy;
        public EnemyBaseLair BaseLair;
        public AlliedRepairBase AlliedBase;
        public Transform TargetTransform;
        public string DisplayName;
        public float Distance;
    }
}

internal struct CombatHudContext
{
    public PlayerShip Player;
    public IReadOnlyList<EnemyShip> Enemies;
    public IReadOnlyList<EnemyBaseLair> EnemyBases;
    public IReadOnlyList<AlliedRepairBase> AlliedBases;
    public IReadOnlyList<ModuleState> Modules;
    public ShipEquipmentState EquipmentState;
    public TargetingController TargetingController;
    public Transform PortalTransform;
    public int CurrentWave;
    public bool GameStarted;
    public bool GameOver;
    public bool LevelUpPending;
    public bool UseVirtualJoystick;
    public string ShipName;
    public int Scrap;
    public bool HasObjective;
    public string ObjectiveProgressText;
    public float ObjectiveProgress01;
}

internal enum OverviewRowKind
{
    Empty,
    AlliedBase,
    Enemy,
    Base,
    Portal
}


