using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// God-of-Weapons style unified ship cargo bay panel (opened after clearing a sector or via [G]).
/// Old RPG inventory ([I]) is fully preserved untouched alongside this new mode.
/// Features:
/// - Symmetric color-coded weapon mount zones + hard weapon cap (impossible to exceed weaponSlotCount).
/// - Unlockable locked cells (+2 free tokens per cleared sector, or 35 scrap per cell).
/// - L-shaped 3-cell items with automatic left/right symmetry, rotation [R], and mirror [F].
/// - Live neon adjacency link lines between physically touching cells (Reactor<->Wep, Shield<->Armor, Engine<->Wep).
/// - Shop / loot offers tray with reroll + Go to Portal button.
/// </summary>
public sealed class ShipBayGodOfWeaponsUI : MonoBehaviour
{
    private const float CellSize = 64f;
    private const float CellGap = 6f;
    private const int RerollCost = 15;

    private SpaceCombatSceneController sceneController;
    private readonly ShipBayGridState bay = new ShipBayGridState();
    private readonly List<PlacedBayItem> shopOffers = new List<PlacedBayItem>(4);

    private GameObject panelRoot;
    private RectTransform gridBoard;
    private RectTransform itemsOverlay;
    private RectTransform linksOverlay;
    private RectTransform previewOverlay;
    private RectTransform offersContainer;
    private TMP_Text headerStatsText;
    private TMP_Text linksSummaryText;
    private TMP_Text statusHintText;
    private TMP_Text autoSymText;

    private readonly Image[] cellImages = new Image[ShipBayGridState.TotalCells];
    private readonly TMP_Text[] cellLabels = new TMP_Text[ShipBayGridState.TotalCells];

    private bool isOpen;
    private bool initializedForShip;
    private ShipDataSO boundShip;
    private bool autoSymmetry = true;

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
            ? $"Сектор зачищен! +{freeExpandTokens} клетки расширения. Разложите модули/оружие и нажмите «В ПОРТАЛ»."
            : $"Sector cleared! +{freeExpandTokens} expand tokens. Arrange your bay and click PORTAL.");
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
        if (kb != null && kb.gKey.wasPressedThisFrame)
        {
            Toggle();
            return;
        }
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
                holdRotSteps = (holdRotSteps + 1) % 4;
                RefreshPreview();
                SetHint(GameSettingsService.IsRussian ? $"Поворот: {holdRotSteps * 90}°" : $"Rotation: {holdRotSteps * 90}°");
            }
            if (kb.fKey.wasPressedThisFrame && holdingItem != null)
            {
                holdFlipX = !holdFlipX;
                RefreshPreview();
                SetHint(GameSettingsService.IsRussian ? (holdFlipX ? "Отражено (зеркало)" : "Обычная ориентация") : (holdFlipX ? "Mirrored" : "Normal"));
            }
        }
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

        // Sync weapons & modules cleanly back into ShipEquipmentState (respecting ship caps!)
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
            {
                state.InstalledWeapons[wi++] = it.Weapon;
            }
            else if (it.Kind == BayItemKind.Module && it.Module != null && mi < maxM)
            {
                state.InstalledModules[mi++] = it.Module;
            }
        }

        // Trigger live stat/weapon refresh on the player ship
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

        // Prioritize showcasing our new L-shaped & multi-slot items!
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

    private int GetScrap()
    {
        RunResources r = GetResources();
        return r != null ? r.Scrap : 0;
    }

    private bool TrySpendScrap(int amount)
    {
        if (amount <= 0) return true;
        RunResources r = GetResources();
        if (r == null || r.Scrap < amount) return false;
        return r.SpendScrap(amount);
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
            if (autoSymmetry && holdingItem.IsLShaped)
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
                holdingItem = null;
                holdingOriginId = -1;
                holdingFromShop = false;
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

        // Pick up an existing placed item to move / rotate / mirror it!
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
                    ? $"Выбрано: {hit.DisplayName} ({hit.SizeLabel}). [R] поворот | [F] зеркало | клик — поставить"
                    : $"Holding: {hit.DisplayName}. [R] rotate | [F] mirror");
                RefreshPreview();
            }
        }
    }

    private void CancelHolding()
    {
        holdingItem = null;
        holdingFromShop = false;
        holdingOriginId = -1;
        ClearChildren(previewOverlay);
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
        if (autoSymText != null) autoSymText.text = ru ? (autoSymmetry ? "СИММЕТРИЯ: ВКЛ" : "СИММЕТРИЯ: ВЫКЛ") : (autoSymmetry ? "SYMMETRY: ON" : "SYMMETRY: OFF");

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
                    img.color = new Color(0.05f, 0.06f, 0.09f, 0.90f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.24f, 0.28f, 0.36f, 0.7f), 1.1f);
                    if (lbl != null) lbl.text = bay.PendingExpandTokens > 0 ? "+" : $"{ShipBayGridState.ExpandScrapCost}";
                }
                else if (bay.WeaponZone[idx])
                {
                    img.color = new Color(0.05f, 0.20f, 0.24f, 0.92f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.22f, 0.92f, 1.0f, 0.85f), 1.6f);
                    if (lbl != null) lbl.text = "◈";
                }
                else
                {
                    img.color = new Color(0.07f, 0.11f, 0.18f, 0.90f);
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.28f, 0.44f, 0.62f, 0.65f), 1.1f);
                    if (lbl != null) lbl.text = string.Empty;
                }
            }
        }

        DrawPlacedItems();
        DrawAdjacencyLinks();
        DrawOffers();
        RefreshPreview();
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
            Color accent = it.Kind == BayItemKind.Weapon ? new Color(0.24f, 0.92f, 1f, 1f) : new Color(0.95f, 0.76f, 0.26f, 1f);
            if (it.Rarity == ModuleRarity.Epic) accent = new Color(0.84f, 0.42f, 1f, 1f);

            // Render exact silhouette cells so L-shaped items look unmistakably L-shaped!
            for (int k = 0; k < rel.Count; k++)
            {
                int c = it.Col + rel[k].x;
                int r = it.Row + rel[k].y;
                GameObject tile = new GameObject($"Tile_{it.Id}_{k}", typeof(RectTransform), typeof(Image));
                tile.transform.SetParent(itemsOverlay, false);
                RectTransform rt = tile.GetComponent<RectTransform>();
                PositionCellRect(rt, c, r);
                Image bg = tile.GetComponent<Image>();
                bg.color = Color.Lerp(new Color(0.08f, 0.14f, 0.22f, 0.96f), accent, 0.34f);
                bg.raycastTarget = false;
                MenuTheme.EnsureBorder(tile, accent, 1.8f);

                if (k == 0 && it.Icon != null)
                {
                    Image ico = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    ico.transform.SetParent(tile.transform, false);
                    ico.sprite = it.Icon;
                    ico.preserveAspect = true;
                    ico.raycastTarget = false;
                    ico.rectTransform.localScale = new Vector3(it.FlipX ? -1f : 1f, 1f, 1f);
                    ico.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -it.RotationSteps * 90f);
                    MenuTheme.SetAnchoredRect(ico.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
                }
                if (k == rel.Count - 1)
                {
                    TMP_Text badge = MenuTheme.CreateText("Size", tile.transform, it.SizeLabel, 9, FontStyles.Bold, MenuTheme.GoldAccentColor);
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
                : (lk.Kind == BayLinkKind.ShieldArmor ? new Color(0.30f, 0.80f, 1f, 0.95f) : new Color(1f, 0.82f, 0.28f, 0.95f));

            GameObject bar = new GameObject($"Link_{i}", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(linksOverlay, false);
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = mid;
            bool horizontal = lk.CellA.x != lk.CellB.x;
            rt.sizeDelta = horizontal ? new Vector2(26f, 7f) : new Vector2(7f, 26f);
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
        if (autoSymmetry && holdingItem.IsLShaped)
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
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 66f);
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
                MenuTheme.SetAnchoredRect(ico.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, -24f), new Vector2(56f, 24f));
            }

            string tag = offer.Kind == BayItemKind.Weapon ? (ru ? "ОРУЖИЕ" : "WEAPON") : (ru ? "МОДУЛЬ" : "MODULE");
            TMP_Text t = MenuTheme.CreateText("Txt", card.transform,
                $"{offer.DisplayName}\n{tag} · {offer.SizeLabel} · {price} лома", 11, FontStyles.Bold, Color.white);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.raycastTarget = false;
            MenuTheme.SetAnchoredRect(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(64f, 4f), new Vector2(-8f, -4f));

            card.GetComponent<Button>().onClick.AddListener(() =>
            {
                holdingItem = offer;
                holdingFromShop = true;
                holdingOriginId = -1;
                holdRotSteps = 0;
                holdFlipX = false;
                SetHint(ru ? $"Выбран: {offer.DisplayName} ({offer.SizeLabel}). [R] поворот | [F] зеркало | клик по сетке!" : $"Picked {offer.DisplayName}");
                DrawOffers();
            });
        }
    }

    private void SetHint(string text)
    {
        if (statusHintText != null) statusHintText.text = text;
    }

    private static Vector2 CellCenter(int col, int row)
    {
        float x = col * (CellSize + CellGap) + CellSize * 0.5f;
        float y = -(row * (CellSize + CellGap) + CellSize * 0.5f);
        return new Vector2(x, y);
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
        panelRoot = new GameObject("ShipBayGodOfWeaponsPanel", typeof(RectTransform), typeof(Image));
        panelRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRt = panelRoot.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(rootRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        panelRoot.GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.06f, 0.88f);

        RectTransform box = MenuTheme.CreateFrame(panelRoot.transform, "BayWindow", new Color(0.03f, 0.07f, 0.12f, 0.98f), MenuTheme.PrimaryFrameOutline);
        MenuTheme.SetAnchoredRect(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-430f, -270f), new Vector2(430f, 270f));

        TMP_Text title = MenuTheme.CreateText("Title", box, ru ? "ОТСЕК КОРАБЛЯ [GOD OF WEAPONS]" : "SHIP BAY [GOD OF WEAPONS]", 18, FontStyles.Bold, new Color(0.32f, 0.92f, 1f, 1f));
        title.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -44f), new Vector2(-180f, -10f));

        headerStatsText = MenuTheme.CreateText("HeaderStats", box, string.Empty, 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
        headerStatsText.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(headerStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -70f), new Vector2(-20f, -44f));

        // Left: 6x5 symmetric grid board
        float bw = ShipBayGridState.GridCols * CellSize + (ShipBayGridState.GridCols - 1) * CellGap;
        float bh = ShipBayGridState.GridRows * CellSize + (ShipBayGridState.GridRows - 1) * CellGap;
        GameObject boardGo = new GameObject("BayGridBoard", typeof(RectTransform));
        boardGo.transform.SetParent(box, false);
        gridBoard = boardGo.GetComponent<RectTransform>();
        gridBoard.anchorMin = new Vector2(0f, 1f);
        gridBoard.anchorMax = new Vector2(0f, 1f);
        gridBoard.pivot = new Vector2(0f, 1f);
        gridBoard.anchoredPosition = new Vector2(24f, -86f);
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
                TMP_Text lbl = MenuTheme.CreateText("Lbl", cell.transform, string.Empty, 11, FontStyles.Bold, new Color(0.75f, 0.90f, 1f, 0.65f));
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

        // Controls row below board
        MakeActionButton(box, "RotBtn", ru ? "ПОВЕРНУТЬ (R)" : "ROTATE (R)", new Vector2(24f, -456f), new Vector2(126f, 30f), () =>
        {
            if (holdingItem != null) { holdRotSteps = (holdRotSteps + 1) % 4; RefreshPreview(); }
        });
        MakeActionButton(box, "FlipBtn", ru ? "ЗЕРКАЛО (F)" : "MIRROR (F)", new Vector2(158f, -456f), new Vector2(118f, 30f), () =>
        {
            if (holdingItem != null) { holdFlipX = !holdFlipX; RefreshPreview(); }
        });
        autoSymText = MakeActionButton(box, "SymBtn", ru ? "СИММЕТРИЯ: ВКЛ" : "SYMMETRY: ON", new Vector2(284f, -456f), new Vector2(154f, 30f), () =>
        {
            autoSymmetry = !autoSymmetry;
            RefreshAll();
        });

        // Right column: Offers & Shop
        TMP_Text shopTitle = MenuTheme.CreateText("ShopTitle", box, ru ? "ПРЕДЛОЖЕНИЯ / ТРЮМ" : "OFFERS / LOOT", 13, FontStyles.Bold, new Color(0.95f, 0.80f, 0.30f, 1f));
        MenuTheme.SetAnchoredRect(shopTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(490f, -108f), new Vector2(780f, -82f));

        GameObject offGo = new GameObject("OffersList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        offGo.transform.SetParent(box, false);
        offersContainer = offGo.GetComponent<RectTransform>();
        offersContainer.anchorMin = new Vector2(0f, 1f);
        offersContainer.anchorMax = new Vector2(0f, 1f);
        offersContainer.pivot = new Vector2(0f, 1f);
        offersContainer.anchoredPosition = new Vector2(490f, -114f);
        offersContainer.sizeDelta = new Vector2(290f, 290f);
        VerticalLayoutGroup vlg = offGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        MakeActionButton(box, "RerollBtn", ru ? $"ОБНОВИТЬ ({RerollCost} лома)" : $"REROLL ({RerollCost})", new Vector2(490f, -416f), new Vector2(170f, 30f), () =>
        {
            if (TrySpendScrap(RerollCost)) { RollOffers(); RefreshAll(); }
            else SetHint(ru ? $"Нужно {RerollCost} лома для обновления." : $"Need {RerollCost} scrap.");
        });
        MakeActionButton(box, "RpgModeBtn", ru ? "РПГ-ИНВЕНТАРЬ [I]" : "RPG INV [I]", new Vector2(670f, -416f), new Vector2(160f, 30f), () =>
        {
            SetOpen(false);
            sceneController?.ShowEquipmentMenu(true);
        });
        MakeActionButton(box, "PortalBtn", ru ? "В ПОРТАЛ ▶" : "TO PORTAL ▶", new Vector2(670f, -456f), new Vector2(160f, 34f), () => SetOpen(false));
        MakeActionButton(box, "CloseBtn", ru ? "Закрыть" : "Close", new Vector2(730f, -14f), new Vector2(106f, 28f), () => SetOpen(false));

        linksSummaryText = MenuTheme.CreateText("LinksSummary", box, string.Empty, 11, FontStyles.Bold, new Color(0.32f, 1f, 0.64f, 1f));
        MenuTheme.SetAnchoredRect(linksSummaryText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -514f), new Vector2(-24f, -490f));

        statusHintText = MenuTheme.CreateText("StatusHint", box, string.Empty, 11, FontStyles.Normal, new Color(0.84f, 0.90f, 0.96f, 0.95f));
        MenuTheme.SetAnchoredRect(statusHintText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -536f), new Vector2(-24f, -512f));

        panelRoot.SetActive(false);
    }

    private static TMP_Text MakeActionButton(Transform parent, string name, string label, Vector2 topLeftPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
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
        return t;
    }
}
