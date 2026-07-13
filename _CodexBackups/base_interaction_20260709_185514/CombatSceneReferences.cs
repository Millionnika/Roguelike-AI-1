using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CombatSceneReferences : MonoBehaviour
{
    [Header("World Roots")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform worldRoot;
    [SerializeField] private Transform enemyRoot;
    [SerializeField] private Transform projectileRoot;
    [SerializeField] private Transform baseRoot;
    [SerializeField] private Transform gateTransform;

    [Header("HUD")]
    [SerializeField] private Canvas hudCanvas;
    [SerializeField] private TMP_Text gateHintText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text joystickHintText;
    [SerializeField] private GameObject joystickRootObject;
    [SerializeField] private RectTransform modulePanelRect;
    [SerializeField] private RectTransform joystickAreaRect;
    [SerializeField] private Image joystickKnobImage;

    [Header("Общая графика")]
    [SerializeField] private Font uiFont;
    [SerializeField] private Sprite squareSprite;
    [SerializeField] private Sprite circleSprite;
    [SerializeField] private Sprite ringSprite;
    [SerializeField, Tooltip("Картинка для пульса сканирования сектора и общей ремонтной ауры. Если поле пустое, используется кольцо по умолчанию.")]
    private Sprite scanPulseSprite;
    [SerializeField, Min(0f), Tooltip("Радиус пульса сканирования сектора в мировых единицах. 0 = использовать радиус обнаружения автопилота.")]
    private float scanPulseRadius;

    public Camera MainCamera => mainCamera;
    public Transform WorldRoot => worldRoot;
    public Transform EnemyRoot => enemyRoot;
    public Transform ProjectileRoot => projectileRoot;
    public Transform BaseRoot => baseRoot;
    public Transform GateTransform => gateTransform;
    public Canvas HudCanvas => hudCanvas;
    public TMP_Text GateHintText => gateHintText;
    public TMP_Text StatusText => statusText;
    public TMP_Text JoystickHintText => joystickHintText;
    public GameObject JoystickRootObject => joystickRootObject;
    public RectTransform ModulePanelRect => modulePanelRect;
    public RectTransform JoystickAreaRect => joystickAreaRect;
    public Image JoystickKnobImage => joystickKnobImage;
    public Font UiFont => uiFont;
    public Sprite SquareSprite => squareSprite;
    public Sprite CircleSprite => circleSprite;
    public Sprite RingSprite => ringSprite;
    public Sprite ScanPulseSprite => scanPulseSprite;
    public float ScanPulseRadius => scanPulseRadius;

    public void CacheWorldRoots(Camera camera, Transform world, Transform enemies, Transform projectiles, Transform bases, Transform gate)
    {
        mainCamera = camera;
        worldRoot = world;
        enemyRoot = enemies;
        projectileRoot = projectiles;
        baseRoot = bases;
        gateTransform = gate;
    }

    public void CacheHud(
        Canvas canvas,
        TMP_Text gateHint,
        TMP_Text status,
        TMP_Text joystickHint,
        GameObject joystickRoot,
        RectTransform modulePanel,
        RectTransform joystickArea,
        Image joystickKnob)
    {
        hudCanvas = canvas;
        gateHintText = gateHint;
        statusText = status;
        joystickHintText = joystickHint;
        joystickRootObject = joystickRoot;
        modulePanelRect = modulePanel;
        joystickAreaRect = joystickArea;
        joystickKnobImage = joystickKnob;
    }

    public void SetHudCanvas(Canvas canvas)
    {
        hudCanvas = canvas;
    }

    public void SetGateHintText(TMP_Text gateHint)
    {
        gateHintText = gateHint;
    }

    public void SetStatusText(TMP_Text status)
    {
        statusText = status;
    }

    public void SetJoystickHintText(TMP_Text hint)
    {
        joystickHintText = hint;
    }

    public void SetJoystickRootObject(GameObject joystickRoot)
    {
        joystickRootObject = joystickRoot;
    }

    public void SetModulePanelRect(RectTransform modulePanel)
    {
        modulePanelRect = modulePanel;
    }

    public void SetJoystickAreaRect(RectTransform joystickArea)
    {
        joystickAreaRect = joystickArea;
    }

    public void SetJoystickKnobImage(Image joystickKnob)
    {
        joystickKnobImage = joystickKnob;
    }

    public void CacheSharedGraphics(Font font, Sprite square, Sprite circle, Sprite ring)
    {
        uiFont = font;
        squareSprite = square;
        circleSprite = circle;
        ringSprite = ring;
    }

    public void ClearTransientHud()
    {
        hudCanvas = null;
        gateHintText = null;
        statusText = null;
        joystickHintText = null;
        joystickRootObject = null;
        modulePanelRect = null;
        joystickAreaRect = null;
        joystickKnobImage = null;
    }

    public void ClearWorldRoots()
    {
        mainCamera = null;
        worldRoot = null;
        enemyRoot = null;
        projectileRoot = null;
        baseRoot = null;
        gateTransform = null;
    }
}
