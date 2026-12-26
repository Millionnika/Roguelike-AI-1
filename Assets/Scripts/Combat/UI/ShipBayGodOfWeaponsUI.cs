using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Clean, non-overlapping 8x6 ship cargo bay UI with:
/// - Strict pixel-locked top-left layout (nothing drifts or overflows).
/// - Left ship portrait card + live recalculated stats card.
/// - Center dense 8x6 grid starting from center core; weapon mount cells carry a crisp reticle sprite + glowing border.
/// - Pixel-accurate single source of truth for rotation [R]/RMB (ghost & preview always match 100%).
/// - Rich hover tooltip showing exact weapon DPS/range/energy or module bonuses + link advice.
/// - Shop / loot offers tray with reroll + Go to Portal button.
/// </summary>
public sealed class ShipBayGodOfWeaponsUI : MonoBehaviour
{
    private const float CellSize = 44f;
    private const float CellGap = 2f;
    private const int RerollCost = 15;

    private SpaceCombatSceneController sceneController;
    private readonly ShipBayGridState bay = new ShipBayGridState();
    private readonly List<PlacedBayItem> shopOffers = new List<PlacedBayItem>(4);

    private GameObject panelRoot;
    private RectTransform windowBox;
    private RectTransform gridBoard;
    private RectTransform itemsOverlay;
    private RectTransform linksOverlay;
    private RectTransform previewOverlay;
    private RectTransform cursorGhostOverlay;
    private RectTransform offersContainer;
    private RectTransform tooltipRect;
    private Image tooltipIcon;
    private TMP_Text tooltipTitle;
    private TMP_Text tooltipMeta;
    private TMP_Text tooltipBody;
    private Image shipIconImg;
    private TMP_Text shipNameText;
    private TMP_Text shipClassText;
    private TMP_Text shipStatsText;
    private TMP_Text headerStatsText;
    private TMP_Text linksSummaryText;
    private TMP_Text statusHintText;
    private GameObject legacyInvButtonGo;
    private GameObject cancelHoldButtonGo;
    private GameObject sellHoldButtonGo;
    private TMP_Text sellHoldButtonText;

    private readonly Image[] cellImages = new Image[ShipBayGridState.TotalCells];
    private readonly Image[] cellReticles = new Image[ShipBayGridState.TotalCells];
    private readonly TMP_Text[] cellLabels = new TMP_Text[ShipBayGridState.TotalCells];

    private static Sprite cachedReticleSprite;

    private bool isOpen;
    private bool initializedForShip;
    private ShipDataSO boundShip;

    private PlacedBayItem holdingItem;
    private bool holdingFromShop;
    private int holdingOriginId = -1;
    private int holdRotSteps;
    private bool holdFlipX;
    private int hoveredCol = -1;
    private int hoveredRow = -1;
    private bool dragActive;
    private int dragStartCol = -1;
    private int dragStartRow = -1;

    public bool IsOpen => isOpen;
    public ShipBayGridState BayState => bay;

    public void Initialize(SpaceCombatSceneController owner)
    {
        sceneController = owner;
    }

    public void OpenAfterSectorClear(int freeExpandTokens = 2)
    {
        EnsureInitializedForCurrentShip();
        bay.PendingExpandTokens += Mathf.Max(0, freeExpandTokens);
        RollOffers();
        SetOpen(true);
        SetHint(GameSettingsService.IsRussian
            ? $"Сектор зачищен! +{freeExpandTokens} клетки расширения. Перетаскивайте предметы, [R] — поворот."
            : $"Sector cleared! +{freeExpandTokens} expand tokens. Drag items, [R] to rotate.");
    }

    public void Toggle()
    {
        EnsureInitializedForCurrentShip();
        if (!isOpen && shopOffers.Count == 0) RollOffers();
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        EnsureUi();
        isOpen = open;
        sceneController?.SetEquipmentMenuOpenState(open);
        if (panelRoot != null) panelRoot.SetActive(open);
        if (open)
        {
            EnsureInitializedForCurrentShip();
            RefreshAll();
            Time.timeScale = 0f;
        }
        else
        {
            CancelHolding();
            HideTooltip();
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        if (!isOpen) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (holdingItem != null) { CancelHolding(); RefreshAll(); }
                else SetOpen(false);
                return;
            }
            if (kb.rKey.wasPressedThisFrame && holdingItem != null) RotateHeldItem();
        }

        if (mouse != null)
        {
            Vector2 mPos = mouse.position.ReadValue();
            // Right-click cleanly cancels the held item (works intuitively for players!)
            if (mouse.rightButton.wasPressedThisFrame && holdingItem != null)
            {
                CancelHolding();
                RefreshAll();
                SetHint(GameSettingsService.IsRussian ? "Выбор отменён." : "Selection cancelled.");
                return;
            }

            bool insideGrid = TryScreenPointToGridCell(mPos, out int gc, out int gr);
            if (insideGrid && holdingItem != null)
            {
                // Snap hovered anchor so the CURSOR sits right in the CENTER of the held item!
                ComputeCenterAnchor(holdingItem, holdRotSteps, holdFlipX, out float cx, out float cy);
                int anchorC = Mathf.RoundToInt(gc - cx);
                int anchorR = Mathf.RoundToInt(gr - cy);
                gc = anchorC;
                gr = anchorR;
            }
            if (insideGrid)
            {
                if (gc != hoveredCol || gr != hoveredRow)
                {
                    hoveredCol = gc;
                    hoveredRow = gr;
                    RefreshPreview();
                    if (holdingItem == null)
                    {
                        int[] occ = bay.BuildOccupancyMap(-1);
                        int hitId = occ[bay.Index(gc, gr)];
                        if (hitId >= 0)
                        {
                            PlacedBayItem hit = bay.Items.Find(x => x != null && x.Id == hitId);
                            if (hit != null) ShowItemTooltip(hit, cellImages[bay.Index(gc, gr)].rectTransform);
                            else HideTooltip();
                        }
                        else HideTooltip();
                    }
                }
            }
            else if (hoveredCol >= 0 || hoveredRow >= 0)
            {
                hoveredCol = -1;
                hoveredRow = -1;
                RefreshPreview();
            }

            // Bulletproof Drag & Drop + Click-to-Move directly on grid coordinates (never blocked by borders or overlays!)
            if (mouse.leftButton.wasPressedThisFrame && insideGrid)
            {
                dragStartCol = gc;
                dragStartRow = gr;
                dragActive = holdingItem == null;
                if (holdingItem == null)
                {
                    TryScreenPointToGridCell(mPos, out int rawC, out int rawR);
                    OnCellClicked(rawC, rawR);
                }
                else
                {
                    OnCellClicked(gc, gr);
                }
            }
            else if (mouse.leftButton.wasReleasedThisFrame && dragActive)
            {
                dragActive = false;
                if (holdingItem != null && insideGrid && (gc != dragStartCol || gr != dragStartRow))
                {
                    OnCellClicked(gc, gr);
                }
            }

            if (holdingItem != null) UpdateCursorGhost(mPos);
            UpdateHoldActionButtons();
        }
    }

    private static void ComputeCenterAnchor(PlacedBayItem item, int rotSteps, bool flipX, out float centerCol, out float centerRow)
    {
        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(item.Width, item.Height, item.IsLShaped, rotSteps, flipX, rel);
        int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
        for (int i = 0; i < rel.Count; i++)
        {
            if (rel[i].x < minC) minC = rel[i].x;
            if (rel[i].x > maxC) maxC = rel[i].x;
            if (rel[i].y < minR) minR = rel[i].y;
            if (rel[i].y > maxR) maxR = rel[i].y;
        }
        centerCol = (minC + maxC) * 0.5f;
        centerRow = (minR + maxR) * 0.5f;
    }

    private void UpdateHoldActionButtons()
    {
        bool hasHeld = holdingItem != null;
        if (cancelHoldButtonGo != null) cancelHoldButtonGo.SetActive(hasHeld);
        bool canSell = hasHeld && !holdingFromShop;
        if (sellHoldButtonGo != null)
        {
            sellHoldButtonGo.SetActive(canSell);
            if (canSell && sellHoldButtonText != null)
            {
                int refund = Mathf.Max(10, GetOfferPrice(holdingItem) / 2);
                sellHoldButtonText.text = GameSettingsService.IsRussian ? $"ПРОДАТЬ (+{refund})" : $"SELL (+{refund})";
            }
        }
    }

    private void SellHeldItem()
    {
        if (holdingItem == null || holdingFromShop) return;
        int refund = Mathf.Max(10, GetOfferPrice(holdingItem) / 2);
        RunResources res = GetResources();
        if (res != null) res.AddScrap(refund);
        bay.Items.Remove(holdingItem);
        string soldName = GetReadableItemName(holdingItem);
        CancelHolding();
        bay.RecomputeLinks();
        ApplyBayToShip();
        PickupAudioFeedback.PlayScrapClink();
        RefreshAll();
        SetHint(GameSettingsService.IsRussian
            ? $"Продано: {soldName} (+{refund} лома). Слот освобождён!"
            : $"Sold {soldName} (+{refund} scrap).");
    }

    private Camera ResolveUiCamera()
    {
        if (panelRoot == null) return null;
        Canvas canvas = panelRoot.GetComponentInParent<Canvas>();
        return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
    }

    private bool TryScreenPointToGridCell(Vector2 screenPos, out int col, out int row)
    {
        col = -1;
        row = -1;
        if (gridBoard == null) return false;
        Camera uiCam = ResolveUiCamera();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(gridBoard, screenPos, uiCam, out Vector2 lp)) return false;
        // gridBoard pivot is (0, 1): x grows right [0..bw], y grows down [0..-bh]
        float localX = lp.x;
        float localY = -lp.y;
        float stride = CellSize + CellGap;
        float bw = ShipBayGridState.GridCols * CellSize + (ShipBayGridState.GridCols - 1) * CellGap;
        float bh = ShipBayGridState.GridRows * CellSize + (ShipBayGridState.GridRows - 1) * CellGap;
        if (localX < 0f || localX > bw || localY < 0f || localY > bh) return false;
        col = Mathf.Clamp(Mathf.FloorToInt(localX / stride), 0, ShipBayGridState.GridCols - 1);
        row = Mathf.Clamp(Mathf.FloorToInt(localY / stride), 0, ShipBayGridState.GridRows - 1);
        return true;
    }

    private void RotateHeldItem()
    {
        holdRotSteps = (holdRotSteps + 1) % 4;
        RefreshPreview();
        if (Mouse.current != null) UpdateCursorGhost(Mouse.current.position.ReadValue());
        SetHint(GameSettingsService.IsRussian ? $"Поворот: {holdRotSteps * 90}°" : $"Rotation: {holdRotSteps * 90}°");
    }

    private void EnsureInitializedForCurrentShip()
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        ShipDataSO ship = state != null ? state.ShipData : null;
        if (initializedForShip && boundShip == ship) return;

        initializedForShip = true;
        boundShip = ship;
        bay.InitializeForShip(ship);
        SyncInitialItemsFromShip(state);
        RollOffers();
    }

    private void SyncInitialItemsFromShip(ShipEquipmentState state)
    {
        if (state == null) return;

        // Place starter weapons STRICTLY in the CENTER weapon core of the 9x7 bay (min 1x2)!
        Vector2Int[] preferredWeaponSpots =
        {
            new Vector2Int(4, 2), new Vector2Int(3, 2),
            new Vector2Int(5, 2), new Vector2Int(4, 1),
            new Vector2Int(3, 1), new Vector2Int(5, 1),
            new Vector2Int(4, 3), new Vector2Int(2, 2)
        };
        int wIdx = 0;
        if (state.InstalledWeapons != null)
        {
            for (int i = 0; i < state.InstalledWeapons.Count; i++)
            {
                WeaponDataSO w = state.InstalledWeapons[i];
                if (w == null) continue;
                PlacedBayItem it = new PlacedBayItem { Kind = BayItemKind.Weapon, Weapon = w };
                bool placed = false;
                for (int p = wIdx; p < preferredWeaponSpots.Length; p++)
                {
                    Vector2Int sp = preferredWeaponSpots[p];
                    if (bay.CanPlace(it, sp.x, sp.y, 0, false, -1, out _))
                    {
                        it.Col = sp.x; it.Row = sp.y; it.Id = bay.NextItemId++;
                        bay.Items.Add(it);
                        wIdx = p + 1;
                        placed = true;
                        break;
                    }
                }
                if (!placed) bay.TryAutoPlace(it, wIdx % 2 == 1);
            }
        }

        // Place starter modules wrapping AROUND the central weapon core for instant links!
        Vector2Int[] preferredModuleSpots =
        {
            new Vector2Int(3, 2), new Vector2Int(5, 2),
            new Vector2Int(3, 3), new Vector2Int(5, 3),
            new Vector2Int(4, 4), new Vector2Int(3, 4),
            new Vector2Int(5, 4), new Vector2Int(2, 2),
            new Vector2Int(6, 2), new Vector2Int(2, 3)
        };
        int mIdx = 0;
        if (state.InstalledModules != null)
        {
            for (int i = 0; i < state.InstalledModules.Count; i++)
            {
                ModuleDataSO m = state.InstalledModules[i];
                if (m == null) continue;
                PlacedBayItem it = new PlacedBayItem { Kind = BayItemKind.Module, Module = m };
                bool placed = false;
                for (int p = mIdx; p < preferredModuleSpots.Length; p++)
                {
                    Vector2Int sp = preferredModuleSpots[p];
                    if (bay.CanPlace(it, sp.x, sp.y, 0, false, -1, out _))
                    {
                        it.Col = sp.x; it.Row = sp.y; it.Id = bay.NextItemId++;
                        bay.Items.Add(it);
                        mIdx = p + 1;
                        placed = true;
                        break;
                    }
                }
                if (!placed) bay.TryAutoPlace(it, false);
            }
        }
        bay.RecomputeLinks();
    }

    private void ApplyBayToShip()
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        if (state == null) return;

        int maxW = state.ShipData != null ? Mathf.Max(1, state.ShipData.weaponSlotCount) : bay.MaxWeaponCount;
        int maxM = state.ShipData != null ? Mathf.Max(1, state.ShipData.moduleSlotCount) : 6;

        while (state.InstalledWeapons.Count < maxW) state.InstalledWeapons.Add(null);
        for (int i = 0; i < state.InstalledWeapons.Count; i++) state.InstalledWeapons[i] = null;

        while (state.InstalledModules.Count < maxM) state.InstalledModules.Add(null);
        for (int i = 0; i < state.InstalledModules.Count; i++) state.InstalledModules[i] = null;

        int wi = 0, mi = 0;
        for (int i = 0; i < bay.Items.Count; i++)
        {
            PlacedBayItem it = bay.Items[i];
            if (it == null) continue;
            if (it.Kind == BayItemKind.Weapon && it.Weapon != null && wi < maxW)
                state.InstalledWeapons[wi++] = it.Weapon;
            else if (it.Kind == BayItemKind.Module && it.Module != null && mi < maxM)
                state.InstalledModules[mi++] = it.Module;
        }

        var psc = sceneController.GetComponent<PlayerShipController>();
        if (psc != null) psc.SendMessage("ApplyEquipmentBonuses", SendMessageOptions.DontRequireReceiver);
    }

    private void RollOffers()
    {
        shopOffers.Clear();
        List<ModuleDataSO> modPool = new List<ModuleDataSO>(Resources.LoadAll<ModuleDataSO>("Modules"));
        List<WeaponDataSO> wepPool = new List<WeaponDataSO>(Resources.LoadAll<WeaponDataSO>("Weapons"));

        WeaponDataSO drumWep = wepPool.Find(w => w != null && w.isLShaped);
        ModuleDataSO cornerMod = modPool.Find(m => m != null && m.isLShaped);

        if (drumWep != null) shopOffers.Add(new PlacedBayItem { Id = 1001, Kind = BayItemKind.Weapon, Weapon = drumWep });
        else if (wepPool.Count > 0) shopOffers.Add(new PlacedBayItem { Id = 1001, Kind = BayItemKind.Weapon, Weapon = wepPool[Random.Range(0, wepPool.Count)] });

        if (cornerMod != null) shopOffers.Add(new PlacedBayItem { Id = 1002, Kind = BayItemKind.Module, Module = cornerMod });
        else if (modPool.Count > 0) shopOffers.Add(new PlacedBayItem { Id = 1002, Kind = BayItemKind.Module, Module = modPool[Random.Range(0, modPool.Count)] });

        if (modPool.Count > 0) shopOffers.Add(new PlacedBayItem { Id = 1003, Kind = BayItemKind.Module, Module = modPool[Random.Range(0, modPool.Count)] });
        if (wepPool.Count > 0) shopOffers.Add(new PlacedBayItem { Id = 1004, Kind = BayItemKind.Weapon, Weapon = wepPool[Random.Range(0, wepPool.Count)] });
    }

    private RunResources GetResources()
    {
        if (sceneController == null) return null;
        EncounterFlowController flow = sceneController.GetComponent<EncounterFlowController>();
        return flow != null && flow.RunManager != null ? flow.RunManager.Resources : null;
    }

    private int GetScrap() => GetResources() != null ? GetResources().Scrap : 0;

    private bool TrySpendScrap(int amount)
    {
        if (amount <= 0) return true;
        RunResources r = GetResources();
        return r != null && r.SpendScrap(amount);
    }

    private void OnCellClicked(int col, int row)
    {
        int idx = bay.Index(col, row);
        if (!bay.Unlocked[idx])
        {
            if (bay.PendingExpandTokens > 0)
            {
                bay.PendingExpandTokens--;
                bay.Unlocked[idx] = true;
                CombatJuiceAudio.PlayLevelUp();
                SetHint(GameSettingsService.IsRussian ? "Клетка открыта (бесплатный жетон)!" : "Cell unlocked (free token)!");
                RefreshAll();
            }
            else if (TrySpendScrap(ShipBayGridState.ExpandScrapCost))
            {
                bay.Unlocked[idx] = true;
                PickupAudioFeedback.PlayScrapClink();
                SetHint(GameSettingsService.IsRussian ? $"Клетка открыта (-{ShipBayGridState.ExpandScrapCost} лома)." : "Cell unlocked!");
                RefreshAll();
            }
            else
            {
                SetHint(GameSettingsService.IsRussian ? $"Нужно {ShipBayGridState.ExpandScrapCost} лома или жетон расширения." : $"Need {ShipBayGridState.ExpandScrapCost} scrap.");
            }
            return;
        }

        if (holdingItem != null)
        {
            // SINGLE source of truth: use the exact rotation/flip shown in both ghost and preview!
            if (bay.CanPlace(holdingItem, col, row, holdRotSteps, holdFlipX, holdingOriginId, out string fail))
            {
                if (holdingFromShop)
                {
                    int price = GetOfferPrice(holdingItem);
                    if (!TrySpendScrap(price))
                    {
                        SetHint(GameSettingsService.IsRussian ? $"Не хватает лома (нужно {price})." : $"Need {price} scrap.");
                        return;
                    }
                    bay.Items.Add(new PlacedBayItem
                    {
                        Id = bay.NextItemId++,
                        Kind = holdingItem.Kind,
                        Module = holdingItem.Module,
                        Weapon = holdingItem.Weapon,
                        Col = col,
                        Row = row,
                        RotationSteps = holdRotSteps,
                        FlipX = holdFlipX
                    });
                    shopOffers.Remove(holdingItem);
                    CombatJuiceAudio.PlayCrit();
                }
                else
                {
                    holdingItem.Col = col;
                    holdingItem.Row = row;
                    holdingItem.RotationSteps = holdRotSteps;
                    holdingItem.FlipX = holdFlipX;
                    PickupAudioFeedback.PlayScrapClink();
                }
                CancelHolding();
                bay.RecomputeLinks();
                ApplyBayToShip();
                RefreshAll();
            }
            else
            {
                SetHint(fail);
            }
            return;
        }

        int[] occ = bay.BuildOccupancyMap(-1);
        int hitId = occ[idx];
        if (hitId >= 0)
        {
            PlacedBayItem hit = bay.Items.Find(x => x != null && x.Id == hitId);
            if (hit != null)
            {
                holdingItem = hit;
                holdingOriginId = hit.Id;
                holdingFromShop = false;
                holdRotSteps = hit.RotationSteps;
                holdFlipX = hit.FlipX;
                HideTooltip();
                SetHint(GameSettingsService.IsRussian
                    ? $"Перенос: {GetReadableItemName(hit)} ({hit.SizeLabel}). [R]/ПКМ — поворот | ЛКМ — поставить"
                    : $"Moving: {GetReadableItemName(hit)}. [R]/RMB rotate | LMB place");
                DrawPlacedItems();
                RefreshPreview();
                if (Mouse.current != null) UpdateCursorGhost(Mouse.current.position.ReadValue());
            }
        }
    }

    private void OnCellHoverEnter(int col, int row, RectTransform cellRt)
    {
        hoveredCol = col;
        hoveredRow = row;
        RefreshPreview();

        if (holdingItem == null)
        {
            int[] occ = bay.BuildOccupancyMap(-1);
            int hitId = occ[bay.Index(col, row)];
            if (hitId >= 0)
            {
                PlacedBayItem hit = bay.Items.Find(x => x != null && x.Id == hitId);
                if (hit != null) { ShowItemTooltip(hit, cellRt); return; }
            }
            HideTooltip();
        }
    }

    private void CancelHolding()
    {
        holdingItem = null;
        holdingFromShop = false;
        holdingOriginId = -1;
        ClearChildren(previewOverlay);
        ClearChildren(cursorGhostOverlay);
    }

    private static int GetOfferPrice(PlacedBayItem it)
    {
        if (it == null) return 0;
        if (it.Kind == BayItemKind.Weapon) return it.Rarity == ModuleRarity.Epic ? 65 : (it.IsLShaped ? 45 : 35);
        return it.Module != null ? Mathf.Max(20, it.Module.scrapCost) : 25;
    }

    private static string GetReadableItemName(PlacedBayItem it)
    {
        if (it == null) return string.Empty;
        if (it.Kind == BayItemKind.Module && it.Module != null)
            return string.IsNullOrWhiteSpace(it.Module.displayName) ? it.Module.name : it.Module.displayName;
        if (it.Kind == BayItemKind.Weapon && it.Weapon != null)
        {
            string n = it.Weapon.name;
            if (n.Contains("DrumAutocannon")) return "Барабанная автопушка";
            if (n.Contains("TwinPlasma")) return "Двойная плазма";
            if (n.Contains("SiegeBeam")) return "Осадный луч";
            if (n.Contains("ChainLightning")) return "Дуговой излучатель";
            if (n.Contains("HeavyRail")) return "Тяжёлый рельсотрон";
            if (n.Contains("HeavyTorpedo")) return "Тяжёлая торпеда";
            if (n.Contains("SwarmMissile")) return "Роевые ракеты";
            if (n.Contains("PulseStorm")) return "Импульсный шторм";
            if (n.Contains("PlasmaCutter")) return "Плазморез";
            if (n.Contains("EmpBlaster")) return "ЭМИ-бластер";
            if (n.Contains("LaserBlue")) return "Синий лазер";
            if (n.Contains("LaserRed")) return "Красный лазер";
            if (n.Contains("LaserGreen")) return "Зелёный лазер";
            return n.Replace("_WeaponData", string.Empty).Replace("_", " ");
        }
        return string.Empty;
    }

    private void RefreshAll()
    {
        if (panelRoot == null) return;
        bool ru = GameSettingsService.IsRussian;
        int wepNow = bay.CountInstalledWeapons();
        if (headerStatsText != null)
        {
            headerStatsText.text = ru
                ? $"ОРУЖИЕ: {wepNow} / {bay.MaxWeaponCount}   |   ЖЕТОНЫ РАСШИРЕНИЯ: +{bay.PendingExpandTokens}   |   ЛОМ: {GetScrap()}"
                : $"WEAPONS: {wepNow} / {bay.MaxWeaponCount}   |   EXPAND TOKENS: +{bay.PendingExpandTokens}   |   SCRAP: {GetScrap()}";
        }
        if (linksSummaryText != null) linksSummaryText.text = bay.BuildSummaryText(ru);
        if (legacyInvButtonGo != null) legacyInvButtonGo.SetActive(sceneController != null && sceneController.EnableLegacyRpgInventory);

        RefreshShipCardAndStats(ru);

        for (int r = 0; r < ShipBayGridState.GridRows; r++)
        {
            for (int c = 0; c < ShipBayGridState.GridCols; c++)
            {
                int idx = bay.Index(c, r);
                Image img = cellImages[idx];
                Image ret = cellReticles[idx];
                TMP_Text lbl = cellLabels[idx];
                if (img == null) continue;
                if (!bay.Unlocked[idx])
                {
                    bool frontier = bay.IsFrontierLockedCell(c, r);
                    img.color = frontier ? new Color(0.06f, 0.09f, 0.13f, 0.96f) : new Color(0.03f, 0.04f, 0.06f, 0.85f);
                    Color bCol = frontier
                        ? (bay.PendingExpandTokens > 0 ? new Color(0.45f, 1f, 0.68f, 0.95f) : new Color(0.86f, 0.78f, 0.56f, 0.78f))
                        : new Color(0.16f, 0.20f, 0.28f, 0.42f);
                    MenuTheme.EnsureBorder(img.gameObject, bCol, frontier ? 1.6f : 1.0f);
                    if (ret != null) ret.enabled = false;
                    if (lbl != null)
                    {
                        lbl.text = frontier ? (bay.PendingExpandTokens > 0 ? "+" : $"{ShipBayGridState.ExpandScrapCost}") : string.Empty;
                        lbl.color = bay.PendingExpandTokens > 0 ? new Color(0.42f, 1f, 0.68f, 1f) : new Color(0.95f, 0.84f, 0.55f, 0.85f);
                    }
                }
                else if (bay.WeaponZone[idx])
                {
                    // Unmistakable WEAPON MOUNT cell: bright cyan-gold frame + crisp reticle background!
                    img.color = new Color(0.05f, 0.22f, 0.28f, 0.96f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.28f, 0.96f, 1.0f, 1.0f), 2.3f);
                    if (ret != null)
                    {
                        ret.enabled = true;
                        ret.color = new Color(0.32f, 0.95f, 1f, 0.58f);
                    }
                    if (lbl != null) lbl.text = string.Empty;
                }
                else
                {
                    img.color = new Color(0.07f, 0.11f, 0.18f, 0.92f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.24f, 0.38f, 0.54f, 0.58f), 1.0f);
                    if (ret != null) ret.enabled = false;
                    if (lbl != null) lbl.text = string.Empty;
                }
            }
        }

        DrawPlacedItems();
        DrawAdjacencyLinks();
        DrawOffers();
        RefreshPreview();
    }

    private void RefreshShipCardAndStats(bool ru)
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        ShipDataSO ship = state != null ? state.ShipData : null;
        if (ship == null) return;

        if (shipIconImg != null)
        {
            shipIconImg.sprite = ship.shipIcon;
            shipIconImg.enabled = ship.shipIcon != null;
            shipIconImg.color = Color.white;
        }
        if (shipNameText != null) shipNameText.text = !string.IsNullOrWhiteSpace(ship.displayName) ? ship.displayName : ship.name;
        if (shipClassText != null) shipClassText.text = ru ? "Пользовательский корпус" : "Player Hull";

        float bSh = 0f, bAr = 0f, bHu = 0f, bCap = 0f, bReg = 0f, bSpd = 0f, bAcc = 0f;
        int modCount = 0;
        for (int i = 0; i < bay.Items.Count; i++)
        {
            PlacedBayItem it = bay.Items[i];
            if (it == null || it.Kind != BayItemKind.Module || it.Module == null) continue;
            modCount++;
            bSh += it.Module.shieldFlatBonus;
            bAr += it.Module.armorFlatBonus;
            bHu += it.Module.hullFlatBonus;
            bCap += it.Module.capacitorFlatBonus;
            bReg += it.Module.capacitorRechargeRateBonus;
            bSpd += it.Module.speedFlatBonus;
            bAcc += it.Module.accelerationFlatBonus;
        }

        float defMul = bay.DefenseBonusMultiplier;
        int defPct = Mathf.RoundToInt((defMul - 1f) * 100f);
        int enPct = Mathf.RoundToInt((1f - bay.EnergyCostMultiplier) * 100f);
        int rofPct = Mathf.RoundToInt(bay.FireRateBonusPercent);
        int shTotal = Mathf.RoundToInt((ship.maxShield + bSh) * defMul);
        int arTotal = Mathf.RoundToInt((ship.maxArmor + bAr) * defMul);
        int huTotal = Mathf.RoundToInt((ship.maxHull + bHu) * defMul);
        string defTag = defPct > 0 ? $" <color=#4de0ff>+{defPct}%*</color>" : string.Empty;
        if (shipStatsText != null)
        {
            shipStatsText.text = ru
                ? $"Скорость: {ship.maxSpeed + bSpd:0.#} <color=#58ff8a>(+{bSpd:0.#})</color>\n" +
                  $"Ускорение: {ship.acceleration + bAcc:0.#} <color=#58ff8a>(+{bAcc:0.#})</color>\n" +
                  $"Щит: {shTotal} <color=#58ff8a>(+{Mathf.RoundToInt(bSh * defMul)})</color>{defTag}\n" +
                  $"Броня: {arTotal} <color=#58ff8a>(+{Mathf.RoundToInt(bAr * defMul)})</color>{defTag}\n" +
                  $"Корпус: {huTotal} <color=#58ff8a>(+{Mathf.RoundToInt(bHu * defMul)})</color>{defTag}\n" +
                  $"Энергия: {Mathf.RoundToInt(ship.capacitor + bCap)} <color=#58ff8a>(+{Mathf.RoundToInt(bCap)})</color>\n" +
                  $"Реген эн.: {ship.capacitorRechargeRate + bReg:0.#} <color=#58ff8a>(+{bReg:0.#})</color>\n" +
                  $"Расход эн.: <color=#58ff8a>-{enPct}%</color>\n" +
                  $"Скорострел.: <color=#ffd858>+{rofPct}%</color>\n" +
                  $"Оружие: {bay.CountInstalledWeapons()}/{bay.MaxWeaponCount}  |  Мод.: {modCount}\n" +
                  $"<color=#4de0ff>*Связей активно: {bay.Links.Count}</color>"
                : $"Speed: {ship.maxSpeed + bSpd:0.#}\nAccel: {ship.acceleration + bAcc:0.#}\nShield: {shTotal}{defTag}\nArmor: {arTotal}{defTag}\nHull: {huTotal}{defTag}\nCap: {Mathf.RoundToInt(ship.capacitor + bCap)}\nRegen: {ship.capacitorRechargeRate + bReg:0.#}\nEnergy Cost: -{enPct}%\nROF: +{rofPct}%\nLinks: {bay.Links.Count}";
        }
    }

    private void DrawPlacedItems()
    {
        ClearChildren(itemsOverlay);
        List<Vector2Int> rel = new List<Vector2Int>(6);
        for (int i = 0; i < bay.Items.Count; i++)
        {
            PlacedBayItem it = bay.Items[i];
            if (it == null) continue;
            ItemGridShapeHelper.GetRelativeCells(it.Width, it.Height, it.IsLShaped, it.RotationSteps, it.FlipX, rel);
            Color accent = it.Kind == BayItemKind.Weapon ? new Color(0.24f, 0.94f, 1f, 1f) : new Color(0.95f, 0.78f, 0.28f, 1f);
            if (it.Rarity == ModuleRarity.Epic) accent = new Color(0.84f, 0.42f, 1f, 1f);

            float alpha = (holdingItem != null && holdingItem.Id == it.Id) ? 0.28f : 0.96f;
            for (int k = 0; k < rel.Count; k++)
            {
                int c = it.Col + rel[k].x;
                int r = it.Row + rel[k].y;
                GameObject tile = new GameObject($"Tile_{it.Id}_{k}", typeof(RectTransform), typeof(Image));
                tile.transform.SetParent(itemsOverlay, false);
                PositionCellRect(tile.GetComponent<RectTransform>(), c, r);
                Image bg = tile.GetComponent<Image>();
                Color col = Color.Lerp(new Color(0.08f, 0.14f, 0.22f, 1f), accent, 0.36f);
                col.a = alpha;
                bg.color = col;
                bg.raycastTarget = false;
                MenuTheme.EnsureBorder(tile, accent, 1.7f);
                // Ensure border child graphics never swallow clicks meant for the grid cells underneath!
                foreach (Graphic g in tile.GetComponentsInChildren<Graphic>(true))
                {
                    if (g != null) g.raycastTarget = false;
                }

                if (k == rel.Count - 1)
                {
                    TMP_Text badge = MenuTheme.CreateText("Size", tile.transform, it.SizeLabel, 8, FontStyles.Bold, MenuTheme.GoldAccentColor);
                    badge.alignment = TextAlignmentOptions.BottomRight;
                    badge.raycastTarget = false;
                    MenuTheme.SetAnchoredRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-3f, -2f));
                }
            }

            // Draw ONE clean centered item icon spanning the whole item silhouette!
            if (it.Icon != null)
            {
                int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
                for (int k = 0; k < rel.Count; k++)
                {
                    int c = it.Col + rel[k].x;
                    int r = it.Row + rel[k].y;
                    if (c < minC) minC = c; if (c > maxC) maxC = c;
                    if (r < minR) minR = r; if (r > maxR) maxR = r;
                }
                float spanW = (maxC - minC + 1) * CellSize + (maxC - minC) * CellGap;
                float spanH = (maxR - minR + 1) * CellSize + (maxR - minR) * CellGap;
                Image ico = new GameObject($"ItemIcon_{it.Id}", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                ico.transform.SetParent(itemsOverlay, false);
                ico.sprite = it.Icon;
                ico.color = new Color(1f, 1f, 1f, alpha);
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                RectTransform irt = ico.rectTransform;
                PinTopLeft(irt, minC * (CellSize + CellGap) + 4f, minR * (CellSize + CellGap) + 4f, spanW - 8f, spanH - 8f);
                irt.localScale = new Vector3(it.FlipX ? -1f : 1f, 1f, 1f);
                irt.localRotation = Quaternion.Euler(0f, 0f, -it.RotationSteps * 90f);
            }

            // Crisp active-link badge right on the top-left corner of the item (shows +N links!)
            int totalItemLinks = bay.CountItemLinks(it.Id, out int rwL, out int saL, out int ewL);
            if (totalItemLinks > 0)
            {
                Color badgeCol = rwL > 0 ? new Color(0.28f, 1f, 0.56f, 1f) : (saL > 0 ? new Color(0.32f, 0.86f, 1f, 1f) : new Color(1f, 0.82f, 0.28f, 1f));
                GameObject lb = new GameObject($"LinkBadge_{it.Id}", typeof(RectTransform), typeof(Image));
                lb.transform.SetParent(itemsOverlay, false);
                PinTopLeft(lb.GetComponent<RectTransform>(), it.Col * (CellSize + CellGap) + 2f, it.Row * (CellSize + CellGap) + 2f, 22f, 15f);
                Image lbImg = lb.GetComponent<Image>();
                lbImg.color = new Color(0.03f, 0.08f, 0.12f, 0.94f);
                lbImg.raycastTarget = false;
                MenuTheme.EnsureBorder(lb, badgeCol, 1.2f);
                foreach (Graphic lg in lb.GetComponentsInChildren<Graphic>(true))
                    if (lg != null) lg.raycastTarget = false;
                TMP_Text lbTxt = MenuTheme.CreateText("T", lb.transform, $"+{totalItemLinks}", 9, FontStyles.Bold, badgeCol);
                lbTxt.alignment = TextAlignmentOptions.Center;
                lbTxt.raycastTarget = false;
                PinTopLeft(lbTxt.rectTransform, 0f, 0f, 22f, 15f);
            }
        }
    }

    private void DrawAdjacencyLinks()
    {
        ClearChildren(linksOverlay);
        for (int i = 0; i < bay.Links.Count; i++)
        {
            BayAdjacencyLink lk = bay.Links[i];
            DrawLinkBeam(linksOverlay, lk.CellA, lk.CellB, lk.Kind, false);
        }
        foreach (Graphic g in linksOverlay.GetComponentsInChildren<Graphic>(true))
            if (g != null) g.raycastTarget = false;
    }

    private static void DrawLinkBeam(Transform parent, Vector2Int cellA, Vector2Int cellB, BayLinkKind kind, bool isPreview)
    {
        Vector2 a = CellCenter(cellA.x, cellA.y);
        Vector2 b = CellCenter(cellB.x, cellB.y);
        Vector2 mid = (a + b) * 0.5f;
        bool horizontal = cellA.x != cellB.x;
        Color col = kind == BayLinkKind.ReactorWeapon
            ? new Color(0.24f, 1f, 0.54f, isPreview ? 0.95f : 0.92f)
            : (kind == BayLinkKind.ShieldArmor ? new Color(0.28f, 0.86f, 1f, isPreview ? 0.95f : 0.92f) : new Color(1f, 0.84f, 0.24f, isPreview ? 0.95f : 0.92f));

        // Soft glowing outer bus bar
        GameObject glow = new GameObject("LinkGlow", typeof(RectTransform), typeof(Image));
        glow.transform.SetParent(parent, false);
        RectTransform grt = glow.GetComponent<RectTransform>();
        grt.anchorMin = grt.anchorMax = new Vector2(0f, 1f);
        grt.pivot = new Vector2(0.5f, 0.5f);
        grt.anchoredPosition = mid;
        grt.sizeDelta = horizontal ? new Vector2(28f, 12f) : new Vector2(12f, 28f);
        Image gImg = glow.GetComponent<Image>();
        gImg.color = new Color(col.r, col.g, col.b, isPreview ? 0.45f : 0.36f);
        gImg.raycastTarget = false;

        // Crisp bright inner core line
        GameObject core = new GameObject("LinkCore", typeof(RectTransform), typeof(Image));
        core.transform.SetParent(parent, false);
        RectTransform crt = core.GetComponent<RectTransform>();
        crt.anchorMin = crt.anchorMax = new Vector2(0f, 1f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = mid;
        crt.sizeDelta = horizontal ? new Vector2(24f, 4f) : new Vector2(4f, 24f);
        Image cImg = core.GetComponent<Image>();
        cImg.color = Color.Lerp(col, Color.white, 0.38f);
        cImg.raycastTarget = false;

        // End node dots connecting both touched cells cleanly
        Vector2 endOffset = horizontal ? new Vector2(11f, 0f) : new Vector2(0f, 11f);
        for (int s = -1; s <= 1; s += 2)
        {
            GameObject dot = new GameObject("LinkNode", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(parent, false);
            RectTransform drt = dot.GetComponent<RectTransform>();
            drt.anchorMin = drt.anchorMax = new Vector2(0f, 1f);
            drt.pivot = new Vector2(0.5f, 0.5f);
            drt.anchoredPosition = mid + endOffset * s;
            drt.sizeDelta = new Vector2(8f, 8f);
            Image dImg = dot.GetComponent<Image>();
            dImg.color = Color.white;
            dImg.raycastTarget = false;
        }
    }

    private void RefreshPreview()
    {
        ClearChildren(previewOverlay);
        if (holdingItem == null || hoveredCol < -2 || hoveredRow < -2) return;

        bool ok = bay.CanPlace(holdingItem, hoveredCol, hoveredRow, holdRotSteps, holdFlipX, holdingOriginId, out string failReason);
        if (!ok && !string.IsNullOrEmpty(failReason))
        {
            SetHint(failReason);
        }
        Color col = ok ? new Color(0.20f, 1f, 0.52f, 0.44f) : new Color(1f, 0.24f, 0.24f, 0.48f);

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(holdingItem.Width, holdingItem.Height, holdingItem.IsLShaped, holdRotSteps, holdFlipX, rel);
        int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
        for (int k = 0; k < rel.Count; k++)
        {
            int c = hoveredCol + rel[k].x;
            int r = hoveredRow + rel[k].y;
            if (c < minC) minC = c; if (c > maxC) maxC = c;
            if (r < minR) minR = r; if (r > maxR) maxR = r;
            if (c < 0 || c >= ShipBayGridState.GridCols || r < 0 || r >= ShipBayGridState.GridRows) continue;
            GameObject p = new GameObject($"Prev_{k}", typeof(RectTransform), typeof(Image));
            p.transform.SetParent(previewOverlay, false);
            PositionCellRect(p.GetComponent<RectTransform>(), c, r);
            Image img = p.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            MenuTheme.EnsureBorder(p, ok ? new Color(0.32f, 1f, 0.62f, 0.95f) : new Color(1f, 0.35f, 0.35f, 0.95f), 1.6f);
            foreach (Graphic g in p.GetComponentsInChildren<Graphic>(true))
                if (g != null) g.raycastTarget = false;
        }

        // Draw crisp item icon right over the snapped preview cells!
        if (holdingItem.Icon != null && minC <= maxC && minR <= maxR)
        {
            float spanW = (maxC - minC + 1) * CellSize + (maxC - minC) * CellGap;
            float spanH = (maxR - minR + 1) * CellSize + (maxR - minR) * CellGap;
            Image ico = new GameObject("PrevIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ico.transform.SetParent(previewOverlay, false);
            ico.sprite = holdingItem.Icon;
            ico.color = new Color(1f, 1f, 1f, 0.85f);
            ico.preserveAspect = true;
            ico.raycastTarget = false;
            RectTransform irt = ico.rectTransform;
            PinTopLeft(irt, minC * (CellSize + CellGap) + 4f, minR * (CellSize + CellGap) + 4f, spanW - 8f, spanH - 8f);
            irt.localScale = new Vector3(holdFlipX ? -1f : 1f, 1f, 1f);
            irt.localRotation = Quaternion.Euler(0f, 0f, -holdRotSteps * 90f);
        }

        // Preview live adjacency links that WILL activate when dropped here!
        if (ok)
        {
            List<BayAdjacencyLink> prevLinks = new List<BayAdjacencyLink>(4);
            bay.PreviewLinksAt(holdingItem, hoveredCol, hoveredRow, holdRotSteps, holdFlipX, holdingOriginId, prevLinks);
            for (int li = 0; li < prevLinks.Count; li++)
            {
                DrawLinkBeam(previewOverlay, prevLinks[li].CellA, prevLinks[li].CellB, prevLinks[li].Kind, true);
            }
            if (prevLinks.Count > 0)
            {
                SetHint(GameSettingsService.IsRussian
                    ? $"★ Создаст связей: +{prevLinks.Count} (подсвечены шинами!)"
                    : $"★ Will activate +{prevLinks.Count} link(s)!");
            }
        }
    }

    private void UpdateCursorGhost(Vector2 screenPos)
    {
        ClearChildren(cursorGhostOverlay);
        if (holdingItem == null || cursorGhostOverlay == null || panelRoot == null) return;
        Camera uiCam = ResolveUiCamera();
        if (hoveredCol >= -1 && hoveredRow >= -1 &&
            RectTransformUtility.RectangleContainsScreenPoint(gridBoard, screenPos, uiCam))
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(cursorGhostOverlay, screenPos, uiCam, out Vector2 localPt)) return;

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(holdingItem.Width, holdingItem.Height, holdingItem.IsLShaped, holdRotSteps, holdFlipX, rel);
        ComputeCenterAnchor(holdingItem, holdRotSteps, holdFlipX, out float cx, out float cy);
        Color accent = holdingItem.Kind == BayItemKind.Weapon ? new Color(0.24f, 0.94f, 1f, 0.65f) : new Color(0.95f, 0.78f, 0.28f, 0.65f);
        float stride = CellSize + CellGap;

        int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
        for (int k = 0; k < rel.Count; k++)
        {
            if (rel[k].x < minC) minC = rel[k].x; if (rel[k].x > maxC) maxC = rel[k].x;
            if (rel[k].y < minR) minR = rel[k].y; if (rel[k].y > maxR) maxR = rel[k].y;
            GameObject g = new GameObject($"Ghost_{k}", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(cursorGhostOverlay, false);
            RectTransform rt = g.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            // Cursor is centered right in the middle of the item shape!
            rt.anchoredPosition = localPt + new Vector2((rel[k].x - cx) * stride, -(rel[k].y - cy) * stride);
            rt.sizeDelta = new Vector2(CellSize - 4f, CellSize - 4f);
            Image img = g.GetComponent<Image>();
            img.color = accent;
            img.raycastTarget = false;
            MenuTheme.EnsureBorder(g, Color.white, 1.2f);
            foreach (Graphic cg in g.GetComponentsInChildren<Graphic>(true))
                if (cg != null) cg.raycastTarget = false;
        }

        if (holdingItem.Icon != null && minC <= maxC && minR <= maxR)
        {
            float spanW = (maxC - minC + 1) * CellSize + (maxC - minC) * CellGap;
            float spanH = (maxR - minR + 1) * CellSize + (maxR - minR) * CellGap;
            Image ico = new GameObject("GhostIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ico.transform.SetParent(cursorGhostOverlay, false);
            ico.sprite = holdingItem.Icon;
            ico.color = new Color(1f, 1f, 1f, 0.90f);
            ico.preserveAspect = true;
            ico.raycastTarget = false;
            RectTransform irt = ico.rectTransform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = localPt;
            irt.sizeDelta = new Vector2(spanW - 8f, spanH - 8f);
            irt.localScale = new Vector3(holdFlipX ? -1f : 1f, 1f, 1f);
            irt.localRotation = Quaternion.Euler(0f, 0f, -holdRotSteps * 90f);
        }
    }

    private void DrawOffers()
    {
        ClearChildren(offersContainer);
        bool ru = GameSettingsService.IsRussian;
        bool wepCapReached = bay.CountInstalledWeapons() >= bay.MaxWeaponCount;
        for (int i = 0; i < shopOffers.Count; i++)
        {
            PlacedBayItem offer = shopOffers[i];
            if (offer == null) continue;
            int price = GetOfferPrice(offer);
            bool blockedByCap = offer.Kind == BayItemKind.Weapon && wepCapReached;
            GameObject card = new GameObject($"Offer_{i}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
            card.transform.SetParent(offersContainer, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(284f, 64f);
            Color border = blockedByCap
                ? new Color(1f, 0.34f, 0.34f, 0.95f)
                : (offer.Kind == BayItemKind.Weapon ? new Color(0.26f, 0.94f, 1f, 1f) : MenuTheme.GoldAccentColor);
            card.GetComponent<Image>().color = holdingItem == offer ? new Color(0.14f, 0.30f, 0.42f, 0.98f) : new Color(0.06f, 0.11f, 0.18f, 0.96f);
            MenuTheme.EnsureBorder(card, border, holdingItem == offer ? 2.2f : 1.3f);

            if (offer.Icon != null)
            {
                Image ico = new GameObject("Ico", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                ico.transform.SetParent(card.transform, false);
                ico.sprite = offer.Icon;
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                PinTopLeft(ico.rectTransform, 8f, 10f, 44f, 44f);
            }

            string tag = offer.Kind == BayItemKind.Weapon ? (ru ? "ОРУЖИЕ" : "WEAPON") : (ru ? "МОДУЛЬ" : "MODULE");
            string capWarn = blockedByCap ? (ru ? " <color=#ff6464>(ЛИМИТ)</color>" : " <color=#ff6464>(CAP)</color>") : string.Empty;
            TMP_Text t = MenuTheme.CreateText("Txt", card.transform,
                $"{GetReadableItemName(offer)}{capWarn}\n<color=#a8cbe4>{tag} · {offer.SizeLabel} · {price} лома</color>", 11, FontStyles.Bold, Color.white);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.raycastTarget = false;
            PinTopLeft(t.rectTransform, 60f, 6f, 214f, 52f);

            RectTransform cardRt = card.GetComponent<RectTransform>();
            card.GetComponent<Button>().onClick.AddListener(() =>
            {
                holdingItem = offer;
                holdingFromShop = true;
                holdingOriginId = -1;
                holdRotSteps = 0;
                holdFlipX = false;
                HideTooltip();
                SetHint(ru ? $"Выбран: {GetReadableItemName(offer)} ({offer.SizeLabel}). [R] — поворот | ПКМ — отмена | ЛКМ — поставить." : $"Picked {GetReadableItemName(offer)}");
                DrawOffers();
                if (Mouse.current != null) UpdateCursorGhost(Mouse.current.position.ReadValue());
            });

            EventTrigger trig = card.GetComponent<EventTrigger>();
            EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => ShowItemTooltip(offer, cardRt));
            trig.triggers.Add(enter);
            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => HideTooltip());
            trig.triggers.Add(exit);
        }
    }

    private void ShowItemTooltip(PlacedBayItem it, RectTransform sourceRt)
    {
        if (it == null || tooltipRect == null) return;
        bool ru = GameSettingsService.IsRussian;
        Color accent = it.Kind == BayItemKind.Weapon ? new Color(0.28f, 0.94f, 1f, 1f) : MenuTheme.GoldAccentColor;
        if (it.Rarity == ModuleRarity.Epic) accent = new Color(0.84f, 0.42f, 1f, 1f);

        tooltipIcon.sprite = it.Icon;
        tooltipIcon.enabled = it.Icon != null;
        tooltipTitle.text = GetReadableItemName(it);
        tooltipTitle.color = accent;
        string kindTxt = it.Kind == BayItemKind.Weapon ? (ru ? "ОРУЖИЕ" : "WEAPON") : (ru ? "МОДУЛЬ" : "MODULE");
        tooltipMeta.text = $"{kindTxt}  ·  {it.SizeLabel}  ·  {it.Rarity}";

        int itemLinks = bay.CountItemLinks(it.Id, out int rwL, out int saL, out int ewL);
        if (it.Kind == BayItemKind.Weapon && it.Weapon != null)
        {
            WeaponDataSO w = it.Weapon;
            float baseDps = w.cooldown > 0.01f ? w.damage / w.cooldown : w.damage;
            float rofMul = 1f + ewL * 0.09f;
            float effCd = w.cooldown / rofMul;
            float effDps = baseDps * rofMul;
            float enMul = Mathf.Max(0.55f, 1f - rwL * 0.10f);
            float effEn = w.capacitorPerShot * enMul;
            string cdLine = ewL > 0
                ? $"Перезарядка: {w.cooldown:0.##} → <color=#ffd858>{effCd:0.##} с (+{ewL * 9}% связь!)</color>"
                : $"Перезарядка: {w.cooldown:0.##} с";
            string dpsLine = ewL > 0
                ? $"DPS: <b>{baseDps:0.#}</b> → <color=#ffd858><b>{effDps:0.#}</b></color>"
                : $"DPS: <b>{baseDps:0.#}</b>";
            string enLine = rwL > 0
                ? $"Энергия: {w.capacitorPerShot:0.#} → <color=#58ff8a>{effEn:0.##} (-{rwL * 10}% связь!)</color>"
                : $"Энергия/выстр.: {w.capacitorPerShot:0.#}";
            string hint = itemLinks > 0
                ? $"<color=#4de0ff>Активных связей: {itemLinks}</color>"
                : "<color=#58ff8a>Связь: рядом с Реакт. (-10% эн.) или Двиг. (+9% скор.)</color>";
            tooltipBody.text = ru
                ? $"Урон: <b>{w.damage:0.#}</b>  |  {dpsLine}\n{cdLine}\nДальность: {w.maxRange:0.#} м  |  {w.firingAngle:0}°\n{enLine}\n\n{hint}"
                : $"Dmg: {w.damage:0.#} | DPS: {effDps:0.#}\nCD: {effCd:0.##}s | Energy: {effEn:0.##}\nLinks: {itemLinks}";
        }
        else if (it.Module != null)
        {
            ModuleDataSO m = it.Module;
            float defM = 1f + saL * 0.12f;
            List<string> lines = new List<string>(8);
            if (m.shieldFlatBonus > 0f) lines.Add(saL > 0 ? $"+{m.shieldFlatBonus:0} → <color=#4de0ff>+{m.shieldFlatBonus * defM:0} щита (+{saL * 12}%)</color>" : $"+{m.shieldFlatBonus:0} к щиту");
            if (m.armorFlatBonus > 0f) lines.Add(saL > 0 ? $"+{m.armorFlatBonus:0} → <color=#4de0ff>+{m.armorFlatBonus * defM:0} брони (+{saL * 12}%)</color>" : $"+{m.armorFlatBonus:0} к броне");
            if (m.hullFlatBonus > 0f) lines.Add(saL > 0 ? $"+{m.hullFlatBonus:0} → <color=#4de0ff>+{m.hullFlatBonus * defM:0} корпуса (+{saL * 12}%)</color>" : $"+{m.hullFlatBonus:0} к корпусу");
            if (m.capacitorFlatBonus > 0f) lines.Add($"+{m.capacitorFlatBonus:0} к энергии");
            if (m.capacitorRechargeRateBonus > 0f) lines.Add($"+{m.capacitorRechargeRateBonus:0.##} реген энергии");
            if (m.speedFlatBonus > 0f) lines.Add($"+{m.speedFlatBonus:0.##} скорость");
            if (m.accelerationFlatBonus > 0f) lines.Add($"+{m.accelerationFlatBonus:0.##} ускорение");
            lines.Add("");
            if (itemLinks > 0)
            {
                lines.Add($"<color=#4de0ff>Активных связей: {itemLinks}</color>");
            }
            else if (m.capacitorFlatBonus > 0f || m.speedFlatBonus > 0f)
                lines.Add("<color=#58ff8a>Связь: ставьте рядом с оружием!</color>");
            else
                lines.Add("<color=#4de0ff>Связь: Щит + Броня = +12% защ.!</color>");
            tooltipBody.text = string.Join("\n", lines);
        }

        tooltipRect.gameObject.SetActive(true);
        tooltipRect.SetAsLastSibling();
        if (windowBox != null && sourceRt != null)
        {
            Vector3 worldPos = sourceRt.position;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                windowBox,
                RectTransformUtility.WorldToScreenPoint(null, worldPos),
                null,
                out Vector2 lp);
            float x = Mathf.Clamp(lp.x + 12f, -470f, 220f);
            float y = Mathf.Clamp(lp.y - 12f, -155f, 240f);
            tooltipRect.anchoredPosition = new Vector2(x, y);
        }
    }

    private void HideTooltip()
    {
        if (tooltipRect != null) tooltipRect.gameObject.SetActive(false);
    }

    private void SetHint(string text)
    {
        if (statusHintText != null) statusHintText.text = text;
    }

    private static Vector2 CellCenter(int col, int row)
    {
        return new Vector2(col * (CellSize + CellGap) + CellSize * 0.5f, -(row * (CellSize + CellGap) + CellSize * 0.5f));
    }

    private static void PositionCellRect(RectTransform rt, int col, int row)
    {
        PinTopLeft(rt, col * (CellSize + CellGap), row * (CellSize + CellGap), CellSize, CellSize);
    }

    private static void PinTopLeft(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static RectTransform CreateCardPanel(Transform parent, string name, float x, float y, float w, float h, Color bgCol, Color borderCol)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        PinTopLeft(rt, x, y, w, h);
        go.GetComponent<Image>().color = bgCol;
        MenuTheme.EnsureBorder(go, borderCol, 1.4f);
        return rt;
    }

    private static void ClearChildren(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            GameObject go = t.GetChild(i).gameObject;
            go.SetActive(false);
            Destroy(go);
        }
    }

    private static Sprite GetReticleSprite()
    {
        if (cachedReticleSprite != null) return cachedReticleSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float dx = x - c, dy = y - c;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            bool ring = Mathf.Abs(r - 16f) < 1.9f;
            bool outerRing = Mathf.Abs(r - 24f) < 1.0f && (Mathf.Abs(dx) > 6f && Mathf.Abs(dy) > 6f);
            bool ticks = (Mathf.Abs(dx) < 1.4f && r >= 10f && r <= 26f) || (Mathf.Abs(dy) < 1.4f && r >= 10f && r <= 26f);
            bool dot = r < 2.2f;
            float a = (ring || ticks || dot) ? 0.92f : (outerRing ? 0.52f : 0f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, true);
        cachedReticleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedReticleSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedReticleSprite;
    }

    private void EnsureUi()
    {
        if (panelRoot != null) return;
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        bool ru = GameSettingsService.IsRussian;
        panelRoot = new GameObject("ShipBayGridPanel", typeof(RectTransform), typeof(Image));
        panelRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRt = panelRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero; rootRt.offsetMax = Vector2.zero;
        panelRoot.GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.06f, 0.88f);

        GameObject winGo = new GameObject("BayWindow", typeof(RectTransform), typeof(Image));
        winGo.transform.SetParent(panelRoot.transform, false);
        windowBox = winGo.GetComponent<RectTransform>();
        windowBox.anchorMin = new Vector2(0.5f, 0.5f);
        windowBox.anchorMax = new Vector2(0.5f, 0.5f);
        windowBox.pivot = new Vector2(0.5f, 0.5f);
        windowBox.anchoredPosition = Vector2.zero;
        windowBox.sizeDelta = new Vector2(980f, 540f);
        winGo.GetComponent<Image>().color = new Color(0.03f, 0.07f, 0.12f, 0.98f);
        MenuTheme.EnsureBorder(winGo, MenuTheme.PrimaryFrameOutline, 1.8f);

        // Left column: Rock-solid ShipCard + StatsCard (never drifts!)
        RectTransform shipCard = CreateCardPanel(windowBox, "ShipCard", 18f, 18f, 192f, 152f, new Color(0.04f, 0.09f, 0.14f, 0.98f), MenuTheme.PrimaryFrameOutline);
        shipIconImg = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shipIconImg.transform.SetParent(shipCard, false);
        shipIconImg.preserveAspect = true;
        shipIconImg.raycastTarget = false;
        PinTopLeft(shipIconImg.rectTransform, 44f, 14f, 104f, 76f);
        shipNameText = MenuTheme.CreateText("Name", shipCard, string.Empty, 14, FontStyles.Bold, Color.white);
        shipNameText.alignment = TextAlignmentOptions.Center;
        PinTopLeft(shipNameText.rectTransform, 8f, 96f, 176f, 24f);
        shipClassText = MenuTheme.CreateText("Class", shipCard, string.Empty, 10, FontStyles.Normal, new Color(0.76f, 0.86f, 0.96f, 0.85f));
        shipClassText.alignment = TextAlignmentOptions.Center;
        PinTopLeft(shipClassText.rectTransform, 8f, 122f, 176f, 20f);

        RectTransform statsCard = CreateCardPanel(windowBox, "StatsCard", 18f, 182f, 192f, 340f, new Color(0.04f, 0.09f, 0.14f, 0.98f), MenuTheme.PrimaryFrameOutline);
        TMP_Text statsHeader = MenuTheme.CreateText("Header", statsCard, ru ? "ХАРАКТЕРИСТИКИ" : "STATS", 13, FontStyles.Bold, Color.white);
        statsHeader.alignment = TextAlignmentOptions.Center;
        PinTopLeft(statsHeader.rectTransform, 8f, 12f, 176f, 26f);
        shipStatsText = MenuTheme.CreateText("Body", statsCard, string.Empty, 12, FontStyles.Normal, new Color(0.88f, 0.93f, 0.98f, 1f));
        shipStatsText.alignment = TextAlignmentOptions.TopLeft;
        PinTopLeft(shipStatsText.rectTransform, 14f, 48f, 166f, 276f);

        // Header
        TMP_Text title = MenuTheme.CreateText("Title", windowBox, ru ? "ОТСЕК КОРАБЛЯ" : "SHIP BAY", 18, FontStyles.Bold, new Color(0.32f, 0.92f, 1f, 1f));
        title.alignment = TextAlignmentOptions.MidlineLeft;
        PinTopLeft(title.rectTransform, 226f, 14f, 460f, 28f);

        headerStatsText = MenuTheme.CreateText("HeaderStats", windowBox, string.Empty, 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
        headerStatsText.alignment = TextAlignmentOptions.MidlineLeft;
        PinTopLeft(headerStatsText.rectTransform, 226f, 44f, 620f, 22f);

        // Center: Dense 8x6 grid with crisp weapon reticle icons
        float bw = ShipBayGridState.GridCols * CellSize + (ShipBayGridState.GridCols - 1) * CellGap;
        float bh = ShipBayGridState.GridRows * CellSize + (ShipBayGridState.GridRows - 1) * CellGap;
        GameObject boardGo = new GameObject("BayGridBoard", typeof(RectTransform));
        boardGo.transform.SetParent(windowBox, false);
        gridBoard = boardGo.GetComponent<RectTransform>();
        PinTopLeft(gridBoard, 226f, 82f, bw, bh);

        Sprite reticleSp = GetReticleSprite();
        for (int r = 0; r < ShipBayGridState.GridRows; r++)
        {
            for (int c = 0; c < ShipBayGridState.GridCols; c++)
            {
                int cc = c, rr = r, idx = bay.Index(c, r);
                GameObject cell = new GameObject($"Cell_{c}_{r}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
                cell.transform.SetParent(gridBoard, false);
                RectTransform cellRt = cell.GetComponent<RectTransform>();
                PositionCellRect(cellRt, c, r);
                cellImages[idx] = cell.GetComponent<Image>();

                Image retImg = new GameObject("Reticle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                retImg.transform.SetParent(cell.transform, false);
                retImg.sprite = reticleSp;
                retImg.preserveAspect = true;
                retImg.raycastTarget = false;
                retImg.enabled = false;
                PinTopLeft(retImg.rectTransform, 6f, 6f, CellSize - 12f, CellSize - 12f);
                cellReticles[idx] = retImg;

                TMP_Text lbl = MenuTheme.CreateText("Lbl", cell.transform, string.Empty, 10, FontStyles.Bold, new Color(0.75f, 0.90f, 1f, 0.65f));
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.raycastTarget = false;
                PinTopLeft(lbl.rectTransform, 0f, 0f, CellSize, CellSize);
                cellLabels[idx] = lbl;

                // Grid clicks & drag-and-drop are handled directly in Update() via TryScreenPointToGridCell
                // so neither _Border overlays nor multi-slot tiles can ever swallow input!
                foreach (Graphic cg in cell.GetComponentsInChildren<Graphic>(true))
                {
                    if (cg != null && cg != cellImages[idx]) cg.raycastTarget = false;
                }
                EventTrigger trig = cell.GetComponent<EventTrigger>();
                EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => { if (holdingItem == null) HideTooltip(); });
                trig.triggers.Add(exit);
            }
        }

        itemsOverlay = new GameObject("ItemsOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        itemsOverlay.SetParent(gridBoard, false);
        PinTopLeft(itemsOverlay, 0f, 0f, bw, bh);

        linksOverlay = new GameObject("LinksOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        linksOverlay.SetParent(gridBoard, false);
        PinTopLeft(linksOverlay, 0f, 0f, bw, bh);

        previewOverlay = new GameObject("PreviewOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        previewOverlay.SetParent(gridBoard, false);
        PinTopLeft(previewOverlay, 0f, 0f, bw, bh);

        // Action buttons row below grid (Rotate + Cancel/RMB + Sell — great for mouse & touch!)
        MakeActionButtonObj(windowBox, "RotBtn", ru ? "ПОВЕРНУТЬ (R)" : "ROTATE (R)", 226f, 418f, 128f, 30f, () =>
        {
            if (holdingItem != null) RotateHeldItem();
        });
        cancelHoldButtonGo = MakeActionButtonObj(windowBox, "CancelHoldBtn", ru ? "ОТМЕНА (ПКМ)" : "CANCEL (RMB)", 360f, 418f, 118f, 30f, () =>
        {
            CancelHolding();
            RefreshAll();
        });
        cancelHoldButtonGo.SetActive(false);
        sellHoldButtonGo = MakeActionButtonObj(windowBox, "SellHoldBtn", ru ? "ПРОДАТЬ" : "SELL", 484f, 418f, 128f, 30f, SellHeldItem);
        sellHoldButtonText = sellHoldButtonGo.GetComponentInChildren<TMP_Text>();
        sellHoldButtonGo.SetActive(false);

        TMP_Text legend = MenuTheme.CreateText("Legend", windowBox,
            ru ? "<color=#44f2ff>ПРИЦЕЛ</color> — оружие (от 1x2)  |  <color=#7ef59e>[+]</color> — открыть клетку за лом"
               : "<color=#44f2ff>RETICLE</color> — weapons (min 1x2)  |  <color=#7ef59e>[+]</color> — unlock cell",
            10, FontStyles.Normal, new Color(0.82f, 0.90f, 0.96f, 0.92f));
        legend.alignment = TextAlignmentOptions.MidlineLeft;
        PinTopLeft(legend.rectTransform, 226f, 452f, 434f, 20f);

        linksSummaryText = MenuTheme.CreateText("LinksSummary", windowBox, string.Empty, 11, FontStyles.Bold, new Color(0.32f, 1f, 0.64f, 1f));
        PinTopLeft(linksSummaryText.rectTransform, 226f, 474f, 434f, 22f);

        statusHintText = MenuTheme.CreateText("StatusHint", windowBox, string.Empty, 11, FontStyles.Normal, new Color(0.84f, 0.90f, 0.96f, 0.95f));
        PinTopLeft(statusHintText.rectTransform, 226f, 498f, 434f, 32f);

        // Right column: Offers / Shop
        TMP_Text shopTitle = MenuTheme.CreateText("ShopTitle", windowBox, ru ? "ПРЕДЛОЖЕНИЯ / ТРЮМ" : "OFFERS / LOOT", 13, FontStyles.Bold, new Color(0.95f, 0.80f, 0.30f, 1f));
        PinTopLeft(shopTitle.rectTransform, 676f, 80f, 284f, 24f);

        GameObject offGo = new GameObject("OffersList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        offGo.transform.SetParent(windowBox, false);
        offersContainer = offGo.GetComponent<RectTransform>();
        PinTopLeft(offersContainer, 676f, 108f, 284f, 286f);
        VerticalLayoutGroup vlg = offGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        MakeActionButtonObj(windowBox, "RerollBtn", ru ? $"ОБНОВИТЬ ({RerollCost} лома)" : $"REROLL ({RerollCost})", 676f, 404f, 178f, 30f, () =>
        {
            if (TrySpendScrap(RerollCost)) { RollOffers(); RefreshAll(); }
            else SetHint(ru ? $"Нужно {RerollCost} лома для обновления." : $"Need {RerollCost} scrap.");
        });
        legacyInvButtonGo = MakeActionButtonObj(windowBox, "LegacyInvBtn", ru ? "РПГ [I]" : "RPG [I]", 862f, 404f, 98f, 30f, () =>
        {
            SetOpen(false);
            sceneController?.OpenLegacyRpgInventory();
        });
        MakeActionButtonObj(windowBox, "PortalBtn", ru ? "В ПОРТАЛ" : "TO PORTAL", 676f, 444f, 284f, 36f, () => SetOpen(false));
        MakeActionButtonObj(windowBox, "CloseBtn", ru ? "Закрыть" : "Close", 854f, 14f, 106f, 28f, () => SetOpen(false));

        // Floating item description tooltip (hidden until hover)
        tooltipRect = CreateCardPanel(windowBox, "ItemTooltip", 0f, 0f, 268f, 198f, new Color(0.02f, 0.05f, 0.09f, 0.98f), new Color(0.32f, 0.92f, 1f, 0.95f));
        tooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRect.pivot = new Vector2(0f, 1f);
        tooltipRect.GetComponent<Image>().raycastTarget = false;
        tooltipIcon = new GameObject("TipIco", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        tooltipIcon.transform.SetParent(tooltipRect, false);
        tooltipIcon.preserveAspect = true; tooltipIcon.raycastTarget = false;
        PinTopLeft(tooltipIcon.rectTransform, 10f, 10f, 40f, 40f);
        tooltipTitle = MenuTheme.CreateText("TipTitle", tooltipRect, string.Empty, 12, FontStyles.Bold, Color.white);
        tooltipTitle.raycastTarget = false;
        PinTopLeft(tooltipTitle.rectTransform, 58f, 8f, 200f, 22f);
        tooltipMeta = MenuTheme.CreateText("TipMeta", tooltipRect, string.Empty, 10, FontStyles.Normal, new Color(0.76f, 0.86f, 0.96f, 0.90f));
        tooltipMeta.raycastTarget = false;
        PinTopLeft(tooltipMeta.rectTransform, 58f, 30f, 200f, 18f);
        tooltipBody = MenuTheme.CreateText("TipBody", tooltipRect, string.Empty, 11, FontStyles.Normal, Color.white);
        tooltipBody.alignment = TextAlignmentOptions.TopLeft;
        tooltipBody.raycastTarget = false;
        PinTopLeft(tooltipBody.rectTransform, 10f, 56f, 248f, 134f);
        tooltipRect.gameObject.SetActive(false);

        cursorGhostOverlay = new GameObject("CursorGhostOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        cursorGhostOverlay.SetParent(windowBox, false);
        cursorGhostOverlay.anchorMin = Vector2.zero; cursorGhostOverlay.anchorMax = Vector2.one;
        cursorGhostOverlay.offsetMin = Vector2.zero; cursorGhostOverlay.offsetMax = Vector2.zero;

        panelRoot.SetActive(false);
    }

    private static GameObject MakeActionButtonObj(Transform parent, string name, string label, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        PinTopLeft(go.GetComponent<RectTransform>(), x, y, w, h);
        go.GetComponent<Image>().color = new Color(0.08f, 0.17f, 0.27f, 0.96f);
        MenuTheme.EnsureBorder(go, MenuTheme.PrimaryFrameOutline, 1.3f);
        TMP_Text t = MenuTheme.CreateText("Text", go.transform, label, 11, FontStyles.Bold, Color.white);
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        PinTopLeft(t.rectTransform, 2f, 2f, w - 4f, h - 4f);
        go.GetComponent<Button>().onClick.AddListener(onClick);
        return go;
    }
}
