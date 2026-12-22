#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Единый чистый конструктор контента Space Frontier (Tools -> Space Frontier -> Конструктор контента).
/// Создаёт корабли (с отдельным префабом в папке класса), оружие и выполняет сервисные операции.
/// </summary>
public sealed class SpaceFrontierContentStudioWindow : EditorWindow
{
    private enum Tab
    {
        EditShip = 0,
        Ships = 1,
        Weapons = 2,
        Utilities = 3
    }

    private Tab currentTab = Tab.EditShip;
    private Vector2 scrollPos;

    // --- Edit Ship tab ---
    private ShipDataSO editShip;
    private Material customThrusterMat;
    private List<ShipDataSO> cachedAllShips = new List<ShipDataSO>();
    private string[] cachedShipNames = Array.Empty<string>();
    private int selectedEditShipIndex;

    // --- Ship fields ---
    private string shipAssetId = "Ship_New";
    private string shipDisplayName = "Новый корабль";
    private string shipRoleRu = "Штурмовик";
    private string shipDescRu = "Создан в конструкторе Space Frontier.";
    private ShipClass shipClass = ShipClass.Medium;
    private bool isEnemyShip;
    private Sprite shipBodySprite;
    private Sprite shipIconSprite;
    private Color shipAccentColor = new Color(0.28f, 0.72f, 1f, 1f);
    private ShipAbilityType shipAbility = ShipAbilityType.EmpPulse;
    private int weaponSlots = 4;
    private int moduleSlots = 4;
    private int droneSlots = 2;
    private float maxShield = 600f;
    private float maxArmor = 450f;
    private float maxHull = 320f;
    private float maxSpeed = 6.2f;
    private float capacitor = 1100f;
    private bool addToSceneAvailableShips = true;

    // --- Weapon fields ---
    private string weaponAssetId = "Weapon_New";
    private string weaponDisplayName = "Новое орудие";
    private FireMode weaponFireMode = FireMode.Projectile;
    private ShipClass weaponRequiredClass = ShipClass.Light;
    private int weaponGridWidth = 1;
    private int weaponGridHeight = 1;
    private float weaponDamage = 32f;
    private float weaponFireRate = 2.2f;
    private float weaponRange = 9f;
    private float weaponExplosionRadius = 0f;
    private Sprite weaponIcon;

    [MenuItem("Tools/Space Frontier/Конструктор контента", false, 10)]
    public static void Open()
    {
        SpaceFrontierContentStudioWindow win = GetWindow<SpaceFrontierContentStudioWindow>("Space Frontier Studio");
        win.minSize = new Vector2(460f, 540f);
        win.Show();
    }

    private static readonly ShipClass[] AllShipClasses =
    {
        ShipClass.Light, ShipClass.Medium, ShipClass.Destroyer, ShipClass.Heavy, ShipClass.Dreadnought
    };
    private static readonly string[] ShipClassNamesRu =
    {
        "Лёгкий", "Средний", "Эсминец", "Тяжёлый", "Дредноут"
    };
    private static readonly ShipAbilityType[] AllAbilities =
    {
        ShipAbilityType.None,
        ShipAbilityType.TeleportBehindTarget,
        ShipAbilityType.RepairAura,
        ShipAbilityType.EmpPulse,
        ShipAbilityType.StasisField,
        ShipAbilityType.HeavyRam
    };
    private static readonly string[] AbilityNamesRu =
    {
        "Нет",
        "Варп-прыжок (телепорт за цель)",
        "Рем. аура (восстановление)",
        "ЭМИ-импульс (оглушение и урон по щитам)",
        "Стазис-поле (замедление и урон)",
        "Форсаж-таран (рывок и отбрасывание)"
    };

    private static ShipClass DrawShipClassPopupRu(string label, string tooltip, ShipClass current)
    {
        int idx = Array.IndexOf(AllShipClasses, current);
        if (idx < 0) idx = 1;
        int next = EditorGUILayout.Popup(new GUIContent(label, tooltip), idx, ShipClassNamesRu);
        return AllShipClasses[Mathf.Clamp(next, 0, AllShipClasses.Length - 1)];
    }

    private static ShipAbilityType DrawAbilityPopupRu(string label, string tooltip, ShipAbilityType current)
    {
        int idx = Array.IndexOf(AllAbilities, current);
        if (idx < 0) idx = 0;
        int next = EditorGUILayout.Popup(new GUIContent(label, tooltip), idx, AbilityNamesRu);
        return AllAbilities[Mathf.Clamp(next, 0, AllAbilities.Length - 1)];
    }

    private void OnEnable()
    {
        RefreshShipCache();
    }

    private void RefreshShipCache()
    {
        cachedAllShips.Clear();
        string[] guids = AssetDatabase.FindAssets("t:ShipDataSO", new[] { "Assets/DataSO/Ships" });
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            ShipDataSO s = AssetDatabase.LoadAssetAtPath<ShipDataSO>(p);
            if (s != null) cachedAllShips.Add(s);
        }
        cachedShipNames = new string[cachedAllShips.Count];
        for (int i = 0; i < cachedAllShips.Count; i++)
        {
            ShipDataSO s = cachedAllShips[i];
            cachedShipNames[i] = $"{s.shipClass} / {s.displayName} ({s.name})";
        }
        if (editShip == null && cachedAllShips.Count > 0)
        {
            selectedEditShipIndex = 0;
            editShip = cachedAllShips[0];
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6f);
        currentTab = (Tab)GUILayout.Toolbar((int)currentTab, new[] { "Редактор", "Новый корабль", "Оружие", "Утилиты" }, GUILayout.Height(28f));
        EditorGUILayout.Space(8f);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        switch (currentTab)
        {
            case Tab.EditShip:
                DrawEditShipTab();
                break;
            case Tab.Ships:
                DrawShipsTab();
                break;
            case Tab.Weapons:
                DrawWeaponsTab();
                break;
            case Tab.Utilities:
                DrawUtilitiesTab();
                break;
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawEditShipTab()
    {
        EditorGUILayout.LabelField("Редактор корабля и двигателя", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (cachedShipNames.Length > 0)
        {
            int newIdx = EditorGUILayout.Popup("Корабль", selectedEditShipIndex, cachedShipNames);
            if (newIdx != selectedEditShipIndex)
            {
                selectedEditShipIndex = newIdx;
                editShip = cachedAllShips[selectedEditShipIndex];
            }
        }
        if (GUILayout.Button("Обновить", GUILayout.Width(80f)))
        {
            RefreshShipCache();
        }
        EditorGUILayout.EndHorizontal();

        editShip = (ShipDataSO)EditorGUILayout.ObjectField("ShipDataSO", editShip, typeof(ShipDataSO), false);
        if (editShip == null)
        {
            EditorGUILayout.HelpBox("Выберите корабль для редактирования.", MessageType.Info);
            return;
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Открыть префаб в редакторе", GUILayout.Height(26f)))
        {
            if (editShip.shipPrefab != null)
            {
                AssetDatabase.OpenAsset(editShip.shipPrefab);
            }
        }
        if (GUILayout.Button("Выделить ShipDataSO", GUILayout.Height(26f)))
        {
            Selection.activeObject = editShip;
            EditorGUIUtility.PingObject(editShip);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Эффект двигателя (в префабе корабля)", EditorStyles.boldLabel);
        if (editShip.shipPrefab == null)
        {
            EditorGUILayout.HelpBox("У корабля не назначен shipPrefab.", MessageType.Warning);
        }
        else
        {
            Material currentMat = FindFirstBoosterMaterial(editShip.shipPrefab);
            EditorGUILayout.LabelField("Текущий материал:", currentMat != null ? currentMat.name : "(не найден)");

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("Янтарный (плавный)", "Огненно-золотой космический выхлоп без квадратного края"), GUILayout.Height(26f)))
            {
                ApplyThrusterMaterialToShipPrefab(editShip, "Assets/VFX/SpaceThrusters/Materials/SpaceThruster_Amber_Smooth.mat");
            }
            if (GUILayout.Button(new GUIContent("Ионный (как порт)", "Голубовато-бирюзовый полупрозрачный выхлоп в тон порта"), GUILayout.Height(26f)))
            {
                ApplyThrusterMaterialToShipPrefab(editShip, "Assets/VFX/SpaceThrusters/Materials/SpaceThruster_DockTeal_Ion.mat");
            }
            if (GUILayout.Button(new GUIContent("Бирюзовая плазма", "Аквамариново-бирюзовый выхлоп с кольцами Маха"), GUILayout.Height(26f)))
            {
                ApplyThrusterMaterialToShipPrefab(editShip, "Assets/VFX/SpaceThrusters/Materials/SpaceThruster_AquaPulse_Plasma.mat");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            customThrusterMat = (Material)EditorGUILayout.ObjectField(new GUIContent("Свой материал", "Можно перетащить любой материал пламени"), customThrusterMat, typeof(Material), false);
            if (GUILayout.Button("Применить", GUILayout.Width(95f)) && customThrusterMat != null)
            {
                ApplyThrusterMaterialToShipPrefab(editShip, AssetDatabase.GetAssetPath(customThrusterMat));
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("При применении автоматически отключается старый BoosterFlameController и фиксируется sortingOrder = 6, чтобы огонь не смещался.", MessageType.None);
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Основные параметры", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        editShip.displayName = EditorGUILayout.TextField(new GUIContent("Название", "Имя корабля в меню и бою"), editShip.displayName);
        editShip.shipClass = DrawShipClassPopupRu("Класс", "Класс корпуса: влияет на масштаб и доступное оружие", editShip.shipClass);
        editShip.shipAbility = DrawAbilityPopupRu("Навык [6]", "Базовый активный навык корабля на клавише 6", editShip.shipAbility);
        if (editShip.shipAbility != ShipAbilityType.None)
        {
            EditorGUILayout.HelpBox(ShipSkillLoadoutService.GetSkillDescription(editShip.shipAbility, true), MessageType.None);
        }
        editShip.maxShield = EditorGUILayout.FloatField(new GUIContent("Щит", "Максимальный запас щита"), editShip.maxShield);
        editShip.maxArmor = EditorGUILayout.FloatField(new GUIContent("Броня", "Максимальный запас брони"), editShip.maxArmor);
        editShip.maxHull = EditorGUILayout.FloatField(new GUIContent("Корпус", "Максимальный запас прочности корпуса"), editShip.maxHull);
        editShip.maxSpeed = EditorGUILayout.FloatField(new GUIContent("Скорость", "Базовая максимальная скорость полёта"), editShip.maxSpeed);
        editShip.capacitor = EditorGUILayout.FloatField(new GUIContent("Энергия", "Ёмкость конденсатора (энергия для модулей и навыков)"), editShip.capacitor);
        editShip.weaponSlotCount = EditorGUILayout.IntSlider(new GUIContent("Слоты оружия", "Количество точек крепления оружия"), editShip.weaponSlotCount, 1, 10);
        editShip.moduleSlotCount = EditorGUILayout.IntSlider(new GUIContent("Слоты модулей", "Количество слотов модулей"), editShip.moduleSlotCount, 1, 6);
        editShip.maxDroneSlots = EditorGUILayout.IntSlider(new GUIContent("Слоты дронов", "Максимальное число дронов в ангаре корабля"), editShip.maxDroneSlots, 1, 4);
        editShip.hullVisualScale = EditorGUILayout.FloatField(new GUIContent("Масштаб корпуса", "Дополнительный множитель размера корпуса в мире"), editShip.hullVisualScale);
        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(editShip);
        }

        if (GUILayout.Button("Сохранить изменения", GUILayout.Height(28f)))
        {
            EditorUtility.SetDirty(editShip);
            AssetDatabase.SaveAssets();
        }
    }

    private static Material FindFirstBoosterMaterial(GameObject prefab)
    {
        if (prefab == null) return null;
        foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.name.Contains("Booster"))
            {
                return sr.sharedMaterial;
            }
        }
        return null;
    }

    private static void ApplyThrusterMaterialToShipPrefab(ShipDataSO ship, string matPath)
    {
        if (ship == null || ship.shipPrefab == null) return;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Debug.LogError($"Material not found: {matPath}");
            return;
        }

        string prefabPath = AssetDatabase.GetAssetPath(ship.shipPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) return;

        int updated = 0;
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!sr.name.Contains("Booster")) continue;
            sr.sharedMaterial = mat;
            sr.sortingOrder = 6;
            Behaviour bfc = sr.GetComponent("BoosterFlameController") as Behaviour;
            if (bfc != null) bfc.enabled = false;
            updated++;
        }

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"Applied '{mat.name}' to {updated} booster(s) in {prefabPath}", ship.shipPrefab);
    }

    private void DrawShipsTab()
    {
        EditorGUILayout.LabelField("Создание корабля", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Создаёт ShipDataSO в папке класса (Assets/DataSO/Ships/<Класс>/) и собственный префаб в Assets/Prefabs/Ships/<Класс>/.", MessageType.Info);

        shipAssetId = EditorGUILayout.TextField("Имя файла (ID)", shipAssetId);
        shipDisplayName = EditorGUILayout.TextField("Название в игре", shipDisplayName);
        shipRoleRu = EditorGUILayout.TextField("Роль (RU)", shipRoleRu);
        shipDescRu = EditorGUILayout.TextField("Описание (RU)", shipDescRu);

        EditorGUI.BeginChangeCheck();
        shipClass = (ShipClass)EditorGUILayout.EnumPopup("Класс корабля", shipClass);
        isEnemyShip = EditorGUILayout.Toggle("Это враг (в папку Enemies)", isEnemyShip);
        if (EditorGUI.EndChangeCheck())
        {
            ApplyShipClassPreset(shipClass);
        }

        if (GUILayout.Button("Заполнить статы по пресету класса"))
        {
            ApplyShipClassPreset(shipClass);
        }

        EditorGUILayout.Space(6f);
        shipBodySprite = (Sprite)EditorGUILayout.ObjectField("Спрайт корпуса (Body)", shipBodySprite, typeof(Sprite), false);
        shipIconSprite = (Sprite)EditorGUILayout.ObjectField("Иконка для UI (опционально)", shipIconSprite, typeof(Sprite), false);
        shipAccentColor = EditorGUILayout.ColorField("Акцентный цвет", shipAccentColor);
        shipAbility = (ShipAbilityType)EditorGUILayout.EnumPopup("Навык [6]", shipAbility);

        EditorGUILayout.Space(6f);
        weaponSlots = EditorGUILayout.IntSlider("Слоты оружия", weaponSlots, 1, 10);
        moduleSlots = EditorGUILayout.IntSlider("Слоты модулей", moduleSlots, 1, 6);
        droneSlots = EditorGUILayout.IntSlider("Слоты дронов", droneSlots, 1, 4);

        EditorGUILayout.Space(6f);
        maxShield = EditorGUILayout.FloatField("Щит", maxShield);
        maxArmor = EditorGUILayout.FloatField("Броня", maxArmor);
        maxHull = EditorGUILayout.FloatField("Корпус", maxHull);
        maxSpeed = EditorGUILayout.FloatField("Скорость", maxSpeed);
        capacitor = EditorGUILayout.FloatField("Энергия (Capacitor)", capacitor);

        if (!isEnemyShip)
        {
            addToSceneAvailableShips = EditorGUILayout.Toggle("Добавить в availableShips сцены", addToSceneAvailableShips);
        }

        EditorGUILayout.Space(10f);
        if (GUILayout.Button("Создать корабль и отдельный префаб", GUILayout.Height(34f)))
        {
            CreateShipAssetAndPrefab();
        }
    }

    private void DrawWeaponsTab()
    {
        EditorGUILayout.LabelField("Создание оружия", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Создаёт WeaponDataSO в Assets/DataSO/Weapons/.", MessageType.Info);

        weaponAssetId = EditorGUILayout.TextField("Имя файла (ID)", weaponAssetId);
        weaponDisplayName = EditorGUILayout.TextField("Название оружия", weaponDisplayName);
        weaponFireMode = (FireMode)EditorGUILayout.EnumPopup("Тип стрельбы", weaponFireMode);
        weaponRequiredClass = (ShipClass)EditorGUILayout.EnumPopup("Мин. класс корабля", weaponRequiredClass);
        weaponGridWidth = EditorGUILayout.IntSlider("Ширина в ячейках", weaponGridWidth, 1, 2);
        weaponGridHeight = EditorGUILayout.IntSlider("Высота в ячейках", weaponGridHeight, 1, 2);
        weaponDamage = EditorGUILayout.FloatField("Урон", weaponDamage);
        weaponFireRate = EditorGUILayout.FloatField("Выстрелов/сек", weaponFireRate);
        weaponRange = EditorGUILayout.FloatField("Дальность", weaponRange);
        weaponExplosionRadius = EditorGUILayout.FloatField("Радиус взрыва (0 = без AoE)", weaponExplosionRadius);
        weaponIcon = (Sprite)EditorGUILayout.ObjectField("Иконка оружия", weaponIcon, typeof(Sprite), false);

        EditorGUILayout.Space(10f);
        if (GUILayout.Button("Создать оружие", GUILayout.Height(34f)))
        {
            CreateWeaponAsset();
        }
    }

    private void DrawUtilitiesTab()
    {
        EditorGUILayout.LabelField("Сервисные инструменты", EditorStyles.boldLabel);
        EditorGUILayout.Space(6f);

        if (GUILayout.Button("Разделить / Обновить префабы всех игровых кораблей", GUILayout.Height(30f)))
        {
            string log = ShipPrefabSplitterUtility.SplitAllAvailableShipPrefabs();
            Debug.Log(log);
            EditorUtility.DisplayDialog("Готово", "Префабы кораблей проверены и обновлены.", "OK");
        }

        EditorGUILayout.Space(4f);
        if (GUILayout.Button("Пересобрать визуал ShipDock", GUILayout.Height(30f)))
        {
            ShipDockPrefabBuilder.Rebuild();
        }
    }

    private void ApplyShipClassPreset(ShipClass cls)
    {
        switch (cls)
        {
            case ShipClass.Light:
                maxShield = 360f; maxArmor = 260f; maxHull = 180f; maxSpeed = 7.4f; capacitor = 850f;
                weaponSlots = 3; moduleSlots = 4; droneSlots = 1;
                break;
            case ShipClass.Medium:
                maxShield = 640f; maxArmor = 480f; maxHull = 340f; maxSpeed = 6.2f; capacitor = 1150f;
                weaponSlots = 4; moduleSlots = 4; droneSlots = 2;
                break;
            case ShipClass.Destroyer:
                maxShield = 1100f; maxArmor = 850f; maxHull = 600f; maxSpeed = 5.2f; capacitor = 1500f;
                weaponSlots = 6; moduleSlots = 5; droneSlots = 2;
                break;
            case ShipClass.Heavy:
                maxShield = 1800f; maxArmor = 1450f; maxHull = 1050f; maxSpeed = 4.4f; capacitor = 1900f;
                weaponSlots = 8; moduleSlots = 5; droneSlots = 3;
                break;
            case ShipClass.Dreadnought:
                maxShield = 3200f; maxArmor = 2600f; maxHull = 1900f; maxSpeed = 3.7f; capacitor = 2500f;
                weaponSlots = 10; moduleSlots = 6; droneSlots = 4;
                break;
        }
    }

    private void CreateShipAssetAndPrefab()
    {
        string cleanId = string.IsNullOrWhiteSpace(shipAssetId) ? "Ship_New" : shipAssetId.Trim().Replace(" ", "_");
        string folderKey = isEnemyShip ? "Enemies" : shipClass.ToString();
        string dataDir = $"Assets/DataSO/Ships/{folderKey}";
        string prefabDir = $"Assets/Prefabs/Ships/{folderKey}";
        EnsureDir(dataDir);
        EnsureDir(prefabDir);

        string soPath = AssetDatabase.GenerateUniqueAssetPath($"{dataDir}/{cleanId}.asset");
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{prefabDir}/{cleanId}_Prefab.prefab");

        ShipDataSO so = CreateInstance<ShipDataSO>();
        so.displayName = string.IsNullOrWhiteSpace(shipDisplayName) ? cleanId : shipDisplayName.Trim();
        so.roleRu = shipRoleRu;
        so.descriptionRu = shipDescRu;
        so.shipClass = shipClass;
        so.maxShield = Mathf.Max(50f, maxShield);
        so.maxArmor = Mathf.Max(50f, maxArmor);
        so.maxHull = Mathf.Max(50f, maxHull);
        so.maxSpeed = Mathf.Max(1f, maxSpeed);
        so.capacitor = Mathf.Max(100f, capacitor);
        so.weaponSlotCount = weaponSlots;
        so.moduleSlotCount = moduleSlots;
        so.maxDroneSlots = droneSlots;
        so.startingDroneCount = Mathf.Min(1, droneSlots);
        so.accentColor = shipAccentColor;
        so.shipAbility = shipAbility;
        so.shipAbilityDisplayName = ShipSkillLoadoutService.GetSkillDisplayName(shipAbility, true);
        so.hullSpriteOverride = shipBodySprite;
        so.shipIcon = shipIconSprite != null ? shipIconSprite : shipBodySprite;

        string templatePath = shipClass == ShipClass.Light
            ? "Assets/Prefabs/Ships/Light/AeXia_Prefab.prefab"
            : "Assets/Prefabs/Ships/Light/Aegis_Prefab.prefab";
        so.shipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(templatePath);

        AssetDatabase.CreateAsset(so, soPath);
        AssetDatabase.SaveAssets();

        string prefabLog = ShipPrefabSplitterUtility.EnsureDedicatedPrefabForShip(so, prefabPath);
        AssetDatabase.SaveAssets();

        if (!isEnemyShip && addToSceneAvailableShips)
        {
            SpaceCombatSceneController ctrl = UnityEngine.Object.FindAnyObjectByType<SpaceCombatSceneController>();
            if (ctrl != null)
            {
                FieldInfo field = typeof(SpaceCombatSceneController).GetField("availableShips", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field?.GetValue(ctrl) is List<ShipDataSO> list && !list.Contains(so))
                {
                    list.Add(so);
                    EditorUtility.SetDirty(ctrl);
                }
            }
        }

        Selection.activeObject = so;
        EditorGUIUtility.PingObject(so);
        Debug.Log($"Created Ship SO={soPath} | {prefabLog}", so);
    }

    private void CreateWeaponAsset()
    {
        string cleanId = string.IsNullOrWhiteSpace(weaponAssetId) ? "Weapon_New" : weaponAssetId.Trim().Replace(" ", "_");
        string dir = "Assets/DataSO/Weapons";
        EnsureDir(dir);
        string path = AssetDatabase.GenerateUniqueAssetPath($"{dir}/{cleanId}.asset");

        WeaponDataSO w = CreateInstance<WeaponDataSO>();
        w.name = string.IsNullOrWhiteSpace(weaponDisplayName) ? cleanId : weaponDisplayName.Trim();
        w.fireMode = weaponFireMode;
        w.requiredClass = weaponRequiredClass;
        w.slotWidth = weaponGridWidth;
        w.slotHeight = weaponGridHeight;
        w.damage = Mathf.Max(1f, weaponDamage);
        w.fireRate = Mathf.Max(0.1f, weaponFireRate);
        w.maxRange = Mathf.Max(1f, weaponRange);
        w.missileExplosionRadius = Mathf.Max(0f, weaponExplosionRadius);
        w.icon = weaponIcon;

        AssetDatabase.CreateAsset(w, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = w;
        EditorGUIUtility.PingObject(w);
        Debug.Log($"Created WeaponDataSO at {path}", w);
    }

    private static void EnsureDir(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
        {
            EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
