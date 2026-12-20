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
    private readonly string[] tabs = { "Корабль", "Оружие", "UI Меню / Кнопка" };

    // Поля для создания корабля
    private string shipName = "Новый Корабль";
    private ShipClass shipClass = ShipClass.Light;
    private float shipShield = 4000f;
    private float shipArmor = 2800f;
    private float shipHull = 2000f;
    private float shipSpeed = 7.5f;
    private int shipWeaponSlots = 3;
    private int shipModuleSlots = 5;
    private int shipDrones = 1;
    private Sprite shipSprite;
    private bool addShipToScenes = true;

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
            case 2: DrawUiTab(); break;
        }
    }

    private void DrawShipTab()
    {
        EditorGUILayout.LabelField("Создание нового корабля игрока", EditorStyles.boldLabel);
        shipName = EditorGUILayout.TextField("Название", shipName);
        shipClass = (ShipClass)EditorGUILayout.EnumPopup("Класс", shipClass);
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
        ship.maxShield = shipShield;
        ship.maxArmor = shipArmor;
        ship.maxHull = shipHull;
        ship.maxSpeed = shipSpeed;
        ship.weaponSlotCount = shipWeaponSlots;
        ship.moduleSlotCount = shipModuleSlots;
        ship.startingDroneCount = shipDrones;
        if (shipSprite != null) ship.shipIcon = shipSprite;

        EditorUtility.SetDirty(ship);
        AssetDatabase.SaveAssets();

        if (addShipToScenes)
        {
            AddShipToCurrentSceneControllers(ship);
        }

        Selection.activeObject = ship;
        EditorUtility.DisplayDialog("Готово", "Создан корабль: " + assetPath, "OK");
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
