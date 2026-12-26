using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class CombatCameraController : MonoBehaviour
{
    [Header("Камера боя")]
    [Tooltip("Камера, которая используется как основная камера боя. Если поле пустое, компонент найдет Camera.main или создаст новую Main Camera.")]
    [SerializeField] private Camera targetCamera;
    [Tooltip("Стартовый orthographic size основной камеры. Определяет базовый масштаб обзора при запуске боя.")]
    [SerializeField, Min(1f)] private float defaultOrthographicSize = 13f;
    [Tooltip("Минимально допустимый zoom камеры. Чем меньше значение, тем ближе камера может приблизиться к кораблю.")]
    [SerializeField, Min(1f)] private float minOrthographicSize = 4f;
    [Tooltip("Максимально допустимый zoom камеры. Чем больше значение, тем дальше камера может отдалиться от корабля.")]
    [SerializeField, Min(1f)] private float maxOrthographicSize = 28f;
    [Tooltip("Шаг изменения zoom от колесика мыши. Рекомендуемый диапазон: 0.5-2.")]
    [SerializeField, Min(0.1f)] private float zoomStep = 2.4f;
    [Tooltip("РЎРєРѕР»СЊРєРѕ СЃС‹СЂС‹С… scroll units СЃС‡РёС‚Р°РµС‚СЃСЏ РѕРґРЅРёРј С€Р°РіРѕРј РєРѕР»РµСЃР° (РјРµРЅСЊС€Рµ = Р±С‹СЃС‚СЂРµРµ zoom).")]
    [SerializeField, Min(1f)] private float scrollUnitsPerNotch = 40f;
    [Tooltip("Сглаживание изменения zoom. Больше значение - быстрее камера приходит к новому масштабу.")]
    [SerializeField, Min(0.1f)] private float zoomSmoothing = 10f;
    [Tooltip("Сглаживание следования камеры за игроком. Больше значение - камера быстрее догоняет цель.")]
    [SerializeField, Min(0.1f)] private float followSmoothing = 6f;
    [Tooltip("Максимальное смещение камеры к выбранной цели в мировых единицах.")]
    [SerializeField, Min(0f)] private float combatTargetOffset = 2.2f;
    [Tooltip("Плавность смещения камеры к выбранной цели и обратно.")]
    [SerializeField, Min(0.1f)] private float combatTargetOffsetSmoothing = 5f;
    [Tooltip("Общая плавность перемещения камеры за кораблём. Меньшее значение даёт более мягкое движение.")]
    [SerializeField, Min(0.1f)] private float cameraMovementSmoothing = 1.7f;
    [Tooltip("Упреждение камеры по скорости цели. 0 = камера смотрит точно на корабль, 1 = сильнее смещается по направлению движения.")]
    [SerializeField, Range(0f, 1f)] private float velocityLookAhead = 0.15f;

    [Header("Взрывная отдача")]
    [SerializeField, Min(0f)] private float explosionShakeAmplitude = 0.42f;
    [SerializeField, Min(0.01f)] private float explosionShakeDuration = 0.24f;
    [SerializeField, Min(1f)] private float explosionShakeFrequency = 28f;
    private Vector2 explosionShakeImpulse;
    private float explosionShakeTimer;

    private Transform target;

    private Transform combatTarget;
    private float targetOrthographicSize;
    private Vector3 smoothedCombatLookAhead;
    private Vector3 combatLookAheadVelocity;

    public Camera CurrentCamera => targetCamera;
    public bool ForceWarpCameraLock { get; set; }

    public void SnapToTarget()
    {
        if (target == null || targetCamera == null)
        {
            return;
        }
        explosionShakeTimer = 0f;
        explosionShakeImpulse = Vector2.zero;
        smoothedCombatLookAhead = Vector3.zero;
        combatLookAheadVelocity = Vector3.zero;
        targetCamera.transform.position = new Vector3(target.position.x, target.position.y, -10f);
    }

    private void Awake()
    {
        Initialize(targetCamera);
    }

    private void OnValidate()
    {
        minOrthographicSize = Mathf.Max(1f, minOrthographicSize);
        maxOrthographicSize = Mathf.Max(minOrthographicSize, maxOrthographicSize);
        defaultOrthographicSize = Mathf.Clamp(defaultOrthographicSize, minOrthographicSize, maxOrthographicSize);
        zoomStep = Mathf.Max(0.1f, zoomStep);
        scrollUnitsPerNotch = Mathf.Max(1f, scrollUnitsPerNotch);
        zoomSmoothing = Mathf.Max(0.1f, zoomSmoothing);
        followSmoothing = Mathf.Max(0.1f, followSmoothing);
        combatTargetOffset = Mathf.Max(0f, combatTargetOffset);
        combatTargetOffsetSmoothing = Mathf.Max(0.1f, combatTargetOffsetSmoothing);
        cameraMovementSmoothing = Mathf.Max(0.1f, cameraMovementSmoothing);
    }

    public void Initialize(Camera camera)
    {
        targetCamera = camera != null ? camera : targetCamera;
        EnsureCamera();
        ResetCamera();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

        public void AddExplosionShake(Vector2 direction, float strength = 1f)
    {
        Vector2 normalized = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        explosionShakeImpulse += normalized * Mathf.Max(0f, strength) * Mathf.Max(0f, explosionShakeAmplitude);
        explosionShakeTimer = Mathf.Max(explosionShakeTimer, Mathf.Max(0.01f, explosionShakeDuration));
    }

public void SetCombatTarget(Transform newTarget)
    {
        combatTarget = newTarget;
    }

    public void Tick(float deltaTime, bool allowZoom = true)
    {
        if (targetCamera == null)
        {
            return;
        }

        if (allowZoom)
        {
            float scrollY = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                float scrollNotches = scrollY / scrollUnitsPerNotch;
                targetOrthographicSize -= scrollNotches * zoomStep;
                targetOrthographicSize = Mathf.Clamp(targetOrthographicSize, minOrthographicSize, maxOrthographicSize);
            }

            // Two-finger pinch-to-zoom for Android & touchscreens
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var t0 = ts.touches[0];
                var t1 = ts.touches[1];
                if (t0.press.isPressed && t1.press.isPressed)
                {
                    Vector2 p0 = t0.position.ReadValue();
                    Vector2 p1 = t1.position.ReadValue();
                    Vector2 prev0 = p0 - t0.delta.ReadValue();
                    Vector2 prev1 = p1 - t1.delta.ReadValue();
                    float prevDist = Vector2.Distance(prev0, prev1);
                    float curDist = Vector2.Distance(p0, p1);
                    float pinchDelta = curDist - prevDist;
                    if (Mathf.Abs(pinchDelta) > 0.5f)
                    {
                        targetOrthographicSize -= pinchDelta * (zoomStep * 0.012f);
                        targetOrthographicSize = Mathf.Clamp(targetOrthographicSize, minOrthographicSize, maxOrthographicSize);
                    }
                }
            }
        }

        targetCamera.orthographicSize = Mathf.Lerp(
            targetCamera.orthographicSize,
            targetOrthographicSize,
            zoomSmoothing * Mathf.Max(0f, deltaTime));
    }

public void LateTick(float deltaTime, Vector2 targetVelocity)
    {
        if (target == null || targetCamera == null)
        {
            return;
        }

        Vector3 current = target.position;
        bool inWarpFlight = ForceWarpCameraLock || targetVelocity.sqrMagnitude > 520f; // > ~23 u/s warp transit
        // During warp keep camera locked cleanly behind/centered on the ship (never pushing past nose and flipping arrival illusion!)
        Vector3 lookAhead = inWarpFlight
            ? Vector3.zero
            : new Vector3(targetVelocity.x, targetVelocity.y, 0f) * velocityLookAhead;
        Vector3 desiredCombatLookAhead = Vector3.zero;
        if (!inWarpFlight && combatTarget != null && combatTarget != target && combatTarget.gameObject.activeInHierarchy)
        {
            Vector2 toCombatTarget = (Vector2)combatTarget.position - (Vector2)current;
            float targetDistance = toCombatTarget.magnitude;
            // Ignore ultra-close swarming enemies (e.g. kamikaze drones <= 2u) so they never whip the camera around!
            if (targetDistance > 2.0f)
            {
                float distanceInfluence = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.0f, 6.5f, targetDistance));
                desiredCombatLookAhead = (Vector3)(toCombatTarget / targetDistance) * combatTargetOffset * distanceInfluence;
            }
        }

        if (inWarpFlight)
        {
            smoothedCombatLookAhead = Vector3.zero;
            combatLookAheadVelocity = Vector3.zero;
        }
        else
        {
            // Dedicated heavy SmoothDamp for target-assist bias: rapid target switches in dense hordes glide butter-smooth!
            float assistSmoothTime = Mathf.Clamp(1.1f / Mathf.Max(0.4f, combatTargetOffsetSmoothing * 0.35f), 0.55f, 1.35f);
            float maxAssistSpeed = Mathf.Max(1.8f, combatTargetOffset * 1.4f);
            smoothedCombatLookAhead = Vector3.SmoothDamp(
                smoothedCombatLookAhead,
                desiredCombatLookAhead,
                ref combatLookAheadVelocity,
                assistSmoothTime,
                maxAssistSpeed,
                Mathf.Max(0.0001f, deltaTime));
        }

        Vector3 targetPosition = new Vector3(current.x, current.y, -10f) + lookAhead + smoothedCombatLookAhead;
        if (explosionShakeTimer > 0f && !inWarpFlight)
        {
            float falloff = Mathf.Clamp01(explosionShakeTimer / Mathf.Max(0.01f, explosionShakeDuration));
            Vector2 noise = new Vector2(
                Mathf.Sin(Time.time * explosionShakeFrequency),
                Mathf.Cos(Time.time * explosionShakeFrequency * 1.37f)) * explosionShakeAmplitude * 0.35f * falloff;
            Vector2 impulse = explosionShakeImpulse * falloff;
            targetPosition += new Vector3(noise.x + impulse.x, noise.y + impulse.y, 0f);
            explosionShakeTimer -= Mathf.Max(0f, deltaTime);
            explosionShakeImpulse = Vector2.Lerp(explosionShakeImpulse, Vector2.zero, Mathf.Clamp01(deltaTime * 12f));
        }

        // During warp: lock camera directly to ship center (zero lag-behind offset & zero dt jitter!).
        if (inWarpFlight)
        {
            targetCamera.transform.position = targetPosition;
            return;
        }

        // Steady exponential damping during normal flight/combat (never speeds up abruptly on target switches!)
        float followRate = Mathf.Max(0.5f, cameraMovementSmoothing + followSmoothing * 0.45f);
        float damp = 1f - Mathf.Exp(-followRate * Mathf.Max(0f, deltaTime));
        targetCamera.transform.position = Vector3.Lerp(targetCamera.transform.position, targetPosition, damp);
    }

    public void ResetCamera()
    {
        if (targetCamera == null)
        {
            return;
        }

        targetCamera.orthographic = true;
        smoothedCombatLookAhead = Vector3.zero;
        combatLookAheadVelocity = Vector3.zero;
        targetOrthographicSize = Mathf.Clamp(defaultOrthographicSize, minOrthographicSize, maxOrthographicSize);
        targetCamera.orthographicSize = targetOrthographicSize;
        targetCamera.clearFlags = CameraClearFlags.SolidColor;
        targetCamera.backgroundColor = new Color(0.032f, 0.056f, 0.102f);
    }

    private void EnsureCamera()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null)
        {
            return;
        }

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        targetCamera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
    }
}
