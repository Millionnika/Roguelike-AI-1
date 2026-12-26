using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Unified dense 8x6 ship cargo bay UI (center-out unlockable grid, opened after clearing a sector or via [I]/[G]).
/// Features:
/// - Left ship portrait + live recalculated stats card.
/// - Dense 8x6 tile grid (2px gap) starting from the center core with bright outlined weapon mount cells.
/// - Hard weapon slot cap enforced visually and mechanically.
/// - Real-time mouse drag & drop + live rotation [R] / RMB while holding an item.
/// - Automatic left/right symmetry for L-shaped 3-cell items (zero extra buttons needed).
/// - Live neon adjacency link lines between touching cells (Reactor + Wep, Shield + Armor, Engine + Wep).
/// - Shop / loot offers tray with reroll + Go to Portal button.
/// </summary>
public sealed class ShipBayGodOfWeaponsUI : MonoBehaviour
{
    private const float CellSize = 52f;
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
    private Image shipIconImg;
    private TMP_Text shipNameText;
    private TMP_Text shipClassText;
    private TMP_Text shipStatsText;
    private TMP_Text headerStatsText;
    private TMP_Text linksSummaryText;
    private TMP_Text statusHintText;
    private GameObject legacyInvButtonGo;

    private readonly Image[] cellImages = new Image[ShipBayGridState.TotalCells];
    private readonly TMP_Text[] cellLabels = new TMP_Text[ShipBayGridState.TotalCells];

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
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (!isOpen) return;

        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (holdingItem != null) { CancelHolding(); RefreshAll(); }
                else SetOpen(false);
                return;
            }
            if (kb.rKey.wasPressedThisFrame && holdingItem != null)
            {
                RotateHeldItem();
            }
        }

        if (mouse != null)
        {
            if (mouse.rightButton.wasPressedThisFrame && holdingItem != null)
            {
                RotateHeldItem();
            }
            if (holdingItem != null)
            {
                UpdateCursorGhost(mouse.position.ReadValue());
            }
        }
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
        bool nextRight = false;
        if (state.InstalledWeapons != null)
        {
            for (int i = 0; i < state.InstalledWeapons.Count; i++)
            {
                WeaponDataSO w = state.InstalledWeapons[i];
                if (w == null) continue;
                PlacedBayItem it = new PlacedBayItem { Kind = BayItemKind.Weapon, Weapon = w };
                bay.TryAutoPlace(it, nextRight);
                nextRight = !nextRight;
            }
        }
        if (state.InstalledModules != null)
        {
            for (int i = 0; i < state.InstalledModules.Count; i++)
            {
                ModuleDataSO m = state.InstalledModules[i];
                if (m == null) continue;
                PlacedBayItem it = new PlacedBayItem { Kind = BayItemKind.Module, Module = m };
                bay.TryAutoPlace(it, false);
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
        if (psc != null)
        {
            psc.SendMessage("ApplyEquipmentBonuses", SendMessageOptions.DontRequireReceiver);
        }
    }

    private void RollOffers()
    {
        shopOffers.Clear();
        List<ModuleDataSO> modPool = new List<ModuleDataSO>(Resources.LoadAll<ModuleDataSO>("Modules"));
        List<WeaponDataSO> wepPool = new List<WeaponDataSO>(Resources.LoadAll<WeaponDataSO>("Weapons"));

        WeaponDataSO drumWep = wepPool.Find(w => w != null && w.isLShaped);
        ModuleDataSO cornerMod = modPool.Find(m => m != null && m.isLShaped);

        if (drumWep != null)
            shopOffers.Add(new PlacedBayItem { Id = 1001, Kind = BayItemKind.Weapon, Weapon = drumWep });
        else if (wepPool.Count > 0)
            shopOffers.Add(new PlacedBayItem { Id = 1001, Kind = BayItemKind.Weapon, Weapon = wepPool[Random.Range(0, wepPool.Count)] });

        if (cornerMod != null)
            shopOffers.Add(new PlacedBayItem { Id = 1002, Kind = BayItemKind.Module, Module = cornerMod });
        else if (modPool.Count > 0)
            shopOffers.Add(new PlacedBayItem { Id = 1002, Kind = BayItemKind.Module, Module = modPool[Random.Range(0, modPool.Count)] });

        if (modPool.Count > 0)
            shopOffers.Add(new PlacedBayItem { Id = 1003, Kind = BayItemKind.Module, Module = modPool[Random.Range(0, modPool.Count)] });

        if (wepPool.Count > 0)
            shopOffers.Add(new PlacedBayItem { Id = 1004, Kind = BayItemKind.Weapon, Weapon = wepPool[Random.Range(0, wepPool.Count)] });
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
            int rot = holdRotSteps;
            bool flip = holdFlipX;
            if (holdingItem.IsLShaped)
                ItemGridShapeHelper.AutoOrientForSymmetry(col, ShipBayGridState.GridCols, true, ref rot, ref flip);

            if (bay.CanPlace(holdingItem, col, row, rot, flip, holdingOriginId, out string fail))
            {
                if (holdingFromShop)
                {
                    int price = GetOfferPrice(holdingItem);
                    if (!TrySpendScrap(price))
                    {
                        SetHint(GameSettingsService.IsRussian ? $"Не хватает лома (нужно {price})." : $"Need {price} scrap.");
                        return;
                    }
                    PlacedBayItem placed = new PlacedBayItem
                    {
                        Id = bay.NextItemId++,
                        Kind = holdingItem.Kind,
                        Module = holdingItem.Module,
                        Weapon = holdingItem.Weapon,
                        Col = col,
                        Row = row,
                        RotationSteps = rot,
                        FlipX = flip
                    };
                    bay.Items.Add(placed);
                    shopOffers.Remove(holdingItem);
                    CombatJuiceAudio.PlayCrit();
                }
                else
                {
                    holdingItem.Col = col;
                    holdingItem.Row = row;
                    holdingItem.RotationSteps = rot;
                    holdingItem.FlipX = flip;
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

        // Pick up an existing placed item so it follows the mouse immediately!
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
                SetHint(GameSettingsService.IsRussian
                    ? $"Перенос: {hit.DisplayName} ({hit.SizeLabel}). [R]/ПКМ — поворот | ЛКМ — поставить"
                    : $"Moving: {hit.DisplayName}. [R]/RMB rotate | LMB place");
                RefreshPreview();
                if (Mouse.current != null) UpdateCursorGhost(Mouse.current.position.ReadValue());
            }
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
                TMP_Text lbl = cellLabels[idx];
                if (img == null) continue;
                if (!bay.Unlocked[idx])
                {
                    img.color = new Color(0.04f, 0.05f, 0.08f, 0.90f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.22f, 0.27f, 0.36f, 0.55f), 1.0f);
                    if (lbl != null)
                    {
                        lbl.text = bay.PendingExpandTokens > 0 ? "+" : $"{ShipBayGridState.ExpandScrapCost}";
                        lbl.color = bay.PendingExpandTokens > 0 ? new Color(0.35f, 1f, 0.62f, 0.90f) : new Color(0.75f, 0.85f, 0.95f, 0.52f);
                    }
                }
                else if (bay.WeaponZone[idx])
                {
                    // Distinct bright cyan-gold outlined WEAPON MOUNT cell!
                    img.color = new Color(0.06f, 0.25f, 0.32f, 0.95f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.26f, 0.96f, 1.0f, 1.0f), 2.2f);
                    if (lbl != null)
                    {
                        lbl.text = "◈";
                        lbl.color = new Color(0.36f, 0.98f, 1f, 0.88f);
                    }
                }
                else
                {
                    img.color = new Color(0.07f, 0.11f, 0.19f, 0.92f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.26f, 0.42f, 0.60f, 0.62f), 1.0f);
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
        int shTotal = Mathf.RoundToInt((ship.maxShield + bSh) * defMul);
        int arTotal = Mathf.RoundToInt((ship.maxArmor + bAr) * defMul);
        int huTotal = Mathf.RoundToInt((ship.maxHull + bHu) * defMul);
        if (shipStatsText != null)
        {
            shipStatsText.text = ru
                ? $"Скорость: {ship.maxSpeed + bSpd:0.#} <color=#58ff8a>(+{bSpd:0.#})</color>\n" +
                  $"Ускорение: {ship.acceleration + bAcc:0.#} <color=#58ff8a>(+{bAcc:0.#})</color>\n" +
                  $"Щит: {shTotal} <color=#58ff8a>(+{Mathf.RoundToInt(bSh * defMul)})</color>\n" +
                  $"Броня: {arTotal} <color=#58ff8a>(+{Mathf.RoundToInt(bAr * defMul)})</color>\n" +
                  $"Корпус: {huTotal} <color=#58ff8a>(+{Mathf.RoundToInt(bHu * defMul)})</color>\n" +
                  $"Энергия: {Mathf.RoundToInt(ship.capacitor + bCap)} <color=#58ff8a>(+{Mathf.RoundToInt(bCap)})</color>\n" +
                  $"Реген эн.: {ship.capacitorRechargeRate + bReg:0.#} <color=#58ff8a>(+{bReg:0.#})</color>\n" +
                  $"Оружие: {bay.CountInstalledWeapons()}/{bay.MaxWeaponCount}\n" +
                  $"Модули: {modCount}"
                : $"Speed: {ship.maxSpeed + bSpd:0.#}\nAccel: {ship.acceleration + bAcc:0.#}\nShield: {shTotal}\nArmor: {arTotal}\nHull: {huTotal}\nCap: {Mathf.RoundToInt(ship.capacitor + bCap)}\nRegen: {ship.capacitorRechargeRate + bReg:0.#}\nWeapons: {bay.CountInstalledWeapons()}/{bay.MaxWeaponCount}\nModules: {modCount}";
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

            float alpha = (holdingItem != null && holdingItem.Id == it.Id) ? 0.35f : 0.96f;
            for (int k = 0; k < rel.Count; k++)
            {
                int c = it.Col + rel[k].x;
                int r = it.Row + rel[k].y;
                GameObject tile = new GameObject($"Tile_{it.Id}_{k}", typeof(RectTransform), typeof(Image));
                tile.transform.SetParent(itemsOverlay, false);
                PositionCellRect(tile.GetComponent<RectTransform>(), c, r);
                Image bg = tile.GetComponent<Image>();
                Color col = Color.Lerp(new Color(0.08f, 0.14f, 0.22f, 1f), accent, 0.34f);
                col.a = alpha;
                bg.color = col;
                bg.raycastTarget = false;
                MenuTheme.EnsureBorder(tile, accent, 1.6f);

                if (k == 0 && it.Icon != null)
                {
                    Image ico = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    ico.transform.SetParent(tile.transform, false);
                    ico.sprite = it.Icon;
                    ico.color = new Color(1f, 1f, 1f, alpha);
                    ico.preserveAspect = true;
                    ico.raycastTarget = false;
                    ico.rectTransform.localScale = new Vector3(it.FlipX ? -1f : 1f, 1f, 1f);
                    ico.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -it.RotationSteps * 90f);
                    MenuTheme.SetAnchoredRect(ico.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
                }
                if (k == rel.Count - 1)
                {
                    TMP_Text badge = MenuTheme.CreateText("Size", tile.transform, it.SizeLabel, 8, FontStyles.Bold, MenuTheme.GoldAccentColor);
                    badge.alignment = TextAlignmentOptions.BottomRight;
                    badge.raycastTarget = false;
                    MenuTheme.SetAnchoredRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-3f, -2f));
                }
            }
        }
    }

    private void DrawAdjacencyLinks()
    {
        ClearChildren(linksOverlay);
        for (int i = 0; i < bay.Links.Count; i++)
        {
            BayAdjacencyLink lk = bay.Links[i];
            Vector2 a = CellCenter(lk.CellA.x, lk.CellA.y);
            Vector2 b = CellCenter(lk.CellB.x, lk.CellB.y);
            Vector2 mid = (a + b) * 0.5f;
            Color col = lk.Kind == BayLinkKind.ReactorWeapon
                ? new Color(0.28f, 1f, 0.56f, 0.95f)
                : (lk.Kind == BayLinkKind.ShieldArmor ? new Color(0.30f, 0.82f, 1f, 0.95f) : new Color(1f, 0.82f, 0.28f, 0.95f));

            GameObject bar = new GameObject($"Link_{i}", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(linksOverlay, false);
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = mid;
            bool horizontal = lk.CellA.x != lk.CellB.x;
            rt.sizeDelta = horizontal ? new Vector2(18f, 6f) : new Vector2(6f, 18f);
            Image img = bar.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }
    }

    private void RefreshPreview()
    {
        ClearChildren(previewOverlay);
        if (holdingItem == null || hoveredCol < 0 || hoveredRow < 0) return;

        int rot = holdRotSteps;
        bool flip = holdFlipX;
        if (holdingItem.IsLShaped)
            ItemGridShapeHelper.AutoOrientForSymmetry(hoveredCol, ShipBayGridState.GridCols, true, ref rot, ref flip);

        bool ok = bay.CanPlace(holdingItem, hoveredCol, hoveredRow, rot, flip, holdingOriginId, out _);
        Color col = ok ? new Color(0.22f, 1f, 0.54f, 0.45f) : new Color(1f, 0.25f, 0.25f, 0.48f);

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(holdingItem.Width, holdingItem.Height, holdingItem.IsLShaped, rot, flip, rel);
        for (int k = 0; k < rel.Count; k++)
        {
            int c = hoveredCol + rel[k].x;
            int r = hoveredRow + rel[k].y;
            if (c < 0 || c >= ShipBayGridState.GridCols || r < 0 || r >= ShipBayGridState.GridRows) continue;
            GameObject p = new GameObject($"Prev_{k}", typeof(RectTransform), typeof(Image));
            p.transform.SetParent(previewOverlay, false);
            PositionCellRect(p.GetComponent<RectTransform>(), c, r);
            Image img = p.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }
    }

    private void UpdateCursorGhost(Vector2 screenPos)
    {
        ClearChildren(cursorGhostOverlay);
        if (holdingItem == null || cursorGhostOverlay == null || panelRoot == null) return;
        Canvas canvas = panelRoot.GetComponentInParent<Canvas>();
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(cursorGhostOverlay, screenPos, uiCam, out Vector2 localPt)) return;

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(holdingItem.Width, holdingItem.Height, holdingItem.IsLShaped, holdRotSteps, holdFlipX, rel);
        Color accent = holdingItem.Kind == BayItemKind.Weapon ? new Color(0.24f, 0.94f, 1f, 0.78f) : new Color(0.95f, 0.78f, 0.28f, 0.78f);

        for (int k = 0; k < rel.Count; k++)
        {
            GameObject g = new GameObject($"Ghost_{k}", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(cursorGhostOverlay, false);
            RectTransform rt = g.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = localPt + new Vector2(rel[k].x * (CellSize + CellGap), -rel[k].y * (CellSize + CellGap));
            rt.sizeDelta = new Vector2(CellSize - 4f, CellSize - 4f);
            Image img = g.GetComponent<Image>();
            img.color = accent;
            img.raycastTarget = false;
            MenuTheme.EnsureBorder(g, Color.white, 1.2f);
        }
    }

    private void DrawOffers()
    {
        ClearChildren(offersContainer);
        bool ru = GameSettingsService.IsRussian;
        for (int i = 0; i < shopOffers.Count; i++)
        {
            PlacedBayItem offer = shopOffers[i];
            if (offer == null) continue;
            int price = GetOfferPrice(offer);
            GameObject card = new GameObject($"Offer_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
            card.transform.SetParent(offersContainer, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(268f, 64f);
            Color border = offer.Kind == BayItemKind.Weapon ? new Color(0.24f, 0.92f, 1f, 1f) : MenuTheme.GoldAccentColor;
            card.GetComponent<Image>().color = holdingItem == offer ? new Color(0.14f, 0.30f, 0.42f, 0.98f) : new Color(0.06f, 0.11f, 0.18f, 0.95f);
            MenuTheme.EnsureBorder(card, border, holdingItem == offer ? 2.2f : 1.2f);

            if (offer.Icon != null)
            {
                Image ico = new GameObject("Ico", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                ico.transform.SetParent(card.transform, false);
                ico.sprite = offer.Icon;
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                MenuTheme.SetAnchoredRect(ico.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, -22f), new Vector2(52f, 22f));
            }

            string tag = offer.Kind == BayItemKind.Weapon ? (ru ? "ОРУЖИЕ" : "WEAPON") : (ru ? "МОДУЛЬ" : "MODULE");
            TMP_Text t = MenuTheme.CreateText("Txt", card.transform,
                $"{offer.DisplayName}\n{tag} · {offer.SizeLabel} · {price} лома", 11, FontStyles.Bold, Color.white);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.raycastTarget = false;
            MenuTheme.SetAnchoredRect(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(60f, 4f), new Vector2(-8f, -4f));

            card.GetComponent<Button>().onClick.AddListener(() =>
            {
                holdingItem = offer;
                holdingFromShop = true;
                holdingOriginId = -1;
                holdRotSteps = 0;
                holdFlipX = false;
                SetHint(ru ? $"Выбран: {offer.DisplayName} ({offer.SizeLabel}). [R]/ПКМ — поворот | клик по сетке!" : $"Picked {offer.DisplayName}");
                DrawOffers();
                if (Mouse.current != null) UpdateCursorGhost(Mouse.current.position.ReadValue());
            });
        }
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
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(col * (CellSize + CellGap), -row * (CellSize + CellGap));
        rt.sizeDelta = new Vector2(CellSize, CellSize);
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

    private void EnsureUi()
    {
        if (panelRoot != null) return;
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        bool ru = GameSettingsService.IsRussian;
        panelRoot = new GameObject("ShipBayGridPanel", typeof(RectTransform), typeof(Image));
        panelRoot.transform.SetParent(canvas.transform, false);
        MenuTheme.SetAnchoredRect(panelRoot.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        panelRoot.GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.06f, 0.88f);

        windowBox = MenuTheme.CreateFrame(panelRoot.transform, "BayWindow", new Color(0.03f, 0.07f, 0.12f, 0.98f), MenuTheme.PrimaryFrameOutline);
        MenuTheme.SetAnchoredRect(windowBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-490f, -265f), new Vector2(490f, 265f));

        // Left column: Ship Portrait + Live Stats (matches user's layout reference!)
        RectTransform shipCard = MenuTheme.CreateFrame(windowBox, "ShipCard", new Color(0.04f, 0.09f, 0.14f, 0.96f), MenuTheme.PrimaryFrameOutline);
        MenuTheme.SetAnchoredRect(shipCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -146f), new Vector2(204f, -18f));
        shipIconImg = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shipIconImg.transform.SetParent(shipCard, false);
        shipIconImg.preserveAspect = true;
        shipIconImg.raycastTarget = false;
        MenuTheme.SetAnchoredRect(shipIconImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-46f, -72f), new Vector2(46f, -8f));
        shipNameText = MenuTheme.CreateText("Name", shipCard, string.Empty, 14, FontStyles.Bold, Color.white);
        shipNameText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(shipNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(6f, -98f), new Vector2(-6f, -74f));
        shipClassText = MenuTheme.CreateText("Class", shipCard, string.Empty, 10, FontStyles.Normal, new Color(0.76f, 0.86f, 0.96f, 0.85f));
        shipClassText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(shipClassText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(6f, -118f), new Vector2(-6f, -98f));

        RectTransform statsCard = MenuTheme.CreateFrame(windowBox, "StatsCard", new Color(0.04f, 0.09f, 0.14f, 0.96f), MenuTheme.PrimaryFrameOutline);
        MenuTheme.SetAnchoredRect(statsCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -490f), new Vector2(204f, -158f));
        TMP_Text statsHeader = MenuTheme.CreateText("Header", statsCard, ru ? "ХАРАКТЕРИСТИКИ" : "STATS", 13, FontStyles.Bold, Color.white);
        statsHeader.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(statsHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(6f, -34f), new Vector2(-6f, -8f));
        shipStatsText = MenuTheme.CreateText("Body", statsCard, string.Empty, 12, FontStyles.Normal, new Color(0.88f, 0.93f, 0.98f, 1f));
        shipStatsText.alignment = TextAlignmentOptions.TopLeft;
        MenuTheme.SetAnchoredRect(shipStatsText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 12f), new Vector2(-10f, -42f));

        // Header
        TMP_Text title = MenuTheme.CreateText("Title", windowBox, ru ? "ОТСЕК КОРАБЛЯ" : "SHIP BAY", 18, FontStyles.Bold, new Color(0.32f, 0.92f, 1f, 1f));
        title.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(224f, -44f), new Vector2(-140f, -10f));

        headerStatsText = MenuTheme.CreateText("HeaderStats", windowBox, string.Empty, 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
        headerStatsText.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(headerStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(224f, -68f), new Vector2(-20f, -44f));

        // Center: Dense 8x6 symmetric grid board (minimal 2px gaps!)
        float bw = ShipBayGridState.GridCols * CellSize + (ShipBayGridState.GridCols - 1) * CellGap;
        float bh = ShipBayGridState.GridRows * CellSize + (ShipBayGridState.GridRows - 1) * CellGap;
        GameObject boardGo = new GameObject("BayGridBoard", typeof(RectTransform));
        boardGo.transform.SetParent(windowBox, false);
        gridBoard = boardGo.GetComponent<RectTransform>();
        gridBoard.anchorMin = new Vector2(0f, 1f);
        gridBoard.anchorMax = new Vector2(0f, 1f);
        gridBoard.pivot = new Vector2(0f, 1f);
        gridBoard.anchoredPosition = new Vector2(224f, -84f);
        gridBoard.sizeDelta = new Vector2(bw, bh);

        for (int r = 0; r < ShipBayGridState.GridRows; r++)
        {
            for (int c = 0; c < ShipBayGridState.GridCols; c++)
            {
                int cc = c, rr = r, idx = bay.Index(c, r);
                GameObject cell = new GameObject($"Cell_{c}_{r}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
                cell.transform.SetParent(gridBoard, false);
                PositionCellRect(cell.GetComponent<RectTransform>(), c, r);
                cellImages[idx] = cell.GetComponent<Image>();
                TMP_Text lbl = MenuTheme.CreateText("Lbl", cell.transform, string.Empty, 10, FontStyles.Bold, new Color(0.75f, 0.90f, 1f, 0.65f));
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.raycastTarget = false;
                MenuTheme.SetAnchoredRect(lbl.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                cellLabels[idx] = lbl;

                cell.GetComponent<Button>().onClick.AddListener(() => OnCellClicked(cc, rr));
                EventTrigger trig = cell.GetComponent<EventTrigger>();
                EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => { hoveredCol = cc; hoveredRow = rr; RefreshPreview(); });
                trig.triggers.Add(enter);
            }
        }

        itemsOverlay = new GameObject("ItemsOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        itemsOverlay.SetParent(gridBoard, false);
        MenuTheme.SetAnchoredRect(itemsOverlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        linksOverlay = new GameObject("LinksOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        linksOverlay.SetParent(gridBoard, false);
        MenuTheme.SetAnchoredRect(linksOverlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        previewOverlay = new GameObject("PreviewOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        previewOverlay.SetParent(gridBoard, false);
        MenuTheme.SetAnchoredRect(previewOverlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Single clean Rotate button below dense grid
        MakeActionButton(windowBox, "RotBtn", ru ? "ПОВЕРНУТЬ (R)" : "ROTATE (R)", new Vector2(224f, -424f), new Vector2(146f, 30f), () =>
        {
            if (holdingItem != null) RotateHeldItem();
        });

        // Right column: Offers / Shop
        TMP_Text shopTitle = MenuTheme.CreateText("ShopTitle", windowBox, ru ? "ПРЕДЛОЖЕНИЯ / ТРЮМ" : "OFFERS / LOOT", 13, FontStyles.Bold, new Color(0.95f, 0.80f, 0.30f, 1f));
        MenuTheme.SetAnchoredRect(shopTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(686f, -104f), new Vector2(960f, -80f));

        GameObject offGo = new GameObject("OffersList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        offGo.transform.SetParent(windowBox, false);
        offersContainer = offGo.GetComponent<RectTransform>();
        offersContainer.anchorMin = new Vector2(0f, 1f);
        offersContainer.anchorMax = new Vector2(0f, 1f);
        offersContainer.pivot = new Vector2(0f, 1f);
        offersContainer.anchoredPosition = new Vector2(686f, -110f);
        offersContainer.sizeDelta = new Vector2(276f, 286f);
        VerticalLayoutGroup vlg = offGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        MakeActionButton(windowBox, "RerollBtn", ru ? $"ОБНОВИТЬ ({RerollCost} лома)" : $"REROLL ({RerollCost})", new Vector2(686f, -408f), new Vector2(170f, 30f), () =>
        {
            if (TrySpendScrap(RerollCost)) { RollOffers(); RefreshAll(); }
            else SetHint(ru ? $"Нужно {RerollCost} лома для обновления." : $"Need {RerollCost} scrap.");
        });
        legacyInvButtonGo = MakeActionButtonObj(windowBox, "LegacyInvBtn", ru ? "РПГ [I]" : "RPG [I]", new Vector2(864f, -408f), new Vector2(92f, 30f), () =>
        {
            SetOpen(false);
            sceneController?.OpenLegacyRpgInventory();
        });
        MakeActionButton(windowBox, "PortalBtn", ru ? "В ПОРТАЛ" : "TO PORTAL", new Vector2(686f, -448f), new Vector2(270f, 34f), () => SetOpen(false));
        MakeActionButton(windowBox, "CloseBtn", ru ? "Закрыть" : "Close", new Vector2(854f, -14f), new Vector2(106f, 28f), () => SetOpen(false));

        linksSummaryText = MenuTheme.CreateText("LinksSummary", windowBox, string.Empty, 11, FontStyles.Bold, new Color(0.32f, 1f, 0.64f, 1f));
        MenuTheme.SetAnchoredRect(linksSummaryText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(224f, -486f), new Vector2(-310f, -462f));

        statusHintText = MenuTheme.CreateText("StatusHint", windowBox, string.Empty, 11, FontStyles.Normal, new Color(0.84f, 0.90f, 0.96f, 0.95f));
        MenuTheme.SetAnchoredRect(statusHintText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(224f, -512f), new Vector2(-24f, -488f));

        // Topmost cursor-following ghost overlay for live drag & rotate
        cursorGhostOverlay = new GameObject("CursorGhostOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        cursorGhostOverlay.SetParent(windowBox, false);
        MenuTheme.SetAnchoredRect(cursorGhostOverlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        panelRoot.SetActive(false);
    }

    private static TMP_Text MakeActionButton(Transform parent, string name, string label, Vector2 topLeftPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        return MakeActionButtonObj(parent, name, label, topLeftPos, size, onClick).GetComponentInChildren<TMP_Text>();
    }

    private static GameObject MakeActionButtonObj(Transform parent, string name, string label, Vector2 topLeftPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeftPos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.08f, 0.17f, 0.27f, 0.96f);
        MenuTheme.EnsureBorder(go, MenuTheme.PrimaryFrameOutline, 1.3f);
        TMP_Text t = MenuTheme.CreateText("Text", go.transform, label, 11, FontStyles.Bold, Color.white);
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        MenuTheme.SetAnchoredRect(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
        go.GetComponent<Button>().onClick.AddListener(onClick);
        return go;
    }
}
