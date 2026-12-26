using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unified God-of-Weapons style cargo bay grid model:
/// - Supports rectangles (1x1, 1x2, 2x1, 2x2) and L-shaped 3-cell items (e.g. Drum Autocannon, Corner Reactor).
/// - Supports 90-degree rotation (R), horizontal mirror (F), and automatic left/right symmetry!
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
    public const int GridCols = 6;
    public const int GridRows = 5;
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

    public void InitializeForShip(ShipDataSO ship)
    {
        Array.Clear(Unlocked, 0, Unlocked.Length);
        Array.Clear(WeaponZone, 0, WeaponZone.Length);
        Items.Clear();
        Links.Clear();

        MaxWeaponCount = ship != null ? Mathf.Clamp(ship.weaponSlotCount, 1, 8) : 4;
        int startColsUnlocked = ship != null && ship.weaponSlotCount >= 6 ? 6 : 4;
        int colStart = (GridCols - startColsUnlocked) / 2;

        // Symmetric starter unlocked bay (top 4 rows centered)
        for (int r = 0; r < 4; r++)
        {
            for (int c = colStart; c < colStart + startColsUnlocked; c++)
            {
                Unlocked[Index(c, r)] = true;
            }
        }
        // Plus 2 bottom center cells for engine / reactor anchor
        Unlocked[Index(2, 4)] = true;
        Unlocked[Index(3, 4)] = true;

        // Symmetric color-coded WEAPON MOUNT ZONES (left & right flanks, rows 0..2, plus top center for big hulls)
        Vector2Int[] symWeaponCoords =
        {
            new Vector2Int(1, 0), new Vector2Int(4, 0),
            new Vector2Int(1, 1), new Vector2Int(4, 1),
            new Vector2Int(0, 0), new Vector2Int(5, 0),
            new Vector2Int(0, 1), new Vector2Int(5, 1),
            new Vector2Int(2, 0), new Vector2Int(3, 0),
            new Vector2Int(1, 2), new Vector2Int(4, 2),
            new Vector2Int(0, 2), new Vector2Int(5, 2),
            new Vector2Int(2, 1), new Vector2Int(3, 1),
        };
        int weaponCellsTarget = Mathf.Clamp(MaxWeaponCount * 3, 6, symWeaponCoords.Length);
        for (int i = 0; i < weaponCellsTarget; i++)
        {
            Vector2Int p = symWeaponCoords[i];
            int idx = Index(p.x, p.y);
            WeaponZone[idx] = true;
            Unlocked[idx] = true; // Weapon mounts are always usable from the start
        }

        PendingExpandTokens = 0;
        RecomputeLinks();
    }

    public bool CanPlace(PlacedBayItem candidate, int col, int row, int rotSteps, bool flipX, int ignoreItemId, out string failReason)
    {
        failReason = string.Empty;
        if (candidate == null) return false;

        if (candidate.Kind == BayItemKind.Weapon && ignoreItemId < 0 && CountInstalledWeapons() >= MaxWeaponCount)
        {
            failReason = GameSettingsService.IsRussian
                ? $"Лимит оружия: {MaxWeaponCount}/{MaxWeaponCount}"
                : $"Weapon limit: {MaxWeaponCount}/{MaxWeaponCount}";
            return false;
        }

        List<Vector2Int> rel = new List<Vector2Int>(6);
        ItemGridShapeHelper.GetRelativeCells(candidate.Width, candidate.Height, candidate.IsLShaped, rotSteps, flipX, rel);

        int[] occ = BuildOccupancyMap(ignoreItemId);
        bool touchesWeaponZone = false;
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
                failReason = GameSettingsService.IsRussian ? "Клетка закрыта — откройте её" : "Locked cell";
                return false;
            }
            if (occ[idx] >= 0)
            {
                failReason = GameSettingsService.IsRussian ? "Занято другим предметом" : "Occupied";
                return false;
            }
            if (WeaponZone[idx]) touchesWeaponZone = true;
        }

        if (candidate.Kind == BayItemKind.Weapon && !touchesWeaponZone)
        {
            failReason = GameSettingsService.IsRussian
                ? "Оружие — только в бирюзовые орудийные ячейки!"
                : "Weapons require cyan weapon mount cells!";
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
                        Links.Add(new BayAdjacencyLink { CellA = new Vector2Int(c, r), CellB = new Vector2Int(nc, nr), Kind = lk.Value });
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
            parts.Add(isRu ? $"Реактор↔Оружие x{WeaponReactorLinks} (-{WeaponReactorLinks * 10}% эн.)" : $"Reactor↔Wep x{WeaponReactorLinks}");
        if (ShieldArmorLinks > 0)
            parts.Add(isRu ? $"Щит↔Броня x{ShieldArmorLinks} (+{ShieldArmorLinks * 12}% защ.)" : $"Shield↔Armor x{ShieldArmorLinks}");
        if (EngineWeaponLinks > 0)
            parts.Add(isRu ? $"Двиг.↔Оружие x{EngineWeaponLinks} (+{EngineWeaponLinks * 9}% скор.)" : $"Engine↔Wep x{EngineWeaponLinks}");
        return parts.Count > 0
            ? string.Join("  |  ", parts)
            : (isRu ? "Ставьте реакторы/двигатели рядом с оружием и щиты рядом с бронёй для связей!" : "Place reactors/engines next to weapons and shields next to armor!");
    }
}
