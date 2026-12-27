using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unified ship cargo bay grid model:
/// - Supports rectangles (1x1, 1x2, 2x1, 2x2) and L-shaped 3-cell items (e.g. Drum Autocannon, Corner Reactor).
/// - Supports 90-degree rotation (R), horizontal mirror, and automatic left/right symmetry!
/// - Color-coded weapon mount cells enforce the ship's hard weapon slot limit visually and mechanically.
/// - Real orthogonal adjacency drives reactor/weapon, shield/armor, and engine/weapon links.
/// </summary>
public enum BayItemKind { Module, Weapon }

public enum BayLinkKind { ReactorWeapon, ShieldArmor, EngineWeapon }

[Serializable]
public sealed class PlacedBayItem
{
    public int Id;
    public BayItemKind Kind;
    public ModuleDataSO Module;
    public WeaponDataSO Weapon;
    public int Col;
    public int Row;
    public int RotationSteps; // 0..3 (90 deg clockwise)
    public bool FlipX;

    public int Width => Kind == BayItemKind.Weapon ? (Weapon != null ? Weapon.SlotWidth : 1) : (Module != null ? Module.SlotWidth : 1);
    public int Height => Kind == BayItemKind.Weapon ? (Weapon != null ? Weapon.SlotHeight : 1) : (Module != null ? Module.SlotHeight : 1);
    public bool IsLShaped => Kind == BayItemKind.Weapon ? (Weapon != null && Weapon.isLShaped) : (Module != null && Module.isLShaped);
    public string DisplayName => Kind == BayItemKind.Weapon
        ? (Weapon != null ? Weapon.name : "Weapon")
        : (Module != null ? (string.IsNullOrWhiteSpace(Module.displayName) ? Module.name : Module.displayName) : "Module");
    public Sprite Icon => Kind == BayItemKind.Weapon ? Weapon?.icon : Module?.icon;
    public ModuleRarity Rarity => Kind == BayItemKind.Weapon
        ? (Weapon != null ? Weapon.rarity : ModuleRarity.Common)
        : (Module != null ? Module.rarity : ModuleRarity.Common);
    public string SizeLabel => IsLShaped ? "L-3" : $"{Width}x{Height}";
}

public struct BayAdjacencyLink
{
    public Vector2Int CellA;
    public Vector2Int CellB;
    public int ItemIdA;
    public int ItemIdB;
    public BayLinkKind Kind;
}

public static class ItemGridShapeHelper
{
    /// <summary>
    /// Computes normalized non-negative relative cell coordinates (dc, dr) where row grows downward.
    /// For LShape: base shape is barrel (0,0)-(0,1) + drum magazine (1,1) — symmetric when flipped across X!
    /// </summary>
    public static void GetRelativeCells(int width, int height, bool isLShaped, int rotSteps, bool flipX, List<Vector2Int> outCells)
    {
        outCells.Clear();
        if (isLShaped)
        {
            outCells.Add(new Vector2Int(0, 0));
            outCells.Add(new Vector2Int(0, 1));
            outCells.Add(new Vector2Int(1, 1));
        }
        else
        {
            int w = Mathf.Max(1, width);
            int h = Mathf.Max(1, height);
            for (int r = 0; r < h; r++)
                for (int c = 0; c < w; c++)
                    outCells.Add(new Vector2Int(c, r));
        }

        if (flipX)
        {
            for (int i = 0; i < outCells.Count; i++)
                outCells[i] = new Vector2Int(-outCells[i].x, outCells[i].y);
        }

        int steps = ((rotSteps % 4) + 4) % 4;
        for (int s = 0; s < steps; s++)
        {
            for (int i = 0; i < outCells.Count; i++)
            {
                Vector2Int p = outCells[i];
                outCells[i] = new Vector2Int(-p.y, p.x);
            }
        }

        int minX = int.MaxValue, minY = int.MaxValue;
        for (int i = 0; i < outCells.Count; i++)
        {
            if (outCells[i].x < minX) minX = outCells[i].x;
            if (outCells[i].y < minY) minY = outCells[i].y;
        }
        for (int i = 0; i < outCells.Count; i++)
            outCells[i] = new Vector2Int(outCells[i].x - minX, outCells[i].y - minY);
    }

    /// <summary>
    /// Auto-orients L-shaped items symmetrically toward the center spine of the bay:
    /// left side mirrors outward-left drum / barrel forward; right side mirrors outward-right!
    /// </summary>
    public static void AutoOrientForSymmetry(int targetCol, int gridCols, bool isLShaped, ref int rotSteps, ref bool flipX)
    {
        if (!isLShaped) return;
        bool onRightSide = targetCol >= gridCols / 2;
        rotSteps = 0;
        flipX = !onRightSide; // Left half: drum faces left (outward); Right half: drum faces right (outward) — mirror-symmetric!
    }
}

public sealed class ShipBayGridState
{
    public const int GridCols = 10;
    public const int GridRows = 8;
    public const int TotalCells = GridCols * GridRows;
    public const int ExpandScrapCost = 35;

    public readonly bool[] Unlocked = new bool[TotalCells];
    public readonly bool[] WeaponZone = new bool[TotalCells];
    public readonly List<PlacedBayItem> Items = new List<PlacedBayItem>();
    public readonly List<BayAdjacencyLink> Links = new List<BayAdjacencyLink>();

    public int PendingExpandTokens;
    public int MaxWeaponCount = 4;
    public int NextItemId = 1;

    public int WeaponReactorLinks;
    public int ShieldArmorLinks;
    public int EngineWeaponLinks;

    public float EnergyCostMultiplier => Mathf.Max(0.55f, 1f - WeaponReactorLinks * 0.10f);
    public float DefenseBonusMultiplier => 1f + ShieldArmorLinks * 0.12f;
    public float FireRateBonusPercent => EngineWeaponLinks * 9f;

    public int Index(int col, int row) => row * GridCols + col;

    public int CountInstalledWeapons()
    {
        int n = 0;
        for (int i = 0; i < Items.Count; i++)
            if (Items[i] != null && Items[i].Kind == BayItemKind.Weapon) n++;
        return n;
    }

    public int CountItemLinks(int itemId, out int reactorWep, out int shieldArmor, out int engineWep)
    {
        reactorWep = 0; shieldArmor = 0; engineWep = 0;
        for (int i = 0; i < Links.Count; i++)
        {
            BayAdjacencyLink lk = Links[i];
            if (lk.ItemIdA != itemId && lk.ItemIdB != itemId) continue;
            if (lk.Kind == BayLinkKind.ReactorWeapon) reactorWep++;
            else if (lk.Kind == BayLinkKind.ShieldArmor) shieldArmor++;
            else if (lk.Kind == BayLinkKind.EngineWeapon) engineWep++;
        }
        return reactorWep + shieldArmor + engineWep;
    }

    public bool IsFrontierLockedCell(int col, int row)
    {
        int idx = Index(col, row);
        if (Unlocked[idx]) return false;
        int[] dc = { 1, -1, 0, 0 };
        int[] dr = { 0, 0, 1, -1 };
        for (int d = 0; d < 4; d++)
        {
            int nc = col + dc[d], nr = row + dr[d];
            if (nc >= 0 && nc < GridCols && nr >= 0 && nr < GridRows && Unlocked[Index(nc, nr)])
                return true;
        }
        return false;
    }

    public void InitializeForShip(ShipDataSO ship)
    {
        Array.Clear(Unlocked, 0, Unlocked.Length);
        Array.Clear(WeaponZone, 0, WeaponZone.Length);
        Items.Clear();
        Links.Clear();

        MaxWeaponCount = ship != null ? Mathf.Clamp(ship.weaponSlotCount, 1, 8) : 4;

        // Compact symmetric 10x8 bay core: exact dead center (cols 2..7, rows 2..5)!
        // Leaves 50–64 locked outer cells so the player meaningfully expands the bay during the run!
        if (MaxWeaponCount <= 2)
        {
            UnlockRect(3, 2, 6, 5); // 16 / 80 cells (20%)
            SetWeaponZoneRect(3, 3, 6, 4); // 8 cells dead center
        }
        else if (MaxWeaponCount == 3)
        {
            UnlockRect(2, 2, 7, 5); // 24 / 80 cells (30%) — 2 locked borders on ALL 4 sides!
            SetWeaponZoneRect(2, 3, 7, 4); // 12 cells dead center -> fits 3x 2x2 launchers symmetrically!
        }
        else if (MaxWeaponCount == 4)
        {
            UnlockRect(2, 2, 7, 5);
            UnlockRect(1, 3, 1, 4);
            UnlockRect(8, 3, 8, 4); // 28 / 80 cells (35%)
            SetWeaponZoneRect(2, 3, 7, 4);
            SetWeaponZoneRect(4, 2, 5, 2);
            SetWeaponZoneRect(4, 5, 5, 5);
        }
        else
        {
            UnlockRect(1, 2, 8, 5); // 32 / 80 cells (40%)
            SetWeaponZoneRect(2, 3, 7, 4);
            SetWeaponZoneRect(3, 2, 6, 2);
            SetWeaponZoneRect(3, 5, 6, 5);
        }

        PendingExpandTokens = 0;
        // Weapon limit matches the physical cyan weapon-mount cells (min 1x2 -> 2 cells per weapon)!
        // E.g. Valkyrie (8 cyan cells) can now equip up to 4 weapons; Aegis (12 cyan cells) up to 6!
        int weaponCellCount = 0;
        for (int i = 0; i < WeaponZone.Length; i++)
            if (WeaponZone[i]) weaponCellCount++;
        MaxWeaponCount = Mathf.Clamp(weaponCellCount / 2, MaxWeaponCount, 8);
        RecomputeLinks();
    }

    private void UnlockRect(int cMin, int rMin, int cMax, int rMax)
    {
        for (int r = rMin; r <= rMax; r++)
        {
            for (int c = cMin; c <= cMax; c++)
            {
                if (c >= 0 && c < GridCols && r >= 0 && r < GridRows)
                    Unlocked[Index(c, r)] = true;
            }
        }
    }

    /// <summary>
    /// Checks if placing the given module at cell (col, row) would create a synergy link with an orthogonal neighbor.
    /// Used to highlight/pulse bonus cells so even a first-time player instantly sees the best spots!
    /// </summary>
    public BayLinkKind? GetCellSynergyHint(PlacedBayItem candidate, int col, int row, int ignoreItemId)
    {
        if (candidate == null || candidate.Kind != BayItemKind.Module || candidate.Module == null) return null;
        if (col < 0 || col >= GridCols || row < 0 || row >= GridRows) return null;
        int idx = Index(col, row);
        if (!Unlocked[idx]) return null;

        int[] occ = BuildOccupancyMap(ignoreItemId);
        if (occ[idx] >= 0) return null;

        Dictionary<int, PlacedBayItem> byId = new Dictionary<int, PlacedBayItem>(Items.Count);
        for (int i = 0; i < Items.Count; i++)
            if (Items[i] != null && Items[i].Id != ignoreItemId) byId[Items[i].Id] = Items[i];

        int[] dc = { 1, -1, 0, 0 };
        int[] dr = { 0, 0, 1, -1 };
        for (int d = 0; d < 4; d++)
        {
            int nc = col + dc[d], nr = row + dr[d];
            if (nc < 0 || nc >= GridCols || nr < 0 || nr >= GridRows) continue;
            int otherId = occ[Index(nc, nr)];
            if (otherId < 0 || !byId.TryGetValue(otherId, out PlacedBayItem other)) continue;
            BayLinkKind? lk = EvaluatePairLink(candidate, other);
            if (lk.HasValue) return lk;
        }
        return null;
    }

    /// <summary>Returns a short child-friendly Russian link hint describing what partner item gives a bonus.</summary>
    public static string GetSimplePlacementTip(PlacedBayItem item, bool isRu)
    {
        if (item == null) return string.Empty;
        if (item.Kind == BayItemKind.Weapon)
            return isRu ? "→ в прицел (рядом реакт./двиг.)" : "→ cyan reticle mount";
        ModuleDataSO m = item.Module;
        if (m == null) return string.Empty;
        if (m.capacitorFlatBonus > 0f || m.capacitorRechargeRateBonus > 0f)
            return isRu ? "→ рядом с оружием (-10% эн.)" : "→ next to weapon (-10% en.)";
        if (m.speedFlatBonus > 0f || m.accelerationFlatBonus > 0f)
            return isRu ? "→ рядом с оружием (+9% скор.)" : "→ next to weapon (+9% ROF)";
        if (m.shieldFlatBonus > 0f)
            return isRu ? "→ рядом с бронёй (+12% защ.)" : "→ next to armor (+12% def.)";
        if (m.armorFlatBonus > 0f || m.hullFlatBonus > 0f)
            return isRu ? "→ рядом со щитом (+12% защ.)" : "→ next to shield (+12% def.)";
        return isRu ? "→ в любую открытую клетку" : "→ any open cell";
    }

    private void SetWeaponZoneRect(int cMin, int rMin, int cMax, int rMax)
    {
        for (int r = rMin; r <= rMax; r++)
        {
            for (int c = cMin; c <= cMax; c++)
            {
                if (c < 0 || c >= GridCols || r < 0 || r >= GridRows) continue;
                int idx = Index(c, r);
                WeaponZone[idx] = true;
                Unlocked[idx] = true;
            }
        }
    }

    public void PreviewLinksAt(PlacedBayItem candidate, int col, int row, int rotSteps, bool flipX, int ignoreItemId, List<BayAdjacencyLink> outLinks)
    {
        outLinks.Clear();
        if (candidate == null) return;
        int[] occ = BuildOccupancyMap(ignoreItemId);
        Dictionary<int, PlacedBayItem> byId = new Dictionary<int, PlacedBayItem>(Items.Count);
        for (int i = 0; i < Items.Count; i++)
            if (Items[i] != null && Items[i].Id != ignoreItemId) byId[Items[i].Id] = Items[i];

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(candidate.Width, candidate.Height, candidate.IsLShaped, rotSteps, flipX, rel);
        HashSet<int> seenOther = new HashSet<int>();
        int[] dc = { 1, -1, 0, 0 };
        int[] dr = { 0, 0, 1, -1 };

        for (int k = 0; k < rel.Count; k++)
        {
            int c = col + rel[k].x;
            int r = row + rel[k].y;
            if (c < 0 || c >= GridCols || r < 0 || r >= GridRows) continue;
            for (int d = 0; d < 4; d++)
            {
                int nc = c + dc[d], nr = r + dr[d];
                if (nc < 0 || nc >= GridCols || nr < 0 || nr >= GridRows) continue;
                int otherId = occ[Index(nc, nr)];
                if (otherId < 0 || seenOther.Contains(otherId) || !byId.TryGetValue(otherId, out PlacedBayItem other)) continue;
                BayLinkKind? lk = EvaluatePairLink(candidate, other);
                if (lk.HasValue)
                {
                    seenOther.Add(otherId);
                    outLinks.Add(new BayAdjacencyLink { CellA = new Vector2Int(c, r), CellB = new Vector2Int(nc, nr), ItemIdA = candidate.Id, ItemIdB = otherId, Kind = lk.Value });
                }
            }
        }
    }

    public bool CanPlace(PlacedBayItem candidate, int col, int row, int rotSteps, bool flipX, int ignoreItemId, out string failReason)
    {
        List<int> dummyLocked = new List<int>(4);
        bool ok = EvaluatePlacementAdvanced(candidate, col, row, rotSteps, flipX, ignoreItemId, false, out int swapId, dummyLocked, out failReason);
        return ok && swapId < 0 && dummyLocked.Count == 0;
    }

    /// <summary>
    /// Evaluates placement with support for:
    /// - Single-item Swap (swapItemId >= 0 when overlapping exactly one existing item).
    /// - Auto-Unlocking locked cells under the footprint (outLockedCells lists their indices).
    /// </summary>
    public bool EvaluatePlacementAdvanced(
        PlacedBayItem candidate,
        int col,
        int row,
        int rotSteps,
        bool flipX,
        int ignoreItemId,
        bool allowSwap,
        out int swapItemId,
        List<int> outLockedCells,
        out string failReason)
    {
        failReason = string.Empty;
        swapItemId = -1;
        outLockedCells?.Clear();
        if (candidate == null) return false;

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(candidate.Width, candidate.Height, candidate.IsLShaped, rotSteps, flipX, rel);

        int[] occ = BuildOccupancyMap(ignoreItemId);
        bool touchesWeaponZone = false;
        bool allInWeaponZone = true;
        int foundOverlapId = -1;
        int overlapCount = 0;

        for (int i = 0; i < rel.Count; i++)
        {
            int c = col + rel[i].x;
            int r = row + rel[i].y;
            if (c < 0 || c >= GridCols || r < 0 || r >= GridRows)
            {
                failReason = GameSettingsService.IsRussian ? "За границей отсека" : "Out of bounds";
                return false;
            }

            int idx = Index(c, r);
            if (!Unlocked[idx])
            {
                outLockedCells?.Add(idx);
            }

            int occId = occ[idx];
            if (occId >= 0)
            {
                if (!allowSwap)
                {
                    failReason = GameSettingsService.IsRussian ? "Занято другим предметом" : "Occupied";
                    return false;
                }
                if (foundOverlapId < 0)
                {
                    foundOverlapId = occId;
                    overlapCount = 1;
                }
                else if (foundOverlapId != occId)
                {
                    overlapCount++;
                    failReason = GameSettingsService.IsRussian ? "Перекрывает больше 1 предмета" : "Overlaps multiple items";
                    return false;
                }
            }

            if (WeaponZone[idx]) touchesWeaponZone = true;
            else allInWeaponZone = false;
        }

        if (candidate.Kind == BayItemKind.Weapon && !allInWeaponZone)
        {
            failReason = GameSettingsService.IsRussian
                ? "Оружие должно целиком стоять в бирюзовых ячейках с прицелом!"
                : "Weapons must fit entirely inside cyan reticle cells!";
            return false;
        }
        if (candidate.Kind == BayItemKind.Module && touchesWeaponZone)
        {
            failReason = GameSettingsService.IsRussian
                ? "Модули ставятся только в тёмные ячейки (не в прицел)!"
                : "Modules can only be placed in dark module cells!";
            return false;
        }

        if (overlapCount == 1 && foundOverlapId >= 0)
        {
            PlacedBayItem other = Items.Find(x => x != null && x.Id == foundOverlapId);
            if (other == null)
            {
                failReason = GameSettingsService.IsRussian ? "Занято другим предметом" : "Occupied";
                return false;
            }
            if (other.Kind != candidate.Kind)
            {
                failReason = GameSettingsService.IsRussian
                    ? "Можно менять местами только оружие с оружием или модуль с модулем!"
                    : "Can only swap same item kinds!";
                return false;
            }
            swapItemId = foundOverlapId;
        }

        if (candidate.Kind == BayItemKind.Weapon && ignoreItemId < 0 && swapItemId < 0 && CountInstalledWeapons() >= MaxWeaponCount)
        {
            failReason = GameSettingsService.IsRussian
                ? $"Лимит оружия: {MaxWeaponCount}/{MaxWeaponCount}"
                : $"Weapon limit: {MaxWeaponCount}/{MaxWeaponCount}";
            return false;
        }

        return true;
    }

    public int[] BuildOccupancyMap(int ignoreItemId = -1)
    {
        int[] map = new int[TotalCells];
        for (int i = 0; i < map.Length; i++) map[i] = -1;
        List<Vector2Int> rel = new List<Vector2Int>(6);
        for (int i = 0; i < Items.Count; i++)
        {
            PlacedBayItem it = Items[i];
            if (it == null || it.Id == ignoreItemId) continue;
            ItemGridShapeHelper.GetRelativeCells(it.Width, it.Height, it.IsLShaped, it.RotationSteps, it.FlipX, rel);
            for (int k = 0; k < rel.Count; k++)
            {
                int c = it.Col + rel[k].x;
                int r = it.Row + rel[k].y;
                if (c >= 0 && c < GridCols && r >= 0 && r < GridRows)
                    map[Index(c, r)] = it.Id;
            }
        }
        return map;
    }

    public bool TryAutoPlace(PlacedBayItem item, bool preferRight = false)
    {
        if (item == null) return false;
        for (int r = 0; r < GridRows; r++)
        {
            for (int step = 0; step < GridCols; step++)
            {
                int c = preferRight ? (GridCols - 1 - step) : step;
                int rot = item.RotationSteps;
                bool flip = item.FlipX;
                if (item.IsLShaped) ItemGridShapeHelper.AutoOrientForSymmetry(c, GridCols, true, ref rot, ref flip);
                if (CanPlace(item, c, r, rot, flip, -1, out _))
                {
                    item.Col = c;
                    item.Row = r;
                    item.RotationSteps = rot;
                    item.FlipX = flip;
                    item.Id = NextItemId++;
                    Items.Add(item);
                    RecomputeLinks();
                    return true;
                }
            }
        }
        return false;
    }

    public void RecomputeLinks()
    {
        Links.Clear();
        WeaponReactorLinks = 0;
        ShieldArmorLinks = 0;
        EngineWeaponLinks = 0;

        int[] occ = BuildOccupancyMap(-1);
        Dictionary<int, PlacedBayItem> byId = new Dictionary<int, PlacedBayItem>(Items.Count);
        for (int i = 0; i < Items.Count; i++)
            if (Items[i] != null) byId[Items[i].Id] = Items[i];

        HashSet<long> seenPairs = new HashSet<long>();
        int[] dx = { 1, 0 };
        int[] dy = { 0, 1 };

        for (int r = 0; r < GridRows; r++)
        {
            for (int c = 0; c < GridCols; c++)
            {
                int idA = occ[Index(c, r)];
                if (idA < 0 || !byId.TryGetValue(idA, out PlacedBayItem a)) continue;
                for (int d = 0; d < 2; d++)
                {
                    int nc = c + dx[d];
                    int nr = r + dy[d];
                    if (nc >= GridCols || nr >= GridRows) continue;
                    int idB = occ[Index(nc, nr)];
                    if (idB < 0 || idB == idA || !byId.TryGetValue(idB, out PlacedBayItem b)) continue;

                    int lo = Mathf.Min(idA, idB), hi = Mathf.Max(idA, idB);
                    long pairKey = ((long)lo << 32) | (uint)hi;
                    if (seenPairs.Contains(pairKey)) continue;

                    BayLinkKind? lk = EvaluatePairLink(a, b);
                    if (lk.HasValue)
                    {
                        seenPairs.Add(pairKey);
                        Links.Add(new BayAdjacencyLink { CellA = new Vector2Int(c, r), CellB = new Vector2Int(nc, nr), ItemIdA = idA, ItemIdB = idB, Kind = lk.Value });
                        if (lk.Value == BayLinkKind.ReactorWeapon) WeaponReactorLinks++;
                        else if (lk.Value == BayLinkKind.ShieldArmor) ShieldArmorLinks++;
                        else if (lk.Value == BayLinkKind.EngineWeapon) EngineWeaponLinks++;
                    }
                }
            }
        }
    }

    private static BayLinkKind? EvaluatePairLink(PlacedBayItem a, PlacedBayItem b)
    {
        bool aW = a.Kind == BayItemKind.Weapon;
        bool bW = b.Kind == BayItemKind.Weapon;
        if (aW != bW)
        {
            ModuleDataSO m = aW ? b.Module : a.Module;
            if (m != null && (m.capacitorFlatBonus > 0f || m.capacitorRechargeRateBonus > 0f)) return BayLinkKind.ReactorWeapon;
            if (m != null && (m.speedFlatBonus > 0f || m.accelerationFlatBonus > 0f)) return BayLinkKind.EngineWeapon;
            return null;
        }
        if (!aW && !bW && a.Module != null && b.Module != null)
        {
            bool aSh = a.Module.shieldFlatBonus > 0f;
            bool bSh = b.Module.shieldFlatBonus > 0f;
            bool aAr = a.Module.armorFlatBonus > 0f || a.Module.hullFlatBonus > 0f;
            bool bAr = b.Module.armorFlatBonus > 0f || b.Module.hullFlatBonus > 0f;
            if ((aSh && bAr) || (bSh && aAr)) return BayLinkKind.ShieldArmor;
        }
        return null;
    }

    public string BuildSummaryText(bool isRu)
    {
        List<string> parts = new List<string>(3);
        if (WeaponReactorLinks > 0)
            parts.Add(isRu ? $"Реактор + Оружие x{WeaponReactorLinks} (-{WeaponReactorLinks * 10}% эн.)" : $"Reactor + Wep x{WeaponReactorLinks}");
        if (ShieldArmorLinks > 0)
            parts.Add(isRu ? $"Щит + Броня x{ShieldArmorLinks} (+{ShieldArmorLinks * 12}% защ.)" : $"Shield + Armor x{ShieldArmorLinks}");
        if (EngineWeaponLinks > 0)
            parts.Add(isRu ? $"Двиг. + Оружие x{EngineWeaponLinks} (+{EngineWeaponLinks * 9}% скор.)" : $"Engine + Wep x{EngineWeaponLinks}");
        return parts.Count > 0
            ? string.Join("  |  ", parts)
            : (isRu ? "Ставьте реакторы/двигатели рядом с оружием и щиты рядом с бронёй для связей!" : "Place reactors/engines next to weapons and shields next to armor!");
    }
}
