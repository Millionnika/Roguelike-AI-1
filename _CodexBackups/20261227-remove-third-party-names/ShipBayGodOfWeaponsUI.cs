using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Clean, non-overlapping 10x8 ship cargo bay UI with:
/// - Strict pixel-locked top-left layout (1100x600 window, zero drift or overlap).
/// - Left ship portrait card + live recalculated stats card.
/// - Center dense 10x8 grid starting from center core; weapon mount cells carry a crisp reticle sprite.
/// - Smooth gliding cursor drag (no abrupt cell-jumping!) + grab/drop/link pulse animations.
/// - Crisp outer silhouette borders around every multi-slot item (1x2, 2x2, 2x3, L-3).
/// - 5 offer cards + single-row Reroll & Portal buttons at bottom right.
/// </summary>
public sealed class ShipBayGodOfWeaponsUI : MonoBehaviour
{
    private const float CellSize = 46f;
    private const float CellGap = 2f;
    private const int BaseRerollCost = 15;
    private const int BaseExpandScrapCost = 35;
    private const float EconomyStepPerSector = 0.14f;
    private const int StashSlotCount = 4;
    private const float WindowWidth = 1126f;
    private const float WindowHeight = 674f;
    private const float GridOriginX = 230f;
    private const float GridOriginY = 78f;
    private const float RightColX = 728f;
    private const float RightColW = 380f;

    private SpaceCombatSceneController sceneController;
    private readonly ShipBayGridState bay = new ShipBayGridState();
    private readonly List<PlacedBayItem> shopOffers = new List<PlacedBayItem>(5);
    private PlacedBayItem lockedOffer;
    private readonly PlacedBayItem[] stashItems = new PlacedBayItem[StashSlotCount];
    private readonly Image[] stashSlotBgs = new Image[StashSlotCount];
    private readonly Image[] stashSlotIcons = new Image[StashSlotCount];
    private readonly TMP_Text[] stashSlotLabels = new TMP_Text[StashSlotCount];
    private EncounterSO lastOfferEncounter;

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
    private TMP_Text rerollBtnText;

    private readonly Image[] cellImages = new Image[ShipBayGridState.TotalCells];
    private readonly Image[] cellReticles = new Image[ShipBayGridState.TotalCells];
    private readonly TMP_Text[] cellLabels = new TMP_Text[ShipBayGridState.TotalCells];

    private static Sprite cachedReticleSprite;
    private static Sprite cachedPlusSprite;
    private static Sprite cachedPadlockClosedSprite;
    private static Sprite cachedPadlockOpenSprite;

    private bool isOpen;
    private bool initializedForShip;
    private ShipDataSO boundShip;

    private PlacedBayItem holdingItem;
    private bool holdingFromShop;
    private bool holdingFromStash;
    private bool holdingSwappedFromBay;
    private int holdingStashIndex = -1;
    private int holdingOriginId = -1;
    private int swapFallbackCol = -1;
    private int swapFallbackRow = -1;
    private int swapFallbackRot;
    private bool swapFallbackFlip;
    private int holdRotSteps;
    private bool holdFlipX;
    private readonly List<int> tempLockedCells = new List<int>(8);
    private int hoveredCol = -1;
    private int hoveredRow = -1;
    private bool dragActive;
    private int dragStartCol = -1;
    private int dragStartRow = -1;

    // Smooth dragging & UI feedback animation state (driven by unscaledDeltaTime since timeScale == 0)
    private RectTransform ghostVisualRoot;
    private Vector2 ghostCurrentPos;
    private Vector2 ghostVelocity;
    private bool ghostInitialized;
    private float ghostTiltDeg;
    private float grabPopTimer;
    private int recentlyPlacedItemId = -1;
    private float dropPulseTimer;
    private float linkPulseTimer;
    private readonly List<RectTransform> placedItemGroups = new List<RectTransform>(16);
    private readonly List<int> placedItemGroupIds = new List<int>(16);
    private readonly List<Image> linkBeamImages = new List<Image>(24);
    private readonly List<Color> linkBeamBaseColors = new List<Color>(24);
    private readonly Color[] cellBaseColors = new Color[ShipBayGridState.TotalCells];
    private readonly byte[] cellPulseFlags = new byte[ShipBayGridState.TotalCells]; // 0=none, 1=weaponOk, 2=weaponCapWarn, 3=modOk, 4=synReactor, 5=synShield, 6=synEngine, 7=expandToken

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
        RefreshAll();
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
            // Auto-refresh shop offers whenever the player enters a new sector (keeps locked offer!).
            EncounterSO currentEnc = ResolveCurrentEncounter();
            if (currentEnc != null && currentEnc != lastOfferEncounter)
            {
                lastOfferEncounter = currentEnc;
                RollOffers();
            }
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

    private static bool TryReadActivePointer(out Vector2 screenPos, out bool pressedThisFrame, out bool isPressed, out bool releasedThisFrame, out bool rightPressedThisFrame)
    {
        Touchscreen ts = Touchscreen.current;
        if (ts != null)
        {
            var pt = ts.primaryTouch;
            bool pDown = pt.press.wasPressedThisFrame;
            bool pHeld = pt.press.isPressed;
            bool pUp = pt.press.wasReleasedThisFrame;
            if (pDown || pHeld || pUp)
            {
                screenPos = pt.position.ReadValue();
                pressedThisFrame = pDown;
                isPressed = pHeld;
                releasedThisFrame = pUp;
                rightPressedThisFrame = false;
                return true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            screenPos = mouse.position.ReadValue();
            pressedThisFrame = mouse.leftButton.wasPressedThisFrame;
            isPressed = mouse.leftButton.isPressed;
            releasedThisFrame = mouse.leftButton.wasReleasedThisFrame;
            rightPressedThisFrame = mouse.rightButton.wasPressedThisFrame;
            return true;
        }

        Pointer ptr = Pointer.current;
        if (ptr != null)
        {
            screenPos = ptr.position.ReadValue();
            pressedThisFrame = ptr.press.wasPressedThisFrame;
            isPressed = ptr.press.isPressed;
            releasedThisFrame = ptr.press.wasReleasedThisFrame;
            rightPressedThisFrame = false;
            return true;
        }

        screenPos = Vector2.zero;
        pressedThisFrame = false;
        isPressed = false;
        releasedThisFrame = false;
        rightPressedThisFrame = false;
        return false;
    }

    private static bool TryReadCurrentPointerPos(out Vector2 screenPos)
    {
        Touchscreen ts = Touchscreen.current;
        if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasPressedThisFrame || ts.primaryTouch.press.wasReleasedThisFrame))
        {
            screenPos = ts.primaryTouch.position.ReadValue();
            return true;
        }
        if (Mouse.current != null)
        {
            screenPos = Mouse.current.position.ReadValue();
            return true;
        }
        if (Pointer.current != null)
        {
            screenPos = Pointer.current.position.ReadValue();
            return true;
        }
        screenPos = Vector2.zero;
        return false;
    }

    private void Update()
    {
        if (!isOpen) return;

        Keyboard kb = Keyboard.current;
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

        if (TryReadActivePointer(out Vector2 pPos, out bool pressedThisFrame, out bool isPressed, out bool releasedThisFrame, out bool rightPressedThisFrame))
        {
            // Right-click cleanly cancels the held item on PC
            if (rightPressedThisFrame && holdingItem != null)
            {
                CancelHolding();
                RefreshAll();
                SetHint(GameSettingsService.IsRussian ? "Выбор отменён." : "Selection cancelled.");
                return;
            }

            bool insideGrid = TryScreenPointToGridFrac(pPos, out float fCol, out float fRow);
            int gc = insideGrid ? Mathf.Clamp(Mathf.FloorToInt(fCol + 0.5f), 0, ShipBayGridState.GridCols - 1) : -1;
            int gr = insideGrid ? Mathf.Clamp(Mathf.FloorToInt(fRow + 0.5f), 0, ShipBayGridState.GridRows - 1) : -1;
            if (insideGrid && holdingItem != null)
            {
                // Continuous center anchor (2x2 lands cleanly on odd AND even rows/cols!)
                ComputeCenterAnchor(holdingItem, holdRotSteps, holdFlipX, out float cx, out float cy);
                gc = Mathf.FloorToInt(fCol - cx + 0.5f);
                gr = Mathf.FloorToInt(fRow - cy + 0.5f);
            }
            if (insideGrid)
            {
                if (gc != hoveredCol || gr != hoveredRow)
                {
                    hoveredCol = gc;
                    hoveredRow = gr;
                    RefreshPreview();
                    if (holdingItem == null && Mouse.current != null)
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

            // Bulletproof Drag & Drop + Tap-to-Move directly on grid coordinates (works for BOTH touch AND mouse!)
            if (pressedThisFrame && insideGrid)
            {
                dragStartCol = gc;
                dragStartRow = gr;
                dragActive = holdingItem == null;
                if (holdingItem == null)
                {
                    TryScreenPointToGridCell(pPos, out int rawC, out int rawR);
                    OnCellClicked(rawC, rawR);
                }
                else
                {
                    OnCellClicked(gc, gr);
                }
            }
            else if (releasedThisFrame && dragActive)
            {
                dragActive = false;
                if (holdingItem != null)
                {
                    if (insideGrid && (gc != dragStartCol || gr != dragStartRow))
                    {
                        bool placedOrSwapped = TryCommitPlacement(gc, gr, false);
                        if (!placedOrSwapped && !holdingFromShop && !holdingFromStash && !holdingSwappedFromBay)
                        {
                            // Never leave a dragged bay item stuck at an invalid spot!
                            CancelHolding();
                            RefreshAll();
                        }
                    }
                    else if (!insideGrid && !holdingFromShop && !holdingFromStash && !holdingSwappedFromBay)
                    {
                        CancelHolding();
                        RefreshAll();
                    }
                }
            }

            if (holdingItem != null && (isPressed || Mouse.current != null))
            {
                UpdateCursorGhost(pPos);
            }
        }

        // Always sync Rotate/Cancel/Sell hold buttons on touch even when no finger is down
        UpdateHoldActionButtons();
        UpdateAnimations(Time.unscaledDeltaTime);
    }

    private void UpdateAnimations(float dt)
    {
        // Grab pop animation on held item ghost
        if (grabPopTimer > 0f)
        {
            grabPopTimer = Mathf.Max(0f, grabPopTimer - dt);
        }
        if (ghostVisualRoot != null && holdingItem != null)
        {
            float t = grabPopTimer / 0.18f;
            float popScale = 1.04f + Mathf.Sin(t * Mathf.PI) * 0.12f;
            ghostVisualRoot.localScale = new Vector3(popScale, popScale, 1f);
            ghostVisualRoot.localRotation = Quaternion.Euler(0f, 0f, ghostTiltDeg);
        }

        // Drop settle pulse on newly placed item
        if (dropPulseTimer > 0f)
        {
            dropPulseTimer = Mathf.Max(0f, dropPulseTimer - dt);
            float t = dropPulseTimer / 0.28f;
            float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
            for (int i = 0; i < placedItemGroupIds.Count; i++)
            {
                RectTransform rt = placedItemGroups[i];
                if (rt == null) continue;
                rt.localScale = placedItemGroupIds[i] == recentlyPlacedItemId ? new Vector3(s, s, 1f) : Vector3.one;
            }
            if (dropPulseTimer <= 0f) recentlyPlacedItemId = -1;
        }

        // Continuous living synergy glow breathing + crisp activation flash when a new link forms!
        if (linkPulseTimer > 0f)
        {
            linkPulseTimer = Mathf.Max(0f, linkPulseTimer - dt);
        }
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f);
        float activateFlash = linkPulseTimer > 0f ? (0.5f + 0.5f * Mathf.Sin((0.55f - linkPulseTimer) * 22f)) * Mathf.Clamp01(linkPulseTimer / 0.55f) : 0f;
        for (int i = 0; i < linkBeamImages.Count; i++)
        {
            Image img = linkBeamImages[i];
            if (img == null) continue;
            Color bc = linkBeamBaseColors[i];
            Color pulsed = Color.Lerp(bc, Color.white, breath * 0.22f + activateFlash * 0.55f);
            pulsed.a = Mathf.Clamp01(bc.a * (0.76f + 0.34f * breath) + activateFlash * 0.30f);
            img.color = pulsed;
            if (img.gameObject.name == "LinkNode")
            {
                float nodeScale = 1.0f + breath * 0.32f + activateFlash * 0.45f;
                img.rectTransform.localScale = new Vector3(nodeScale, nodeScale, 1f);
            }
        }

        // First-time-player visual guidance: blink/pulse valid target cells & synergy spots!
        UpdateCellGuidancePulse();
    }

    private void UpdateCellGuidancePulse()
    {
        float pFast = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
        float pSoft = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
        for (int i = 0; i < ShipBayGridState.TotalCells; i++)
        {
            Image img = cellImages[i];
            if (img == null) continue;
            byte flag = cellPulseFlags[i];
            Color bc = cellBaseColors[i];
            switch (flag)
            {
                case 1: // Holding weapon -> blink bright cyan-white weapon mounts!
                    img.color = Color.Lerp(new Color(0.06f, 0.30f, 0.38f, 0.98f), new Color(0.32f, 0.98f, 1f, 0.98f), pFast * 0.65f);
                    if (cellReticles[i] != null && cellReticles[i].enabled)
                        cellReticles[i].color = Color.Lerp(new Color(0.32f, 0.95f, 1f, 0.65f), Color.white, pFast);
                    break;
                case 2: // Weapon limit reached -> gentle red warning pulse on weapon zone
                    img.color = Color.Lerp(bc, new Color(0.95f, 0.20f, 0.22f, 0.95f), pFast * 0.55f);
                    break;
                case 3: // Holding module -> soft pulse on any valid empty cell
                    img.color = Color.Lerp(bc, new Color(0.24f, 0.42f, 0.62f, 0.95f), pSoft * 0.42f);
                    break;
                case 4: // Module synergy: Reactor <-> Weapon (electric emerald!)
                    img.color = Color.Lerp(new Color(0.06f, 0.28f, 0.14f, 0.98f), new Color(0.17f, 1f, 0.44f, 0.98f), pFast * 0.72f);
                    break;
                case 5: // Module synergy: Shield <-> Armor (royal sapphire-violet — distinct from cyan weapon mounts!)
                    img.color = Color.Lerp(new Color(0.16f, 0.10f, 0.36f, 0.98f), new Color(0.56f, 0.41f, 1f, 0.98f), pFast * 0.72f);
                    break;
                case 6: // Module synergy: Engine <-> Weapon (blazing solar amber-orange!)
                    img.color = Color.Lerp(new Color(0.32f, 0.16f, 0.04f, 0.98f), new Color(1f, 0.58f, 0.10f, 0.98f), pFast * 0.72f);
                    break;
                case 7: // Free expand token -> emerald blinking [+] frontier cell!
                    img.color = Color.Lerp(new Color(0.06f, 0.22f, 0.14f, 0.98f), new Color(0.22f, 0.82f, 0.48f, 0.98f), pFast * 0.55f);
                    break;
                default:
                    img.color = bc;
                    break;
            }
        }
    }

    private void RebuildCellPulseFlags()
    {
        System.Array.Clear(cellPulseFlags, 0, cellPulseFlags.Length);
        int[] occ = holdingItem != null ? bay.BuildOccupancyMap(holdingOriginId) : bay.BuildOccupancyMap(-1);
        bool wepCapBlocked = holdingItem != null && holdingItem.Kind == BayItemKind.Weapon && holdingOriginId < 0 && bay.CountInstalledWeapons() >= bay.MaxWeaponCount;

        if (holdingItem == null)
        {
            if (bay.PendingExpandTokens > 0)
            {
                for (int r = 0; r < ShipBayGridState.GridRows; r++)
                    for (int c = 0; c < ShipBayGridState.GridCols; c++)
                        if (!bay.Unlocked[bay.Index(c, r)] && bay.IsFrontierLockedCell(c, r))
                            cellPulseFlags[bay.Index(c, r)] = 7;
            }
            return;
        }

        if (holdingItem.Kind == BayItemKind.Weapon)
        {
            for (int r = 0; r < ShipBayGridState.GridRows; r++)
            {
                for (int c = 0; c < ShipBayGridState.GridCols; c++)
                {
                    int idx = bay.Index(c, r);
                    if (bay.Unlocked[idx] && bay.WeaponZone[idx] && occ[idx] < 0)
                        cellPulseFlags[idx] = wepCapBlocked ? (byte)2 : (byte)1;
                }
            }
            return;
        }

        // For modules (including multi-cell 1x2 / 2x2 / L-3 shapes), evaluate ALL valid placements
        // so every cell belonging to a legal synergy placement (e.g. the outer corner of an L-3 reactor)
        // blinks in the synergy color, and unreachable single holes don't mislead the player!
        List<Vector2Int> rel = new List<Vector2Int>(6);
        List<BayAdjacencyLink> pLinks = new List<BayAdjacencyLink>(8);
        int maxRot = (holdingItem.IsLShaped || holdingItem.Width != holdingItem.Height) ? 4 : 1;
        int maxFlip = holdingItem.IsLShaped ? 2 : 1;

        for (int flipIdx = 0; flipIdx < maxFlip; flipIdx++)
        {
            bool flip = flipIdx == 1;
            for (int rot = 0; rot < maxRot; rot++)
            {
                ItemGridShapeHelper.GetRelativeCells(holdingItem.Width, holdingItem.Height, holdingItem.IsLShaped, rot, flip, rel);
                for (int r = 0; r < ShipBayGridState.GridRows; r++)
                {
                    for (int c = 0; c < ShipBayGridState.GridCols; c++)
                    {
                        if (!bay.CanPlace(holdingItem, c, r, rot, flip, holdingOriginId, out _))
                            continue;

                        bay.PreviewLinksAt(holdingItem, c, r, rot, flip, holdingOriginId, pLinks);
                        byte flag = 3;
                        if (pLinks.Count > 0)
                        {
                            BayLinkKind lk = pLinks[0].Kind;
                            flag = lk == BayLinkKind.ReactorWeapon ? (byte)4 : (lk == BayLinkKind.ShieldArmor ? (byte)5 : (byte)6);
                        }

                        for (int k = 0; k < rel.Count; k++)
                        {
                            int tc = c + rel[k].x;
                            int tr = r + rel[k].y;
                            if (tc < 0 || tc >= ShipBayGridState.GridCols || tr < 0 || tr >= ShipBayGridState.GridRows) continue;
                            int idx = bay.Index(tc, tr);
                            // Upgrade empty/generic (0 or 3) to synergy color (4/5/6); never overwrite synergy with generic.
                            if (cellPulseFlags[idx] == 0 || (cellPulseFlags[idx] == 3 && flag >= 4))
                                cellPulseFlags[idx] = flag;
                        }
                    }
                }
            }
        }
    }

    private void ShowDefaultGuidanceHint()
    {
        bool ru = GameSettingsService.IsRussian;
        if (holdingItem != null)
        {
            if (holdingItem.Kind == BayItemKind.Weapon)
            {
                bool cap = holdingOriginId < 0 && bay.CountInstalledWeapons() >= bay.MaxWeaponCount;
                SetHint(cap
                    ? (ru ? $"ЛИМИТ ОРУЖИЯ ({bay.MaxWeaponCount}/{bay.MaxWeaponCount})! Сначала нажмите на старую пушку → ПРОДАТЬ."
                          : $"Weapon limit reached! Click an installed weapon -> SELL first.")
                    : (ru ? "Поставьте оружие на мигающие БИРЮЗОВЫЕ клетки с ПРИЦЕЛОМ! [R] — поворот, ПКМ — отмена."
                          : "Drop weapon on blinking CYAN reticle cells! [R] rotate, RMB cancel."));
            }
            else
            {
                SetHint(ru
                    ? $"Подсвечены лучшие места! {ShipBayGridState.GetSimplePlacementTip(holdingItem, true)}"
                    : $"Best spots are blinking! {ShipBayGridState.GetSimplePlacementTip(holdingItem, false)}");
            }
            return;
        }

        if (bay.PendingExpandTokens > 0)
        {
            SetHint(ru
                ? $"Шаг 1: нажмите на мигающие зелёные [+] — откройте ещё {bay.PendingExpandTokens} кл.!"
                : $"Step 1: click blinking green [+] cells to unlock {bay.PendingExpandTokens} more!");
        }
        else
        {
            SetHint(ru
                ? "Нажмите на предмет в отсеке, чтобы переставить, или выберите новый справа!"
                : "Click an item to move it, or pick a new offer on the right!");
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
        if (holdingFromStash && holdingStashIndex >= 0 && holdingStashIndex < StashSlotCount)
            stashItems[holdingStashIndex] = null;
        else
            bay.Items.Remove(holdingItem);
        string soldName = GetReadableItemName(holdingItem);
        holdingSwappedFromBay = false;
        CancelHolding();
        bay.RecomputeLinks();
        ApplyBayToShip();
        PickupAudioFeedback.PlayScrapClink();
        RefreshAll();
        SetHint(GameSettingsService.IsRussian
            ? $"Продано: {soldName} (+{refund} лома). Слот освобождён!"
            : $"Sold {soldName} (+{refund} scrap).");
    }

    private void DrawStashSlots()
    {
        for (int s = 0; s < StashSlotCount; s++)
        {
            Image bg = stashSlotBgs[s];
            Image ico = stashSlotIcons[s];
            TMP_Text lbl = stashSlotLabels[s];
            if (bg == null) continue;
            PlacedBayItem st = stashItems[s];
            bool isEmpty = st == null;
            bg.color = isEmpty ? new Color(0.04f, 0.08f, 0.13f, 0.90f) : new Color(0.10f, 0.20f, 0.30f, 0.96f);
            Color bCol = (holdingItem != null && isEmpty)
                ? new Color(0.32f, 1f, 0.62f, 0.92f)
                : (!isEmpty ? (st.Kind == BayItemKind.Weapon ? new Color(0.28f, 0.94f, 1f, 0.95f) : MenuTheme.GoldAccentColor) : new Color(0.32f, 0.56f, 0.74f, 0.55f));
            MenuTheme.EnsureBorder(bg.gameObject, bCol, (holdingItem != null && isEmpty) ? 1.8f : 1.1f);
            foreach (Graphic g in bg.GetComponentsInChildren<Graphic>(true))
                if (g != null && g != bg) g.raycastTarget = false;

            if (ico != null)
            {
                ico.sprite = isEmpty ? null : st.Icon;
                ico.enabled = !isEmpty && st.Icon != null;
                if (!isEmpty)
                {
                    ico.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -st.RotationSteps * 90f);
                    ico.rectTransform.localScale = new Vector3(st.FlipX ? -1f : 1f, 1f, 1f);
                }
            }
            if (lbl != null)
            {
                lbl.text = isEmpty ? (GameSettingsService.IsRussian ? "пусто" : "empty") : st.SizeLabel;
                lbl.color = isEmpty ? new Color(0.55f, 0.66f, 0.78f, 0.52f) : MenuTheme.GoldAccentColor;
            }
        }
    }

    private void OnStashSlotClicked(int idx)
    {
        if (idx < 0 || idx >= StashSlotCount) return;
        bool ru = GameSettingsService.IsRussian;
        PlacedBayItem existing = stashItems[idx];

        // Park held bay item temporarily in stash buffer so player can reorganize & rotate!
        if (holdingItem != null && !holdingFromShop && existing == null)
        {
            if (holdingFromStash && holdingStashIndex >= 0 && holdingStashIndex < StashSlotCount)
                stashItems[holdingStashIndex] = null;
            else
                bay.Items.Remove(holdingItem);

            holdingItem.RotationSteps = holdRotSteps;
            holdingItem.FlipX = holdFlipX;
            stashItems[idx] = holdingItem;
            holdingSwappedFromBay = false;
            CancelHolding();
            bay.RecomputeLinks();
            ApplyBayToShip();
            PickupAudioFeedback.PlayScrapClink();
            RefreshAll();
            SetHint(ru ? "Предмет в буфере переноса! Освободите место и заберите его обратно." : "Parked in swap buffer!");
            return;
        }

        // Pick up parked item from stash buffer
        if (holdingItem == null && existing != null)
        {
            holdingItem = existing;
            holdingFromShop = false;
            holdingFromStash = true;
            holdingStashIndex = idx;
            holdingOriginId = -1;
            holdRotSteps = existing.RotationSteps;
            holdFlipX = existing.FlipX;
            grabPopTimer = 0.18f;
            ghostInitialized = false;
            HideTooltip();
            RebuildCellPulseFlags();
            ShowDefaultGuidanceHint();
            DrawStashSlots();
            RebuildCursorGhostVisual();
            if (TryReadCurrentPointerPos(out Vector2 sp)) UpdateCursorGhost(sp);
        }
    }

    private Camera ResolveUiCamera()
    {
        if (panelRoot == null) return null;
        Canvas canvas = panelRoot.GetComponentInParent<Canvas>();
        return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
    }

    private bool TryScreenPointToGridFrac(Vector2 screenPos, out float fCol, out float fRow)
    {
        fCol = -1f;
        fRow = -1f;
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
        // 0.0 = center of col 0, 1.0 = center of col 1, 0.5 = seam between col 0 and col 1!
        fCol = (localX - CellSize * 0.5f) / stride;
        fRow = (localY - CellSize * 0.5f) / stride;
        return true;
    }

    private bool TryScreenPointToGridCell(Vector2 screenPos, out int col, out int row)
    {
        if (!TryScreenPointToGridFrac(screenPos, out float fCol, out float fRow))
        {
            col = -1;
            row = -1;
            return false;
        }
        col = Mathf.Clamp(Mathf.FloorToInt(fCol + 0.5f), 0, ShipBayGridState.GridCols - 1);
        row = Mathf.Clamp(Mathf.FloorToInt(fRow + 0.5f), 0, ShipBayGridState.GridRows - 1);
        return true;
    }

    private void RotateHeldItem()
    {
        holdRotSteps = (holdRotSteps + 1) % 4;
        grabPopTimer = 0.14f;
        RebuildCursorGhostVisual();
        RefreshPreview();
        if (TryReadCurrentPointerPos(out Vector2 sp)) UpdateCursorGhost(sp);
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

        // Place starter weapons STRICTLY in the DEAD VERTICAL & HORIZONTAL CENTER (rows 3..4) of the 10x8 bay!
        // For Aegis (3x 2x2 missiles): sits symmetrically at (2,3), (4,3), (6,3) with 2 locked rows top & bottom!
        Vector2Int[] preferredWeaponSpots =
        {
            new Vector2Int(4, 3), new Vector2Int(2, 3),
            new Vector2Int(6, 3), new Vector2Int(3, 3),
            new Vector2Int(5, 3), new Vector2Int(4, 2),
            new Vector2Int(4, 4), new Vector2Int(2, 2)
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

        // Place starter modules tightly wrapped ABOVE (row 2) and BELOW (row 5) the centered weapon row for instant links!
        Vector2Int[] preferredModuleSpots =
        {
            new Vector2Int(2, 2), new Vector2Int(4, 2),
            new Vector2Int(6, 2), new Vector2Int(3, 2),
            new Vector2Int(5, 2), new Vector2Int(7, 2),
            new Vector2Int(2, 5), new Vector2Int(4, 5),
            new Vector2Int(6, 5), new Vector2Int(3, 5),
            new Vector2Int(5, 5), new Vector2Int(7, 5),
            new Vector2Int(1, 3), new Vector2Int(8, 3),
            new Vector2Int(1, 4), new Vector2Int(8, 4)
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

        int maxW = Mathf.Max(bay.MaxWeaponCount, state.ShipData != null ? state.ShipData.weaponSlotCount : 4);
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
        if (psc != null) psc.SyncWeaponsFromBay();
    }

    private EncounterSO ResolveCurrentEncounter()
    {
        if (sceneController == null) return null;
        EncounterFlowController flow = sceneController.GetComponent<EncounterFlowController>();
        return flow != null && flow.RunManager != null ? flow.RunManager.CurrentEncounter : null;
    }

    private void RollOffers()
    {
        // Preserve the player's locked offer across both Reroll and new sectors!
        PlacedBayItem preserved = lockedOffer != null && shopOffers.Contains(lockedOffer) ? lockedOffer : null;
        shopOffers.Clear();
        if (preserved != null) shopOffers.Add(preserved);

        List<ModuleDataSO> modPool = new List<ModuleDataSO>(Resources.LoadAll<ModuleDataSO>("Modules"));
        List<WeaponDataSO> wepPool = new List<WeaponDataSO>(Resources.LoadAll<WeaponDataSO>("Weapons"));

        WeaponDataSO drumWep = wepPool.Find(w => w != null && w.isLShaped);
        ModuleDataSO cornerMod = modPool.Find(m => m != null && m.isLShaped);

        int idSeq = 1001;
        if (shopOffers.Count < 5 && drumWep != null) shopOffers.Add(new PlacedBayItem { Id = idSeq++, Kind = BayItemKind.Weapon, Weapon = drumWep });
        if (shopOffers.Count < 5 && cornerMod != null) shopOffers.Add(new PlacedBayItem { Id = idSeq++, Kind = BayItemKind.Module, Module = cornerMod });
        while (shopOffers.Count < 5)
        {
            bool pickWep = (shopOffers.Count % 2 == 0) ? (wepPool.Count > 0) : (modPool.Count == 0);
            if (pickWep && wepPool.Count > 0)
                shopOffers.Add(new PlacedBayItem { Id = idSeq++, Kind = BayItemKind.Weapon, Weapon = wepPool[Random.Range(0, wepPool.Count)] });
            else if (modPool.Count > 0)
                shopOffers.Add(new PlacedBayItem { Id = idSeq++, Kind = BayItemKind.Module, Module = modPool[Random.Range(0, modPool.Count)] });
            else
                break;
        }
        lastOfferEncounter = ResolveCurrentEncounter();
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

    private bool CanAffordUnlockCells(int count, out int tokensToUse, out int scrapToUse, out int missingScrap)
    {
        tokensToUse = 0;
        scrapToUse = 0;
        missingScrap = 0;
        if (count <= 0) return true;

        int perCell = GetExpandScrapCost();
        tokensToUse = Mathf.Min(count, bay.PendingExpandTokens);
        int rem = count - tokensToUse;
        scrapToUse = rem * perCell;
        int have = GetScrap();
        if (have < scrapToUse)
        {
            missingScrap = scrapToUse - have;
            return false;
        }
        return true;
    }

    private string FormatUnlockCost(int count, int tokens, int scrap, bool isRu)
    {
        if (tokens > 0 && scrap > 0)
            return isRu ? $"{tokens} жет. + {scrap} лома" : $"{tokens} tok. + {scrap} scrap";
        if (tokens > 0)
            return isRu ? $"{tokens} беспл. жет." : $"{tokens} free tok.";
        return isRu ? $"{scrap} лома" : $"{scrap} scrap";
    }

    private void OnCellClicked(int col, int row)
    {
        int idx = bay.Index(col, row);
        if (holdingItem != null)
        {
            TryCommitPlacement(col, row, true);
            return;
        }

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
            else if (TrySpendScrap(GetExpandScrapCost()))
            {
                int cost = GetExpandScrapCost();
                bay.Unlocked[idx] = true;
                PickupAudioFeedback.PlayScrapClink();
                SetHint(GameSettingsService.IsRussian ? $"Клетка открыта (-{cost} лома)." : $"Cell unlocked (-{cost} scrap)!");
                RefreshAll();
            }
            else
            {
                int cost = GetExpandScrapCost();
                SetHint(GameSettingsService.IsRussian ? $"Нужно {cost} лома или жетон расширения." : $"Need {cost} scrap.");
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
                holdingFromStash = false;
                holdingSwappedFromBay = false;
                holdRotSteps = hit.RotationSteps;
                holdFlipX = hit.FlipX;
                grabPopTimer = 0.18f;
                ghostInitialized = false;
                HideTooltip();
                RebuildCellPulseFlags();
                ShowDefaultGuidanceHint();
                DrawPlacedItems();
                RebuildCursorGhostVisual();
                RefreshPreview();
                if (TryReadCurrentPointerPos(out Vector2 sp)) UpdateCursorGhost(sp);
            }
        }
    }

    private bool TryCommitPlacement(int col, int row, bool cancelOnBadLockedFallback)
    {
        if (holdingItem == null) return false;
        bool ru = GameSettingsService.IsRussian;

        if (!bay.EvaluatePlacementAdvanced(holdingItem, col, row, holdRotSteps, holdFlipX, holdingOriginId, true, out int swapItemId, tempLockedCells, out string fail))
        {
            SetHint(fail);
            return false;
        }

        // Auto-unlock locked cells directly under footprint if player can afford it!
        int tokensToUse = 0, scrapForUnlock = 0;
        if (tempLockedCells.Count > 0)
        {
            if (!CanAffordUnlockCells(tempLockedCells.Count, out tokensToUse, out scrapForUnlock, out int missingScrap))
            {
                SetHint(ru
                    ? $"Не хватает {missingScrap} лома, чтобы открыть {tempLockedCells.Count} кл.!"
                    : $"Need {missingScrap} more scrap to unlock {tempLockedCells.Count} cell(s)!");
                if (cancelOnBadLockedFallback && !holdingFromShop && !holdingFromStash && !holdingSwappedFromBay)
                {
                    CancelHolding();
                    RefreshAll();
                }
                return false;
            }
        }

        // Validate shop price BEFORE mutating bay or unlocking cells
        int shopPrice = holdingFromShop ? GetOfferPrice(holdingItem) : 0;
        if (holdingFromShop && GetScrap() < shopPrice + scrapForUnlock)
        {
            SetHint(ru
                ? $"Не хватает лома (нужно {shopPrice + scrapForUnlock})."
                : $"Need {shopPrice + scrapForUnlock} scrap.");
            return false;
        }

        // Deduct cell unlock cost & unlock cells
        if (tempLockedCells.Count > 0)
        {
            if (tokensToUse > 0) bay.PendingExpandTokens -= tokensToUse;
            if (scrapForUnlock > 0) TrySpendScrap(scrapForUnlock);
            for (int i = 0; i < tempLockedCells.Count; i++)
                bay.Unlocked[tempLockedCells[i]] = true;
            CombatJuiceAudio.PlayLevelUp();
        }

        // Remember old bay position before moving/swapping so swapped item has a guaranteed safe fallback
        int prevCol = -1, prevRow = -1, prevRot = 0;
        bool prevFlip = false;
        if (!holdingFromShop && !holdingFromStash && holdingOriginId >= 0)
        {
            prevCol = holdingItem.Col;
            prevRow = holdingItem.Row;
            prevRot = holdingItem.RotationSteps;
            prevFlip = holdingItem.FlipX;
        }

        PlacedBayItem swappedOut = null;
        if (swapItemId >= 0)
        {
            swappedOut = bay.Items.Find(x => x != null && x.Id == swapItemId);
            if (swappedOut != null)
            {
                bay.Items.Remove(swappedOut);
            }
        }

        int prevLinksCount = bay.Links.Count;
        int placedId;
        if (holdingFromShop)
        {
            TrySpendScrap(shopPrice);
            placedId = bay.NextItemId++;
            bay.Items.Add(new PlacedBayItem
            {
                Id = placedId,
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
        else if (holdingFromStash)
        {
            if (holdingStashIndex >= 0 && holdingStashIndex < StashSlotCount)
                stashItems[holdingStashIndex] = null;
            holdingItem.Col = col;
            holdingItem.Row = row;
            holdingItem.RotationSteps = holdRotSteps;
            holdingItem.FlipX = holdFlipX;
            holdingItem.Id = bay.NextItemId++;
            bay.Items.Add(holdingItem);
            placedId = holdingItem.Id;
            PickupAudioFeedback.PlayScrapClink();
        }
        else if (holdingSwappedFromBay)
        {
            holdingItem.Col = col;
            holdingItem.Row = row;
            holdingItem.RotationSteps = holdRotSteps;
            holdingItem.FlipX = holdFlipX;
            holdingItem.Id = bay.NextItemId++;
            bay.Items.Add(holdingItem);
            placedId = holdingItem.Id;
            PickupAudioFeedback.PlayScrapClink();
        }
        else
        {
            holdingItem.Col = col;
            holdingItem.Row = row;
            holdingItem.RotationSteps = holdRotSteps;
            holdingItem.FlipX = holdFlipX;
            placedId = holdingItem.Id;
            PickupAudioFeedback.PlayScrapClink();
        }

        bay.RecomputeLinks();
        recentlyPlacedItemId = placedId;
        dropPulseTimer = 0.28f;
        if (bay.Links.Count > prevLinksCount)
        {
            linkPulseTimer = 0.55f;
        }
        ApplyBayToShip();

        if (swappedOut != null)
        {
            // Instant Swap: seamlessly grab the replaced item right into the player's hand!
            holdingItem = swappedOut;
            holdingFromShop = false;
            holdingFromStash = false;
            holdingSwappedFromBay = true;
            holdingStashIndex = -1;
            holdingOriginId = -1;
            swapFallbackCol = prevCol;
            swapFallbackRow = prevRow;
            swapFallbackRot = prevRot;
            swapFallbackFlip = prevFlip;
            holdRotSteps = swappedOut.RotationSteps;
            holdFlipX = swappedOut.FlipX;
            grabPopTimer = 0.18f;
            ghostInitialized = false;
            HideTooltip();
            RebuildCellPulseFlags();
            DrawPlacedItems();
            DrawAdjacencyLinks();
            DrawOffers();
            DrawStashSlots();
            RebuildCursorGhostVisual();
            RefreshPreview();
            if (TryReadCurrentPointerPos(out Vector2 sp)) UpdateCursorGhost(sp);
            SetHint(ru
                ? $"Поменяли местами! Поставьте «{GetReadableItemName(swappedOut)}»."
                : $"Swapped! Place «{GetReadableItemName(swappedOut)}».");
        }
        else
        {
            string unlockMsg = tempLockedCells.Count > 0
                ? (ru ? $"Открыто {tempLockedCells.Count} кл. ({FormatUnlockCost(tempLockedCells.Count, tokensToUse, scrapForUnlock, true)}) и установлено!"
                      : $"Unlocked {tempLockedCells.Count} cell(s) and placed!")
                : null;
            holdingSwappedFromBay = false;
            CancelHolding();
            RefreshAll();
            if (unlockMsg != null) SetHint(unlockMsg);
        }
        return true;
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
        // Lossless safety: if cancelling/closing while holding a swapped-out bay item, put it back safely!
        if (holdingSwappedFromBay && holdingItem != null)
        {
            bool restored = false;
            if (swapFallbackCol >= 0 && swapFallbackRow >= 0 &&
                bay.CanPlace(holdingItem, swapFallbackCol, swapFallbackRow, swapFallbackRot, swapFallbackFlip, -1, out _))
            {
                holdingItem.Col = swapFallbackCol;
                holdingItem.Row = swapFallbackRow;
                holdingItem.RotationSteps = swapFallbackRot;
                holdingItem.FlipX = swapFallbackFlip;
                holdingItem.Id = bay.NextItemId++;
                bay.Items.Add(holdingItem);
                restored = true;
            }
            if (!restored && bay.TryAutoPlace(holdingItem))
            {
                restored = true;
            }
            if (!restored)
            {
                for (int i = 0; i < StashSlotCount; i++)
                {
                    if (stashItems[i] == null)
                    {
                        stashItems[i] = holdingItem;
                        restored = true;
                        break;
                    }
                }
            }
            if (restored)
            {
                bay.RecomputeLinks();
                ApplyBayToShip();
            }
        }

        holdingItem = null;
        holdingFromShop = false;
        holdingFromStash = false;
        holdingSwappedFromBay = false;
        holdingStashIndex = -1;
        holdingOriginId = -1;
        swapFallbackCol = -1;
        swapFallbackRow = -1;
        ghostVisualRoot = null;
        ghostInitialized = false;
        ghostTiltDeg = 0f;
        ghostVelocity = Vector2.zero;
        ClearChildren(previewOverlay);
        ClearChildren(cursorGhostOverlay);
    }

    private int GetCompletedSectorCount()
    {
        if (sceneController == null) return 0;
        EncounterFlowController flow = sceneController.GetComponent<EncounterFlowController>();
        return flow != null && flow.RunManager != null ? Mathf.Max(0, flow.RunManager.CompletedEncounterCount) : 0;
    }

    private float GetEconomyScale() => 1f + GetCompletedSectorCount() * EconomyStepPerSector;

    private static float GetRarityMultiplier(ModuleRarity rarity)
    {
        switch (rarity)
        {
            case ModuleRarity.Uncommon: return 1.22f;
            case ModuleRarity.Rare: return 1.45f;
            case ModuleRarity.Epic: return 1.95f;
            case ModuleRarity.Prototype: return 2.55f;
            default: return 1.0f;
        }
    }

    private static string GetRarityLabelRu(ModuleRarity rarity)
    {
        switch (rarity)
        {
            case ModuleRarity.Uncommon: return "Необычн.";
            case ModuleRarity.Rare: return "Редкий";
            case ModuleRarity.Epic: return "Эпич.";
            case ModuleRarity.Prototype: return "Прототип";
            default: return "Обычн.";
        }
    }

    private int GetRerollCost() => Mathf.Max(10, Mathf.RoundToInt(BaseRerollCost * GetEconomyScale()));

    private int GetExpandScrapCost() => Mathf.Max(25, Mathf.RoundToInt(BaseExpandScrapCost * GetEconomyScale()));

    private int GetOfferPrice(PlacedBayItem it)
    {
        if (it == null) return 0;
        float econ = GetEconomyScale();
        float rarityMul = GetRarityMultiplier(it.Rarity);
        if (it.Kind == BayItemKind.Weapon)
        {
            float baseWep = it.IsLShaped ? 40f : 32f;
            return Mathf.Max(20, Mathf.RoundToInt(baseWep * rarityMul * econ));
        }
        float baseMod = it.Module != null ? Mathf.Max(20f, it.Module.scrapCost) : 25f;
        // Modules already carry partial rarity pricing in SO, so apply a gentler rarity multiplier.
        float modRarityMul = Mathf.Lerp(1f, rarityMul, 0.55f);
        return Mathf.Max(18, Mathf.RoundToInt(baseMod * modRarityMul * econ));
    }

    private int GetOfferLockCost(PlacedBayItem it)
    {
        if (it == null) return 10;
        // Clearly scales with BOTH item rarity AND run progression!
        float econ = GetEconomyScale();
        float rarityMul = GetRarityMultiplier(it.Rarity);
        float priceShare = GetOfferPrice(it) * 0.28f;
        float minFloor = 8f * rarityMul * econ;
        return Mathf.Max(8, Mathf.RoundToInt(Mathf.Max(priceShare, minFloor)));
    }

    private static string GetReadableItemName(PlacedBayItem it)
    {
        if (it == null) return string.Empty;
        if (it.Kind == BayItemKind.Module && it.Module != null)
        {
            string dn = string.IsNullOrWhiteSpace(it.Module.displayName) ? it.Module.name : it.Module.displayName;
            if (dn == "Shield Matrix") return "Матрица щита";
            if (dn == "Reactor Core") return "Реакторное ядро";
            if (dn == "Hull Plating") return "Бронеплита";
            if (dn == "Thruster Booster") return "Ускоритель тяги";
            return dn;
        }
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
            if (n.Contains("Missile_Green")) return "Зелёные ракеты";
            if (n.Contains("Missile")) return "Ракетная установка";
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
            int secNum = GetCompletedSectorCount() + 1;
            headerStatsText.text = ru
                ? $"ОРУЖИЕ: {wepNow} / {bay.MaxWeaponCount}   |   ЖЕТОНЫ: +{bay.PendingExpandTokens}   |   ЛОМ: {GetScrap()}   |   СЕКТОР {secNum}"
                : $"WEAPONS: {wepNow} / {bay.MaxWeaponCount}   |   TOKENS: +{bay.PendingExpandTokens}   |   SCRAP: {GetScrap()}   |   SECTOR {secNum}";
        }
        if (rerollBtnText != null)
        {
            int rCost = GetRerollCost();
            rerollBtnText.text = ru ? $"ОБНОВИТЬ ({rCost} лома)" : $"REROLL ({rCost})";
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
                    bool hasToken = bay.PendingExpandTokens > 0;
                    // Ultra-calm transparent locked cells & faint borders so the unlocked core stands out cleanly!
                    Color baseCol = frontier
                        ? new Color(0.08f, 0.10f, 0.14f, 0.30f)
                        : new Color(0.05f, 0.06f, 0.09f, 0.16f);
                    img.color = baseCol;
                    cellBaseColors[idx] = baseCol;
                    Color bCol = frontier
                        ? (hasToken ? new Color(0.36f, 0.96f, 0.62f, 0.72f) : new Color(0.62f, 0.70f, 0.82f, 0.22f))
                        : new Color(0.55f, 0.62f, 0.72f, 0.14f);
                    MenuTheme.EnsureBorder(img.gameObject, bCol, frontier ? (hasToken ? 1.3f : 0.9f) : 0.8f);
                    if (ret != null)
                    {
                        ret.sprite = GetPlusCrossSprite();
                        ret.enabled = true;
                        ret.color = frontier
                            ? (hasToken ? new Color(0.42f, 1f, 0.68f, 0.68f) : new Color(0.76f, 0.82f, 0.90f, 0.11f))
                            : new Color(0.72f, 0.78f, 0.86f, 0.07f);
                    }
                    if (lbl != null)
                    {
                        int expCost = GetExpandScrapCost();
                        lbl.text = (frontier && !hasToken) ? $"{expCost}" : string.Empty;
                        lbl.color = new Color(0.84f, 0.76f, 0.52f, 0.42f);
                    }
                }
                else if (bay.WeaponZone[idx])
                {
                    // Calm slate-teal weapon mount cells so active synergies ALWAYS pop louder than empty mounts!
                    Color baseCol = new Color(0.04f, 0.14f, 0.19f, 0.94f);
                    img.color = baseCol;
                    cellBaseColors[idx] = baseCol;
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.16f, 0.58f, 0.68f, 0.85f), 1.6f);
                    if (ret != null)
                    {
                        ret.sprite = GetReticleSprite();
                        ret.enabled = true;
                        ret.color = new Color(0.26f, 0.76f, 0.88f, 0.38f);
                    }
                    if (lbl != null) lbl.text = string.Empty;
                }
                else
                {
                    Color baseCol = new Color(0.07f, 0.11f, 0.18f, 0.92f);
                    img.color = baseCol;
                    cellBaseColors[idx] = baseCol;
                    MenuTheme.EnsureBorder(img.gameObject, new Color(0.24f, 0.38f, 0.54f, 0.58f), 1.0f);
                    if (ret != null) ret.enabled = false;
                    if (lbl != null) lbl.text = string.Empty;
                }
            }
        }

        RebuildCellPulseFlags();
        ShowDefaultGuidanceHint();
        DrawPlacedItems();
        DrawAdjacencyLinks();
        DrawStashSlots();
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
        float capTotal = ship.capacitor + bCap;
        float regTotal = ship.capacitorRechargeRate + bReg;
        float spdTotal = ship.maxSpeed + bSpd;
        float accTotal = ship.acceleration + bAcc;

        // Live preview stat deltas (▲ green / ▼ red) while dragging/hovering an item BEFORE dropping!
        float dSpd = 0f, dAcc = 0f, dCap = 0f, dReg = 0f;
        int dSh = 0, dAr = 0, dHu = 0, dEnPct = 0, dRofPct = 0, dLinks = 0;
        bool hasPreview = false;
        if (holdingItem != null && hoveredCol >= -2 && hoveredRow >= -2 &&
            bay.CanPlace(holdingItem, hoveredCol, hoveredRow, holdRotSteps, holdFlipX, holdingOriginId, out _))
        {
            hasPreview = true;
            float pSh = bSh, pAr = bAr, pHu = bHu, pCap = bCap, pReg = bReg, pSpd = bSpd, pAcc = bAcc;
            if (holdingFromShop && holdingItem.Kind == BayItemKind.Module && holdingItem.Module != null)
            {
                pSh += holdingItem.Module.shieldFlatBonus;
                pAr += holdingItem.Module.armorFlatBonus;
                pHu += holdingItem.Module.hullFlatBonus;
                pCap += holdingItem.Module.capacitorFlatBonus;
                pReg += holdingItem.Module.capacitorRechargeRateBonus;
                pSpd += holdingItem.Module.speedFlatBonus;
                pAcc += holdingItem.Module.accelerationFlatBonus;
            }

            // Recompute projected link counts excluding moved item's old links + adding previewed links at cursor!
            int oldRW = 0, oldSA = 0, oldEW = 0;
            if (!holdingFromShop)
                bay.CountItemLinks(holdingOriginId, out oldRW, out oldSA, out oldEW);
            List<BayAdjacencyLink> prevLinks = new List<BayAdjacencyLink>(4);
            bay.PreviewLinksAt(holdingItem, hoveredCol, hoveredRow, holdRotSteps, holdFlipX, holdingOriginId, prevLinks);
            int newRW = 0, newSA = 0, newEW = 0;
            for (int li = 0; li < prevLinks.Count; li++)
            {
                if (prevLinks[li].Kind == BayLinkKind.ReactorWeapon) newRW++;
                else if (prevLinks[li].Kind == BayLinkKind.ShieldArmor) newSA++;
                else if (prevLinks[li].Kind == BayLinkKind.EngineWeapon) newEW++;
            }

            int pRW = Mathf.Max(0, bay.WeaponReactorLinks - oldRW + newRW);
            int pSA = Mathf.Max(0, bay.ShieldArmorLinks - oldSA + newSA);
            int pEW = Mathf.Max(0, bay.EngineWeaponLinks - oldEW + newEW);
            float pDefMul = 1f + pSA * 0.12f;
            int pEnPct = Mathf.RoundToInt((1f - Mathf.Max(0.55f, 1f - pRW * 0.10f)) * 100f);
            int pRofPct = pEW * 9;

            dSpd = pSpd - bSpd;
            dAcc = pAcc - bAcc;
            dSh = Mathf.RoundToInt((ship.maxShield + pSh) * pDefMul) - shTotal;
            dAr = Mathf.RoundToInt((ship.maxArmor + pAr) * pDefMul) - arTotal;
            dHu = Mathf.RoundToInt((ship.maxHull + pHu) * pDefMul) - huTotal;
            dCap = pCap - bCap;
            dReg = pReg - bReg;
            dEnPct = pEnPct - enPct;
            dRofPct = pRofPct - rofPct;
            dLinks = (newRW + newSA + newEW) - (oldRW + oldSA + oldEW);
        }

        string defTag = defPct > 0 ? $" <color=#4de0ff>+{defPct}%*</color>" : string.Empty;
        if (shipStatsText != null)
        {
            string linkNote = hasPreview && dLinks != 0
                ? $"  {FormatArrowDelta(dLinks, string.Empty)}"
                : string.Empty;
            shipStatsText.text = ru
                ? $"Скорость: {spdTotal:0.#} {FormatLiveDelta(hasPreview, dSpd, bSpd, "0.#")}\n" +
                  $"Ускорение: {accTotal:0.#} {FormatLiveDelta(hasPreview, dAcc, bAcc, "0.#")}\n" +
                  $"Щит: {shTotal} {FormatLiveDeltaInt(hasPreview, dSh, Mathf.RoundToInt(bSh * defMul))}{defTag}\n" +
                  $"Броня: {arTotal} {FormatLiveDeltaInt(hasPreview, dAr, Mathf.RoundToInt(bAr * defMul))}{defTag}\n" +
                  $"Корпус: {huTotal} {FormatLiveDeltaInt(hasPreview, dHu, Mathf.RoundToInt(bHu * defMul))}{defTag}\n" +
                  $"Энергия: {Mathf.RoundToInt(capTotal)} {FormatLiveDeltaInt(hasPreview, Mathf.RoundToInt(dCap), Mathf.RoundToInt(bCap))}\n" +
                  $"Реген эн.: {regTotal:0.#} {FormatLiveDelta(hasPreview, dReg, bReg, "0.#")}\n" +
                  $"Расход эн.: <color=#58ff8a>-{enPct}%</color>{(hasPreview && dEnPct != 0 ? " " + FormatArrowDelta(dEnPct, "%", true) : string.Empty)}\n" +
                  $"Скорострел.: <color=#ffd858>+{rofPct}%</color>{(hasPreview && dRofPct != 0 ? " " + FormatArrowDelta(dRofPct, "%") : string.Empty)}\n" +
                  $"Оружие: {bay.CountInstalledWeapons()}/{bay.MaxWeaponCount}  |  Мод.: {modCount}\n" +
                  $"<color=#4de0ff>*Связей активно: {bay.Links.Count}</color>{linkNote}"
                : $"Speed: {spdTotal:0.#} {FormatLiveDelta(hasPreview, dSpd, bSpd, "0.#")}\nShield: {shTotal} {FormatLiveDeltaInt(hasPreview, dSh, Mathf.RoundToInt(bSh * defMul))}\nArmor: {arTotal} {FormatLiveDeltaInt(hasPreview, dAr, Mathf.RoundToInt(bAr * defMul))}\nLinks: {bay.Links.Count}";
        }
    }

    private static string FormatArrowDelta(float delta, string suffix, bool invertNegLabel = false)
    {
        if (Mathf.Abs(delta) < 0.01f) return string.Empty;
        bool good = delta > 0f;
        string sign = invertNegLabel ? (good ? "-" : "+") : (good ? "+" : "-");
        string arrow = good ? "▲" : "▼";
        string col = good ? "#58ff8a" : "#ff5e5e";
        return $"<color={col}>{arrow}{sign}{Mathf.Abs(delta):0.#}{suffix}</color>";
    }

    private static string FormatLiveDelta(bool preview, float delta, float currentBonus, string fmt)
    {
        if (preview && Mathf.Abs(delta) >= 0.01f)
            return FormatArrowDelta(delta, string.Empty);
        return $"<color=#58ff8a>(+{currentBonus.ToString(fmt)})</color>";
    }

    private static string FormatLiveDeltaInt(bool preview, int delta, int currentBonus)
    {
        if (preview && delta != 0)
            return FormatArrowDelta(delta, string.Empty);
        return $"<color=#58ff8a>(+{currentBonus})</color>";
    }

    private void DrawPlacedItems()
    {
        ClearChildren(itemsOverlay);
        placedItemGroups.Clear();
        placedItemGroupIds.Clear();

        List<Vector2Int> rel = new List<Vector2Int>(6);
        HashSet<Vector2Int> cellSet = new HashSet<Vector2Int>();
        float stride = CellSize + CellGap;

        for (int i = 0; i < bay.Items.Count; i++)
        {
            PlacedBayItem it = bay.Items[i];
            if (it == null) continue;
            ItemGridShapeHelper.GetRelativeCells(it.Width, it.Height, it.IsLShaped, it.RotationSteps, it.FlipX, rel);
            cellSet.Clear();

            int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
            for (int k = 0; k < rel.Count; k++)
            {
                int c = it.Col + rel[k].x;
                int r = it.Row + rel[k].y;
                cellSet.Add(new Vector2Int(c, r));
                if (c < minC) minC = c; if (c > maxC) maxC = c;
                if (r < minR) minR = r; if (r > maxR) maxR = r;
            }

            Color accent = it.Kind == BayItemKind.Weapon ? new Color(0.24f, 0.94f, 1f, 1f) : new Color(0.95f, 0.78f, 0.28f, 1f);
            if (it.Rarity == ModuleRarity.Epic) accent = new Color(0.84f, 0.42f, 1f, 1f);
            bool isHeld = holdingItem != null && holdingItem.Id == it.Id;
            float alpha = isHeld ? 0.24f : 0.97f;

            // Group container centered on the item bounding box so drop-settle pulse scales cleanly around center!
            float bx = minC * stride;
            float by = minR * stride;
            float bw = (maxC - minC + 1) * CellSize + (maxC - minC) * CellGap;
            float bh = (maxR - minR + 1) * CellSize + (maxR - minR) * CellGap;

            GameObject grpGo = new GameObject($"ItemGroup_{it.Id}", typeof(RectTransform));
            grpGo.transform.SetParent(itemsOverlay, false);
            RectTransform grpRt = grpGo.GetComponent<RectTransform>();
            grpRt.anchorMin = grpRt.anchorMax = new Vector2(0f, 1f);
            grpRt.pivot = new Vector2(0.5f, 0.5f);
            grpRt.anchoredPosition = new Vector2(bx + bw * 0.5f, -(by + bh * 0.5f));
            grpRt.sizeDelta = new Vector2(bw, bh);
            placedItemGroups.Add(grpRt);
            placedItemGroupIds.Add(it.Id);

            // Solid unified interior fills (NO internal dividing box lines!)
            Color fillCol = Color.Lerp(new Color(0.06f, 0.11f, 0.19f, 1f), accent, 0.28f);
            fillCol.a = alpha;
            for (int k = 0; k < rel.Count; k++)
            {
                int c = it.Col + rel[k].x;
                int r = it.Row + rel[k].y;
                float lx = (c - minC) * stride;
                float ly = (r - minR) * stride;
                float padR = cellSet.Contains(new Vector2Int(c + 1, r)) ? CellGap : 0f;
                float padB = cellSet.Contains(new Vector2Int(c, r + 1)) ? CellGap : 0f;

                GameObject tile = new GameObject($"Fill_{it.Id}_{k}", typeof(RectTransform), typeof(Image));
                tile.transform.SetParent(grpRt, false);
                PinTopLeft(tile.GetComponent<RectTransform>(), lx, ly, CellSize + padR, CellSize + padB);
                Image bg = tile.GetComponent<Image>();
                bg.color = fillCol;
                bg.raycastTarget = false;
            }

            // Single centered crisp item icon spanning the whole silhouette!
            if (it.Icon != null)
            {
                Image ico = new GameObject($"ItemIcon_{it.Id}", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                ico.transform.SetParent(grpRt, false);
                ico.sprite = it.Icon;
                ico.color = new Color(1f, 1f, 1f, alpha);
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                RectTransform irt = ico.rectTransform;
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = Vector2.zero;
                irt.sizeDelta = new Vector2(bw - 10f, bh - 10f);
                irt.localScale = new Vector3(it.FlipX ? -1f : 1f, 1f, 1f);
                irt.localRotation = Quaternion.Euler(0f, 0f, -it.RotationSteps * 90f);
            }

            // Crisp outer silhouette border (perimeter edges ONLY — never splits multi-slot items!)
            int totalItemLinks = bay.CountItemLinks(it.Id, out int rwL, out int saL, out int ewL);
            Color edgeCol = isHeld ? new Color(accent.r, accent.g, accent.b, 0.55f) : Color.Lerp(accent, Color.white, 0.12f);
            if (totalItemLinks > 0 && !isHeld)
            {
                // Distinct outer synergy glow rim: emerald (Reactor), royal sapphire-violet (Shield/Armor), solar amber (Engine)
                Color synGlow = rwL > 0 ? new Color(0.17f, 1f, 0.44f, 0.96f)
                    : (saL > 0 ? new Color(0.56f, 0.41f, 1f, 0.96f) : new Color(1f, 0.58f, 0.10f, 0.96f));
                DrawSilhouetteOutline(grpRt, cellSet, minC, minR, new Color(synGlow.r, synGlow.g, synGlow.b, 0.62f), 5.2f);
                edgeCol = Color.Lerp(synGlow, Color.white, 0.22f);
            }
            DrawSilhouetteOutline(grpRt, cellSet, minC, minR, edgeCol, 2.2f);

            // Size badge tucked into bottom-right corner of the last cell
            Vector2Int lastCell = new Vector2Int(it.Col + rel[rel.Count - 1].x, it.Row + rel[rel.Count - 1].y);
            TMP_Text badge = MenuTheme.CreateText("Size", grpRt, it.SizeLabel, 9, FontStyles.Bold, MenuTheme.GoldAccentColor);
            badge.alignment = TextAlignmentOptions.BottomRight;
            badge.raycastTarget = false;
            PinTopLeft(badge.rectTransform, (lastCell.x - minC) * stride, (lastCell.y - minR) * stride, CellSize - 4f, CellSize - 3f);

            // Crisp active-link badge on top-left corner of the item (never overlapped by seam connectors!)
            if (totalItemLinks > 0)
            {
                Color badgeCol = rwL > 0 ? new Color(0.17f, 1f, 0.44f, 1f) : (saL > 0 ? new Color(0.64f, 0.50f, 1f, 1f) : new Color(1f, 0.62f, 0.14f, 1f));
                GameObject lb = new GameObject($"LinkBadge_{it.Id}", typeof(RectTransform), typeof(Image));
                lb.transform.SetParent(grpRt, false);
                PinTopLeft(lb.GetComponent<RectTransform>(), 2f, 2f, 20f, 14f);
                Image lbImg = lb.GetComponent<Image>();
                lbImg.color = new Color(0.02f, 0.06f, 0.10f, 0.98f);
                lbImg.raycastTarget = false;
                MenuTheme.EnsureBorder(lb, badgeCol, 1.2f);
                foreach (Graphic lg in lb.GetComponentsInChildren<Graphic>(true))
                    if (lg != null) lg.raycastTarget = false;
                TMP_Text lbTxt = MenuTheme.CreateText("T", lb.transform, $"+{totalItemLinks}", 9, FontStyles.Bold, badgeCol);
                lbTxt.alignment = TextAlignmentOptions.Center;
                lbTxt.raycastTarget = false;
                PinTopLeft(lbTxt.rectTransform, 0f, 0f, 20f, 14f);
            }
        }
    }

    private static void DrawSilhouetteOutline(RectTransform parent, HashSet<Vector2Int> cellSet, int minC, int minR, Color col, float t)
    {
        float stride = CellSize + CellGap;
        float half = t * 0.5f;
        foreach (Vector2Int cell in cellSet)
        {
            float lx = (cell.x - minC) * stride;
            float ly = (cell.y - minR) * stride;
            bool hasT = cellSet.Contains(new Vector2Int(cell.x, cell.y - 1));
            bool hasB = cellSet.Contains(new Vector2Int(cell.x, cell.y + 1));
            bool hasL = cellSet.Contains(new Vector2Int(cell.x - 1, cell.y));
            bool hasR = cellSet.Contains(new Vector2Int(cell.x + 1, cell.y));

            if (!hasT)
            {
                float ex = hasR ? CellGap : 0f;
                AddEdgeBar(parent, lx - (hasL ? half : 0f), ly, CellSize + ex + (hasL ? half : 0f), t, col);
            }
            if (!hasB)
            {
                float ex = hasR ? CellGap : 0f;
                AddEdgeBar(parent, lx - (hasL ? half : 0f), ly + CellSize - t, CellSize + ex + (hasL ? half : 0f), t, col);
            }
            if (!hasL)
            {
                float ey = hasB ? CellGap : 0f;
                AddEdgeBar(parent, lx, ly - (hasT ? half : 0f), t, CellSize + ey + (hasT ? half : 0f), col);
            }
            if (!hasR)
            {
                float ey = hasB ? CellGap : 0f;
                AddEdgeBar(parent, lx + CellSize - t, ly - (hasT ? half : 0f), t, CellSize + ey + (hasT ? half : 0f), col);
            }
        }
    }

    private static void AddEdgeBar(RectTransform parent, float x, float y, float w, float h, Color col)
    {
        GameObject bar = new GameObject("Edge", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(parent, false);
        PinTopLeft(bar.GetComponent<RectTransform>(), x, y, w, h);
        Image img = bar.GetComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
    }

    private void DrawAdjacencyLinks()
    {
        ClearChildren(linksOverlay);
        linkBeamImages.Clear();
        linkBeamBaseColors.Clear();
        for (int i = 0; i < bay.Links.Count; i++)
        {
            BayAdjacencyLink lk = bay.Links[i];
            DrawLinkBeam(linksOverlay, lk.CellA, lk.CellB, lk.Kind, false, linkBeamImages, linkBeamBaseColors);
        }
        foreach (Graphic g in linksOverlay.GetComponentsInChildren<Graphic>(true))
            if (g != null) g.raycastTarget = false;
    }

    private static void DrawLinkBeam(Transform parent, Vector2Int cellA, Vector2Int cellB, BayLinkKind kind, bool isPreview, List<Image> outImages = null, List<Color> outColors = null)
    {
        Vector2 a = CellCenter(cellA.x, cellA.y);
        Vector2 b = CellCenter(cellB.x, cellB.y);
        Vector2 mid = (a + b) * 0.5f;
        bool horizontal = cellA.x != cellB.x;
        Color col = kind == BayLinkKind.ReactorWeapon
            ? new Color(0.17f, 1f, 0.44f, isPreview ? 0.98f : 0.95f)
            : (kind == BayLinkKind.ShieldArmor ? new Color(0.56f, 0.41f, 1f, isPreview ? 0.98f : 0.95f) : new Color(1f, 0.58f, 0.10f, isPreview ? 0.98f : 0.95f));

        // Clean glowing seam bar STRICTLY along the shared edge between the two linked cells (NEVER covers icons or +N badges!)
        GameObject glow = new GameObject("LinkGlow", typeof(RectTransform), typeof(Image));
        glow.transform.SetParent(parent, false);
        RectTransform grt = glow.GetComponent<RectTransform>();
        grt.anchorMin = grt.anchorMax = new Vector2(0f, 1f);
        grt.pivot = new Vector2(0.5f, 0.5f);
        grt.anchoredPosition = mid;
        grt.sizeDelta = horizontal ? new Vector2(12f, CellSize * 0.78f) : new Vector2(CellSize * 0.78f, 12f);
        Image gImg = glow.GetComponent<Image>();
        Color gCol = new Color(col.r, col.g, col.b, isPreview ? 0.62f : 0.48f);
        gImg.color = gCol;
        gImg.raycastTarget = false;
        if (outImages != null) { outImages.Add(gImg); outColors.Add(gCol); }

        // Crisp bright neon seam line right on the gap
        GameObject core = new GameObject("LinkCore", typeof(RectTransform), typeof(Image));
        core.transform.SetParent(parent, false);
        RectTransform crt = core.GetComponent<RectTransform>();
        crt.anchorMin = crt.anchorMax = new Vector2(0f, 1f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = mid;
        crt.sizeDelta = horizontal ? new Vector2(4.5f, CellSize * 0.68f) : new Vector2(CellSize * 0.68f, 4.5f);
        Image cImg = core.GetComponent<Image>();
        Color cCol = Color.Lerp(col, Color.white, 0.35f);
        cImg.color = cCol;
        cImg.raycastTarget = false;
        if (outImages != null) { outImages.Add(cImg); outColors.Add(cCol); }

        // Animated colored diamond gem centered on the seam with crisp white glint inside!
        GameObject dot = new GameObject("LinkNode", typeof(RectTransform), typeof(Image));
        dot.transform.SetParent(parent, false);
        RectTransform drt = dot.GetComponent<RectTransform>();
        drt.anchorMin = drt.anchorMax = new Vector2(0f, 1f);
        drt.pivot = new Vector2(0.5f, 0.5f);
        drt.anchoredPosition = mid;
        drt.sizeDelta = new Vector2(9f, 9f);
        drt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image dImg = dot.GetComponent<Image>();
        Color dCol = Color.Lerp(col, Color.white, 0.55f);
        dImg.color = dCol;
        dImg.raycastTarget = false;
        if (outImages != null) { outImages.Add(dImg); outColors.Add(dCol); }
    }

    private void RefreshPreview()
    {
        ClearChildren(previewOverlay);
        RefreshShipCardAndStats(GameSettingsService.IsRussian);
        if (holdingItem == null || hoveredCol < -2 || hoveredRow < -2) return;

        bool ru = GameSettingsService.IsRussian;
        bool advOk = bay.EvaluatePlacementAdvanced(holdingItem, hoveredCol, hoveredRow, holdRotSteps, holdFlipX, holdingOriginId, true, out int swapId, tempLockedCells, out string failReason);
        bool canUnlock = true;
        int tokensNeed = 0, scrapNeed = 0, missingScrap = 0;
        if (advOk && tempLockedCells.Count > 0)
        {
            canUnlock = CanAffordUnlockCells(tempLockedCells.Count, out tokensNeed, out scrapNeed, out missingScrap);
            if (!canUnlock)
            {
                failReason = ru
                    ? $"Не хватает {missingScrap} лома, чтобы открыть {tempLockedCells.Count} кл.!"
                    : $"Need {missingScrap} more scrap to unlock {tempLockedCells.Count} cell(s)!";
            }
        }

        bool ok = advOk && canUnlock;
        bool isSwap = ok && swapId >= 0;
        bool isAutoUnlock = ok && tempLockedCells.Count > 0;
        if (!ok && !string.IsNullOrEmpty(failReason))
        {
            SetHint(failReason);
        }
        else if (isAutoUnlock && isSwap)
        {
            SetHint(ru ? $"Откроет {tempLockedCells.Count} кл. ({FormatUnlockCost(tempLockedCells.Count, tokensNeed, scrapNeed, true)}) и поменяет местами!" : "Unlock & swap!");
        }
        else if (isAutoUnlock)
        {
            SetHint(ru ? $"Откроет {tempLockedCells.Count} кл. ({FormatUnlockCost(tempLockedCells.Count, tokensNeed, scrapNeed, true)}) и поставит!" : $"Unlock {tempLockedCells.Count} cell(s) & place!");
        }
        else if (isSwap)
        {
            SetHint(ru ? "Кликните, чтобы поменять предметы местами!" : "Click to swap items!");
        }

        Color fillCol = !ok
            ? new Color(1f, 0.22f, 0.22f, 0.34f)
            : (isAutoUnlock
                ? new Color(1f, 0.80f, 0.18f, 0.32f)
                : (isSwap ? new Color(0.28f, 0.72f, 1f, 0.32f) : new Color(0.18f, 0.98f, 0.50f, 0.30f)));
        Color edgeCol = !ok
            ? new Color(1f, 0.36f, 0.36f, 0.96f)
            : (isAutoUnlock
                ? new Color(1f, 0.88f, 0.34f, 0.98f)
                : (isSwap ? new Color(0.45f, 0.86f, 1f, 0.98f) : new Color(0.36f, 1f, 0.66f, 0.96f)));

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(holdingItem.Width, holdingItem.Height, holdingItem.IsLShaped, holdRotSteps, holdFlipX, rel);
        HashSet<Vector2Int> cellSet = new HashSet<Vector2Int>();
        int minC = int.MaxValue, minR = int.MaxValue;
        for (int k = 0; k < rel.Count; k++)
        {
            int c = hoveredCol + rel[k].x;
            int r = hoveredRow + rel[k].y;
            if (c < 0 || c >= ShipBayGridState.GridCols || r < 0 || r >= ShipBayGridState.GridRows) continue;
            cellSet.Add(new Vector2Int(c, r));
            if (c < minC) minC = c;
            if (r < minR) minR = r;
            GameObject p = new GameObject($"Prev_{k}", typeof(RectTransform), typeof(Image));
            p.transform.SetParent(previewOverlay, false);
            PositionCellRect(p.GetComponent<RectTransform>(), c, r);
            Image img = p.GetComponent<Image>();
            img.color = fillCol;
            img.raycastTarget = false;
        }

        // Crisp outer perimeter highlight ONLY (no competing duplicate icon — smooth ghost follows cursor right above!)
        if (cellSet.Count > 0)
        {
            GameObject outlineGo = new GameObject("PrevOutline", typeof(RectTransform));
            outlineGo.transform.SetParent(previewOverlay, false);
            RectTransform ort = outlineGo.GetComponent<RectTransform>();
            float stride = CellSize + CellGap;
            PinTopLeft(ort, minC * stride, minR * stride, 1f, 1f);
            DrawSilhouetteOutline(ort, cellSet, minC, minR, edgeCol, 2.6f);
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

    private void RebuildCursorGhostVisual()
    {
        ClearChildren(cursorGhostOverlay);
        ghostVisualRoot = null;
        if (holdingItem == null || cursorGhostOverlay == null) return;

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(holdingItem.Width, holdingItem.Height, holdingItem.IsLShaped, holdRotSteps, holdFlipX, rel);
        Color accent = holdingItem.Kind == BayItemKind.Weapon ? new Color(0.24f, 0.94f, 1f, 1f) : new Color(0.95f, 0.78f, 0.28f, 1f);
        if (holdingItem.Rarity == ModuleRarity.Epic) accent = new Color(0.84f, 0.42f, 1f, 1f);
        float stride = CellSize + CellGap;

        int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
        HashSet<Vector2Int> cellSet = new HashSet<Vector2Int>();
        for (int k = 0; k < rel.Count; k++)
        {
            cellSet.Add(rel[k]);
            if (rel[k].x < minC) minC = rel[k].x; if (rel[k].x > maxC) maxC = rel[k].x;
            if (rel[k].y < minR) minR = rel[k].y; if (rel[k].y > maxR) maxR = rel[k].y;
        }
        float bw = (maxC - minC + 1) * CellSize + (maxC - minC) * CellGap;
        float bh = (maxR - minR + 1) * CellSize + (maxR - minR) * CellGap;

        GameObject rootGo = new GameObject("GhostRoot", typeof(RectTransform));
        rootGo.transform.SetParent(cursorGhostOverlay, false);
        ghostVisualRoot = rootGo.GetComponent<RectTransform>();
        ghostVisualRoot.anchorMin = ghostVisualRoot.anchorMax = ghostVisualRoot.pivot = new Vector2(0.5f, 0.5f);
        ghostVisualRoot.sizeDelta = new Vector2(bw, bh);
        ghostVisualRoot.anchoredPosition = ghostCurrentPos;

        // Soft floating drop shadow beneath held item for tactile lift!
        GameObject shadowGo = new GameObject("GhostShadow", typeof(RectTransform), typeof(Image));
        shadowGo.transform.SetParent(ghostVisualRoot, false);
        RectTransform srt = shadowGo.GetComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = new Vector2(8f, -10f);
        srt.sizeDelta = new Vector2(bw + 6f, bh + 6f);
        Image sImg = shadowGo.GetComponent<Image>();
        sImg.color = new Color(0f, 0f, 0f, 0.42f);
        sImg.raycastTarget = false;

        Color fillCol = Color.Lerp(new Color(0.06f, 0.12f, 0.20f, 1f), accent, 0.34f);
        fillCol.a = 0.86f;
        for (int k = 0; k < rel.Count; k++)
        {
            Vector2Int p = rel[k];
            float padR = cellSet.Contains(new Vector2Int(p.x + 1, p.y)) ? CellGap : 0f;
            float padB = cellSet.Contains(new Vector2Int(p.x, p.y + 1)) ? CellGap : 0f;
            GameObject g = new GameObject($"GhostFill_{k}", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(ghostVisualRoot, false);
            PinTopLeft(g.GetComponent<RectTransform>(), (p.x - minC) * stride, (p.y - minR) * stride, CellSize + padR, CellSize + padB);
            Image img = g.GetComponent<Image>();
            img.color = fillCol;
            img.raycastTarget = false;
        }

        if (holdingItem.Icon != null)
        {
            Image ico = new GameObject("GhostIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ico.transform.SetParent(ghostVisualRoot, false);
            ico.sprite = holdingItem.Icon;
            ico.color = new Color(1f, 1f, 1f, 0.96f);
            ico.preserveAspect = true;
            ico.raycastTarget = false;
            RectTransform irt = ico.rectTransform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = Vector2.zero;
            irt.sizeDelta = new Vector2(bw - 10f, bh - 10f);
            irt.localScale = new Vector3(holdFlipX ? -1f : 1f, 1f, 1f);
            irt.localRotation = Quaternion.Euler(0f, 0f, -holdRotSteps * 90f);
        }

        DrawSilhouetteOutline(ghostVisualRoot, cellSet, minC, minR, Color.white, 2.2f);
    }

    private void UpdateCursorGhost(Vector2 screenPos)
    {
        if (holdingItem == null || cursorGhostOverlay == null || panelRoot == null) return;
        if (ghostVisualRoot == null) RebuildCursorGhostVisual();
        if (ghostVisualRoot == null) return;

        Camera uiCam = ResolveUiCamera();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(cursorGhostOverlay, screenPos, uiCam, out Vector2 targetPt)) return;

        // Smooth glide ALWAYS visible under the mouse (even inside the grid!) — eliminates jerky cell jumping!
        float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
        if (!ghostInitialized)
        {
            ghostCurrentPos = targetPt;
            ghostVelocity = Vector2.zero;
            ghostInitialized = true;
        }
        else
        {
            Vector2 prevPos = ghostCurrentPos;
            float smooth = 1f - Mathf.Exp(-26f * dt);
            ghostCurrentPos = Vector2.Lerp(ghostCurrentPos, targetPt, smooth);
            ghostVelocity = (ghostCurrentPos - prevPos) / dt;
        }
        ghostVisualRoot.anchoredPosition = ghostCurrentPos;
        float desiredTilt = Mathf.Clamp(-ghostVelocity.x * 0.008f, -10f, 10f);
        ghostTiltDeg = Mathf.Lerp(ghostTiltDeg, desiredTilt, 1f - Mathf.Exp(-14f * dt));
        ghostVisualRoot.localRotation = Quaternion.Euler(0f, 0f, ghostTiltDeg);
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
            int lockCost = GetOfferLockCost(offer);
            bool canAffordLock = GetScrap() >= lockCost;
            bool isLocked = lockedOffer == offer;
            bool blockedByCap = offer.Kind == BayItemKind.Weapon && wepCapReached;
            GameObject card = new GameObject($"Offer_{i}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
            card.transform.SetParent(offersContainer, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(RightColW, 72f);
            Color border = isLocked
                ? new Color(1f, 0.84f, 0.20f, 1f)
                : (blockedByCap
                    ? new Color(1f, 0.34f, 0.34f, 0.95f)
                    : (offer.Kind == BayItemKind.Weapon ? new Color(0.26f, 0.94f, 1f, 1f) : MenuTheme.GoldAccentColor));
            card.GetComponent<Image>().color = holdingItem == offer ? new Color(0.14f, 0.30f, 0.42f, 0.98f) : (isLocked ? new Color(0.14f, 0.12f, 0.04f, 0.98f) : new Color(0.06f, 0.11f, 0.18f, 0.96f));
            MenuTheme.EnsureBorder(card, border, (holdingItem == offer || isLocked) ? 2.2f : 1.3f);
            // Prevent border child graphics from flickering PointerEnter/Exit or stealing clicks!
            foreach (Graphic g in card.GetComponentsInChildren<Graphic>(true))
                if (g != null && g != card.GetComponent<Image>()) g.raycastTarget = false;

            if (offer.Icon != null)
            {
                Image ico = new GameObject("Ico", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                ico.transform.SetParent(card.transform, false);
                ico.sprite = offer.Icon;
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                PinTopLeft(ico.rectTransform, 10f, 12f, 48f, 48f);
            }

            string tag = offer.Kind == BayItemKind.Weapon ? (ru ? "ОРУЖИЕ" : "WEAPON") : (ru ? "МОДУЛЬ" : "MODULE");
            string rarityRu = ru ? GetRarityLabelRu(offer.Rarity) : offer.Rarity.ToString();
            string capWarn = blockedByCap ? (ru ? " <color=#ff6464>(ЛИМИТ)</color>" : " <color=#ff6464>(CAP)</color>") : (isLocked ? (ru ? " <color=#ffd858>[ЗАМОК]</color>" : " <color=#ffd858>[LOCKED]</color>") : string.Empty);
            string tipLine = ShipBayGridState.GetSimplePlacementTip(offer, ru);
            TMP_Text t = MenuTheme.CreateText("Txt", card.transform,
                $"{GetReadableItemName(offer)}{capWarn}\n<color=#a8cbe4>{tag} · {rarityRu} · {price} лома</color>\n<color=#64f0a8>{tipLine}</color>", 11, FontStyles.Bold, Color.white);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.raycastTarget = false;
            PinTopLeft(t.rectTransform, 64f, 6f, RightColW - 172f, 60f);

            // Visual mini-grid shape diagram right inside the card so ANY player immediately sees exact size & shape!
            DrawMiniShapePreview(card.transform, offer, RightColW - 58f, 12f, 48f, 48f);

            // Obvious Padlock button with visible scrap cost & tooltip (Rule 7: clear at first glance!)
            GameObject lockBtnGo = new GameObject("LockOfferBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
            lockBtnGo.transform.SetParent(card.transform, false);
            RectTransform lockBtnRt = lockBtnGo.GetComponent<RectTransform>();
            PinTopLeft(lockBtnRt, RightColW - 102f, 12f, 38f, 48f);
            Image lockBg = lockBtnGo.GetComponent<Image>();
            lockBg.color = isLocked
                ? new Color(0.46f, 0.34f, 0.06f, 0.98f)
                : (canAffordLock ? new Color(0.08f, 0.14f, 0.22f, 0.96f) : new Color(0.18f, 0.08f, 0.10f, 0.94f));
            MenuTheme.EnsureBorder(lockBtnGo,
                isLocked ? new Color(1f, 0.86f, 0.28f, 1f) : (canAffordLock ? new Color(0.48f, 0.66f, 0.84f, 0.72f) : new Color(0.86f, 0.34f, 0.34f, 0.68f)),
                isLocked ? 1.5f : 1.0f);
            foreach (Graphic lg in lockBtnGo.GetComponentsInChildren<Graphic>(true))
                if (lg != null && lg != lockBg) lg.raycastTarget = false;

            Image lockIco = new GameObject("LockIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            lockIco.transform.SetParent(lockBtnGo.transform, false);
            lockIco.sprite = GetPadlockSprite(isLocked);
            lockIco.preserveAspect = true;
            lockIco.raycastTarget = false;
            lockIco.color = isLocked
                ? new Color(1f, 0.88f, 0.28f, 1f)
                : (canAffordLock ? new Color(0.82f, 0.90f, 1f, 0.95f) : new Color(0.95f, 0.48f, 0.48f, 0.90f));
            PinTopLeft(lockIco.rectTransform, 8f, 4f, 22f, 24f);

            TMP_Text lockCostTxt = MenuTheme.CreateText("L", lockBtnGo.transform,
                isLocked ? (ru ? "ОК" : "ON") : $"{lockCost}",
                10, FontStyles.Bold,
                isLocked ? new Color(1f, 0.92f, 0.42f, 1f) : (canAffordLock ? new Color(0.95f, 0.84f, 0.48f, 1f) : new Color(1f, 0.48f, 0.48f, 1f)));
            lockCostTxt.alignment = TextAlignmentOptions.Center;
            lockCostTxt.raycastTarget = false;
            PinTopLeft(lockCostTxt.rectTransform, 1f, 29f, 36f, 16f);

            PlacedBayItem capturedOffer = offer;
            int capturedLockCost = lockCost;
            lockBtnGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (lockedOffer == capturedOffer)
                {
                    lockedOffer = null;
                    SetHint(ru ? "Замок снят: предмет снова обновится." : "Offer unlocked.");
                }
                else if (TrySpendScrap(capturedLockCost))
                {
                    lockedOffer = capturedOffer;
                    PickupAudioFeedback.PlayScrapClink();
                    SetHint(ru ? $"Закреплено: {GetReadableItemName(capturedOffer)} (-{capturedLockCost} лома). Не пропадёт при «Обновить» и в новом секторе!" : "Offer locked!");
                }
                else
                {
                    SetHint(ru ? $"Нужно {capturedLockCost} лома, чтобы закрепить этот предмет ({GetRarityLabelRu(capturedOffer.Rarity)})." : $"Need {capturedLockCost} scrap to lock.");
                }
                RefreshAll();
            });

            EventTrigger lockTrig = lockBtnGo.GetComponent<EventTrigger>();
            EventTrigger.Entry lockEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            lockEnter.callback.AddListener(_ =>
            {
                if (isLocked)
                    ShowSimpleTooltip(
                        ru ? "Замок включён" : "Offer Locked",
                        ru ? $"Предмет «{GetReadableItemName(capturedOffer)}» сохранён.\nОн НЕ пропадёт при «Обновить» и при перелёте в следующий сектор.\n\nНажмите, чтобы снять замок."
                           : "Item is saved across rerolls and next sector. Click to unlock.",
                        new Color(1f, 0.86f, 0.28f, 1f),
                        lockBtnRt);
                else
                    ShowSimpleTooltip(
                        ru ? $"Сохранить предмет ({capturedLockCost} лома)" : $"Lock offer ({capturedLockCost} scrap)",
                        ru ? $"Закрепит «{GetReadableItemName(capturedOffer)}» в магазине.\nОн не пропадёт при «Обновить» и при перелёте в новый сектор!\n\nРедкость: {GetRarityLabelRu(capturedOffer.Rarity)}\nЦена замка растёт с редкостью и сектором."
                           : $"Keeps this item across rerolls and next sector.\nCost scales with rarity and sector.",
                        new Color(0.45f, 0.86f, 1f, 1f),
                        lockBtnRt);
            });
            lockTrig.triggers.Add(lockEnter);
            EventTrigger.Entry lockExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            lockExit.callback.AddListener(_ => HideTooltip());
            lockTrig.triggers.Add(lockExit);

            RectTransform cardRt = card.GetComponent<RectTransform>();
            card.GetComponent<Button>().onClick.AddListener(() =>
            {
                holdingItem = offer;
                holdingFromShop = true;
                holdingOriginId = -1;
                holdRotSteps = 0;
                holdFlipX = false;
                grabPopTimer = 0.18f;
                ghostInitialized = false;
                HideTooltip();
                RebuildCellPulseFlags();
                ShowDefaultGuidanceHint();
                DrawOffers();
                RebuildCursorGhostVisual();
                if (TryReadCurrentPointerPos(out Vector2 sp)) UpdateCursorGhost(sp);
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

    /// <summary>Draws a crisp mini-grid silhouette (1x1, 1x2, 2x1, 2x2, 2x3, L-3) directly inside an offer card.</summary>
    private static void DrawMiniShapePreview(Transform parent, PlacedBayItem item, float x, float y, float boxW, float boxH)
    {
        if (item == null) return;
        GameObject box = new GameObject("ShapePreview", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(parent, false);
        RectTransform brt = box.GetComponent<RectTransform>();
        PinTopLeft(brt, x, y, boxW, boxH);
        Image bImg = box.GetComponent<Image>();
        bImg.color = new Color(0.02f, 0.05f, 0.10f, 0.92f);
        bImg.raycastTarget = false;
        Color accent = item.Kind == BayItemKind.Weapon ? new Color(0.28f, 0.94f, 1f, 1f) : new Color(0.95f, 0.78f, 0.28f, 1f);
        if (item.Rarity == ModuleRarity.Epic) accent = new Color(0.84f, 0.42f, 1f, 1f);
        MenuTheme.EnsureBorder(box, new Color(accent.r, accent.g, accent.b, 0.45f), 1.0f);

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(item.Width, item.Height, item.IsLShaped, 0, false, rel);
        int maxC = 0, maxR = 0;
        for (int i = 0; i < rel.Count; i++)
        {
            if (rel[i].x > maxC) maxC = rel[i].x;
            if (rel[i].y > maxR) maxR = rel[i].y;
        }
        int cols = maxC + 1;
        int rows = maxR + 1;
        float gap = 2f;
        float maxGrid = Mathf.Min(boxW - 8f, boxH - 14f);
        float cellSz = Mathf.Floor(Mathf.Min((maxGrid - gap * (cols - 1)) / cols, (maxGrid - gap * (rows - 1)) / rows));
        cellSz = Mathf.Clamp(cellSz, 6f, 14f);
        float totalW = cols * cellSz + (cols - 1) * gap;
        float totalH = rows * cellSz + (rows - 1) * gap;
        float ox = (boxW - totalW) * 0.5f;
        float oy = (boxH - 10f - totalH) * 0.5f + 2f;

        for (int i = 0; i < rel.Count; i++)
        {
            GameObject sq = new GameObject($"C_{i}", typeof(RectTransform), typeof(Image));
            sq.transform.SetParent(brt, false);
            PinTopLeft(sq.GetComponent<RectTransform>(), ox + rel[i].x * (cellSz + gap), oy + rel[i].y * (cellSz + gap), cellSz, cellSz);
            Image sqImg = sq.GetComponent<Image>();
            sqImg.color = accent;
            sqImg.raycastTarget = false;
        }

        TMP_Text lbl = MenuTheme.CreateText("Sz", brt, item.SizeLabel, 8, FontStyles.Bold, new Color(0.86f, 0.94f, 1f, 0.95f));
        lbl.alignment = TextAlignmentOptions.Bottom;
        lbl.raycastTarget = false;
        PinTopLeft(lbl.rectTransform, 0f, boxH - 12f, boxW, 11f);
        foreach (Graphic g in box.GetComponentsInChildren<Graphic>(true))
            if (g != null) g.raycastTarget = false;
    }

    private void ShowItemTooltip(PlacedBayItem it, RectTransform sourceRt)
    {
        if (it == null || tooltipRect == null) return;
        bool ru = GameSettingsService.IsRussian;
        Color accent = it.Kind == BayItemKind.Weapon ? new Color(0.28f, 0.94f, 1f, 1f) : MenuTheme.GoldAccentColor;
        if (it.Rarity == ModuleRarity.Epic) accent = new Color(0.84f, 0.42f, 1f, 1f);

        tooltipIcon.color = Color.white;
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
        // Keep tooltip strictly below cursorGhostOverlay so dragged items stay on top!
        if (cursorGhostOverlay != null)
            tooltipRect.SetSiblingIndex(Mathf.Max(0, cursorGhostOverlay.GetSiblingIndex() - 1));
        else
            tooltipRect.SetAsLastSibling();

        if (windowBox != null && sourceRt != null)
        {
            Camera uiCam = ResolveUiCamera();
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(uiCam, sourceRt.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(windowBox, screenPos, uiCam, out Vector2 lp);
            float tipW = tooltipRect.sizeDelta.x;
            float tipH = tooltipRect.sizeDelta.y;
            float srcW = sourceRt.rect.width;
            float halfW = WindowWidth * 0.5f;
            float halfH = WindowHeight * 0.5f;

            // Smart side placement: never cover the item/offer card you're trying to click!
            float x = (lp.x > 60f)
                ? (lp.x - tipW - 14f)         // Right half & shop cards -> open neatly to the LEFT
                : (lp.x + srcW + 14f);        // Left half of grid -> open neatly to the RIGHT
            x = Mathf.Clamp(x, -halfW + 14f, halfW - tipW - 14f);
            float y = Mathf.Clamp(lp.y + 8f, -halfH + tipH + 14f, halfH - 14f);
            tooltipRect.anchoredPosition = new Vector2(x, y);
        }
    }

    private void ShowSimpleTooltip(string title, string body, Color accent, RectTransform sourceRt)
    {
        if (tooltipRect == null) return;
        tooltipIcon.sprite = GetPadlockSprite(title.Contains("включ") || title.Contains("Locked"));
        tooltipIcon.enabled = tooltipIcon.sprite != null;
        tooltipIcon.color = accent;
        tooltipTitle.text = title;
        tooltipTitle.color = accent;
        tooltipMeta.text = GameSettingsService.IsRussian ? "ПОДСКАЗКА МАГАЗИНА" : "SHOP TIP";
        tooltipBody.text = body;
        tooltipRect.gameObject.SetActive(true);
        if (cursorGhostOverlay != null)
            tooltipRect.SetSiblingIndex(Mathf.Max(0, cursorGhostOverlay.GetSiblingIndex() - 1));
        else
            tooltipRect.SetAsLastSibling();
        PositionTooltipBeside(sourceRt);
    }

    private void PositionTooltipBeside(RectTransform sourceRt)
    {
        if (windowBox == null || sourceRt == null) return;
        Camera uiCam = ResolveUiCamera();
        Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(uiCam, sourceRt.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(windowBox, screenPos, uiCam, out Vector2 lp);
        float tipW = tooltipRect.sizeDelta.x;
        float tipH = tooltipRect.sizeDelta.y;
        float srcW = sourceRt.rect.width;
        float halfW = WindowWidth * 0.5f;
        float halfH = WindowHeight * 0.5f;
        float x = (lp.x > 60f) ? (lp.x - tipW - 14f) : (lp.x + srcW + 14f);
        x = Mathf.Clamp(x, -halfW + 14f, halfW - tipW - 14f);
        float y = Mathf.Clamp(lp.y + 8f, -halfH + tipH + 14f, halfH - 14f);
        tooltipRect.anchoredPosition = new Vector2(x, y);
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

    private static Sprite GetPlusCrossSprite()
    {
        if (cachedPlusSprite != null) return cachedPlusSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float dx = Mathf.Abs(x - c), dy = Mathf.Abs(y - c);
            bool horiz = dy < 3.6f && dx < 18f;
            bool vert = dx < 3.6f && dy < 18f;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, (horiz || vert) ? 0.95f : 0f));
        }
        tex.Apply(false, true);
        cachedPlusSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedPlusSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedPlusSprite;
    }

    private static Sprite GetPadlockSprite(bool closed)
    {
        if (closed && cachedPadlockClosedSprite != null) return cachedPadlockClosedSprite;
        if (!closed && cachedPadlockOpenSprite != null) return cachedPadlockOpenSprite;
        const int sz = 48;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float px = x + 0.5f;
            float py = y + 0.5f;
            // Lock body (rounded rect at bottom)
            bool inBody = px >= 10f && px <= 38f && py >= 6f && py <= 26f;
            bool cornerCut = (px < 13f || px > 35f) && (py < 9f || py > 23f);
            float bDist = inBody && !cornerCut ? 1f : 0f;
            // Keyhole cutout inside body
            float kdx = px - 24f;
            float kdy = py - 17.5f;
            bool keyCircle = (kdx * kdx + kdy * kdy) <= 9.5f;
            bool keySlot = Mathf.Abs(kdx) <= 1.9f && py >= 10.5f && py <= 16.5f;
            if (keyCircle || keySlot) bDist = 0f;
            // Shackle arch on top (shifted up-right slightly when unlocked so open vs closed is unmistakable!)
            float shCenterX = closed ? 24f : 29f;
            float shBottomY = closed ? 25f : 29f;
            float arcCenterY = closed ? 32f : 35.5f;
            float dx = px - shCenterX;
            float dy = py - arcCenterY;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            bool arc = py >= arcCenterY && r >= 6.8f && r <= 11.4f;
            bool leftLeg = Mathf.Abs(dx + 9.1f) <= 2.3f && py >= shBottomY && py <= arcCenterY;
            bool rightLeg = Mathf.Abs(dx - 9.1f) <= 2.3f && py >= (closed ? shBottomY : arcCenterY - 2f) && py <= arcCenterY;
            float a = (bDist > 0f || arc || leftLeg || rightLeg) ? 1f : 0f;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, true);
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        sp.hideFlags = HideFlags.HideAndDontSave;
        if (closed) cachedPadlockClosedSprite = sp;
        else cachedPadlockOpenSprite = sp;
        return sp;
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
        windowBox.sizeDelta = new Vector2(WindowWidth, WindowHeight);
        winGo.GetComponent<Image>().color = new Color(0.03f, 0.07f, 0.12f, 0.98f);
        MenuTheme.EnsureBorder(winGo, MenuTheme.PrimaryFrameOutline, 1.8f);

        // Left column: Rock-solid ShipCard + StatsCard (never drifts!)
        RectTransform shipCard = CreateCardPanel(windowBox, "ShipCard", 18f, 18f, 196f, 156f, new Color(0.04f, 0.09f, 0.14f, 0.98f), MenuTheme.PrimaryFrameOutline);
        shipIconImg = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shipIconImg.transform.SetParent(shipCard, false);
        shipIconImg.preserveAspect = true;
        shipIconImg.raycastTarget = false;
        PinTopLeft(shipIconImg.rectTransform, 46f, 14f, 104f, 76f);
        shipNameText = MenuTheme.CreateText("Name", shipCard, string.Empty, 14, FontStyles.Bold, Color.white);
        shipNameText.alignment = TextAlignmentOptions.Center;
        PinTopLeft(shipNameText.rectTransform, 8f, 98f, 180f, 24f);
        shipClassText = MenuTheme.CreateText("Class", shipCard, string.Empty, 10, FontStyles.Normal, new Color(0.76f, 0.86f, 0.96f, 0.85f));
        shipClassText.alignment = TextAlignmentOptions.Center;
        PinTopLeft(shipClassText.rectTransform, 8f, 124f, 180f, 20f);

        RectTransform statsCard = CreateCardPanel(windowBox, "StatsCard", 18f, 186f, 196f, 470f, new Color(0.04f, 0.09f, 0.14f, 0.98f), MenuTheme.PrimaryFrameOutline);
        TMP_Text statsHeader = MenuTheme.CreateText("Header", statsCard, ru ? "ХАРАКТЕРИСТИКИ" : "STATS", 13, FontStyles.Bold, Color.white);
        statsHeader.alignment = TextAlignmentOptions.Center;
        PinTopLeft(statsHeader.rectTransform, 8f, 12f, 180f, 26f);
        shipStatsText = MenuTheme.CreateText("Body", statsCard, string.Empty, 12, FontStyles.Normal, new Color(0.88f, 0.93f, 0.98f, 1f));
        shipStatsText.alignment = TextAlignmentOptions.TopLeft;
        PinTopLeft(shipStatsText.rectTransform, 14f, 48f, 170f, 404f);

        // Header
        TMP_Text title = MenuTheme.CreateText("Title", windowBox, ru ? "ОТСЕК КОРАБЛЯ" : "SHIP BAY", 19, FontStyles.Bold, new Color(0.32f, 0.92f, 1f, 1f));
        title.alignment = TextAlignmentOptions.MidlineLeft;
        PinTopLeft(title.rectTransform, GridOriginX, 14f, 480f, 28f);

        headerStatsText = MenuTheme.CreateText("HeaderStats", windowBox, string.Empty, 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
        headerStatsText.alignment = TextAlignmentOptions.MidlineLeft;
        PinTopLeft(headerStatsText.rectTransform, GridOriginX, 44f, 620f, 22f);

        // Center: Dense 10x8 grid with crisp weapon reticle icons
        float bw = ShipBayGridState.GridCols * CellSize + (ShipBayGridState.GridCols - 1) * CellGap;
        float bh = ShipBayGridState.GridRows * CellSize + (ShipBayGridState.GridRows - 1) * CellGap;
        GameObject boardGo = new GameObject("BayGridBoard", typeof(RectTransform));
        boardGo.transform.SetParent(windowBox, false);
        gridBoard = boardGo.GetComponent<RectTransform>();
        PinTopLeft(gridBoard, GridOriginX, GridOriginY, bw, bh);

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

        // Action buttons row below grid (Rotate + Cancel/RMB + Sell)
        float actionsY = 472f;
        MakeActionButtonObj(windowBox, "RotBtn", ru ? "ПОВЕРНУТЬ (R)" : "ROTATE (R)", GridOriginX, actionsY, 134f, 32f, () =>
        {
            if (holdingItem != null) RotateHeldItem();
        });
        cancelHoldButtonGo = MakeActionButtonObj(windowBox, "CancelHoldBtn", ru ? "ОТМЕНА (ПКМ)" : "CANCEL (RMB)", GridOriginX + 142f, actionsY, 124f, 32f, () =>
        {
            CancelHolding();
            RefreshAll();
        });
        cancelHoldButtonGo.SetActive(false);
        sellHoldButtonGo = MakeActionButtonObj(windowBox, "SellHoldBtn", ru ? "ПРОДАТЬ" : "SELL", GridOriginX + 274f, actionsY, 138f, 32f, SellHeldItem);
        sellHoldButtonText = sellHoldButtonGo.GetComponentInChildren<TMP_Text>();
        sellHoldButtonGo.SetActive(false);

        TMP_Text legend = MenuTheme.CreateText("Legend", windowBox,
            ru ? "<color=#44f2ff>ПРИЦЕЛ</color> — оружие (от 1x2)  |  <color=#7ef59e>[+]</color> — открыть клетку за лом"
               : "<color=#44f2ff>RETICLE</color> — weapons (min 1x2)  |  <color=#7ef59e>[+]</color> — unlock cell",
            10, FontStyles.Normal, new Color(0.82f, 0.90f, 0.96f, 0.92f));
        legend.alignment = TextAlignmentOptions.MidlineLeft;
        PinTopLeft(legend.rectTransform, GridOriginX, 512f, bw, 20f);

        linksSummaryText = MenuTheme.CreateText("LinksSummary", windowBox, string.Empty, 11, FontStyles.Bold, new Color(0.32f, 1f, 0.64f, 1f));
        PinTopLeft(linksSummaryText.rectTransform, GridOriginX, 534f, bw, 22f);

        statusHintText = MenuTheme.CreateText("StatusHint", windowBox, string.Empty, 11, FontStyles.Normal, new Color(0.84f, 0.90f, 0.96f, 0.95f));
        PinTopLeft(statusHintText.rectTransform, GridOriginX, 558f, bw, 28f);

        // Compact 4-slot Stash / Swap Buffer shelf right below the grid for temporary parking & rotating items!
        TMP_Text stashLbl = MenuTheme.CreateText("StashTitle", windowBox, ru ? "БУФЕР ПЕРЕНОСА (парковка для поворота):" : "SWAP BUFFER (park & rotate):", 10, FontStyles.Bold, new Color(0.75f, 0.88f, 1f, 0.90f));
        stashLbl.alignment = TextAlignmentOptions.MidlineLeft;
        PinTopLeft(stashLbl.rectTransform, GridOriginX, 588f, bw, 16f);

        for (int s = 0; s < StashSlotCount; s++)
        {
            int idx = s;
            GameObject slotGo = new GameObject($"Stash_{s}", typeof(RectTransform), typeof(Image), typeof(Button));
            slotGo.transform.SetParent(windowBox, false);
            PinTopLeft(slotGo.GetComponent<RectTransform>(), GridOriginX + s * 64f, 608f, 56f, 52f);
            Image sbg = slotGo.GetComponent<Image>();
            sbg.color = new Color(0.05f, 0.09f, 0.14f, 0.95f);
            MenuTheme.EnsureBorder(slotGo, new Color(0.32f, 0.56f, 0.74f, 0.65f), 1.2f);
            foreach (Graphic sg in slotGo.GetComponentsInChildren<Graphic>(true))
                if (sg != null && sg != sbg) sg.raycastTarget = false;
            stashSlotBgs[s] = sbg;

            Image ico = new GameObject("Ico", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ico.transform.SetParent(slotGo.transform, false);
            ico.preserveAspect = true;
            ico.raycastTarget = false;
            ico.enabled = false;
            PinTopLeft(ico.rectTransform, 6f, 4f, 44f, 34f);
            stashSlotIcons[s] = ico;

            TMP_Text sl = MenuTheme.CreateText("Sz", slotGo.transform, string.Empty, 9, FontStyles.Bold, MenuTheme.GoldAccentColor);
            sl.alignment = TextAlignmentOptions.Bottom;
            sl.raycastTarget = false;
            PinTopLeft(sl.rectTransform, 2f, 36f, 52f, 14f);
            stashSlotLabels[s] = sl;

            slotGo.GetComponent<Button>().onClick.AddListener(() => OnStashSlotClicked(idx));
        }

        // Right column: 5 Offers / Shop + single bottom row [REROLL] [TO PORTAL]
        TMP_Text shopTitle = MenuTheme.CreateText("ShopTitle", windowBox, ru ? "ПРЕДЛОЖЕНИЯ / ТРЮМ (5)" : "OFFERS / LOOT (5)", 13, FontStyles.Bold, new Color(0.95f, 0.80f, 0.30f, 1f));
        PinTopLeft(shopTitle.rectTransform, RightColX, 78f, RightColW, 24f);

        GameObject offGo = new GameObject("OffersList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        offGo.transform.SetParent(windowBox, false);
        offersContainer = offGo.GetComponent<RectTransform>();
        PinTopLeft(offersContainer, RightColX, 108f, RightColW, 398f);
        VerticalLayoutGroup vlg = offGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        // Bottom single-line button pair: ОБНОВИТЬ + В ПОРТАЛ side-by-side!
        int initReroll = GetRerollCost();
        GameObject rerollBtn = MakeActionButtonObj(windowBox, "RerollBtn", ru ? $"ОБНОВИТЬ ({initReroll} лома)" : $"REROLL ({initReroll})", RightColX, 520f, 186f, 42f, () =>
        {
            int rCost = GetRerollCost();
            if (TrySpendScrap(rCost)) { RollOffers(); RefreshAll(); }
            else SetHint(ru ? $"Нужно {rCost} лома для обновления." : $"Need {rCost} scrap.");
        });
        rerollBtnText = rerollBtn.GetComponentInChildren<TMP_Text>();
        GameObject portalBtn = MakeActionButtonObj(windowBox, "PortalBtn", ru ? "В ПОРТАЛ" : "TO PORTAL", RightColX + 194f, 520f, 186f, 42f, () => SetOpen(false));
        portalBtn.GetComponent<Image>().color = new Color(0.08f, 0.24f, 0.32f, 0.98f);
        MenuTheme.EnsureBorder(portalBtn, new Color(0.28f, 0.94f, 1f, 0.95f), 1.8f);

        legacyInvButtonGo = MakeActionButtonObj(windowBox, "LegacyInvBtn", ru ? "РПГ [I]" : "RPG [I]", 890f, 14f, 102f, 28f, () =>
        {
            SetOpen(false);
            sceneController?.OpenLegacyRpgInventory();
        });
        MakeActionButtonObj(windowBox, "CloseBtn", ru ? "Закрыть" : "Close", 1000f, 14f, 108f, 28f, () => SetOpen(false));

        // Floating item description tooltip (hidden until hover; CanvasGroup guarantees ZERO click interception!)
        tooltipRect = CreateCardPanel(windowBox, "ItemTooltip", 0f, 0f, 304f, 206f, new Color(0.02f, 0.05f, 0.09f, 1.0f), new Color(0.32f, 0.92f, 1f, 0.95f));
        tooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRect.pivot = new Vector2(0f, 1f);
        CanvasGroup tipCg = tooltipRect.gameObject.AddComponent<CanvasGroup>();
        tipCg.blocksRaycasts = false;
        tipCg.interactable = false;
        tooltipIcon = new GameObject("TipIco", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        tooltipIcon.transform.SetParent(tooltipRect, false);
        tooltipIcon.preserveAspect = true;
        PinTopLeft(tooltipIcon.rectTransform, 12f, 12f, 42f, 42f);
        tooltipTitle = MenuTheme.CreateText("TipTitle", tooltipRect, string.Empty, 13, FontStyles.Bold, Color.white);
        PinTopLeft(tooltipTitle.rectTransform, 62f, 10f, 230f, 22f);
        tooltipMeta = MenuTheme.CreateText("TipMeta", tooltipRect, string.Empty, 10, FontStyles.Normal, new Color(0.76f, 0.86f, 0.96f, 0.92f));
        PinTopLeft(tooltipMeta.rectTransform, 62f, 33f, 230f, 18f);
        tooltipBody = MenuTheme.CreateText("TipBody", tooltipRect, string.Empty, 11, FontStyles.Normal, Color.white);
        tooltipBody.alignment = TextAlignmentOptions.TopLeft;
        tooltipBody.textWrappingMode = TextWrappingModes.Normal;
        PinTopLeft(tooltipBody.rectTransform, 12f, 62f, 280f, 132f);
        foreach (Graphic tg in tooltipRect.GetComponentsInChildren<Graphic>(true))
            if (tg != null) tg.raycastTarget = false;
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
