using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class SpaceCombatSceneController
{
    private void RefreshLocalizedTexts()
    {
        combatHudPresenter?.RefreshLocalizedTexts();
        pauseMenuPresenter?.RefreshLocalizedTexts();
        RefreshPauseMenuSettings();
        RefreshPauseRunSummary();
        perkSelectionPresenter?.RefreshLocalizedTexts();
        gameOverPresenter?.RefreshLocalizedTexts();
        confirmationDialogPresenter?.RefreshLocalizedTexts();
        RefreshAutoPilotButton();

        RefreshStartMenuPresenter();
    }

    private void ShowStartMenu(bool show)
    {
        if (show)
        {
            startMenuPresenter?.Show();
            RefreshStartMenuPresenter();
        }
        else
        {
            startMenuPresenter?.Hide();
        }
    }

    private void RefreshStartMenuPresenter()
    {
        if (startMenuPresenter == null)
        {
            return;
        }

        startMenuPresenter.Refresh(
            availableShips,
            selectedShipIndex,
            false,
            currentLanguage == LanguageOption.RU,
            selectedFpsIndex,
            useVirtualJoystick,
            Mathf.RoundToInt(masterVolume * 100f),
            GameSettingsService.ControlMode);
    }

    private void RefreshPauseMenuSettings()
    {
        pauseMenuPresenter?.RefreshSettings(
            currentLanguage == LanguageOption.RU,
            selectedFpsIndex,
            Mathf.RoundToInt(masterVolume * 100f),
            GameSettingsService.ControlMode);
    }

    private void RefreshPauseRunSummary()
    {
        if (pauseMenuPresenter == null)
        {
            return;
        }

        ShipDataSO ship = availableShips != null && selectedShipIndex >= 0 && selectedShipIndex < availableShips.Count
            ? availableShips[selectedShipIndex]
            : null;
        string shipLabel = ship != null && !string.IsNullOrWhiteSpace(ship.displayName)
            ? Localize("ship_label") + ship.displayName
            : string.Empty;
        string sectorLabel = currentLanguage == LanguageOption.RU
            ? "Волна: " + wave
            : "Wave: " + wave;
        pauseMenuPresenter.UpdateRunSummary(shipLabel, sectorLabel);
    }

    private void OpenEquipmentFromPause()
    {
        SetPaused(false);
        ToggleEquipmentMenu();
    }

    private void BuildHud()
    {
        EnsureEventSystemForHud();
        Transform uiRoot = ResolveInspectorUiRoot();
        GameObject canvasObject = uiRoot.gameObject;
        hudCanvas = canvasObject.GetComponent<Canvas>();
        if (hudCanvas == null)
        {
            hudCanvas = canvasObject.AddComponent<Canvas>();
        }
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

        bool hasAuthoredHud = HasAuthoredInspectorHud(uiRoot);
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = canvasObject.AddComponent<CanvasScaler>();
        }
        if (!hasAuthoredHud)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1400f, 900f);
            scaler.matchWidthOrHeight = 0.6f;
        }

        if (canvasObject.GetComponent<GraphicRaycaster>() == null)
        {
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        combatSceneReferences?.SetHudCanvas(hudCanvas);

        if (CombatSceneUiBinder.HasAuthoredInspectorHud(uiRoot))
        {
            EnsureCombatHudPresenter();
            EnsureCombatLogPresenter();
            combatHudPresenter.BindOrBuild(uiRoot);
            equipmentUiController = combatHudPresenter.EquipmentUiController;
            statusText = combatHudPresenter.StatusText;
            combatSceneReferences?.SetStatusText(statusText);
            EnsurePauseMenuPresenter();
            pauseMenuPresenter.Bind(uiRoot);
            BindAutoPilotButton(uiRoot);
            CreateEquipmentMenuButton(uiRoot);
            CreateSectorMapPreviewButton(uiRoot);
            CreateCombatLogToggleButton(uiRoot);
            BindAlliedBaseInteractionUi(uiRoot);
            EnsurePerkSelectionPresenter();
            perkSelectionPresenter.Bind(uiRoot);
            EnsureEncounterChoicePresenter();
            encounterChoicePresenter.BindOrUpgrade(uiRoot);
            EnsureNonCombatEncounterPresenter();
            nonCombatEncounterPresenter.BindOrUpgrade(uiRoot);
            EnsureRewardChoicePresenter();
            rewardChoicePresenter.Bind(uiRoot);
            EnsureGameOverPresenter();
            gameOverPresenter.Bind(uiRoot);
            EnsureConfirmationDialogPresenter();
            confirmationDialogPresenter.Bind(uiRoot);
            EnsureStartMenuPresenter();
            startMenuPresenter.Bind(uiRoot, availableShips);
            if (!CombatSceneUiBinder.BindCombatLogPanel(uiRoot, combatLogPresenter, combatSceneReferences))
            {
                CreateCombatLogPanel(uiRoot);
            }
            CombatSceneUiBinder.BindGateHint(uiRoot, combatSceneReferences);
            CombatSceneUiBinder.BindModulePanel(uiRoot, playerModuleController, combatSceneReferences);
            CombatSceneUiBinder.BindVirtualJoystick(uiRoot, combatSceneReferences);
            gateHintText = combatSceneReferences != null ? combatSceneReferences.GateHintText : null;
            statusText = combatSceneReferences != null ? combatSceneReferences.StatusText : statusText;
            joystickHintText = combatSceneReferences != null ? combatSceneReferences.JoystickHintText : null;
            joystickRootObject = combatSceneReferences != null ? combatSceneReferences.JoystickRootObject : null;
            modulePanelRect = combatSceneReferences != null ? combatSceneReferences.ModulePanelRect : null;
            joystickAreaRect = combatSceneReferences != null ? combatSceneReferences.JoystickAreaRect : null;
            joystickKnobImage = combatSceneReferences != null ? combatSceneReferences.JoystickKnobImage : null;
            if (useVirtualJoystick && joystickRootObject == null)
            {
                CreateVirtualJoystick(uiRoot);
                combatSceneReferences?.SetJoystickHintText(joystickHintText);
                combatSceneReferences?.SetJoystickRootObject(joystickRootObject);
                combatSceneReferences?.SetJoystickAreaRect(joystickAreaRect);
                combatSceneReferences?.SetJoystickKnobImage(joystickKnobImage);
            }
            if (joystickRootObject != null)
            {
                joystickRootObject.SetActive(useVirtualJoystick);
            }
            SyncCombatLogForJoystick(uiRoot, useVirtualJoystick);
            ApplyVirtualJoystickSide(uiRoot);
            SettingsPanelView.OnJoystickSideChanged -= HandleJoystickSideChanged;
            SettingsPanelView.OnJoystickSideChanged += HandleJoystickSideChanged;
            EnsureMinimapController();
            minimapController?.Initialize(player, uiRoot);
            return;
        }

        Image rootBackground = CreateImage("Frame", uiRoot, new Color(0.01f, 0.015f, 0.02f, 0f));
        RectTransform rootRect = rootBackground.rectTransform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        EnsureCombatHudPresenter();
        combatHudPresenter.BindOrBuild(uiRoot);
        equipmentUiController = combatHudPresenter.EquipmentUiController;
        statusText = combatHudPresenter.StatusText;
        CreateCombatLogPanel(uiRoot);
        CreateGateHint(uiRoot);
        CreateModuleHud(uiRoot);
        EnsurePauseMenuPresenter();
        pauseMenuPresenter.Build(uiRoot, uiFactory, uiFont, squareSprite);
        BindAutoPilotButton(uiRoot);
        CreateEquipmentMenuButton(uiRoot);
        CreateSectorMapPreviewButton(uiRoot);
        CreateCombatLogToggleButton(uiRoot);
        BindAlliedBaseInteractionUi(uiRoot);
        CreateStatusLabel(uiRoot);
        EnsurePerkSelectionPresenter();
        perkSelectionPresenter.Build(uiRoot, uiFactory, uiFont, squareSprite);
        EnsureGameOverPresenter();
        gameOverPresenter.Build(uiRoot, uiFactory, uiFont, squareSprite);
        EnsureConfirmationDialogPresenter();
        confirmationDialogPresenter.Build(uiRoot, uiFactory, uiFont, squareSprite);
        EnsureStartMenuPresenter();
        startMenuPresenter.Build(uiRoot, availableShips);
        if (useVirtualJoystick)
        {
            CreateVirtualJoystick(uiRoot);
        }
        SyncCombatLogForJoystick(uiRoot, useVirtualJoystick);
        ApplyVirtualJoystickSide(uiRoot);
        SettingsPanelView.OnJoystickSideChanged -= HandleJoystickSideChanged;
        SettingsPanelView.OnJoystickSideChanged += HandleJoystickSideChanged;

        EnsureMinimapController();
        minimapController?.Initialize(player, uiRoot);
        if (combatSceneReferences != null)
        {
            combatSceneReferences.SetGateHintText(gateHintText);
            combatSceneReferences.SetStatusText(statusText);
            combatSceneReferences.SetJoystickHintText(joystickHintText);
            combatSceneReferences.SetJoystickRootObject(joystickRootObject);
            combatSceneReferences.SetModulePanelRect(modulePanelRect);
            combatSceneReferences.SetJoystickAreaRect(joystickAreaRect);
            combatSceneReferences.SetJoystickKnobImage(joystickKnobImage);
        }
    }

    private static void EnsureEventSystemForHud()
    {
        EventSystem[] allEventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        EventSystem eventSystem = null;
        for (int i = 0; i < allEventSystems.Length; i++)
        {
            EventSystem candidate = allEventSystems[i];
            if (candidate == null) continue;
            if (eventSystem == null)
            {
                eventSystem = candidate;
                if (!eventSystem.gameObject.activeSelf) eventSystem.gameObject.SetActive(true);
            }
            else if (candidate.gameObject.activeSelf)
            {
                candidate.enabled = false;
                candidate.gameObject.SetActive(false);
            }
        }
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        if (eventSystem != null && eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private Transform ResolveInspectorUiRoot()
    {
        GameObject inspectorUi = FindSceneGameObject("InspectorUI");
        if (inspectorUi != null)
        {
            inspectorUi.SetActive(true);
            return inspectorUi.transform;
        }

        GameObject canvasObject = new GameObject("InspectorUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        return canvasObject.transform;
    }

    private static GameObject FindSceneGameObject(string objectName)
    {
        GameObject activeObject = GameObject.Find(objectName);
        if (activeObject != null)
        {
            return activeObject;
        }

        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject candidate = allObjects[i];
            if (candidate == null || candidate.name != objectName || !candidate.scene.IsValid())
            {
                continue;
            }

            return candidate;
        }

        return null;
    }

    private static bool HasAuthoredInspectorHud(Transform uiRoot)
    {
        return uiRoot != null &&
               (uiRoot.Find("OverviewPanel") != null ||
                uiRoot.Find("StartMenu") != null ||
                uiRoot.Find("PlayerStatus") != null ||
                uiRoot.Find("ModulePanel") != null ||
                uiRoot.Find("EquipmentPanel") != null ||
                uiRoot.Find("CombatLog") != null ||
                uiRoot.Find("AlliedBaseInteractButton") != null ||
                uiRoot.Find("BaseInteractionMenu") != null);
    }

    private void BindCombatLogPanel(Transform uiRoot)
    {
        Transform panel = uiRoot.Find("CombatLog");
        if (panel == null)
        {
            CreateCombatLogPanel(uiRoot);
            return;
        }

        TMP_Text titleText = FindText(panel, "Label");
        TMP_Text logText = FindText(panel, "Viewport/Content/Text");
        Transform content = panel.Find("Viewport/Content");
        RectTransform contentRect = content != null ? content.GetComponent<RectTransform>() : null;
        ScrollRect scrollRect = panel.GetComponent<ScrollRect>();
        if (scrollRect == null)
        {
            scrollRect = panel.gameObject.AddComponent<ScrollRect>();
        }

        Transform viewport = panel.Find("Viewport");
        scrollRect.viewport = viewport != null ? viewport.GetComponent<RectTransform>() : null;
        if (titleText == null || logText == null || contentRect == null || scrollRect.viewport == null)
        {
            CreateCombatLogPanel(uiRoot);
            return;
        }
        EnsureCombatLogPresenter();
        combatLogPresenter.Configure(titleText, logText, scrollRect, contentRect);
    }

    private void BindGateHint(Transform uiRoot)
    {
        Transform panel = uiRoot.Find("GateHint");
        if (panel == null)
        {
            CreateGateHint(uiRoot);
            panel = uiRoot.Find("GateHint");
        }
        gateHintText = FindText(panel, "Text");
    }

    private void BindModulePanel(Transform uiRoot)
    {
        Transform panel = uiRoot.Find("ModulePanel");
        modulePanelRect = panel != null ? panel.GetComponent<RectTransform>() : null;
        EnsurePlayerModuleController();
        playerModuleController.BindModuleSlots(modulePanelRect);
    }

    private void BindVirtualJoystick(Transform uiRoot)
    {
        Transform root = uiRoot.Find("VirtualJoystick");
        joystickRootObject = root != null ? root.gameObject : null;
        Transform baseTransform = root != null ? root.Find("Base") : null;
        joystickAreaRect = baseTransform != null ? baseTransform.GetComponent<RectTransform>() : null;
        joystickKnobImage = FindImage(baseTransform, "Knob");
        joystickHintText = FindText(baseTransform, "Hint");
    }

    private static Image FindImage(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<Image>() : null;
    }

    private static TMP_Text FindText(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private void CreateCombatLogPanel(Transform parent)
    {
        Image panel = CreateImage("CombatLog", parent, new Color(0f, 0.03f, 0.06f, 0.82f));
        RectTransform rect = panel.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.sizeDelta = new Vector2(360f, 200f);
        rect.anchoredPosition = new Vector2(14f, 14f);
        AddOutline(panel.gameObject, new Color(0.16f, 0.34f, 0.48f, 1f));

        TMP_Text titleText = CreateText("Label", panel.transform, "COMBAT LOG", 16, FontStyle.Bold, new Color(0.52f, 0.8f, 1f));
        SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -8f), new Vector2(-10f, -30f));

        GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewportObject.transform.SetParent(panel.transform, false);
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        viewportImage.raycastTarget = true;
        Mask viewportMask = viewportObject.GetComponent<Mask>();
        viewportMask.showMaskGraphic = false;
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        SetAnchoredRect(viewportRect, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(10f, 10f), new Vector2(-10f, -36f));

        RectTransform contentRect = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        contentRect.SetParent(viewportRect, false);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 160f);

        TMP_Text logText = CreateText("Text", contentRect, string.Empty, 13, FontStyle.Normal, new Color(0.74f, 0.86f, 1f));
        logText.alignment = TextAlignmentOptions.TopLeft;
        logText.textWrappingMode = TextWrappingModes.Normal;
        logText.overflowMode = TextOverflowModes.Overflow;
        SetAnchoredRect(logText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, -160f));

        ScrollRect scrollRect = panel.gameObject.AddComponent<ScrollRect>();
        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        EnsureCombatLogPresenter();
        combatLogPresenter.Configure(titleText, logText, scrollRect, contentRect);
    }

    private void CreateGateHint(Transform parent)
    {
        Image panel = CreateImage("GateHint", parent, new Color(0.04f, 0.11f, 0.17f, 0.88f));
        RectTransform rect = panel.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.sizeDelta = new Vector2(470f, 34f);
        rect.anchoredPosition = new Vector2(20f, 226f);
        AddOutline(panel.gameObject, new Color(0.38f, 0.77f, 1f, 1f));

        gateHintText = CreateText("Text", panel.transform, "Warp gate inactive", 14, FontStyle.Bold, new Color(0.76f, 0.9f, 1f));
        SetAnchoredRect(gateHintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(10f, 6f), new Vector2(-10f, -6f));
        panel.gameObject.SetActive(false);
    }

    private void CreateModuleHud(Transform parent)
    {
        RectTransform root = new GameObject("ModulePanel", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        modulePanelRect = root;
        root.anchorMin = new Vector2(1f, 0f);
        root.anchorMax = new Vector2(1f, 0f);
        root.pivot = new Vector2(1f, 0f);
        root.sizeDelta = new Vector2(360f, 100f);
        root.anchoredPosition = new Vector2(-310f, 18f);

        for (int i = 0; i < 4; i++)
        {
            Image slot = CreateImage("ModuleSlot_" + i, root, new Color(0.05f, 0.1f, 0.14f, 0.92f));
            RectTransform slotRect = slot.rectTransform;
            slotRect.anchorMin = new Vector2(0f, 0f);
            slotRect.anchorMax = new Vector2(0f, 0f);
            slotRect.pivot = new Vector2(0f, 0f);
            slotRect.sizeDelta = new Vector2(78f, 78f);
            slotRect.anchoredPosition = new Vector2(i * 88f, 10f);
            AddOutline(slot.gameObject, new Color(0.19f, 0.36f, 0.48f, 1f));
            slot.gameObject.AddComponent<Button>();

            TMP_Text key = CreateText("Key", slot.transform, string.Empty, 6, FontStyle.Bold, Color.white);
            SetAnchoredRect(key.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(0f, -28f));

            TMP_Text label = CreateText("Label", slot.transform, string.Empty, 8, FontStyle.Bold, new Color(0.84f, 0.92f, 1f));
            label.alignment = TextAlignmentOptions.Center;
            SetAnchoredRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(6f, 24f), new Vector2(-6f, -24f));

        }

        EnsurePlayerModuleController();
        playerModuleController.BindModuleSlots(modulePanelRect);
    }

    private static Sprite cachedJoystickRingSprite;
    private static Sprite cachedJoystickKnobSprite;

    private static void EnsureJoystickSprites()
    {
        if (cachedJoystickRingSprite == null)
        {
            const int sz = 192;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 1f) { tex.SetPixel(x, y, Color.clear); continue; }

                // Soft dark glass dish
                float bgAlpha = Mathf.Lerp(0.24f, 0.44f, d * d);
                Color c = new Color(0.03f, 0.08f, 0.14f, bgAlpha);

                // Crisp double cyan rim
                if (d >= 0.90f && d <= 0.97f)
                {
                    float rim = 1f - Mathf.Abs(d - 0.935f) / 0.035f;
                    c = Color.Lerp(c, new Color(0.20f, 0.84f, 1f, 0.82f), Mathf.Clamp01(rim));
                }
                else if (d >= 0.42f && d <= 0.445f)
                {
                    c = Color.Lerp(c, new Color(0.28f, 0.82f, 1f, 0.28f), 0.7f);
                }

                // 4 subtle directional chevrons (N/S/E/W)
                float ax = Mathf.Abs(dx);
                float ay = Mathf.Abs(dy);
                bool arrowV = ay >= 0.68f && ay <= 0.81f && ax <= (0.81f - ay) * 0.85f;
                bool arrowH = ax >= 0.68f && ax <= 0.81f && ay <= (0.81f - ax) * 0.85f;
                if (arrowV || arrowH)
                {
                    c = Color.Lerp(c, new Color(0.45f, 0.92f, 1f, 0.72f), 0.82f);
                }

                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            cachedJoystickRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 96f);
            cachedJoystickRingSprite.hideFlags = HideFlags.HideAndDontSave;
        }
        if (cachedJoystickKnobSprite == null)
        {
            const int sz = 96;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                if (d > 1f) { tex.SetPixel(x, y, Color.clear); continue; }
                float alpha = d > 0.92f ? Mathf.Clamp01((1f - d) / 0.08f) * 0.92f : 0.88f;
                float rim = d >= 0.72f && d <= 0.90f ? 1f : 0f;
                float core = Mathf.Clamp01(1f - d * 0.85f);
                Color body = Color.Lerp(new Color(0.08f, 0.24f, 0.36f, alpha), new Color(0.28f, 0.86f, 1f, alpha), core * 0.78f);
                if (rim > 0f) body = Color.Lerp(body, new Color(0.72f, 0.96f, 1f, 0.96f), 0.85f);
                tex.SetPixel(x, y, body);
            }
            tex.Apply();
            cachedJoystickKnobSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
            cachedJoystickKnobSprite.hideFlags = HideFlags.HideAndDontSave;
        }
    }

    private void CreateVirtualJoystick(Transform parent)
    {
        if (joystickRootObject != null) return;
        EnsureJoystickSprites();

        joystickRootObject = new GameObject("VirtualJoystick", typeof(RectTransform));
        joystickRootObject.transform.SetParent(parent, false);
        RectTransform root = joystickRootObject.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        Image baseImage = CreateImage("Base", joystickRootObject.transform, Color.white);
        baseImage.sprite = cachedJoystickRingSprite;
        baseImage.preserveAspect = true;
        baseImage.raycastTarget = true;
        joystickAreaRect = baseImage.rectTransform;
        // Centered pivot so ScreenPointToLocalPointInRectangle maps center -> (0, 0) cleanly!
        joystickAreaRect.anchorMin = new Vector2(0f, 0f);
        joystickAreaRect.anchorMax = new Vector2(0f, 0f);
        joystickAreaRect.pivot = new Vector2(0.5f, 0.5f);
        joystickAreaRect.sizeDelta = new Vector2(192f, 192f);
        joystickAreaRect.anchoredPosition = new Vector2(132f, 132f);

        joystickKnobImage = CreateImage("Knob", baseImage.transform, Color.white);
        joystickKnobImage.sprite = cachedJoystickKnobSprite;
        joystickKnobImage.preserveAspect = true;
        joystickKnobImage.raycastTarget = false;
        RectTransform knobRect = joystickKnobImage.rectTransform;
        knobRect.anchorMin = new Vector2(0.5f, 0.5f);
        knobRect.anchorMax = new Vector2(0.5f, 0.5f);
        knobRect.pivot = new Vector2(0.5f, 0.5f);
        knobRect.sizeDelta = new Vector2(78f, 78f);
        knobRect.anchoredPosition = Vector2.zero;

        joystickHintText = CreateText("Hint", baseImage.transform, string.Empty, 12, FontStyle.Bold, new Color(0.66f, 0.92f, 1f, 0.72f));
        joystickHintText.alignment = TextAlignmentOptions.Center;
        joystickHintText.raycastTarget = false;
        SetAnchoredRect(joystickHintText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(0f, -36f));
    }

    private Vector2 savedDesktopCombatLogPos;
    private Vector2 savedDesktopCombatLogSize;
    private bool hasSavedDesktopCombatLogLayout;

    private bool testLogPanelsVisible;
    private Vector2 savedOverviewOffsetMin;
    private bool hasSavedOverviewLayout;

    private void HandleJoystickSideChanged()
    {
        Transform uiRoot = combatSceneReferences != null && combatSceneReferences.HudCanvas != null
            ? combatSceneReferences.HudCanvas.transform
            : ResolveInspectorUiRoot();
        ApplyVirtualJoystickSide(uiRoot);
        SyncCombatLogForJoystick(uiRoot, useVirtualJoystick);
    }

    private void ApplyVirtualJoystickSide(Transform uiRoot)
    {
        bool rightSide = GameSettingsService.JoystickOnRight;
        if (joystickAreaRect != null)
        {
            joystickAreaRect.anchorMin = new Vector2(rightSide ? 1f : 0f, 0f);
            joystickAreaRect.anchorMax = new Vector2(rightSide ? 1f : 0f, 0f);
            joystickAreaRect.pivot = new Vector2(0.5f, 0.5f);
            joystickAreaRect.sizeDelta = new Vector2(192f, 192f);
            joystickAreaRect.anchoredPosition = new Vector2(rightSide ? -132f : 132f, 132f);
        }

        // Slightly shorten OverviewPanel when joystick sits on the right so they never overlap!
        if (uiRoot == null) return;
        Transform ovTf = uiRoot.Find("OverviewPanel");
        if (ovTf != null && ovTf is RectTransform ovRt)
        {
            if (!hasSavedOverviewLayout)
            {
                savedOverviewOffsetMin = ovRt.offsetMin;
                hasSavedOverviewLayout = true;
            }
            float minBottom = (useVirtualJoystick && rightSide) ? 248f : savedOverviewOffsetMin.y;
            ovRt.offsetMin = new Vector2(savedOverviewOffsetMin.x, minBottom);
        }
    }

    private void CreateCombatLogToggleButton(Transform parent)
    {
        if (parent == null) return;
        string caption = GameSettingsService.IsRussian ? "ЖУРНАЛ" : "LOG";
        float yPos = (useVirtualJoystick && !GameSettingsService.JoystickOnRight) ? 236f : 14f;
        Transform existing = parent.Find("CombatLogToggleButton");
        if (existing != null)
        {
            UiButtonView view = MenuTheme.BindButton(existing, "CombatLogToggleButton", () => ToggleTestLogPanels(parent));
            if (view != null && view.Label != null) view.Label.text = caption;
            if (view != null && view.Rect != null)
            {
                view.Rect.anchorMin = new Vector2(0f, 0f);
                view.Rect.anchorMax = new Vector2(0f, 0f);
                view.Rect.pivot = new Vector2(0f, 0f);
                view.Rect.anchoredPosition = new Vector2(14f, yPos);
            }
            SetTestLogPanelsVisibility(parent, testLogPanelsVisible);
            return;
        }

        UiButtonView btn = MenuTheme.CreateButton(
            parent,
            "CombatLogToggleButton",
            caption,
            new Vector2(0f, 0f),
            new Vector2(14f, yPos),
            new Vector2(82f, 28f),
            MenuTheme.GetOrCreateSquareSprite(squareSprite),
            false,
            11);
        if (btn != null)
        {
            if (btn.Rect != null)
            {
                btn.Rect.anchorMin = new Vector2(0f, 0f);
                btn.Rect.anchorMax = new Vector2(0f, 0f);
                btn.Rect.pivot = new Vector2(0f, 0f);
                btn.Rect.anchoredPosition = new Vector2(14f, yPos);
            }
            MenuTheme.RebindClick(btn, () => ToggleTestLogPanels(parent));
            if (btn.Background != null) btn.Background.color = new Color(0.06f, 0.14f, 0.22f, 0.88f);
            MenuTheme.EnsureBorder(btn.Rect.gameObject, new Color(0.28f, 0.78f, 0.96f, 0.70f), 1.1f);
        }
        // Hidden by default to keep HUD clean!
        SetTestLogPanelsVisibility(parent, false);
    }

    private void SetGateHintVisible(bool show)
    {
        if (gateHintText == null || gateHintText.transform.parent == null) return;
        gateHintText.transform.parent.gameObject.SetActive(show && testLogPanelsVisible);
    }

    private void ToggleTestLogPanels(Transform uiRoot)
    {
        testLogPanelsVisible = !testLogPanelsVisible;
        SetTestLogPanelsVisibility(uiRoot, testLogPanelsVisible);
    }

    private static void SetTestLogPanelsVisibility(Transform uiRoot, bool visible)
    {
        if (uiRoot == null) return;
        Transform logTf = uiRoot.Find("CombatLog");
        if (logTf != null) logTf.gameObject.SetActive(visible);
        Transform gateTf = uiRoot.Find("GateHint");
        if (gateTf != null) gateTf.gameObject.SetActive(visible);
    }

    private void SyncCombatLogForJoystick(Transform uiRoot, bool joystickActive)
    {
        if (uiRoot == null) return;
        Transform logTf = uiRoot.Find("CombatLog");
        if (logTf == null) return;
        RectTransform logRt = logTf.GetComponent<RectTransform>();
        if (logRt == null) return;

        if (!hasSavedDesktopCombatLogLayout)
        {
            savedDesktopCombatLogPos = logRt.anchoredPosition;
            savedDesktopCombatLogSize = logRt.sizeDelta;
            hasSavedDesktopCombatLogLayout = true;
        }

        if (joystickActive && !GameSettingsService.JoystickOnRight)
        {
            // Keep CombatLog cleanly ABOVE the left-bottom virtual joystick so they never overlap!
            logRt.anchoredPosition = new Vector2(14f, 248f);
            logRt.sizeDelta = new Vector2(Mathf.Min(savedDesktopCombatLogSize.x, 320f), Mathf.Min(savedDesktopCombatLogSize.y, 132f));
        }
        else
        {
            logRt.anchoredPosition = savedDesktopCombatLogPos;
            logRt.sizeDelta = savedDesktopCombatLogSize;
        }
        // Reposition ЖУРНАЛ button right above left joystick when needed
        Transform logBtnTf = uiRoot.Find("CombatLogToggleButton");
        if (logBtnTf != null && logBtnTf is RectTransform logBtnRt)
        {
            logBtnRt.anchoredPosition = new Vector2(14f, (joystickActive && !GameSettingsService.JoystickOnRight) ? 236f : 14f);
        }
        // Ensure default hidden state stays respected until player taps ЖУРНАЛ
        SetTestLogPanelsVisibility(uiRoot, testLogPanelsVisible);
    }

private void CreateStatusLabel(Transform parent)
    {
        statusText = CreateText("StatusLabel", parent, "Move: WASD  Select: LMB  Modules: 1-5  Skill: 6  Warp: G", 15, FontStyle.Bold, new Color(0.88f, 0.94f, 1f));
        if (statusText != null)
        {
            RectTransform rect = statusText.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(24f, 24f);
            rect.sizeDelta = new Vector2(520f, 28f);
        }

        sectorEffectWarningText = CreateText("SectorEffectWarning", parent, string.Empty, 15, FontStyle.Bold, new Color(1f, 0.48f, 0.28f, 1f));
        if (sectorEffectWarningText != null)
        {
            RectTransform warningRect = sectorEffectWarningText.rectTransform;
            warningRect.anchorMin = new Vector2(0f, 0f);
            warningRect.anchorMax = new Vector2(0f, 0f);
            warningRect.pivot = new Vector2(0f, 0f);
            warningRect.anchoredPosition = new Vector2(24f, 56f);
            warningRect.sizeDelta = new Vector2(720f, 34f);
            sectorEffectWarningText.alignment = TextAlignmentOptions.Left;
            sectorEffectWarningText.enableWordWrapping = true;
            sectorEffectWarningText.gameObject.SetActive(false);
        }
    }

    private void CreateSectorMapPreviewButton(Transform parent)
    {
        if (parent == null) return;
        string caption = GameSettingsService.IsRussian ? "КАРТА [M]" : "MAP [M]";
        Transform existing = parent.Find("SectorMapPreviewButton");
        if (existing != null)
        {
            UiButtonView existingView = MenuTheme.BindButton(existing, "SectorMapPreviewButton", () => encounterFlowController?.ToggleSectorMapPreview());
            if (existingView != null && existingView.Label != null)
                existingView.Label.text = caption;
            return;
        }

        UiButtonView mapBtn = MenuTheme.CreateButton(
            parent,
            "SectorMapPreviewButton",
            caption,
            new Vector2(0f, 1f),
            new Vector2(272f, -70f),
            new Vector2(88f, 30f),
            MenuTheme.GetOrCreateSquareSprite(squareSprite),
            false,
            11);
        if (mapBtn != null)
        {
            MenuTheme.RebindClick(mapBtn, () => encounterFlowController?.ToggleSectorMapPreview());
            if (mapBtn.Background != null)
                mapBtn.Background.color = new Color(0.06f, 0.14f, 0.22f, 0.94f);
            MenuTheme.EnsureBorder(mapBtn.Rect.gameObject, new Color(0.28f, 0.78f, 0.96f, 0.85f), 1.2f);
        }
    }

    private void CreateEquipmentMenuButton(Transform parent)
    {
        string buttonCaption = GameSettingsService.IsRussian ? "СНАРЯЖЕНИЕ" : "LOADOUT";
        Transform existing = parent.Find("EquipmentMenuButton");
        if (existing != null)
        {
            Image existingBg = existing.GetComponent<Image>();
            if (existingBg != null)
            {
                existingBg.color = MenuTheme.ButtonBg;
            }
            MenuTheme.EnsureBorder(existing.gameObject, MenuTheme.ButtonOutline, 1.4f);
            MenuTheme.EnsureButtonAnimator(existing.gameObject);

            Button existingButton = MenuTheme.GetOrAddComponent<Button>(existing.gameObject);
            MenuTheme.ConfigureButtonStyle(existingButton, existingBg);
            existingButton.onClick.RemoveAllListeners();
            existingButton.onClick.AddListener(ToggleEquipmentMenu);

            if (existing.GetComponent<RectTransform>() is RectTransform existingRect)
            {
                existingRect.anchorMin = new Vector2(0.5f, 0f);
                existingRect.anchorMax = new Vector2(0.5f, 0f);
                existingRect.pivot = new Vector2(0.5f, 0f);
                existingRect.sizeDelta = new Vector2(52f, 52f);
                existingRect.anchoredPosition = new Vector2(-12f, 14f);
            }

            if (existing.Find("Label") is Transform labelTransform)
            {
                TMP_Text label = labelTransform.GetComponent<TMP_Text>();
                if (label != null)
                {
                    label.text = buttonCaption;
                    label.fontSize = 12.5f;
                    label.color = MenuTheme.TitleColor;
                    MenuTheme.ApplyTextStyle(label);
                }
            }

            return;
        }

        UiButtonView button = MenuTheme.CreateButton(
            parent,
            "EquipmentMenuButton",
            buttonCaption,
            new Vector2(0.5f, 0f),
            new Vector2(12f, 14f),
            new Vector2(114f, 44f),
            MenuTheme.GetOrCreateSquareSprite(squareSprite),
            false,
            13);
        MenuTheme.RebindClick(button, ToggleEquipmentMenu);
    }

    private void EnsureEncounterChoiceUi()
    {
        if (hudCanvas == null)
        {
            return;
        }

        EnsureEncounterChoicePresenter();
        if (!encounterChoicePresenter.HasPanel)
        {
            GameObject panelObject = new GameObject("EncounterChoicePanel", typeof(RectTransform));
            panelObject.transform.SetParent(hudCanvas.transform, false);
            panelObject.SetActive(false);
        }

        encounterChoicePresenter.BindOrUpgrade(hudCanvas.transform);
    }

    private void EnsureNonCombatUi()
    {
        if (hudCanvas == null)
        {
            return;
        }

        EnsureNonCombatEncounterPresenter();
        if (!nonCombatEncounterPresenter.HasPanel)
        {
            GameObject panelObject = new GameObject("NonCombatEncounterPanel", typeof(RectTransform));
            panelObject.transform.SetParent(hudCanvas.transform, false);
            panelObject.SetActive(false);
        }

        nonCombatEncounterPresenter.BindOrUpgrade(hudCanvas.transform);
    }

    private void EnsureRewardChoiceUi()
    {
        if (hudCanvas == null)
        {
            return;
        }

        EnsureRewardChoicePresenter();
        if (rewardChoicePresenter.HasPanel)
        {
            rewardChoicePresenter.Bind(hudCanvas.transform);
        }
        else
        {
            rewardChoicePresenter.Build(hudCanvas.transform, uiFactory, uiFont, squareSprite);
        }
    }

    private UiButtonView CreateMenuButton(Transform parent, string id, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
    {
        Image buttonImage = CreateImage(id, parent, new Color(0.08f, 0.16f, 0.22f, 0.98f));
        buttonImage.gameObject.AddComponent<Button>();
        RectTransform rect = buttonImage.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
        AddOutline(buttonImage.gameObject, new Color(0.22f, 0.42f, 0.58f, 1f));
        EnsureButtonScaleAnimator(buttonImage.gameObject);

        TMP_Text label = CreateText("Label", buttonImage.transform, id, 20, FontStyle.Bold, Color.white);
        label.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

        return new UiButtonView
        {
            Id = id,
            Rect = rect,
            Background = buttonImage,
            Label = label
        };
    }

    private void HandlePausedInput()
    {
        if (HandleConfirmationInput())
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (pauseMenuPresenter != null && pauseMenuPresenter.IsSettingsVisible)
            {
                pauseMenuPresenter.OpenMainPage();
                return;
            }

            ResumeRun();
            return;
        }

        if (startMenuPresenter != null && startMenuPresenter.IsVisible)
        {
            HandleStartMenuInput();
        }
    }

    private void HandleGameOverInput()
    {
        HandleConfirmationInput();
    }

    private void ShowGameOverPanel(bool show)
    {
        if (show)
        {
            gameOverPresenter?.Show();
        }
        else
        {
            gameOverPresenter?.Hide();
        }
    }

    private void ShowPauseMenu(bool show)
    {
        if (show)
        {
            RefreshPauseRunSummary();
            RefreshPauseMenuSettings();
            pauseMenuPresenter?.Show();
        }
        else
        {
            pauseMenuPresenter?.Hide();
        }

        if (!show)
        {
            pauseSettingsOpened = false;
        }
    }

    private void OpenPauseSettings()
    {
        pauseSettingsOpened = true;
        RefreshPauseMenuSettings();
        pauseMenuPresenter?.OpenSettingsPage();
    }

    private void HandleStartMenuBackRequested()
    {
        if (pauseSettingsOpened && gamePaused)
        {
            pauseSettingsOpened = false;
            ShowStartMenu(false);
            ShowPauseMenu(true);
        }
        else
        {
            startMenuPresenter?.SetPage(StartMenuPage.Main);
        }
    }

    private void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void RequestConfirmation(ConfirmAction action, string bodyText)
    {
        EnsureConfirmationDialogPresenter();
        if (hudCanvas != null)
        {
            confirmationDialogPresenter.Build(hudCanvas.transform, uiFactory, uiFont, squareSprite);
        }

        pendingConfirmAction = action;
        confirmationDialogPresenter?.Show(Localize("confirm_title"), bodyText, ExecutePendingConfirmation, CancelPendingConfirmation);
    }

    private bool HandleConfirmationInput()
    {
        if (pendingConfirmAction == ConfirmAction.None || confirmationDialogPresenter == null || !confirmationDialogPresenter.IsVisible)
        {
            return false;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            confirmationDialogPresenter.CancelFromKeyboard();
        }

        return true;
    }

    private void CancelPendingConfirmation()
    {
        pendingConfirmAction = ConfirmAction.None;
    }

    private void ExecutePendingConfirmation()
    {
        ConfirmAction action = pendingConfirmAction;
        pendingConfirmAction = ConfirmAction.None;

        if (action == ConfirmAction.ReturnToMainMenu)
        {
            ReturnToMainMenu();
        }
        else if (action == ConfirmAction.ExitGame)
        {
            ExitGame();
        }
    }

    private static void EnsureButtonScaleAnimator(GameObject buttonObject)
    {
        if (buttonObject == null)
        {
            return;
        }

        if (buttonObject.GetComponent<UIButtonScaleAnimator>() == null)
        {
            buttonObject.AddComponent<UIButtonScaleAnimator>();
        }
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.type = Image.Type.Simple;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string content, int size, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = content;
        text.fontSize = IsCompactHudText(name) ? size : Mathf.Max(size, 12);
        text.fontStyle = style;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.outlineWidth = 0.12f;
        text.outlineColor = new Color(0f, 0f, 0f, 0.78f);
        return text;
    }

    private static TMP_Text CreateText(string name, Transform parent, string content, int size, FontStyle style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = content;
        text.fontSize = IsCompactHudText(name) ? size : Mathf.Max(size, 12);
        text.fontStyle = style == FontStyle.Bold
            ? FontStyles.Bold
            : style == FontStyle.Italic
                ? FontStyles.Italic
                : style == FontStyle.BoldAndItalic
                    ? FontStyles.Bold | FontStyles.Italic
                    : FontStyles.Normal;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.outlineWidth = 0.12f;
        text.outlineColor = new Color(0f, 0f, 0f, 0.78f);
        return text;
    }

    private static bool IsCompactHudText(string name)
    {
        return name == "Key" || name == "Label";
    }

    private static void AddOutline(GameObject target, Color color)
    {
        if (target == null)
        {
            return;
        }

        Outline outline = target.GetComponent<Outline>();
        if (outline == null)
        {
            outline = target.AddComponent<Outline>();
        }

        outline.effectColor = color;
        outline.effectDistance = new Vector2(1f, -1f);
    }

    private static void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
