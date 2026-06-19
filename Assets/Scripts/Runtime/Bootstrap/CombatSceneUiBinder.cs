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
            return false;
        }
        combatLogPresenter.Configure(titleText, logText, scrollRect, contentRect);
        return true;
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

        references.SetGateHintText(FindText(panel, "Text"));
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
                uiRoot.Find("PlayerStatus") != null);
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
