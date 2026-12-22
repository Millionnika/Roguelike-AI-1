using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Единое окно-мастер в Tools/Roguelike/Content Creator для быстрого создания
/// кораблей, оружия и элементов UI (панелей и кнопок) прямо в редакторе.
/// </summary>
public sealed class RoguelikeContentCreatorWindow : EditorWindow
{
    private int selectedTab;
    private readonly string[] tabs = { "Корабль", "Оружие", "Окружение", "UI Меню / Кнопка" };

    // Поля для создания корабля
    private string shipName = "Новый Корабль";
    private ShipClass shipClass = ShipClass.Light;
    private int shipPresetIndex;
    private readonly string[] shipPresetLabels =
    {
        "Лёгкий истребитель (Scale 0.92)",
        "Средний фрегат (Scale 1.08)",
        "Эсминец (Scale 1.18)",
        "Тяжёлый крейсер (Scale 1.32)",
        "Дредноут / Титан (Scale 1.45)"
    };
    private float shipHullScale = 0.94f;
    private float shipShield = 4000f;
    private float shipArmor = 2800f;
    private float shipHull = 2000f;
    private float shipSpeed = 7.5f;
    private int shipWeaponSlots = 3;
    private int shipModuleSlots = 5;
    private int shipDrones = 1;
    private Sprite shipSprite;
    private bool addShipToScenes = true;

    // Поля для создания окружения по стандартным пропорциям
    private int envTemplateIndex;
    private readonly string[] envTemplates =
    {
        "Планета (фон) — Scale 5.5, Alpha 0.28, Order -55",
        "Гигантский обломок / Луна — Scale 2.0, Alpha 0.18, Order -28",
        "Астероид (передний фон) — Scale 0.6, Alpha 0.24, Order -6",
        "Космическая станция — Scale 2.0, Order 0"
    };
    private Sprite envSprite;
    private float envScale = 5.5f;

    // Поля для создания оружия
    private string weaponName = "Новое Оружие";
    private ModuleRarity weaponRarity = ModuleRarity.Rare;
    private float weaponDamage = 55f;
    private float weaponCooldown = 0.4f;
    private float weaponRange = 9f;
    private int weaponTemplateIndex;
    private readonly string[] weaponTemplates = { "Плазма", "Миниган", "Лазер", "Ракета", "Рельсотрон" };

    // Поля для создания UI
    private string uiElementName = "CustomButton";
    private string uiElementText = "НОВАЯ КНОПКА";
    private Vector2 uiPosition = new Vector2(0f, 0f);
    private Vector2 uiSize = new Vector2(180f, 44f);
    private bool uiIsPanel;

    [MenuItem("Tools/Roguelike/Content Creator (Корабли, Оружие, UI)")]
    public static void OpenWindow()
    {
        RoguelikeContentCreatorWindow win = GetWindow<RoguelikeContentCreatorWindow>("Content Creator");
        win.minSize = new Vector2(420f, 440f);
        win.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);
        selectedTab = GUILayout.Toolbar(selectedTab, tabs, GUILayout.Height(28));
        EditorGUILayout.Space(10);

        switch (selectedTab)
        {
            case 0: DrawShipTab(); break;
            case 1: DrawWeaponTab(); break;
            case 2: DrawEnvironmentTab(); break;
            case 3: DrawUiTab(); break;
        }
    }

    private void DrawShipTab()
    {
        EditorGUILayout.LabelField("Создание нового корабля игрока", EditorStyles.boldLabel);
        int nextPreset = EditorGUILayout.Popup("Шаблон пропорций", shipPresetIndex, shipPresetLabels);
        if (nextPreset != shipPresetIndex || GUILayout.Button("Применить шаблон пропорций", GUILayout.Height(24)))
        {
            shipPresetIndex = nextPreset;
            ApplyShipProportionPreset(shipPresetIndex);
        }

        shipName = EditorGUILayout.TextField("Название", shipName);
        shipClass = (ShipClass)EditorGUILayout.EnumPopup("Класс", shipClass);
        shipHullScale = EditorGUILayout.Slider("Масштаб корпуса (Hull Scale)", shipHullScale, 0.7f, 1.8f);
        shipShield = EditorGUILayout.FloatField("Щит", shipShield);
        shipArmor = EditorGUILayout.FloatField("Броня", shipArmor);
        shipHull = EditorGUILayout.FloatField("Корпус", shipHull);
        shipSpeed = EditorGUILayout.FloatField("Скорость", shipSpeed);
        shipWeaponSlots = EditorGUILayout.IntSlider("Слоты оружия", shipWeaponSlots, 1, 6);
        shipModuleSlots = EditorGUILayout.IntSlider("Слоты модулей", shipModuleSlots, 1, 8);
        shipDrones = EditorGUILayout.IntSlider("Стартовые дроны", shipDrones, 1, 4);
        shipSprite = (Sprite)EditorGUILayout.ObjectField("Спрайт (опционально)", shipSprite, typeof(Sprite), false);
        addShipToScenes = EditorGUILayout.Toggle("Добавить в GameScene/MainMenu", addShipToScenes);

        EditorGUILayout.Space(12);
        if (GUILayout.Button("Создать Корабль", GUILayout.Height(36)))
        {
            CreateShipAsset();
        }
    }

    private void DrawWeaponTab()
    {
        EditorGUILayout.LabelField("Создание нового оружия", EditorStyles.boldLabel);
        weaponName = EditorGUILayout.TextField("Название", weaponName);
        weaponRarity = (ModuleRarity)EditorGUILayout.EnumPopup("Редкость", weaponRarity);
        weaponTemplateIndex = EditorGUILayout.Popup("База снаряда", weaponTemplateIndex, weaponTemplates);
        weaponDamage = EditorGUILayout.FloatField("Урон", weaponDamage);
        weaponCooldown = EditorGUILayout.FloatField("Перезарядка (с)", weaponCooldown);
        weaponRange = EditorGUILayout.FloatField("Дальность", weaponRange);

        EditorGUILayout.Space(12);
        if (GUILayout.Button("Создать Оружие (и добавить в Resources)", GUILayout.Height(36)))
        {
            CreateWeaponAsset();
        }
    }

    private void DrawUiTab()
    {
        EditorGUILayout.LabelField("Создание UI элемента на сцене", EditorStyles.boldLabel);
        uiIsPanel = EditorGUILayout.Toggle("Создать Панель (вместо Кнопки)", uiIsPanel);
        uiElementName = EditorGUILayout.TextField("Имя объекта", uiElementName);
        uiElementText = EditorGUILayout.TextField(uiIsPanel ? "Заголовок панели" : "Текст кнопки", uiElementText);
        uiPosition = EditorGUILayout.Vector2Field("Позиция (Anchored)", uiPosition);
        uiSize = EditorGUILayout.Vector2Field("Размер (Width, Height)", uiSize);

        EditorGUILayout.Space(12);
        if (GUILayout.Button("Добавить на Canvas (InspectorUI)", GUILayout.Height(36)))
        {
            CreateUiElementOnCanvas();
        }
    }

    private void CreateShipAsset()
    {
        ShipDataSO src = AssetDatabase.LoadAssetAtPath<ShipDataSO>("Assets/DataSO/Ships/Aegis/Aegis_ShipData.asset");
        if (src == null)
        {
            EditorUtility.DisplayDialog("Ошибка", "Не найден шаблон Aegis_ShipData.asset", "OK");
            return;
        }

        string safeName = SanitizeFileName(shipName);
        string assetPath = "Assets/DataSO/Ships/Aegis/Ship_" + safeName + ".asset";
        AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(src), assetPath);
        AssetDatabase.SaveAssets();

        ShipDataSO ship = AssetDatabase.LoadAssetAtPath<ShipDataSO>(assetPath);
        ship.displayName = shipName;
        ship.shipClass = shipClass;
        ship.hullVisualScale = shipHullScale;
        ship.maxShield = shipShield;
        ship.maxArmor = shipArmor;
        ship.maxHull = shipHull;
        ship.maxSpeed = shipSpeed;
        ship.weaponSlotCount = shipWeaponSlots;
        ship.moduleSlotCount = shipModuleSlots;
        ship.startingDroneCount = shipDrones;
        if (shipSprite != null)
        {
            ship.shipIcon = shipSprite;
            ship.hullSpriteOverride = shipSprite;
        }

        EditorUtility.SetDirty(ship);
        AssetDatabase.SaveAssets();

        if (addShipToScenes)
        {
            AddShipToCurrentSceneControllers(ship);
        }

        Selection.activeObject = ship;
        EditorUtility.DisplayDialog("Готово", "Создан корабль: " + assetPath, "OK");
    }

    private void ApplyShipProportionPreset(int preset)
    {
        switch (preset)
        {
            case 0: // Light Fighter
                shipClass = ShipClass.Light; shipHullScale = 0.92f; shipSpeed = 8.8f; shipShield = 3600f; shipArmor = 2400f; shipHull = 1800f; shipWeaponSlots = 3; shipModuleSlots = 5; shipDrones = 1; break;
            case 1: // Medium Frigate
                shipClass = ShipClass.Medium; shipHullScale = 1.08f; shipSpeed = 6.6f; shipShield = 5200f; shipArmor = 3800f; shipHull = 2800f; shipWeaponSlots = 6; shipModuleSlots = 6; shipDrones = 2; break;
            case 2: // Destroyer
                shipClass = ShipClass.Destroyer; shipHullScale = 1.18f; shipSpeed = 6.2f; shipShield = 6400f; shipArmor = 4800f; shipHull = 3600f; shipWeaponSlots = 8; shipModuleSlots = 6; shipDrones = 2; break;
            case 3: // Heavy Cruiser
                shipClass = ShipClass.Heavy; shipHullScale = 1.32f; shipSpeed = 5.2f; shipShield = 8200f; shipArmor = 6200f; shipHull = 4800f; shipWeaponSlots = 10; shipModuleSlots = 7; shipDrones = 3; break;
            default: // Dreadnought
                shipClass = ShipClass.Dreadnought; shipHullScale = 1.45f; shipSpeed = 4.6f; shipShield = 11000f; shipArmor = 8400f; shipHull = 6500f; shipWeaponSlots = 10; shipModuleSlots = 8; shipDrones = 4; break;
        }
    }

    private void DrawEnvironmentTab()
    {
        EditorGUILayout.LabelField("Шаблоны пропорций окружения (Планеты / Станции / Астероиды)", EditorStyles.boldLabel);
        int next = EditorGUILayout.Popup("Шаблон объекта", envTemplateIndex, envTemplates);
        if (next != envTemplateIndex)
        {
            envTemplateIndex = next;
            envScale = envTemplateIndex == 0 ? 5.5f : envTemplateIndex == 1 ? 2.0f : envTemplateIndex == 2 ? 0.6f : 2.0f;
        }
        envSprite = (Sprite)EditorGUILayout.ObjectField("Спрайт объекта", envSprite, typeof(Sprite), false);
        envScale = EditorGUILayout.Slider("Масштаб (Scale)", envScale, 0.2f, 12f);

        EditorGUILayout.HelpBox("Эталонные пропорции проекта:\n• Игрок (Лёгкий–Дредноут): Scale 0.9 – 1.45 (~1.5 – 4.5 ед.)\n• Станция / База: Scale 1.8 – 2.6 (~6 – 8 ед.)\n• Планета на фоне: Scale 4.2 – 7.8 (Order -55, Alpha 0.28)", MessageType.Info);

        if (GUILayout.Button("Создать объект окружения на сцене", GUILayout.Height(36)))
        {
            CreateEnvironmentObjectOnScene();
        }
    }

    private void CreateEnvironmentObjectOnScene()
    {
        GameObject go = new GameObject("EnvObject_" + envTemplateIndex);
        go.transform.localScale = Vector3.one * envScale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = envSprite;
        sr.sortingOrder = envTemplateIndex == 0 ? -55 : envTemplateIndex == 1 ? -28 : envTemplateIndex == 2 ? -6 : 0;
        float alpha = envTemplateIndex == 0 ? 0.28f : envTemplateIndex == 1 ? 0.18f : envTemplateIndex == 2 ? 0.22f : 1f;
        sr.color = new Color(0.88f, 0.93f, 1f, alpha);
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    private void CreateWeaponAsset()
    {
        string[] srcPaths =
        {
            "Assets/DataSO/Weapons/PlazmaV1/PlazmaV1_WeaponData.asset",
            "Assets/DataSO/Weapons/Minigan505/Minigan505_WeaponData.asset",
            "Assets/DataSO/Weapons/l_Laser/l_Laser_WeaponData.asset",
            "Assets/DataSO/Weapons/Missile/Missile.asset",
            "Assets/DataSO/Weapons/Рельсотрончик/Рельсотрончик_WeaponData.asset"
        };
        string srcPath = srcPaths[Mathf.Clamp(weaponTemplateIndex, 0, srcPaths.Length - 1)];
        WeaponDataSO src = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(srcPath);
        if (src == null)
        {
            EditorUtility.DisplayDialog("Ошибка", "Не найден шаблон оружия: " + srcPath, "OK");
            return;
        }

        string safeName = SanitizeFileName(weaponName);
        string resDir = "Assets/Resources/Weapons";
        if (!Directory.Exists(resDir)) Directory.CreateDirectory(resDir);
        string assetPath = resDir + "/Weapon_" + safeName + ".asset";
        AssetDatabase.CopyAsset(srcPath, assetPath);
        AssetDatabase.SaveAssets();

        WeaponDataSO w = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(assetPath);
        w.name = weaponName;
        w.rarity = weaponRarity;
        w.damage = weaponDamage;
        w.cooldown = weaponCooldown;
        w.maxRange = weaponRange;
        EditorUtility.SetDirty(w);
        AssetDatabase.SaveAssets();

        Selection.activeObject = w;
        EditorUtility.DisplayDialog("Готово", "Создано оружие в Resources: " + assetPath, "OK");
    }

    private void CreateUiElementOnCanvas()
    {
        GameObject ui = GameObject.Find("InspectorUI");
        if (ui == null)
        {
            Canvas c = FindAnyObjectByType<Canvas>();
            ui = c != null ? c.gameObject : null;
        }
        if (ui == null)
        {
            EditorUtility.DisplayDialog("Ошибка", "На текущей сцене не найден Canvas / InspectorUI.", "OK");
            return;
        }

        if (uiIsPanel)
        {
            RectTransform frame = MenuTheme.CreateFrame(ui.transform, uiElementName, MenuTheme.WindowBg, MenuTheme.AccentFrameOutline);
            frame.anchorMin = new Vector2(0.5f, 0.5f);
            frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.pivot = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = uiPosition;
            frame.sizeDelta = uiSize;
            MenuTheme.CreateFrameHeader(frame, uiElementText, MenuTheme.AccentFrameOutline);
            Selection.activeGameObject = frame.gameObject;
        }
        else
        {
            UiButtonView btn = MenuTheme.CreateButton(ui.transform, uiElementName, uiElementText, new Vector2(0.5f, 0.5f), uiPosition, uiSize, null, false, 14);
            Selection.activeGameObject = btn.Rect.gameObject;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    private static void AddShipToCurrentSceneControllers(ShipDataSO ship)
    {
        foreach (var c in FindObjectsByType<SpaceCombatSceneController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(c);
            var prop = so.FindProperty("availableShips");
            if (prop != null && prop.isArray)
            {
                prop.InsertArrayElementAtIndex(prop.arraySize);
                prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = ship;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(c);
            }
        }
    }

    private static string SanitizeFileName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Custom_" + Random.Range(100, 999);
        foreach (char ch in Path.GetInvalidFileNameChars()) raw = raw.Replace(ch, '_');
        return raw.Replace(' ', '_');
    }
}
