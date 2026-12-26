using UnityEngine;

[CreateAssetMenu(menuName = "Roguelike/Weapon Data", fileName = "WeaponData")]
public sealed class WeaponDataSO : ScriptableObject
{
    [System.Serializable]
    public sealed class WeaponArcVisualSettings
    {
        [Tooltip("Показывать дугу этого оружия в бою.")]
        public bool enabled = true;
        [Tooltip("Количество сегментов дуги.")]
        [Min(16)] public int segments = 72;
        [Tooltip("Толщина линии дуги.")]
        [Min(0.005f)] public float lineWidth = 0.03f;
        [Tooltip("Базовый цвет дуги.")]
        public Color color = new Color(0.5f, 0.95f, 1f, 1f);
        [Tooltip("Прозрачность дуги.")]
        [Range(0f, 1f)] public float alpha = 0.5f;
        [Tooltip("Порядок отрисовки дуги.")]
        public int sortingOrder = 18;

        public void ClampValues()
        {
            segments = Mathf.Max(16, segments);
            lineWidth = Mathf.Max(0.005f, lineWidth);
            alpha = Mathf.Clamp01(alpha);
        }
    }

    [Header("Основные параметры")]
    [Tooltip("Режим стрельбы: снаряд, hitscan, луч или ракета.")]
    public FireMode fireMode = FireMode.Projectile;
    [Tooltip("Редкость оружия для рамки, подсказки и таблиц добычи.")]
    public ModuleRarity rarity = ModuleRarity.Common;
    [Tooltip("Профиль распределения урона по слоям защиты.")]
    public DamageDistributionProfileSO damageProfile;
    [Tooltip("Базовый урон одного выстрела до модификаторов корабля.")]
    [Min(0f)] public float damage = 28f;
    [Tooltip("Перезарядка между выстрелами в секундах.")]
    [Min(0f)] public float cooldown = 0.45f;
    [Tooltip("Базовая эффективная дальность оружия.")]
    [Min(0f)] public float maxRange = 6f;
    [Tooltip("Разрешённый сектор наведения в градусах.")]
    [Range(0f, 360f)] public float firingAngle = 360f;
    [Tooltip("Случайный разброс выстрела в градусах.")]
    [Range(0f, 45f)] public float spreadAngle = 0f;
    [Tooltip("Скорость поворота оружия в градусах в секунду.")]
    [Min(1f)] public float aimTurnSpeed = 720f;
    [Tooltip("Визуальный поворот снаряда относительно направления полёта.")]
    [Range(-180f, 180f)] public float projectileRotationOffset = 90f;

    [Header("Снаряд")]
    [Tooltip("Префаб летящего снаряда для режима Projectile или Missile.")]
    public GameObject projectilePrefab;
    [Tooltip("Базовая скорость снаряда.")]
    [Min(0f)] public float projectileSpeed = 18f;
    [Tooltip("Максимальная дистанция полёта снаряда.")]
    [Min(0f)] public float projectileMaxDistance = 8f;
    [Tooltip("Время жизни снаряда в секундах.")]
    [Min(0f)] public float projectileLifetime = 2f;
    [Tooltip("Масштаб визуала снаряда при создании.")]
    [Min(0.01f)] public float projectileVisualScale = 0.16f;

    [Header("Ракета")]
    [Tooltip("Скорость поворота ракеты к цели в градусах в секунду.")]
    [Min(1f)] public float missileTurnSpeed = 240f;
    [Tooltip("Радиус поиска цели для самонаведения.")]
    [Min(0.1f)] public float missileSeekRadius = 18f;
    [Tooltip("Радиус взрыва ракеты. 0 означает отсутствие урона по области.")]
    [Min(0f)] public float missileExplosionRadius = 0f;
    [Tooltip("Множитель урона на краю радиуса взрыва.")]
    [Range(0f, 1f)] public float missileExplosionEdgeDamageMultiplier = 0.5f;
    [Tooltip("Амплитуда бокового колебания траектории.")]
    [Min(0f)] public float missileWobbleAmplitude = 0.08f;
    [Tooltip("Частота бокового колебания траектории.")]
    [Min(0f)] public float missileWobbleFrequency = 8f;
    [Tooltip("Обычное ускорение ракеты в полёте.")]
    [Min(0f)] public float missileAcceleration = 0.6f;
    [Tooltip("Множитель скорости на старте ракеты.")]
    [Min(0.01f)] public float missileLaunchSpeedMultiplier = 0.35f;
    [Tooltip("Длительность медленного вылета после запуска, в секундах.")]
    [Min(0f)] public float missileLaunchDuration = 0.2f;
    [Tooltip("Длительность фазы доводки на цель, в секундах.")]
    [Min(0f)] public float missileAimPauseDuration = 0.12f;
    [Tooltip("Множитель скорости в фазе доводки.")]
    [Min(0f)] public float missileAimPauseSpeedMultiplier = 0.05f;
    [Tooltip("Множитель максимальной скорости в фазе резкого ускорения.")]
    [Min(0.1f)] public float missileBoostSpeedMultiplier = 2.8f;
    [Tooltip("Ускорение в фазе резкого рывка после доводки.")]
    [Min(0f)] public float missileBoostAcceleration = 42f;

    [Header("Совместимость")]
    [Tooltip("Устаревшее поле скорострельности, оставлено для обратной совместимости.")]
    public float fireRate = 0.45f;
    [Tooltip("Расход энергии за один выстрел.")]
    public float capacitorPerShot = 9f;
    [Tooltip("Минимальный класс корабля для установки оружия.")]
    public ShipClass requiredClass = ShipClass.Light;
    [Min(1)] public int slotSize = 1;
    [Tooltip("Ширина оружия в ячейках сетки (колонки). Например, 2x2 или 1x2.")]
    [Min(1)] public int slotWidth = 1;
    [Tooltip("Высота оружия в ячейках сетки (строки, до 2). Например, 2x2 или 1x2 (вертикально).")]
    [Min(1)] public int slotHeight = 1;
    [Tooltip("Г-образная форма (3 клетки: ствол 2x1 + боковая обойма/барабан). Поддерживает авто-симметрию, поворот (R) и зеркало (F).")]
    public bool isLShaped = false;

    public int SlotWidth
    {
        get
        {
            if (isLShaped) return 2;
            if (slotWidth <= 1 && slotHeight <= 1 && slotSize == 4) return 2;
            return Mathf.Clamp(slotWidth, 1, 6);
        }
    }

    public int SlotHeight
    {
        get
        {
            if (isLShaped) return 2;
            if (slotWidth <= 1 && slotHeight <= 1) return 2; // Every weapon occupies at least 1x2 cells!
            return Mathf.Clamp(slotHeight, 1, 2);
        }
    }

    public int TotalSlotCount => isLShaped ? 3 : SlotWidth * SlotHeight;

    [Header("Визуал")]
    [Tooltip("Иконка оружия для интерфейса.")]
    public Sprite icon;
    [Tooltip("Статичный визуал на слоте оружия, не префаб летящего снаряда.")]
    public GameObject visualPrefab;
    [Tooltip("Физический визуал для вражеских лазеров. Используется дронами и не меняет урон.")]
    public GameObject enemyProjectileVisualPrefab;
    [Tooltip("Визуальные настройки дуги этого оружия.")]
    public WeaponArcVisualSettings arcVisual = new WeaponArcVisualSettings();

    [Header("Крепление оружия")]
    [Tooltip("Задать одинаковую посадку оружия для всех слотов этого типа.")]
    public bool applySharedMountPose = false;
    [Tooltip("Смещение pivot/оси вращения WeaponMount относительно WeaponSlot.")]
    public Vector3 mountLocalPosition = Vector3.zero;
    [Tooltip("Смещение картинки WeaponVisualInstance относительно WeaponMount.")]
    public Vector3 visualLocalPosition = Vector3.zero;
    [Tooltip("Локальный поворот картинки WeaponVisualInstance относительно WeaponMount.")]
    public Vector3 visualLocalEulerAngles = Vector3.zero;
    [Tooltip("Локальный масштаб картинки WeaponVisualInstance.")]
    public Vector3 visualLocalScale = Vector3.one;
    [Tooltip("Положение точки вылета Muzzle относительно WeaponMount.")]
    public Vector3 muzzleLocalPosition = Vector3.up * 0.32f;
    [Tooltip("Локальный поворот Muzzle относительно WeaponMount.")]
    public Vector3 muzzleLocalEulerAngles = Vector3.zero;
    [Tooltip("Префаб эффекта успешного попадания снаряда.")]
    public GameObject impactVfxPrefab;
    [Tooltip("Сколько секунд эффект попадания живёт.")]
    [Min(0f)] public float impactVfxLifetime = 0.75f;
    [Tooltip("Масштаб эффекта попадания при создании.")]
    [Min(0.01f)] public float impactVfxScale = 1f;
    [Tooltip("Префаб следа снаряда.")]
    public GameObject projectileTrailPrefab;
    [Tooltip("Масштаб следа снаряда.")]
    [Min(0.01f)] public float projectileTrailScale = 1f;
    [Tooltip("Отделять след от снаряда при его исчезновении.")]
    public bool detachTrailOnDespawn = true;
    [Tooltip("Сколько секунд отделённый след живёт после исчезновения снаряда.")]
    [Min(0f)] public float detachedTrailLifetime = 0.4f;

    [Header("Shot VFX")]
    [Tooltip("Physical prefab spawned at the weapon muzzle when this weapon fires.")]
    public GameObject muzzleVfxPrefab;
    [Tooltip("How long the muzzle effect remains in the scene.")]
    [Min(0f)] public float muzzleVfxLifetime = 0.22f;
    [Tooltip("Scale applied to the muzzle effect prefab.")]
    [Min(0.01f)] public float muzzleVfxScale = 1f;

    [Header("Sound")]
    [Tooltip("Audio clip played when this weapon fires.")]
    public AudioClip fireSound;

    private void OnValidate()
    {
        aimTurnSpeed = Mathf.Max(1f, aimTurnSpeed);
        missileLaunchSpeedMultiplier = Mathf.Max(0.01f, missileLaunchSpeedMultiplier);
        missileLaunchDuration = Mathf.Max(0f, missileLaunchDuration);
        missileAimPauseDuration = Mathf.Max(0f, missileAimPauseDuration);
        missileAimPauseSpeedMultiplier = Mathf.Max(0f, missileAimPauseSpeedMultiplier);
        missileBoostSpeedMultiplier = Mathf.Max(0.1f, missileBoostSpeedMultiplier);
        missileBoostAcceleration = Mathf.Max(0f, missileBoostAcceleration);
        missileExplosionRadius = Mathf.Max(0f, missileExplosionRadius);
        missileExplosionEdgeDamageMultiplier = Mathf.Clamp01(missileExplosionEdgeDamageMultiplier);
        impactVfxLifetime = Mathf.Max(0f, impactVfxLifetime);
        impactVfxScale = Mathf.Max(0.01f, impactVfxScale);
        projectileTrailScale = Mathf.Max(0.01f, projectileTrailScale);
        detachedTrailLifetime = Mathf.Max(0f, detachedTrailLifetime);
        muzzleVfxLifetime = Mathf.Max(0f, muzzleVfxLifetime);
        muzzleVfxScale = Mathf.Max(0.01f, muzzleVfxScale);
        slotWidth = Mathf.Clamp(slotWidth, 1, 6);
        slotHeight = Mathf.Clamp(slotHeight, 1, 2);
        slotSize = Mathf.Max(1, TotalSlotCount);
        arcVisual ??= new WeaponArcVisualSettings();
        arcVisual.ClampValues();
        if (visualLocalScale.x <= 0.0001f || visualLocalScale.y <= 0.0001f || visualLocalScale.z <= 0.0001f)
        {
            visualLocalScale = Vector3.one;
        }
    }
}

/// <summary>
/// Единая 2D-логика раскладки оружия в сетке из 2 строк x N колонок (индексация column-major: col * 2 + row).
/// </summary>
public static class WeaponGridLayout
{
    public const int GridRows = 2;

    public static void CollectOccupiedIndices(int rootIndex, WeaponDataSO weapon, int capacity, System.Collections.Generic.List<int> output)
    {
        if (output == null) return;
        output.Clear();
        if (weapon == null || rootIndex < 0 || rootIndex >= capacity) return;

        int w = weapon.SlotWidth;
        int h = weapon.SlotHeight;
        int startCol = rootIndex / GridRows;
        int startRow = rootIndex % GridRows;

        if (startRow + h > GridRows)
        {
            output.Add(rootIndex);
            return;
        }

        for (int dc = 0; dc < w; dc++)
        {
            for (int dr = 0; dr < h; dr++)
            {
                int idx = (startCol + dc) * GridRows + (startRow + dr);
                if (idx >= 0 && idx < capacity)
                {
                    output.Add(idx);
                }
            }
        }
    }

    public static void BuildSlotOccupancyMap(
        System.Collections.Generic.IReadOnlyList<WeaponDataSO> installedWeapons,
        int capacity,
        int[] outOwnerRoots)
    {
        if (outOwnerRoots == null) return;
        int len = outOwnerRoots.Length;
        for (int i = 0; i < len; i++) outOwnerRoots[i] = -1;
        if (installedWeapons == null) return;

        int limit = Mathf.Min(capacity, Mathf.Min(installedWeapons.Count, len));
        System.Collections.Generic.List<int> cells = new System.Collections.Generic.List<int>(6);
        for (int i = 0; i < limit; i++)
        {
            WeaponDataSO w = installedWeapons[i];
            if (w == null) continue;
            CollectOccupiedIndices(i, w, limit, cells);
            for (int c = 0; c < cells.Count; c++)
            {
                int idx = cells[c];
                if (idx >= 0 && idx < len && outOwnerRoots[idx] < 0)
                {
                    outOwnerRoots[idx] = i;
                }
            }
        }
    }

    public static int NormalizeDropRootIndex(int hoveredIndex, WeaponDataSO weapon)
    {
        return NormalizeDropRootIndex(hoveredIndex, weapon, -1);
    }

    public static int NormalizeDropRootIndex(int hoveredIndex, WeaponDataSO weapon, int capacity)
    {
        if (hoveredIndex < 0 || weapon == null) return hoveredIndex;
        int col = hoveredIndex / GridRows;
        int row = hoveredIndex % GridRows;

        if (weapon.SlotHeight >= GridRows)
        {
            row = 0;
        }
        else if (row + weapon.SlotHeight > GridRows)
        {
            row = Mathf.Max(0, GridRows - weapon.SlotHeight);
        }

        if (capacity > 0 && weapon.SlotWidth > 1)
        {
            int totalCols = Mathf.Max(1, Mathf.CeilToInt(capacity / (float)GridRows));
            if (col + weapon.SlotWidth > totalCols)
            {
                col = Mathf.Max(0, totalCols - weapon.SlotWidth);
            }
        }

        int normalized = col * GridRows + row;
        return capacity > 0 ? Mathf.Clamp(normalized, 0, capacity - 1) : normalized;
    }

    public static int NormalizeInventoryDropRootIndex(int hoveredIndex, WeaponDataSO weapon, int cols, int rows)
    {
        if (hoveredIndex < 0 || weapon == null || cols <= 0 || rows <= 0) return hoveredIndex;
        int row = Mathf.Clamp(hoveredIndex / cols, 0, Mathf.Max(0, rows - weapon.SlotHeight));
        int col = Mathf.Clamp(hoveredIndex % cols, 0, Mathf.Max(0, cols - weapon.SlotWidth));
        return row * cols + col;
    }

    public static bool CanPlaceWeaponAt(
        System.Collections.Generic.IReadOnlyList<WeaponDataSO> installedWeapons,
        int capacity,
        int rootIndex,
        WeaponDataSO weapon,
        int ignoreOwnerRoot = -1)
    {
        if (weapon == null || rootIndex < 0 || rootIndex >= capacity) return false;

        int w = weapon.SlotWidth;
        int h = weapon.SlotHeight;
        int startCol = rootIndex / GridRows;
        int startRow = rootIndex % GridRows;
        if (startRow + h > GridRows) return false;

        int[] ownerMap = new int[Mathf.Max(capacity, installedWeapons != null ? installedWeapons.Count : 0)];
        BuildSlotOccupancyMap(installedWeapons, capacity, ownerMap);

        for (int dc = 0; dc < w; dc++)
        {
            for (int dr = 0; dr < h; dr++)
            {
                int idx = (startCol + dc) * GridRows + (startRow + dr);
                if (idx < 0 || idx >= capacity) return false;
                int owner = ownerMap[idx];
                if (owner >= 0 && owner != ignoreOwnerRoot)
                {
                    return false;
                }
            }
        }
        return true;
    }

    public static void CollectInventoryRectIndices(int rootIndex, int w, int h, int cols, int rows, System.Collections.Generic.List<int> output)
    {
        if (output == null) return;
        output.Clear();
        if (rootIndex < 0 || cols <= 0 || rows <= 0 || rootIndex >= cols * rows) return;

        int startRow = rootIndex / cols;
        int startCol = rootIndex % cols;
        if (startCol + w > cols || startRow + h > rows)
        {
            output.Add(rootIndex);
            return;
        }

        for (int dr = 0; dr < h; dr++)
        {
            for (int dc = 0; dc < w; dc++)
            {
                output.Add((startRow + dr) * cols + (startCol + dc));
            }
        }
    }

    public static void BuildCombinedInventoryOccupancyMap(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> modules,
        System.Collections.Generic.IReadOnlyList<WeaponDataSO> weapons,
        int cols,
        int rows,
        int[] outOwnerRoots,
        bool[] outIsWeapon)
    {
        int total = cols * rows;
        int len = Mathf.Min(total, Mathf.Min(outOwnerRoots.Length, outIsWeapon.Length));
        for (int i = 0; i < len; i++)
        {
            outOwnerRoots[i] = -1;
            outIsWeapon[i] = false;
        }

        if (modules != null)
        {
            var mCells = new System.Collections.Generic.List<int>(6);
            for (int i = 0; i < modules.Count && i < len; i++)
            {
                ModuleDataSO m = modules[i];
                if (m == null) continue;
                CollectInventoryRectIndices(i, m.SlotWidth, m.SlotHeight, cols, rows, mCells);
                for (int c = 0; c < mCells.Count; c++)
                {
                    int idx = mCells[c];
                    if (idx >= 0 && idx < len && outOwnerRoots[idx] < 0)
                    {
                        outOwnerRoots[idx] = i;
                        outIsWeapon[idx] = false;
                    }
                }
            }
        }

        if (weapons != null)
        {
            var cells = new System.Collections.Generic.List<int>(6);
            for (int i = 0; i < weapons.Count && i < len; i++)
            {
                WeaponDataSO w = weapons[i];
                if (w == null) continue;
                CollectInventoryRectIndices(i, w.SlotWidth, w.SlotHeight, cols, rows, cells);
                for (int c = 0; c < cells.Count; c++)
                {
                    int idx = cells[c];
                    if (idx >= 0 && idx < len && outOwnerRoots[idx] < 0)
                    {
                        outOwnerRoots[idx] = i;
                        outIsWeapon[idx] = true;
                    }
                }
            }
        }
    }

    public static bool CanPlaceWeaponInInventory(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> modules,
        System.Collections.Generic.IReadOnlyList<WeaponDataSO> weapons,
        int rootIndex,
        WeaponDataSO weapon,
        int cols,
        int rows,
        int ignoreWeaponRoot = -1)
    {
        if (weapon == null || rootIndex < 0) return false;
        int w = weapon.SlotWidth;
        int h = weapon.SlotHeight;
        int startRow = rootIndex / cols;
        int startCol = rootIndex % cols;
        if (startCol + w > cols || startRow + h > rows) return false;

        int total = cols * rows;
        int[] owners = new int[total];
        bool[] isWeapon = new bool[total];
        BuildCombinedInventoryOccupancyMap(modules, weapons, cols, rows, owners, isWeapon);

        for (int dr = 0; dr < h; dr++)
        {
            for (int dc = 0; dc < w; dc++)
            {
                int idx = (startRow + dr) * cols + (startCol + dc);
                if (idx < 0 || idx >= total) return false;
                if (owners[idx] >= 0 && !(isWeapon[idx] && owners[idx] == ignoreWeaponRoot))
                {
                    return false;
                }
            }
        }
        return true;
    }

    public static int FindFirstFreeInventorySpot(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> modules,
        System.Collections.Generic.IReadOnlyList<WeaponDataSO> weapons,
        WeaponDataSO weapon,
        int cols,
        int rows)
    {
        if (weapon == null) return -1;
        int total = cols * rows;
        for (int i = 0; i < total; i++)
        {
            if (CanPlaceWeaponInInventory(modules, weapons, i, weapon, cols, rows))
            {
                return i;
            }
        }
        return -1;
    }

    // --- Unified 2D grid support for ModuleDataSO (same rules as WeaponDataSO) ---

    public static void CollectModuleOccupiedIndices(int rootIndex, ModuleDataSO module, int capacity, System.Collections.Generic.List<int> output)
    {
        if (output == null) return;
        output.Clear();
        if (module == null || rootIndex < 0 || rootIndex >= capacity) return;

        int w = module.SlotWidth;
        int h = module.SlotHeight;
        int startCol = rootIndex / GridRows;
        int startRow = rootIndex % GridRows;

        if (startRow + h > GridRows)
        {
            output.Add(rootIndex);
            return;
        }

        for (int dc = 0; dc < w; dc++)
        {
            for (int dr = 0; dr < h; dr++)
            {
                int idx = (startCol + dc) * GridRows + (startRow + dr);
                if (idx >= 0 && idx < capacity)
                {
                    output.Add(idx);
                }
            }
        }
    }

    public static void BuildModuleSlotOccupancyMap(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> installedModules,
        int capacity,
        int[] outOwnerRoots)
    {
        if (outOwnerRoots == null) return;
        int len = outOwnerRoots.Length;
        for (int i = 0; i < len; i++) outOwnerRoots[i] = -1;
        if (installedModules == null) return;

        int limit = Mathf.Min(capacity, Mathf.Min(installedModules.Count, len));
        var cells = new System.Collections.Generic.List<int>(6);
        for (int i = 0; i < limit; i++)
        {
            ModuleDataSO m = installedModules[i];
            if (m == null) continue;
            CollectModuleOccupiedIndices(i, m, limit, cells);
            for (int c = 0; c < cells.Count; c++)
            {
                int idx = cells[c];
                if (idx >= 0 && idx < len && outOwnerRoots[idx] < 0)
                {
                    outOwnerRoots[idx] = i;
                }
            }
        }
    }

    public static int NormalizeModuleDropRootIndex(int hoveredIndex, ModuleDataSO module, int capacity)
    {
        if (hoveredIndex < 0 || module == null) return hoveredIndex;
        int col = hoveredIndex / GridRows;
        int row = hoveredIndex % GridRows;
        if (module.SlotHeight >= GridRows) row = 0;
        else if (row + module.SlotHeight > GridRows) row = Mathf.Max(0, GridRows - module.SlotHeight);

        if (capacity > 0 && module.SlotWidth > 1)
        {
            int totalCols = Mathf.Max(1, Mathf.CeilToInt(capacity / (float)GridRows));
            if (col + module.SlotWidth > totalCols) col = Mathf.Max(0, totalCols - module.SlotWidth);
        }

        int normalized = col * GridRows + row;
        return capacity > 0 ? Mathf.Clamp(normalized, 0, capacity - 1) : normalized;
    }

    public static int NormalizeModuleInventoryDropRootIndex(int hoveredIndex, ModuleDataSO module, int cols, int rows)
    {
        if (hoveredIndex < 0 || module == null || cols <= 0 || rows <= 0) return hoveredIndex;
        int row = Mathf.Clamp(hoveredIndex / cols, 0, Mathf.Max(0, rows - module.SlotHeight));
        int col = Mathf.Clamp(hoveredIndex % cols, 0, Mathf.Max(0, cols - module.SlotWidth));
        return row * cols + col;
    }

    public static bool CanPlaceModuleAt(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> installedModules,
        int capacity,
        int rootIndex,
        ModuleDataSO module,
        int ignoreOwnerRoot = -1)
    {
        if (module == null || rootIndex < 0 || rootIndex >= capacity) return false;

        int w = module.SlotWidth;
        int h = module.SlotHeight;
        int startCol = rootIndex / GridRows;
        int startRow = rootIndex % GridRows;
        if (startRow + h > GridRows) return false;

        int[] ownerMap = new int[Mathf.Max(capacity, installedModules != null ? installedModules.Count : 0)];
        BuildModuleSlotOccupancyMap(installedModules, capacity, ownerMap);

        for (int dc = 0; dc < w; dc++)
        {
            for (int dr = 0; dr < h; dr++)
            {
                int idx = (startCol + dc) * GridRows + (startRow + dr);
                if (idx < 0 || idx >= capacity) return false;
                int owner = ownerMap[idx];
                if (owner >= 0 && owner != ignoreOwnerRoot) return false;
            }
        }
        return true;
    }

    public static int FindFirstFreeModuleSlot(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> installedModules,
        int capacity,
        ModuleDataSO module)
    {
        if (module == null || capacity <= 0) return -1;
        for (int i = 0; i < capacity; i++)
        {
            if (CanPlaceModuleAt(installedModules, capacity, i, module)) return i;
        }
        return -1;
    }

    public static bool CanPlaceModuleInInventory(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> modules,
        System.Collections.Generic.IReadOnlyList<WeaponDataSO> weapons,
        int rootIndex,
        ModuleDataSO module,
        int cols,
        int rows,
        int ignoreModuleRoot = -1)
    {
        if (module == null || rootIndex < 0 || cols <= 0 || rows <= 0) return false;
        int w = module.SlotWidth;
        int h = module.SlotHeight;
        int startRow = rootIndex / cols;
        int startCol = rootIndex % cols;
        if (startCol + w > cols || startRow + h > rows) return false;

        int total = cols * rows;
        int[] owners = new int[total];
        bool[] isWeapon = new bool[total];
        BuildCombinedInventoryOccupancyMap(modules, weapons, cols, rows, owners, isWeapon);

        for (int dr = 0; dr < h; dr++)
        {
            for (int dc = 0; dc < w; dc++)
            {
                int idx = (startRow + dr) * cols + (startCol + dc);
                if (idx < 0 || idx >= total) return false;
                if (owners[idx] >= 0 && !(!isWeapon[idx] && owners[idx] == ignoreModuleRoot)) return false;
            }
        }
        return true;
    }

    public static int FindFirstFreeModuleInventorySpot(
        System.Collections.Generic.IReadOnlyList<ModuleDataSO> modules,
        System.Collections.Generic.IReadOnlyList<WeaponDataSO> weapons,
        ModuleDataSO module,
        int cols,
        int rows)
    {
        if (module == null) return -1;
        int total = cols * rows;
        for (int i = 0; i < total; i++)
        {
            if (CanPlaceModuleInInventory(modules, weapons, i, module, cols, rows)) return i;
        }
        return -1;
    }
}
