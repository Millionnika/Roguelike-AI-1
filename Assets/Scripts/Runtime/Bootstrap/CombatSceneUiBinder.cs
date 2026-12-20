using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class CombatSceneUiBinder
{
    public static bool BindCombatLogPanel(Transform uiRoot, CombatLogPresenter combatLogPresenter, CombatSceneReferences references)
    {
        if (uiRoot == null || combatLogPresenter == null)
        {
            return false;
        }

        Transform panel = uiRoot.Find("CombatLog");
        if (panel == null)
        {
            return false;
        }

        TMP_Text titleText = FindCombatLogTitleText(panel);
        RectTransform viewportRect = FindCombatLogViewportRect(panel);
        RectTransform contentRect = FindCombatLogContentRect(panel, viewportRect);
        TMP_Text logText = FindCombatLogBodyText(panel, contentRect, titleText);
        if (titleText == null || logText == null || contentRect == null || viewportRect == null)
        {
            return false;
        }

        ScrollRect scrollRect = panel.GetComponent<ScrollRect>();
        if (scrollRect == null)
        {
            scrollRect = panel.gameObject.AddComponent<ScrollRect>();
        }

        scrollRect.viewport = viewportRect;
        combatLogPresenter.Configure(titleText, logText, scrollRect, contentRect);
        combatLogPresenter.ConfigureFilters(
            FindButton(panel, "CombatLogFilterAll"),
            FindButton(panel, "CombatLogFilterOutgoing"),
            FindButton(panel, "CombatLogFilterIncoming"),
            FindButton(panel, "CombatLogFilterSystem"));
        return true;
    }

    private static TMP_Text FindCombatLogTitleText(Transform panel)
    {
        TMP_Text titleText = FindText(panel, "Label");
        if (titleText != null)
        {
            return titleText;
        }

        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text candidate = texts[i];
            if (candidate == null)
            {
                continue;
            }

            string lowerName = candidate.name.ToLowerInvariant();
            if (lowerName.Contains("label") || lowerName.Contains("title"))
            {
                return candidate;
            }
        }

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text candidate = texts[i];
            if (candidate == null)
            {
                continue;
            }

            if (candidate.transform.parent == panel)
            {
                return candidate;
            }
        }

        return texts.Length > 0 ? texts[0] : null;
    }

    private static RectTransform FindCombatLogViewportRect(Transform panel)
    {
        Transform viewport = panel.Find("Viewport");
        if (viewport != null)
        {
            return viewport.GetComponent<RectTransform>();
        }

        Mask[] masks = panel.GetComponentsInChildren<Mask>(true);
        for (int i = 0; i < masks.Length; i++)
        {
            if (masks[i] == null || masks[i].transform == panel)
            {
                continue;
            }

            RectTransform rect = masks[i].GetComponent<RectTransform>();
            if (rect != null)
            {
                return rect;
            }
        }

        return null;
    }

    private static RectTransform FindCombatLogContentRect(Transform panel, RectTransform viewportRect)
    {
        Transform content = panel.Find("Viewport/Content");
        if (content != null)
        {
            return content.GetComponent<RectTransform>();
        }

        if (viewportRect == null)
        {
            return null;
        }

        Transform viewportContent = viewportRect.Find("Content");
        if (viewportContent != null)
        {
            return viewportContent.GetComponent<RectTransform>();
        }

        for (int i = 0; i < viewportRect.childCount; i++)
        {
            RectTransform rect = viewportRect.GetChild(i) as RectTransform;
            if (rect != null)
            {
                return rect;
            }
        }

        return null;
    }

    private static TMP_Text FindCombatLogBodyText(Transform panel, RectTransform contentRect, TMP_Text titleText)
    {
        TMP_Text logText = FindText(panel, "Viewport/Content/Text");
        if (logText != null)
        {
            return logText;
        }

        if (contentRect != null)
        {
            TMP_Text[] contentTexts = contentRect.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < contentTexts.Length; i++)
            {
                TMP_Text candidate = contentTexts[i];
                if (candidate != null && candidate != titleText)
                {
                    return candidate;
                }
            }
        }

        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text candidate = texts[i];
            if (candidate == null || candidate == titleText)
            {
                continue;
            }

            string lowerName = candidate.name.ToLowerInvariant();
            if (lowerName.Contains("text") || lowerName.Contains("log"))
            {
                return candidate;
            }
        }

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text candidate = texts[i];
            if (candidate != null && candidate != titleText)
            {
                return candidate;
            }
        }

        return null;
    }

    public static void BindGateHint(Transform uiRoot, CombatSceneReferences references)
    {
        if (uiRoot == null || references == null)
        {
            return;
        }

        Transform panel = uiRoot.Find("GateHint");
        if (panel == null)
        {
            return;
        }

        if (panel is RectTransform panelRt && panelRt.sizeDelta.x < 420f)
        {
            panelRt.sizeDelta = new Vector2(420f, Mathf.Max(38f, panelRt.sizeDelta.y));
        }
        Image gateBg = panel.GetComponent<Image>();
        if (gateBg != null)
        {
            gateBg.color = MenuTheme.WindowBg;
        }
        Outline oldOutline = panel.GetComponent<Outline>();
        if (oldOutline != null) oldOutline.enabled = false;
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.AccentFrameOutline, 1.2f);
        TMP_Text gateText = FindText(panel, "Text");
        if (gateText != null)
        {
            gateText.textWrappingMode = TextWrappingModes.Normal;
            gateText.overflowMode = TextOverflowModes.Ellipsis;
            gateText.enableAutoSizing = true;
            gateText.fontSizeMin = 10f;
            gateText.fontSizeMax = 13.5f;
            gateText.color = MenuTheme.BodyTextColor;
            MenuTheme.ApplyTextStyle(gateText);
        }
        references.SetGateHintText(gateText);
    }

    public static void BindModulePanel(Transform uiRoot, PlayerModuleController playerModuleController, CombatSceneReferences references)
    {
        if (uiRoot == null || playerModuleController == null || references == null)
        {
            return;
        }

        Transform panel = uiRoot.Find("ModulePanel");
        RectTransform modulePanelRect = panel != null ? panel.GetComponent<RectTransform>() : null;
        references.SetModulePanelRect(modulePanelRect);
        playerModuleController.BindModuleSlots(modulePanelRect);

        if (panel != null)
        {
            for (int i = 0; i < 5; i++)
            {
                Transform slot = panel.Find("ModuleSlot_" + i);
                if (slot == null)
                {
                    continue;
                }

                Button button = slot.GetComponent<Button>();
                if (button == null)
                {
                    button = slot.gameObject.AddComponent<Button>();
                }

                int moduleIndex = i;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => playerModuleController.ToggleActivationSlot(moduleIndex));
            }

            Transform skillSlot = panel.Find("ModuleSlot_5");
            if (skillSlot != null)
            {
                Button skillButton = skillSlot.GetComponent<Button>();
                if (skillButton == null)
                {
                    skillButton = skillSlot.gameObject.AddComponent<Button>();
                }

                skillButton.onClick.RemoveAllListeners();
                skillButton.onClick.AddListener(() => playerModuleController.ToggleShipAbilityActivation());
            }
        }
    }

    public static void BindVirtualJoystick(Transform uiRoot, CombatSceneReferences references)
    {
        if (uiRoot == null || references == null)
        {
            return;
        }

        Transform root = uiRoot.Find("VirtualJoystick");
        GameObject joystickRootObject = root != null ? root.gameObject : null;
        Transform baseTransform = root != null ? root.Find("Base") : null;
        RectTransform joystickAreaRect = baseTransform != null ? baseTransform.GetComponent<RectTransform>() : null;
        Image joystickKnobImage = FindImage(baseTransform, "Knob");
        TMP_Text joystickHintText = FindText(baseTransform, "Hint");

        references.SetJoystickRootObject(joystickRootObject);
        references.SetJoystickAreaRect(joystickAreaRect);
        references.SetJoystickKnobImage(joystickKnobImage);
        references.SetJoystickHintText(joystickHintText);
    }

    public static bool HasAuthoredInspectorHud(Transform uiRoot)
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

    private static Button FindButton(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<Button>() : null;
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
}
