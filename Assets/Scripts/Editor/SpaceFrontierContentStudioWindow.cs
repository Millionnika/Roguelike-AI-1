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
public sealed partial class SpaceFrontierContentStudioWindow : EditorWindow
{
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
        win.minSize = new Vector2(960f, 540f);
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
        AssetDatabase.SaveAssetIfDirty(so);

        string prefabLog = ShipPrefabSplitterUtility.EnsureDedicatedPrefabForShip(so, prefabPath);
        AssetDatabase.SaveAssetIfDirty(so);

        if (!isEnemyShip && addToSceneAvailableShips)
        {
            SpaceCombatSceneController ctrl = UnityEngine.Object.FindAnyObjectByType<SpaceCombatSceneController>();
            if (ctrl != null)
            {
                var serialized = new SerializedObject(ctrl);
                var list = serialized.FindProperty("availableShips");
                if (list != null && list.isArray)
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize-1).objectReferenceValue = so;
                    serialized.ApplyModifiedProperties();
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
                }
            }
        }

        Selection.activeObject = so;
        OpenCreated(soPath);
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
        AssetDatabase.SaveAssetIfDirty(w);
        Selection.activeObject = w;
        OpenCreated(path);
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
