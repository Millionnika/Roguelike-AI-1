using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Редакторный сборщик единого префаба меню (Assets/Prefabs/UI/UnifiedGameMenu.prefab)
/// в стиле EquipmentMenu и интегратор в сцены MainMenuScene и GameScene.
/// </summary>
public static class UnifiedMenuPrefabBuilder
{
    public const string PrefabPath = "Assets/Prefabs/UI/UnifiedGameMenu.prefab";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenuScene.unity";
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string ShipsDataDir = "Assets/DataSO/Ships";

    //[MenuItem("Tools/Roguelike/UI/Build Unified Menu Prefab")]
    public static void BuildPrefabMenuItem()
    {
        GameObject prefab = BuildOrUpdatePrefab();
        if (prefab != null)
        {
            Selection.activeObject = prefab;
            Debug.Log("UnifiedMenuPrefabBuilder: префаб сохранён -> " + PrefabPath);
        }
    }

    //[MenuItem("Tools/Roguelike/UI/Apply Unified Menu To Scenes")]
    public static void ApplyToScenesMenuItem()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("UnifiedMenuPrefabBuilder: остановите Play Mode перед применением префаба к сценам.");
            return;
        }

        GameObject prefab = BuildOrUpdatePrefab();
        if (prefab == null)
        {
            Debug.LogError("UnifiedMenuPrefabBuilder: не удалось создать префаб " + PrefabPath);
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string originalScenePath = SceneManager.GetActiveScene().path;
        List<ShipDataSO> playerShips = CollectPlayerShipsFromAssets();

        ApplyToGameScene(prefab, playerShips);
        ApplyToMainMenuScene(prefab, playerShips);

        if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
        {
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
        }

        Debug.Log("UnifiedMenuPrefabBuilder: единое меню применено к GameScene и MainMenuScene.");
    }

    public static GameObject BuildOrUpdatePrefab()
    {
        string directory = Path.GetDirectoryName(PrefabPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        List<ShipDataSO> previewShips = CollectPlayerShipsFromAssets();
        GameObject root = new GameObject("UnifiedGameMenu", typeof(RectTransform));
        GameObject tempHolders = new GameObject("TempMenuBuilders");
        try
        {
            MenuTheme.Stretch(root);

            // 1. StartMenu (главный экран + ангар + настройки)
            StartMenuPresenter startTemp = tempHolders.AddComponent<StartMenuPresenter>();
            startTemp.Initialize(null, null, null, key => key, _ => string.Empty, _ => string.Empty, GameSettingsService.FpsOptions);
            startTemp.Build(root.transform, previewShips);
            startTemp.Refresh(previewShips, 0, false, true, 2, false, 100, ControlSchemeMode.Auto);

            // 2. PauseButton + PauseMenu (главная страница паузы + встроенные настройки)
            PauseMenuPresenter pauseTemp = tempHolders.AddComponent<PauseMenuPresenter>();
            pauseTemp.Initialize(key => key);
            pauseTemp.Build(root.transform, null, null, null);
            pauseTemp.RefreshLocalizedTexts();
            pauseTemp.RefreshSettings(true, 2, 100, ControlSchemeMode.Auto);

            // 3. GameOverPanel
            GameOverPresenter gameOverTemp = tempHolders.AddComponent<GameOverPresenter>();
            gameOverTemp.Initialize(key => key);
            gameOverTemp.Build(root.transform, null, null, null);
            gameOverTemp.RefreshLocalizedTexts();

            // 4. ConfirmationPanel
            ConfirmationDialogPresenter confirmTemp = tempHolders.AddComponent<ConfirmationDialogPresenter>();
            confirmTemp.Initialize(key => key);
            confirmTemp.Build(root.transform, null, null, null);
            confirmTemp.RefreshLocalizedTexts();

            // Устанавливаем стартовые состояния видимости в префабе
            SetChildActive(root.transform, "PauseButton", true);
            SetChildActive(root.transform, "StartMenu", false);
            SetChildActive(root.transform, "PauseMenu", false);
            SetChildActive(root.transform, "GameOverPanel", false);
            SetChildActive(root.transform, "ConfirmationPanel", false);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return savedPrefab;
        }
        finally
        {
            Object.DestroyImmediate(tempHolders);
            Object.DestroyImmediate(root);
        }
    }

    private static List<ShipDataSO> CollectPlayerShipsFromAssets()
    {
        var result = new List<ShipDataSO>();
        if (!Directory.Exists(ShipsDataDir))
        {
            return result;
        }

        string[] guids = AssetDatabase.FindAssets("t:ShipDataSO", new[] { ShipsDataDir });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (path.Contains("/Boss/") || path.Contains("/Dron_L1/"))
            {
                continue;
            }

            ShipDataSO ship = AssetDatabase.LoadAssetAtPath<ShipDataSO>(path);
            if (ship != null)
            {
                result.Add(ship);
            }
        }

        return result;
    }

    private static void ApplyToGameScene(GameObject prefab, List<ShipDataSO> playerShips)
    {
        if (!File.Exists(GameScenePath))
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        GameObject inspectorUi = GameObject.Find("InspectorUI");
        if (inspectorUi == null)
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            inspectorUi = canvas != null ? canvas.gameObject : null;
        }

        if (inspectorUi == null)
        {
            Debug.LogWarning("UnifiedMenuPrefabBuilder: InspectorUI не найден в GameScene.");
            return;
        }

        RemoveOldMenuChildren(inspectorUi.transform);
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, inspectorUi.transform) as GameObject;
        if (instance == null)
        {
            return;
        }
        instance.transform.SetAsLastSibling();

        StartMenuPresenter startMenu = Object.FindAnyObjectByType<StartMenuPresenter>(FindObjectsInactive.Include);
        if (startMenu != null)
        {
            SerializedObject so = new SerializedObject(startMenu);
            so.FindProperty("startMenuObject").objectReferenceValue = MenuTheme.FindUiPanel(instance.transform, "StartMenu")?.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        PauseMenuPresenter pauseMenu = Object.FindAnyObjectByType<PauseMenuPresenter>(FindObjectsInactive.Include);
        if (pauseMenu != null)
        {
            SerializedObject so = new SerializedObject(pauseMenu);
            so.FindProperty("pauseMenuObject").objectReferenceValue = MenuTheme.FindUiPanel(instance.transform, "PauseMenu")?.gameObject;
            Transform pauseBtn = MenuTheme.FindUiPanel(instance.transform, "PauseButton");
            so.FindProperty("pauseHudButtonRect").objectReferenceValue = pauseBtn != null ? pauseBtn.GetComponent<RectTransform>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        GameOverPresenter gameOver = Object.FindAnyObjectByType<GameOverPresenter>(FindObjectsInactive.Include);
        if (gameOver != null)
        {
            SerializedObject so = new SerializedObject(gameOver);
            so.FindProperty("panelObject").objectReferenceValue = MenuTheme.FindUiPanel(instance.transform, "GameOverPanel")?.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        ConfirmationDialogPresenter confirm = Object.FindAnyObjectByType<ConfirmationDialogPresenter>(FindObjectsInactive.Include);
        if (confirm != null)
        {
            SerializedObject so = new SerializedObject(confirm);
            so.FindProperty("panelObject").objectReferenceValue = MenuTheme.FindUiPanel(instance.transform, "ConfirmationPanel")?.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Если в GameScene в availableShips меньше кораблей, чем найдено, дополним список?
        // Оставляем текущий список GameScene нетронутым, если он не пустой, чтобы не менять баланс владельца без спроса.
        SpaceCombatSceneController sceneCtrl = Object.FindAnyObjectByType<SpaceCombatSceneController>(FindObjectsInactive.Include);
        if (sceneCtrl != null)
        {
            SerializedObject ctrlSo = new SerializedObject(sceneCtrl);
            SerializedProperty directProp = ctrlSo.FindProperty("startDirectlyFromExternalMenu");
            if (directProp != null)
            {
                directProp.boolValue = true;
            }

            if (playerShips != null && playerShips.Count > 0)
            {
                SerializedProperty shipsProp = ctrlSo.FindProperty("availableShips");
                if (shipsProp != null && shipsProp.arraySize == 0)
                {
                    for (int i = 0; i < playerShips.Count; i++)
                    {
                        shipsProp.InsertArrayElementAtIndex(i);
                        shipsProp.GetArrayElementAtIndex(i).objectReferenceValue = playerShips[i];
                    }
                }
            }

            ctrlSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ApplyToMainMenuScene(GameObject prefab, List<ShipDataSO> fallbackShips)
    {
        if (!File.Exists(MainMenuScenePath))
        {
            return;
        }

        // Берём актуальный список кораблей из GameScene, чтобы главное меню и игра совпадали 1-в-1.
        List<ShipDataSO> syncedShips = CollectGameSceneShips();
        if (syncedShips.Count == 0)
        {
            syncedShips = fallbackShips;
        }

        Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null)
        {
            Debug.LogWarning("UnifiedMenuPrefabBuilder: Canvas не найден в MainMenuScene.");
            return;
        }

        RemoveOldMenuChildren(canvas.transform);
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, canvas.transform) as GameObject;
        if (instance == null)
        {
            return;
        }

        SetChildActive(instance.transform, "PauseButton", false);
        SetChildActive(instance.transform, "StartMenu", true);

        MainMenuSharedStartMenuController controller = Object.FindAnyObjectByType<MainMenuSharedStartMenuController>(FindObjectsInactive.Include);
        if (controller != null)
        {
            StartMenuPresenter startMenu = controller.GetComponent<StartMenuPresenter>() ?? Object.FindAnyObjectByType<StartMenuPresenter>(FindObjectsInactive.Include);
            ConfirmationDialogPresenter confirm = controller.GetComponent<ConfirmationDialogPresenter>() ?? controller.gameObject.AddComponent<ConfirmationDialogPresenter>();

            if (startMenu != null)
            {
                SerializedObject smSo = new SerializedObject(startMenu);
                smSo.FindProperty("startMenuObject").objectReferenceValue = MenuTheme.FindUiPanel(instance.transform, "StartMenu")?.gameObject;
                smSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (confirm != null)
            {
                SerializedObject cSo = new SerializedObject(confirm);
                cSo.FindProperty("panelObject").objectReferenceValue = MenuTheme.FindUiPanel(instance.transform, "ConfirmationPanel")?.gameObject;
                cSo.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("menuCanvas").objectReferenceValue = canvas;
            ctrlSo.FindProperty("startMenuPresenter").objectReferenceValue = startMenu;
            ctrlSo.FindProperty("confirmationDialogPresenter").objectReferenceValue = confirm;

            if (syncedShips != null && syncedShips.Count > 0)
            {
                SerializedProperty shipsProp = ctrlSo.FindProperty("availableShips");
                shipsProp.ClearArray();
                for (int i = 0; i < syncedShips.Count; i++)
                {
                    shipsProp.InsertArrayElementAtIndex(i);
                    shipsProp.GetArrayElementAtIndex(i).objectReferenceValue = syncedShips[i];
                }
            }

            ctrlSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static List<ShipDataSO> CollectGameSceneShips()
    {
        var result = new List<ShipDataSO>();
        if (!File.Exists(GameScenePath))
        {
            return result;
        }

        Scene gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        SpaceCombatSceneController sceneCtrl = Object.FindAnyObjectByType<SpaceCombatSceneController>(FindObjectsInactive.Include);
        if (sceneCtrl != null)
        {
            SerializedObject so = new SerializedObject(sceneCtrl);
            SerializedProperty shipsProp = so.FindProperty("availableShips");
            if (shipsProp != null)
            {
                for (int i = 0; i < shipsProp.arraySize; i++)
                {
                    ShipDataSO ship = shipsProp.GetArrayElementAtIndex(i).objectReferenceValue as ShipDataSO;
                    if (ship != null && !result.Contains(ship))
                    {
                        result.Add(ship);
                    }
                }
            }
        }

        if (gameScene.IsValid())
        {
            // Ничего не меняем в GameScene здесь
        }

        return result;
    }

    private static void RemoveOldMenuChildren(Transform uiRoot)
    {
        string[] legacyNames =
        {
            "UnifiedGameMenu",
            "StartMenu",
            "PauseMenu",
            "PauseButton",
            "GameOverPanel",
            "ConfirmationPanel"
        };

        for (int i = 0; i < legacyNames.Length; i++)
        {
            Transform existing = uiRoot.Find(legacyNames[i]);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
        }
    }

    private static void SetChildActive(Transform parent, string name, bool active)
    {
        Transform child = parent != null ? parent.Find(name) : null;
        if (child != null)
        {
            child.gameObject.SetActive(active);
        }
    }
}
