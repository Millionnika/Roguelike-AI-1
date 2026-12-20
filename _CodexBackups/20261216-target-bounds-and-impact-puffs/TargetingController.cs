using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TargetingController : MonoBehaviour
{
    [Header("Рамка цели")]
    [Tooltip("Спрайт рамки цели. Если пусто, берётся спрайт из рантайм-генерации.")]
    [SerializeField] private Sprite targetFrameSourceSprite;
    [Tooltip("Цвет рамки цели.")]
    [SerializeField] private Color targetFrameColor = new Color(0.45f, 0.75f, 1f, 0.95f);
    [Tooltip("Отступ рамки цели от корпуса объекта.")]
    [SerializeField, Min(0f)] private float targetFramePadding = 0.12f;
    [Tooltip("Во сколько раз рамка сжимается вокруг самых крупных целей.")]
    [SerializeField, Range(0.45f, 1f)] private float targetFrameLargeObjectScale = 0.58f;
    [Tooltip("Размер цели, с которого начинается сжатие рамки.")]
    [SerializeField, Min(0.1f)] private float targetFrameLargeObjectStartSize = 3f;
    [Header("Линия цели")]
    [Tooltip("Цвет линии цели в бою.")]
    [SerializeField] private Color targetLineColor = new Color(0.9f, 0.96f, 1f, 1f);
    [SerializeField, Range(0f, 1f)] private float targetLineAlpha = 0.42f;
    [Tooltip("Толщина линии цели. Обычно 0.02-0.06.")]
    [SerializeField, Min(0.01f)] private float targetLineWidth = 0.035f;
    [Tooltip("Sorting Order линии цели. Поднимайте, если линия перекрывается другими эффектами.")]
    [SerializeField] private int targetLineSortingOrder = 1;
    [Tooltip("Пунктир линии цели, если включён.")]
    [SerializeField] private bool targetLineDashed;
    [Tooltip("Длина штриха пунктира.")]
    [SerializeField, Min(0.02f)] private float targetLineDashSize = 0.35f;
    [Tooltip("Длина промежутка пунктира.")]
    [SerializeField, Min(0.01f)] private float targetLineGapSize = 0.2f;
    [Header("Выбор цели")]
    [Tooltip("Отступ клика по миру для выбора цели. Чем больше значение, тем легче попасть по цели.")]
    [SerializeField, Min(0f)] private float targetWorldClickPadding = 0.25f;
    [Tooltip("Автовыбор цели при наведении курсора/попадании в зону выбора.")]
    [SerializeField] private bool autoTargetEnabled = true;
    [Header("Подсказка атаки")]
    [SerializeField] private bool showAttackAssist;
    [SerializeField] private Color attackAssistOkColor = new Color(0.42f, 1f, 0.56f, 0.95f);
    [SerializeField] private Color attackAssistWarningColor = new Color(1f, 0.72f, 0.28f, 0.95f);
    [SerializeField, Min(0.2f)] private float attackAssistTextHeight = 1.4f;
    [SerializeField, Min(2f)] private int attackAssistFontSize = 4;
    [Header("Дуги оружия")]
    [SerializeField] private bool showWeaponArcVisual = true;
    [SerializeField] private bool showPerWeaponArcVisual = true;
    [SerializeField, Min(0.01f)] private float weaponArcRefreshInterval = 0.05f;

    private IReadOnlyList<EnemyShip> enemies;
    private IReadOnlyList<EnemyBaseLair> enemyBases;
    private IReadOnlyList<AlliedRepairBase> alliedBases;
    private Transform portalTransform;
    private PlayerShip player;
    private Camera mainCamera;
    private Transform worldRoot;
    private Action<string, string> logMessage;
    private Func<string, string> localize;

    private EnemyShip targetEnemy;
    private EnemyBaseLair targetBase;
    private Transform targetTransformOverride;
    private string targetLabelOverride;
    private bool targetAllowsWeaponFire = true;
    private bool manualTargetSelection;
    private bool manualAutoApproachRequested;
    private bool priorityTargetLock;
    private GameObject targetFrameObject;
    private SpriteRenderer targetFrameRenderer;
    private Sprite runtimeTargetFrameSprite;
    private LineRenderer targetLineRenderer;
    private Material targetingMaterial;
    private Texture2D dashedLineTexture;
    private ShipEquipmentState equipmentState;
    private TextMeshPro attackAssistText;
    private LineRenderer weaponArcRenderer;
    private string lastTargetLockLogName;
    private float nextWeaponArcRefreshTime;
    private readonly List<LineRenderer> perWeaponArcRenderers = new List<LineRenderer>();
    private readonly List<LineRenderer> targetWeaponArcRenderers = new List<LineRenderer>();

    internal EnemyShip TargetEnemy => targetEnemy;
    public EnemyBaseLair TargetBase => targetBase;
    public bool AutoTargetEnabled => autoTargetEnabled;
    public bool HasPlayerTarget => TryGetPlayerTargetPosition(out _);
    public bool TargetAllowsWeaponFire => targetAllowsWeaponFire;
    public bool HasPriorityTargetLock => priorityTargetLock && HasLockedHostileTarget;
    public bool HasLockedHostileTarget => (targetEnemy != null && targetEnemy.IsAlive()) || (targetBase != null && targetBase.IsAlive);
    public string CurrentTargetLabel
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(targetLabelOverride))
            {
                return targetLabelOverride;
            }

            if (targetEnemy != null)
            {
                return string.IsNullOrWhiteSpace(targetEnemy.Type) ? targetEnemy.Id : targetEnemy.Type;
            }

            if (targetBase != null)
            {
                return targetBase.name;
            }

            if (targetTransformOverride != null)
            {
                return targetTransformOverride.name;
            }

            return string.Empty;
        }
    }
    public Vector3 PlayerTargetPosition
    {
        get
        {
            TryGetPlayerTargetPosition(out Vector3 position);
            return position;
        }
    }

    internal void Initialize(
        PlayerShip playerShip,
        IReadOnlyList<EnemyShip> enemyList,
        IReadOnlyList<EnemyBaseLair> enemyBaseList,
        IReadOnlyList<AlliedRepairBase> alliedBaseList,
        Transform portalTransform,
        Transform worldRootTransform,
        Camera camera,
        Action<string, string> logCallback,
        Func<string, string> localizeCallback)
    {
        player = playerShip;
        enemies = enemyList;
        enemyBases = enemyBaseList;
        alliedBases = alliedBaseList;
        this.portalTransform = portalTransform;
        worldRoot = worldRootTransform;
        mainCamera = camera;
        logMessage = logCallback;
        localize = localizeCallback;
    }

    internal void SetEnemies(IReadOnlyList<EnemyShip> enemyList)
    {
        enemies = enemyList;
    }

    internal void SetEnemyBases(IReadOnlyList<EnemyBaseLair> baseList)
    {
        enemyBases = baseList;
    }

    internal void SetAlliedBases(IReadOnlyList<AlliedRepairBase> baseList)
    {
        alliedBases = baseList;
    }

    internal void SetPortalTransform(Transform portal)
    {
        portalTransform = portal;
    }

    internal void SetPlayer(PlayerShip playerShip)
    {
        player = playerShip;
    }

    internal void SetEquipmentState(ShipEquipmentState state)
    {
        equipmentState = state;
        nextWeaponArcRefreshTime = 0f;
    }

    public void SetCamera(Camera camera)
    {
        mainCamera = camera;
    }

    public void SetWorldRoot(Transform root)
    {
        worldRoot = root;
        if (targetFrameObject != null)
        {
            targetFrameObject.transform.SetParent(GetVisualParent(), true);
        }
        if (targetLineRenderer != null)
        {
            targetLineRenderer.transform.SetParent(GetVisualParent(), true);
        }
    }

    internal void SetTargetEnemy(EnemyShip enemy)
    {
        targetTransformOverride = null;
        targetLabelOverride = string.Empty;
        targetAllowsWeaponFire = true;
        if (HasPriorityTargetLock)
        {
            bool keepingLockedEnemy = targetEnemy != null && targetEnemy.IsAlive() && targetEnemy == enemy;
            if (!keepingLockedEnemy)
            {
                return;
            }
        }

        if (manualTargetSelection)
        {
            // Если цель выбрана вручную, не переписываем её, пока текущая цель жива.
            // Автопилот не должен сбрасывать ручную цель раньше времени.
            bool manualEnemyAlive = targetEnemy != null && targetEnemy.IsAlive();
            bool manualBaseAlive = targetBase != null && targetBase.IsAlive;
            if (manualEnemyAlive || manualBaseAlive)
            {
                return;
            }
        }

        targetEnemy = enemy != null && enemy.IsAlive() ? enemy : null;
        if (targetEnemy != null)
        {
            targetBase = null;
            manualAutoApproachRequested = false;
        }

        UpdateTargetState();
    }

    public void ClearTarget()
    {
        targetEnemy = null;
        targetBase = null;
        targetTransformOverride = null;
        targetLabelOverride = string.Empty;
        targetAllowsWeaponFire = true;
        manualTargetSelection = false;
        manualAutoApproachRequested = false;
        priorityTargetLock = false;
        UpdateTargetState();
        SetTargetingVisualsActive(false);
    }

    internal bool TrySelectFromOverview(EnemyShip enemy)
    {
        return TrySelectFromOverview(enemy, false);
    }

    internal bool TrySelectFromOverview(EnemyShip enemy, bool engageAutoApproach)
    {
        if (enemy == null || !enemy.IsAlive())
        {
            return false;
        }

        targetBase = null;
        targetTransformOverride = null;
        targetLabelOverride = string.Empty;
        targetEnemy = enemy;
        manualTargetSelection = true;
        manualAutoApproachRequested = engageAutoApproach;
        UpdateTargetState();
        LogTargetLocked(string.IsNullOrWhiteSpace(enemy.Type) ? enemy.Id : enemy.Type);
        return true;
    }

    internal bool TrySelectFromOverview(EnemyBaseLair baseLair, bool engageAutoApproach)
    {
        if (baseLair == null || !baseLair.IsAlive)
        {
            return false;
        }

        targetEnemy = null;
        targetTransformOverride = null;
        targetLabelOverride = string.Empty;
        targetBase = baseLair;
        targetAllowsWeaponFire = true;
        manualTargetSelection = true;
        manualAutoApproachRequested = engageAutoApproach;
        UpdateTargetState();
        LogTargetLocked(baseLair.name);
        return true;
    }

    internal bool TrySelectFromOverview(AlliedRepairBase alliedBase, bool engageAutoApproach)
    {
        if (alliedBase == null || !alliedBase.gameObject.activeInHierarchy)
        {
            return false;
        }

        targetEnemy = null;
        targetBase = null;
        targetTransformOverride = alliedBase.transform;
        targetLabelOverride = string.IsNullOrWhiteSpace(alliedBase.name) ? alliedBase.gameObject.name : alliedBase.name;
        targetAllowsWeaponFire = false;
        manualTargetSelection = true;
        manualAutoApproachRequested = engageAutoApproach;
        UpdateTargetState();
        LogTargetLocked(targetLabelOverride);
        return true;
    }

    internal bool TrySelectFromOverview(Transform targetTransform, string targetLabel, bool engageAutoApproach, bool allowWeaponFire = true)
    {
        if (targetTransform == null || !targetTransform.gameObject.activeInHierarchy)
        {
            return false;
        }

        targetEnemy = null;
        targetBase = null;
        targetTransformOverride = targetTransform;
        targetLabelOverride = string.IsNullOrWhiteSpace(targetLabel) ? targetTransform.name : targetLabel;
        targetAllowsWeaponFire = allowWeaponFire;
        manualTargetSelection = true;
        manualAutoApproachRequested = engageAutoApproach;
        UpdateTargetState();
        LogTargetLocked(targetLabelOverride);
        return true;
    }

    public bool TrySelectFromWorld(Vector3 worldPoint)
    {
        return TrySelectFromWorld(worldPoint, false);
    }

    public bool TrySelectFromWorld(Vector3 worldPoint, bool engageAutoApproach)
    {
        EnemyShip selectedEnemy = null;
        float bestDistanceSqr = float.MaxValue;

        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyShip enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive())
                {
                    continue;
                }

                float distanceSqr;
                if (!TrySelectTargetAtWorldPoint(enemy.Transform, worldPoint, out distanceSqr))
                {
                    continue;
                }

                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    selectedEnemy = enemy;
                }
            }
        }

        EnemyBaseLair selectedBase = null;
        if (enemyBases != null)
        {
            for (int i = 0; i < enemyBases.Count; i++)
            {
                EnemyBaseLair baseLair = enemyBases[i];
                if (baseLair == null || !baseLair.IsAlive)
                {
                    continue;
                }

                float distanceSqr;
                if (!TrySelectTargetAtWorldPoint(baseLair.transform, worldPoint, out distanceSqr))
                {
                    continue;
                }

                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    selectedEnemy = null;
                    selectedBase = baseLair;
                }
            }
        }

        AlliedRepairBase selectedAlliedBase = null;
        if (alliedBases != null)
        {
            for (int i = 0; i < alliedBases.Count; i++)
            {
                AlliedRepairBase alliedBase = alliedBases[i];
                if (alliedBase == null || !alliedBase.gameObject.activeInHierarchy)
                {
                    continue;
                }

                float distanceSqr;
                if (!TrySelectTargetAtWorldPoint(alliedBase.transform, worldPoint, out distanceSqr))
                {
                    continue;
                }

                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    selectedEnemy = null;
                    selectedBase = null;
                    selectedAlliedBase = alliedBase;
                }
            }
        }

        Transform selectedTransform = null;
        string selectedLabel = string.Empty;
        if (portalTransform != null && portalTransform.gameObject.activeInHierarchy)
        {
            float distanceSqr;
            if (TrySelectTargetAtWorldPoint(portalTransform, worldPoint, out distanceSqr) && distanceSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distanceSqr;
                selectedEnemy = null;
                selectedBase = null;
                selectedAlliedBase = null;
                selectedTransform = portalTransform;
                selectedLabel = string.IsNullOrWhiteSpace(portalTransform.name) ? portalTransform.gameObject.name : portalTransform.name;
            }
        }

        if (selectedEnemy != null)
        {
            return TrySelectFromOverview(selectedEnemy, engageAutoApproach);
        }

        if (selectedBase != null)
        {
            return TrySelectFromOverview(selectedBase, engageAutoApproach);
        }

        if (selectedAlliedBase != null)
        {
            TrySelectFromOverview(selectedAlliedBase, engageAutoApproach);
            return false;
        }

        if (selectedTransform != null)
        {
            TrySelectFromOverview(selectedTransform, selectedLabel, engageAutoApproach, false);
            return false;
        }

        return false;
    }

    public bool HasManualTargetSelection => manualTargetSelection;
    public bool IsPriorityLockedTarget(Transform targetTransform)
    {
        if (!HasPriorityTargetLock || targetTransform == null)
        {
            return false;
        }

        return TryGetCurrentTargetTransform(out Transform currentTarget) && currentTarget == targetTransform;
    }

    public bool TryLockCurrentTarget()
    {
        UpdateTargetState();
        if (!HasLockedHostileTarget)
        {
            priorityTargetLock = false;
            return false;
        }

        priorityTargetLock = true;
        manualTargetSelection = true;
        manualAutoApproachRequested = false;
        return true;
    }

    public void ClearPriorityTargetLock()
    {
        priorityTargetLock = false;
    }

    public bool ManualAutoApproachRequested => manualAutoApproachRequested;
    public void ClearManualAutoApproachRequest()
    {
        manualAutoApproachRequested = false;
    }
    public void SetAutoTargetEnabled(bool enabled)
    {
        autoTargetEnabled = enabled;
    }

    public void ToggleAutoTargetEnabled()
    {
        autoTargetEnabled = !autoTargetEnabled;
    }

    public void TickAutoTarget(float weaponRange)
    {
        if (!autoTargetEnabled || player == null || player.Transform == null)
        {
            return;
        }

        float clampedRange = Mathf.Max(0.1f, weaponRange);
        float rangeSqr = clampedRange * clampedRange;

        UpdateTargetState();

        if (HasPriorityTargetLock)
        {
            return;
        }

        if (manualTargetSelection)
        {
            if (TryGetCurrentTargetTransform(out Transform manualTargetTransform) &&
                manualTargetTransform != null)
            {
                return;
            }

            manualTargetSelection = false;
            targetEnemy = null;
            targetBase = null;
            manualAutoApproachRequested = false;
        }

        if (targetEnemy != null &&
            targetEnemy.IsAlive() &&
            targetEnemy.Transform != null &&
            IsTargetInsideWeaponEnvelope(targetEnemy.Transform))
        {
            return;
        }

        if (targetBase != null &&
            targetBase.IsAlive &&
            IsTargetInsideWeaponEnvelope(targetBase.transform))
        {
            return;
        }

        EnemyShip bestEnemy = FindNearestEnemyInRange(rangeSqr);
        EnemyBaseLair bestBase = FindNearestBaseInRange(rangeSqr);
        if (bestEnemy != null && bestBase != null)
        {
            float enemyDistance = ((Vector2)bestEnemy.Transform.position - (Vector2)player.Transform.position).sqrMagnitude;
            float baseDistance = ((Vector2)bestBase.transform.position - (Vector2)player.Transform.position).sqrMagnitude;
            if (enemyDistance <= baseDistance)
            {
                targetEnemy = bestEnemy;
                targetBase = null;
            }
            else
            {
                targetEnemy = null;
                targetBase = bestBase;
            }
        }
        else if (bestEnemy != null)
        {
            targetEnemy = bestEnemy;
            targetBase = null;
        }
        else if (bestBase != null)
        {
            targetEnemy = null;
            targetBase = bestBase;
        }
        else
        {
            targetEnemy = null;
            targetBase = null;
        }

        UpdateTargetState();
    }

    public void AutoAcquireNearestEnemyInRange(float maxRange)
    {
        if (manualTargetSelection || player == null || player.Transform == null || enemies == null)
        {
            return;
        }

        float clampedRange = Mathf.Max(0.1f, maxRange);
        float bestSqr = clampedRange * clampedRange;
        EnemyShip best = null;
        Vector2 playerPosition = player.Transform.position;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
            {
                continue;
            }

            float distanceSqr = ((Vector2)enemy.Transform.position - playerPosition).sqrMagnitude;
            if (distanceSqr <= bestSqr)
            {
                bestSqr = distanceSqr;
                best = enemy;
            }
        }

        if (best != null)
        {
            SetTargetEnemy(best);
        }
    }


private EnemyShip FindNearestEnemyInRange(float rangeSqr)
    {
        if (enemies == null || player == null || player.Transform == null)
        {
            return null;
        }

        EnemyShip best = null;
        float bestSqr = rangeSqr;
        Vector2 playerPosition = player.Transform.position;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
            {
                continue;
            }

            float distanceSqr = ((Vector2)enemy.Transform.position - playerPosition).sqrMagnitude;
            if (distanceSqr <= bestSqr && IsTargetInsideWeaponEnvelope(enemy.Transform))
            {
                bestSqr = distanceSqr;
                best = enemy;
            }
        }

        return best;
    }

    private EnemyBaseLair FindNearestBaseInRange(float rangeSqr)
    {
        if (enemyBases == null || player == null || player.Transform == null)
        {
            return null;
        }

        EnemyBaseLair best = null;
        float bestSqr = rangeSqr;
        Vector2 playerPosition = player.Transform.position;

        for (int i = 0; i < enemyBases.Count; i++)
        {
            EnemyBaseLair baseLair = enemyBases[i];
            if (baseLair == null || !baseLair.IsAlive)
            {
                continue;
            }

            float distanceSqr = ((Vector2)baseLair.transform.position - playerPosition).sqrMagnitude;
            if (distanceSqr <= bestSqr && IsTargetInsideWeaponEnvelope(baseLair.transform))
            {
                bestSqr = distanceSqr;
                best = baseLair;
            }
        }

        return best;
    }

    private bool IsTargetInsideWeaponEnvelope(Transform targetTransform)
    {
        if (targetTransform == null || equipmentState == null || player == null || player.Transform == null)
        {
            return false;
        }

        float targetRadius = ResolveTargetRadius(targetTransform);
        if (equipmentState.RuntimeWeapons != null)
        {
            for (int i = 0; i < equipmentState.RuntimeWeapons.Count; i++)
            {
                WeaponInstance weapon = equipmentState.RuntimeWeapons[i];
                if (weapon == null || weapon.Data == null)
                {
                    continue;
                }

                if (IsInsideWeaponArcWithTouch(weapon, targetTransform.position, targetRadius))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static float ResolveTargetRadius(Transform targetTransform)
    {
        if (targetTransform == null)
        {
            return 0f;
        }

        Collider2D collider = targetTransform.GetComponentInChildren<Collider2D>();
        if (collider != null)
        {
            return Mathf.Max(collider.bounds.extents.x, collider.bounds.extents.y);
        }

        SpriteRenderer renderer = targetTransform.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null)
        {
            return Mathf.Max(renderer.bounds.extents.x, renderer.bounds.extents.y);
        }

        return 0f;
    }

    private static bool IsInsideWeaponArcWithTouch(WeaponInstance weapon, Vector3 targetPosition, float targetRadius)
    {
        if (weapon == null || weapon.Data == null)
        {
            return false;
        }

        Vector2 origin = weapon.GetMuzzlePosition();
        Vector2 toTarget = (Vector2)targetPosition - origin;
        float distance = toTarget.magnitude;
        float range = Mathf.Max(0.1f, weapon.EffectiveMaxRange);
        if (distance > range + Mathf.Max(0f, targetRadius))
        {
            return false;
        }

        float arc = Mathf.Clamp(weapon.Data.firingAngle, 0f, 360f);
        if (arc >= 359.9f || distance <= 0.0001f)
        {
            return true;
        }

        Vector2 forward = weapon.GetArcCenterDirection();
        float angleToCenter = Vector2.Angle(forward, toTarget.normalized);
        float halfArc = arc * 0.5f;
        float extraAngle = targetRadius > 0f && distance > 0.0001f
            ? Mathf.Rad2Deg * Mathf.Asin(Mathf.Clamp(targetRadius / Mathf.Max(0.0001f, distance), 0f, 1f))
            : 0f;

        return angleToCenter <= halfArc + extraAngle;
    }

    private bool IsTargetInRange(Vector3 targetPosition, float rangeSqr)
    {
        Vector2 playerPosition = player.Transform.position;
        float distanceSqr = ((Vector2)targetPosition - playerPosition).sqrMagnitude;
        return distanceSqr <= rangeSqr;
    }
    public bool TryGetPlayerTargetPosition(out Vector3 targetPosition)
    {
        if (TryGetCurrentTargetTransform(out Transform targetTransform))
        {
            targetPosition = targetTransform.position;
            return true;
        }

        targetPosition = Vector3.zero;
        return false;
    }

    public bool TryGetCurrentTargetTransform(out Transform targetTransform)
    {
        if (targetTransformOverride != null && targetTransformOverride.gameObject.activeInHierarchy)
        {
            targetTransform = targetTransformOverride;
            return true;
        }

        if (targetEnemy != null && targetEnemy.IsAlive() && targetEnemy.Transform != null)
        {
            targetTransform = targetEnemy.Transform;
            return true;
        }

        if (targetBase != null && targetBase.IsAlive)
        {
            targetTransform = targetBase.transform;
            return true;
        }

        targetTransform = null;
        return false;
    }

    public bool TryGetCurrentTargetRadius(out float targetRadius)
    {
        targetRadius = 0f;
        if (!TryGetCurrentTargetTransform(out Transform targetTransform) || targetTransform == null)
        {
            return false;
        }

        targetRadius = ResolveTargetRadius(targetTransform);
        return true;
    }

    public void UpdateTargetState()
    {
        if (targetTransformOverride != null && !targetTransformOverride.gameObject.activeInHierarchy)
        {
            targetTransformOverride = null;
            targetLabelOverride = string.Empty;
            targetAllowsWeaponFire = true;
            manualTargetSelection = false;
            manualAutoApproachRequested = false;
            priorityTargetLock = false;
        }

        if (targetEnemy != null && !targetEnemy.IsAlive())
        {
            targetEnemy = null;
            targetAllowsWeaponFire = true;
            manualTargetSelection = false;
            manualAutoApproachRequested = false;
            priorityTargetLock = false;
        }
        if (targetBase != null && !targetBase.IsAlive)
        {
            targetBase = null;
            targetAllowsWeaponFire = true;
            manualTargetSelection = false;
            manualAutoApproachRequested = false;
            priorityTargetLock = false;
        }

        if (enemies == null)
        {
            return;
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy != null && enemy.TargetRenderer != null)
            {
                enemy.TargetRenderer.gameObject.SetActive(enemy == targetEnemy);
            }
        }
    }

    public void TickVisuals()
    {
        UpdateTargetState();
        RotateTargetRing();

        Transform targetTransform = null;
        bool hasTarget = player != null && player.Transform != null && TryGetCurrentTargetTransform(out targetTransform);
        if (!hasTarget)
        {
            SetTargetingVisualsActive(false);
            return;
        }

        EnsureTargetingVisuals();

        Bounds targetBounds;
        if (!TryCalculateTargetBounds(targetTransform, out targetBounds))
        {
            targetBounds = new Bounds(targetTransform.position, Vector3.one);
        }

        if (targetFrameRenderer != null && targetFrameRenderer.sprite != null)
        {
            float largestDimension = Mathf.Max(targetBounds.size.x, targetBounds.size.y);
            float largeTargetBlend = Mathf.InverseLerp(targetFrameLargeObjectStartSize, targetFrameLargeObjectStartSize * 2.4f, largestDimension);
            float boundsScale = Mathf.Lerp(1f, targetFrameLargeObjectScale, largeTargetBlend);
            Vector3 size = targetBounds.size * boundsScale + new Vector3(targetFramePadding, targetFramePadding, 0f);
            size.x = Mathf.Max(0.6f, size.x);
            size.y = Mathf.Max(0.6f, size.y);
            Vector3 spriteSize = targetFrameRenderer.sprite.bounds.size;
            targetFrameObject.SetActive(true);
            targetFrameObject.transform.position = new Vector3(targetBounds.center.x, targetBounds.center.y, 0f);
            targetFrameObject.transform.rotation = Quaternion.identity;
            targetFrameObject.transform.localScale = new Vector3(
                spriteSize.x > 0.001f ? size.x / spriteSize.x : 1f,
                spriteSize.y > 0.001f ? size.y / spriteSize.y : 1f,
                1f);
            targetFrameRenderer.color = targetFrameColor;
        }

        if (targetLineRenderer != null)
        {
            Vector3 start = player.Transform.position;
            Vector3 end = targetBounds.center;
            start.z = 0f;
            end.z = 0f;
            ConfigureLineRenderer(
                targetLineRenderer,
                GetResolvedTargetLineColor(),
                targetLineWidth,
                targetLineSortingOrder,
                targetLineDashed,
                targetLineDashSize,
                targetLineGapSize,
                start,
                end);
        }

        UpdateAttackAssist(targetBounds.center);
        UpdateWeaponArcVisual();
        UpdateTargetWeaponArcVisuals();
    }

    private Color GetResolvedTargetLineColor()
    {
        Color color = targetLineColor;
        color.a = Mathf.Clamp01(targetLineAlpha);
        return color;
    }

    private void OnDestroy()
    {
        if (runtimeTargetFrameSprite != null)
        {
            Destroy(runtimeTargetFrameSprite);
        }
        if (targetingMaterial != null)
        {
            Destroy(targetingMaterial);
        }
        if (dashedLineTexture != null)
        {
            Destroy(dashedLineTexture);
        }
        if (attackAssistText != null)
        {
            Destroy(attackAssistText.gameObject);
        }
        if (weaponArcRenderer != null)
        {
            Destroy(weaponArcRenderer.gameObject);
        }
        for (int i = 0; i < perWeaponArcRenderers.Count; i++)
        {
            if (perWeaponArcRenderers[i] != null)
            {
                Destroy(perWeaponArcRenderers[i].gameObject);
            }
        }
        perWeaponArcRenderers.Clear();
        for (int i = 0; i < targetWeaponArcRenderers.Count; i++)
        {
            if (targetWeaponArcRenderers[i] != null)
            {
                Destroy(targetWeaponArcRenderers[i].gameObject);
            }
        }
        targetWeaponArcRenderers.Clear();
    }

    private bool TrySelectTargetAtWorldPoint(Transform targetTransform, Vector3 worldPosition, out float distanceSqr)
    {
        distanceSqr = float.MaxValue;
        if (targetTransform == null || !targetTransform.gameObject.activeInHierarchy)
        {
            return false;
        }

        Bounds bounds;
        if (!TryCalculateTargetBounds(targetTransform, out bounds))
        {
            return false;
        }

        bounds.Expand(new Vector3(targetWorldClickPadding, targetWorldClickPadding, 0f));
        if (!bounds.Contains(worldPosition))
        {
            return false;
        }

        distanceSqr = ((Vector2)bounds.center - (Vector2)worldPosition).sqrMagnitude;
        return true;
    }

    private void EnsureTargetingVisuals()
    {
        Transform parent = GetVisualParent();
        if (targetFrameObject == null)
        {
            targetFrameObject = new GameObject("TargetFrame");
            targetFrameObject.transform.SetParent(parent, false);
            targetFrameRenderer = targetFrameObject.AddComponent<SpriteRenderer>();
            targetFrameRenderer.sortingOrder = 40;
        }

        if (targetFrameRenderer != null && targetFrameRenderer.sprite == null)
        {
            targetFrameRenderer.sprite = GetTargetFrameSprite();
        }

        if (targetLineRenderer == null)
        {
            GameObject lineObject = new GameObject("TargetLine");
            lineObject.transform.SetParent(parent, false);
            targetLineRenderer = lineObject.AddComponent<LineRenderer>();
            targetLineRenderer.positionCount = 2;
            targetLineRenderer.useWorldSpace = true;
            targetLineRenderer.alignment = LineAlignment.View;
            targetLineRenderer.textureMode = LineTextureMode.Stretch;
            targetLineRenderer.numCapVertices = 4;
            targetLineRenderer.sortingOrder = targetLineSortingOrder;
            targetLineRenderer.material = GetTargetingMaterial();
        }

        if (attackAssistText == null && showAttackAssist)
        {
            GameObject textObject = new GameObject("TargetAttackAssist");
            textObject.transform.SetParent(parent, false);
            attackAssistText = textObject.AddComponent<TextMeshPro>();
            attackAssistText.alignment = TextAlignmentOptions.Center;
            attackAssistText.fontSize = attackAssistFontSize;
            attackAssistText.enableWordWrapping = false;
            attackAssistText.raycastTarget = false;
            MeshRenderer renderer = attackAssistText.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sortingOrder = 55;
            }
        }

        if (weaponArcRenderer == null && showWeaponArcVisual && !showPerWeaponArcVisual)
        {
            GameObject arcObject = new GameObject("WeaponArcVisual");
            arcObject.transform.SetParent(parent, false);
            weaponArcRenderer = arcObject.AddComponent<LineRenderer>();
            weaponArcRenderer.useWorldSpace = true;
            weaponArcRenderer.alignment = LineAlignment.View;
            weaponArcRenderer.textureMode = LineTextureMode.Stretch;
            weaponArcRenderer.numCapVertices = 2;
            weaponArcRenderer.material = GetTargetingMaterial();
        }
    }

    private Transform GetVisualParent()
    {
        return worldRoot != null ? worldRoot : transform;
    }

    private void RotateTargetRing()
    {
        if (enemies == null)
        {
            return;
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy != null && enemy.TargetRenderer != null && enemy == targetEnemy)
            {
                enemy.TargetRenderer.transform.Rotate(0f, 0f, 65f * Time.deltaTime);
            }
        }
    }

    private void SetTargetingVisualsActive(bool active)
    {
        if (targetFrameObject != null)
        {
            targetFrameObject.SetActive(active);
        }
        if (targetLineRenderer != null)
        {
            targetLineRenderer.gameObject.SetActive(active);
        }
        if (attackAssistText != null)
        {
            attackAssistText.gameObject.SetActive(active && showAttackAssist);
        }
        if (weaponArcRenderer != null)
        {
            weaponArcRenderer.gameObject.SetActive(active && showWeaponArcVisual && !showPerWeaponArcVisual);
        }
        for (int i = 0; i < perWeaponArcRenderers.Count; i++)
        {
            if (perWeaponArcRenderers[i] != null)
            {
                perWeaponArcRenderers[i].gameObject.SetActive(active && showWeaponArcVisual && showPerWeaponArcVisual);
            }
        }
        for (int i = 0; i < targetWeaponArcRenderers.Count; i++)
        {
            if (targetWeaponArcRenderers[i] != null)
            {
                targetWeaponArcRenderers[i].gameObject.SetActive(active && showWeaponArcVisual);
            }
        }
    }

    private void UpdateAttackAssist(Vector3 targetPosition)
    {
        if (!showAttackAssist)
        {
            if (attackAssistText != null)
            {
                attackAssistText.gameObject.SetActive(false);
            }
            return;
        }

        EnsureTargetingVisuals();
        if (attackAssistText == null || player == null || player.Transform == null)
        {
            return;
        }

        if (!TryGetAttackAssistMetrics(targetPosition, out float distance, out float range, out float angle, out float allowedAngle))
        {
            attackAssistText.gameObject.SetActive(false);
            return;
        }

        bool inRange = distance <= range + 0.01f;
        bool inAngle = allowedAngle >= 359.9f || angle <= allowedAngle * 0.5f + 0.1f;
        attackAssistText.color = inRange && inAngle ? attackAssistOkColor : attackAssistWarningColor;
        attackAssistText.text = "R " + distance.ToString("0.0") + "/" + range.ToString("0.0") +
                                "  A " + angle.ToString("0") + "°/" + allowedAngle.ToString("0") + "°";
        Vector3 anchor = player.Transform.position;
        attackAssistText.transform.position = new Vector3(anchor.x, anchor.y + attackAssistTextHeight, 0f);
        attackAssistText.gameObject.SetActive(true);
    }

    private bool TryGetAttackAssistMetrics(Vector3 targetPosition, out float distance, out float range, out float angle, out float allowedAngle)
    {
        distance = 0f;
        range = 0f;
        angle = 0f;
        allowedAngle = 360f;

        if (player == null || player.Transform == null || equipmentState == null || equipmentState.InstalledWeapons == null)
        {
            return false;
        }

        Vector2 toTarget = (Vector2)(targetPosition - player.Transform.position);
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return false;
        }

        distance = toTarget.magnitude;
        Vector2 forward = player.Transform.up;
        angle = Vector2.Angle(forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector2.up, toTarget.normalized);

        int weaponCount = equipmentState.InstalledWeapons.Count;
        int validWeapons = 0;
        float totalRange = 0f;
        float maxAngle = 0f;
        for (int i = 0; i < weaponCount; i++)
        {
            WeaponDataSO weapon = equipmentState.InstalledWeapons[i];
            if (weapon == null)
            {
                continue;
            }

            float weaponRange = weapon.maxRange > 0f
                ? weapon.maxRange
                : (weapon.projectileMaxDistance > 0f ? weapon.projectileMaxDistance : 6f);
            totalRange += weaponRange;
            validWeapons++;
            maxAngle = Mathf.Max(maxAngle, Mathf.Clamp(weapon.firingAngle, 0f, 360f));
        }

        if (validWeapons == 0)
        {
            return false;
        }

        range = Mathf.Max(0.1f, totalRange / validWeapons);
        allowedAngle = Mathf.Max(1f, maxAngle);
        return true;
    }

    private void UpdateWeaponArcVisual()
    {
        if (!showWeaponArcVisual)
        {
            if (weaponArcRenderer != null)
            {
                weaponArcRenderer.gameObject.SetActive(false);
            }
            return;
        }

        if (showPerWeaponArcVisual)
        {
            UpdatePerWeaponArcVisuals();
            if (weaponArcRenderer != null)
            {
                weaponArcRenderer.gameObject.SetActive(false);
            }
            return;
        }

        float now = Time.unscaledTime;
        if (now < nextWeaponArcRefreshTime)
        {
            return;
        }

        nextWeaponArcRefreshTime = now + Mathf.Max(0.01f, weaponArcRefreshInterval);

        EnsureTargetingVisuals();
        if (weaponArcRenderer == null || player == null || player.Transform == null)
        {
            return;
        }

        if (!TryGetWeaponArcSpec(out float range, out float allowedAngle, out WeaponDataSO visualWeapon))
        {
            weaponArcRenderer.gameObject.SetActive(false);
            return;
        }

        GetWeaponArcAnchor(out Vector2 center, out Vector2 forward);
        float clampedAngle = Mathf.Clamp(allowedAngle, 1f, 360f);
        int segments = GetWeaponArcSegments(visualWeapon);
        ApplyArcStyle(weaponArcRenderer, visualWeapon);
        weaponArcRenderer.gameObject.SetActive(true);

        if (clampedAngle >= 359.5f)
        {
            weaponArcRenderer.loop = true;
            weaponArcRenderer.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)segments;
                float radians = t * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                weaponArcRenderer.SetPosition(i, new Vector3(center.x + dir.x * range, center.y + dir.y * range, 0f));
            }
            return;
        }

        weaponArcRenderer.loop = false;
        int arcPoints = segments + 1;
        int totalPoints = arcPoints + 2;
        weaponArcRenderer.positionCount = totalPoints;
        float half = clampedAngle * 0.5f;
        Vector2 leftDir = (Quaternion.Euler(0f, 0f, -half) * forward).normalized;
        weaponArcRenderer.SetPosition(0, new Vector3(center.x, center.y, 0f));
        weaponArcRenderer.SetPosition(1, new Vector3(center.x + leftDir.x * range, center.y + leftDir.y * range, 0f));

        for (int i = 0; i < arcPoints; i++)
        {
            float t = i / (float)(arcPoints - 1);
            float angle = Mathf.Lerp(-half, half, t);
            Vector2 dir = (Quaternion.Euler(0f, 0f, angle) * forward).normalized;
            weaponArcRenderer.SetPosition(i + 1, new Vector3(center.x + dir.x * range, center.y + dir.y * range, 0f));
        }

        weaponArcRenderer.SetPosition(totalPoints - 1, new Vector3(center.x, center.y, 0f));
    }

    private bool TryGetWeaponArcSpec(out float range, out float allowedAngle, out WeaponDataSO visualWeapon)
    {
        range = 0f;
        allowedAngle = 360f;
        visualWeapon = null;
        if (equipmentState == null || equipmentState.InstalledWeapons == null)
        {
            return false;
        }

        int validWeapons = 0;
        float totalRange = 0f;
        float maxAngle = 0f;
        for (int i = 0; i < equipmentState.InstalledWeapons.Count; i++)
        {
            WeaponDataSO weapon = equipmentState.InstalledWeapons[i];
            if (!ShouldRenderWeaponArc(weapon))
            {
                continue;
            }

            float weaponRange = GetWeaponBaseRange(weapon);
            totalRange += weaponRange;
            validWeapons++;
            maxAngle = Mathf.Max(maxAngle, Mathf.Clamp(weapon.firingAngle, 0f, 360f));
            visualWeapon ??= weapon;
        }

        if (validWeapons == 0)
        {
            return false;
        }

        range = Mathf.Max(0.1f, totalRange / validWeapons);
        allowedAngle = Mathf.Max(1f, maxAngle);
        return true;
    }

    private void UpdatePerWeaponArcVisuals()
    {
        if (player == null || player.Transform == null || equipmentState == null)
        {
            SetPerWeaponArcCount(0);
            return;
        }

        int count = 0;
        if (equipmentState.RuntimeWeapons != null && equipmentState.RuntimeWeapons.Count > 0)
        {
            for (int i = 0; i < equipmentState.RuntimeWeapons.Count; i++)
            {
                WeaponInstance runtimeWeapon = equipmentState.RuntimeWeapons[i];
                if (runtimeWeapon != null && ShouldRenderWeaponArc(runtimeWeapon.Data))
                {
                    count++;
                }
            }
        }
        else if (equipmentState.InstalledWeapons != null)
        {
            for (int i = 0; i < equipmentState.InstalledWeapons.Count; i++)
            {
                if (ShouldRenderWeaponArc(equipmentState.InstalledWeapons[i]))
                {
                    count++;
                }
            }
        }

        SetPerWeaponArcCount(count);
        if (count == 0)
        {
            return;
        }

        int rendererIndex = 0;
        if (equipmentState.RuntimeWeapons != null && equipmentState.RuntimeWeapons.Count > 0)
        {
            for (int i = 0; i < equipmentState.RuntimeWeapons.Count; i++)
            {
                WeaponInstance runtimeWeapon = equipmentState.RuntimeWeapons[i];
                if (runtimeWeapon == null || !ShouldRenderWeaponArc(runtimeWeapon.Data))
                {
                    continue;
                }

                LineRenderer renderer = perWeaponArcRenderers[rendererIndex++];
                if (renderer == null)
                {
                    continue;
                }

                Transform muzzle = runtimeWeapon.MuzzleTransform;
                Vector2 center = muzzle != null ? (Vector2)muzzle.position : (Vector2)player.Transform.position;
                Vector2 forward = player.Transform.up;
                if (muzzle != null)
                {
                    Transform mount = muzzle.parent != null ? muzzle.parent : muzzle;
                    Transform slot = mount.parent != null ? mount.parent : mount;
                    center = slot.position;
                    Vector2 slotForward = slot.up.sqrMagnitude > 0.0001f ? (Vector2)slot.up : (Vector2)muzzle.up;
                    forward = slotForward.sqrMagnitude > 0.0001f ? slotForward.normalized : (Vector2)player.Transform.up;
                }

                float range = runtimeWeapon.GetEffectiveMaxRange(player != null ? player.BonusWeaponRange : 0f);
                float angle = Mathf.Clamp(runtimeWeapon.Data.firingAngle, 1f, 360f);
                DrawArcRenderer(renderer, center, forward, Mathf.Max(0.1f, range), angle, runtimeWeapon.Data);
            }
        }
        else if (equipmentState.InstalledWeapons != null)
        {
            for (int i = 0; i < equipmentState.InstalledWeapons.Count; i++)
            {
                WeaponDataSO weapon = equipmentState.InstalledWeapons[i];
                if (!ShouldRenderWeaponArc(weapon))
                {
                    continue;
                }

                LineRenderer renderer = perWeaponArcRenderers[rendererIndex++];
                if (renderer == null)
                {
                    continue;
                }

                Vector2 center = player.Transform.position;
                Vector2 forward = player.Transform.up;
                if (equipmentState.WeaponMuzzles != null && i < equipmentState.WeaponMuzzles.Count && equipmentState.WeaponMuzzles[i] != null)
                {
                    Transform muzzle = equipmentState.WeaponMuzzles[i];
                    Transform mount = muzzle.parent != null ? muzzle.parent : muzzle;
                    Transform slot = mount.parent != null ? mount.parent : mount;
                    center = slot.position;
                    Vector2 slotForward = slot.up.sqrMagnitude > 0.0001f ? (Vector2)slot.up : (Vector2)muzzle.up;
                    forward = slotForward.sqrMagnitude > 0.0001f ? slotForward.normalized : (Vector2)player.Transform.up;
                }

                float baseRange = GetWeaponBaseRange(weapon);
                float range = baseRange + Mathf.Max(0f, player != null ? player.BonusWeaponRange : 0f);
                DrawArcRenderer(renderer, center, forward, Mathf.Max(0.1f, range), Mathf.Clamp(weapon.firingAngle, 1f, 360f), weapon);
            }
        }
    }

    private void UpdateTargetWeaponArcVisuals()
    {
        if (!showWeaponArcVisual)
        {
            SetTargetWeaponArcCount(0);
            return;
        }

        if (targetEnemy != null && targetEnemy.IsAlive() && targetEnemy.Transform != null)
        {
            DrawTargetWeaponArcVisuals(targetEnemy.WeaponInstances);
            return;
        }

        if (targetBase != null && targetBase.IsAlive)
        {
            BaseDefenseBattery battery = targetBase.GetComponent<BaseDefenseBattery>();
            if (battery != null)
            {
                DrawTargetWeaponArcVisuals(battery.RuntimeWeapons);
                return;
            }
        }

        SetTargetWeaponArcCount(0);
    }

    private void DrawTargetWeaponArcVisuals(IReadOnlyList<WeaponInstance> weapons)
    {
        ShipDataSO targetShipData = ResolveCurrentTargetShipData();
        int count = 0;
        if (weapons != null)
        {
            for (int i = 0; i < weapons.Count; i++)
            {
                WeaponInstance weapon = weapons[i];
                if (weapon != null && ShouldRenderWeaponArc(weapon.Data))
                {
                    count++;
                }
            }
        }

        SetTargetWeaponArcCount(count);
        if (count == 0 || weapons == null)
        {
            return;
        }

        int rendererIndex = 0;
        for (int i = 0; i < weapons.Count; i++)
        {
            WeaponInstance weapon = weapons[i];
            if (weapon == null || !ShouldRenderWeaponArc(weapon.Data))
            {
                continue;
            }

            LineRenderer renderer = targetWeaponArcRenderers[rendererIndex++];
            if (renderer == null)
            {
                continue;
            }

            Vector2 center = weapon.GetMuzzlePosition();
            Vector2 forward = weapon.GetArcCenterDirection();
            float range = Mathf.Max(0.1f, weapon.EffectiveMaxRange);
            float angle = Mathf.Clamp(weapon.Data.firingAngle, 1f, 360f);
            ApplyTargetArcStyle(renderer, weapon.Data, targetShipData);
            DrawArcRendererGeometry(renderer, center, forward, range, angle, weapon.Data);
        }
    }

    private void SetPerWeaponArcCount(int count)
    {
        Transform parent = GetVisualParent();
        while (perWeaponArcRenderers.Count < count)
        {
            GameObject arcObject = new GameObject("WeaponArcVisual_" + perWeaponArcRenderers.Count);
            arcObject.transform.SetParent(parent, false);
            LineRenderer renderer = arcObject.AddComponent<LineRenderer>();
            renderer.useWorldSpace = true;
            renderer.alignment = LineAlignment.View;
            renderer.textureMode = LineTextureMode.Stretch;
            renderer.numCapVertices = 2;
            renderer.material = GetTargetingMaterial();
            perWeaponArcRenderers.Add(renderer);
        }

        for (int i = 0; i < perWeaponArcRenderers.Count; i++)
        {
            if (perWeaponArcRenderers[i] != null)
            {
                perWeaponArcRenderers[i].gameObject.SetActive(i < count);
            }
        }
    }

    private void SetTargetWeaponArcCount(int count)
    {
        Transform parent = GetVisualParent();
        while (targetWeaponArcRenderers.Count < count)
        {
            GameObject arcObject = new GameObject("TargetWeaponArcVisual_" + targetWeaponArcRenderers.Count);
            arcObject.transform.SetParent(parent, false);
            LineRenderer renderer = arcObject.AddComponent<LineRenderer>();
            renderer.useWorldSpace = true;
            renderer.alignment = LineAlignment.View;
            renderer.textureMode = LineTextureMode.Stretch;
            renderer.numCapVertices = 2;
            renderer.material = GetTargetingMaterial();
            targetWeaponArcRenderers.Add(renderer);
        }

        for (int i = 0; i < targetWeaponArcRenderers.Count; i++)
        {
            if (targetWeaponArcRenderers[i] != null)
            {
                targetWeaponArcRenderers[i].gameObject.SetActive(i < count);
            }
        }
    }

    private void DrawArcRenderer(LineRenderer renderer, Vector2 center, Vector2 forward, float range, float allowedAngle, WeaponDataSO weaponData)
    {
        DrawArcRenderer(renderer, center, forward, range, allowedAngle, weaponData, 1f, 0);
    }

    private void DrawArcRenderer(LineRenderer renderer, Vector2 center, Vector2 forward, float range, float allowedAngle, WeaponDataSO weaponData, float alphaMultiplier, int sortingOrderOffset)
    {
        ApplyArcStyle(renderer, weaponData, alphaMultiplier, sortingOrderOffset);
        DrawArcRendererGeometry(renderer, center, forward, range, allowedAngle, weaponData);
    }

    private void DrawArcRendererGeometry(LineRenderer renderer, Vector2 center, Vector2 forward, float range, float allowedAngle, WeaponDataSO weaponData)
    {
        if (renderer == null || !ShouldRenderWeaponArc(weaponData))
        {
            return;
        }

        float clampedAngle = Mathf.Clamp(allowedAngle, 1f, 360f);
        int segments = GetWeaponArcSegments(weaponData);
        renderer.gameObject.SetActive(true);

        if (clampedAngle >= 359.5f)
        {
            renderer.loop = true;
            renderer.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)segments;
                float radians = t * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                renderer.SetPosition(i, new Vector3(center.x + dir.x * range, center.y + dir.y * range, 0f));
            }
            return;
        }

        renderer.loop = false;
        int arcPoints = segments + 1;
        int totalPoints = arcPoints + 2;
        renderer.positionCount = totalPoints;
        float half = clampedAngle * 0.5f;
        Vector2 leftDir = (Quaternion.Euler(0f, 0f, -half) * forward).normalized;
        renderer.SetPosition(0, new Vector3(center.x, center.y, 0f));
        renderer.SetPosition(1, new Vector3(center.x + leftDir.x * range, center.y + leftDir.y * range, 0f));
        for (int i = 0; i < arcPoints; i++)
        {
            float t = i / (float)(arcPoints - 1);
            float angle = Mathf.Lerp(-half, half, t);
            Vector2 dir = (Quaternion.Euler(0f, 0f, angle) * forward).normalized;
            renderer.SetPosition(i + 1, new Vector3(center.x + dir.x * range, center.y + dir.y * range, 0f));
        }
        renderer.SetPosition(totalPoints - 1, new Vector3(center.x, center.y, 0f));
    }

    private static bool ShouldRenderWeaponArc(WeaponDataSO weaponData)
    {
        return weaponData != null && weaponData.arcVisual != null && weaponData.arcVisual.enabled;
    }

    private static float GetWeaponBaseRange(WeaponDataSO weaponData)
    {
        if (weaponData == null)
        {
            return 0f;
        }

        return weaponData.maxRange > 0f
            ? weaponData.maxRange
            : (weaponData.projectileMaxDistance > 0f ? weaponData.projectileMaxDistance : 6f);
    }

    private static int GetWeaponArcSegments(WeaponDataSO weaponData)
    {
        return weaponData != null && weaponData.arcVisual != null
            ? Mathf.Max(16, weaponData.arcVisual.segments)
            : 72;
    }

    private static void ApplyArcStyle(LineRenderer renderer, WeaponDataSO weaponData)
    {
        ApplyArcStyle(renderer, weaponData, 1f, 0);
    }

    private static void ApplyArcStyle(LineRenderer renderer, WeaponDataSO weaponData, float alphaMultiplier, int sortingOrderOffset)
    {
        if (renderer == null)
        {
            return;
        }

        float lineWidth = weaponData != null && weaponData.arcVisual != null
            ? Mathf.Max(0.005f, weaponData.arcVisual.lineWidth)
            : 0.03f;
        Color arcColor = ResolveArcColor(weaponData);
        arcColor.a = Mathf.Clamp01(arcColor.a * Mathf.Max(0f, alphaMultiplier));
        int sortingOrder = weaponData != null && weaponData.arcVisual != null
            ? weaponData.arcVisual.sortingOrder
            : 18;
        sortingOrder += sortingOrderOffset;

        renderer.startWidth = lineWidth;
        renderer.endWidth = lineWidth;
        renderer.startColor = arcColor;
        renderer.endColor = arcColor;
        renderer.sortingOrder = sortingOrder;
    }

    private static Color ResolveArcColor(WeaponDataSO weaponData)
    {
        Color color = weaponData != null && weaponData.arcVisual != null
            ? weaponData.arcVisual.color
            : new Color(0.5f, 0.95f, 1f, 1f);
        color.a = weaponData != null && weaponData.arcVisual != null
            ? Mathf.Clamp01(weaponData.arcVisual.alpha)
            : 0.5f;
        return color;
    }

    private void GetWeaponArcAnchor(out Vector2 center, out Vector2 forward)
    {
        center = player != null && player.Transform != null ? (Vector2)player.Transform.position : Vector2.zero;
        forward = player != null && player.Transform != null ? (Vector2)player.Transform.up : Vector2.up;

        if (equipmentState == null || equipmentState.WeaponMuzzles == null)
        {
            return;
        }

        for (int i = 0; i < equipmentState.WeaponMuzzles.Count; i++)
        {
            Transform muzzle = equipmentState.WeaponMuzzles[i];
            if (muzzle == null)
            {
                continue;
            }

            Transform mount = muzzle.parent != null ? muzzle.parent : muzzle;
            Transform slot = mount.parent != null ? mount.parent : mount;
            center = muzzle.position;
            Vector2 arcForward = slot.up.sqrMagnitude > 0.0001f ? (Vector2)slot.up : (Vector2)mount.up;
            forward = arcForward.sqrMagnitude > 0.0001f ? arcForward.normalized : Vector2.up;
            return;
        }
    }

    private ShipDataSO ResolveCurrentTargetShipData()
    {
        if (targetEnemy != null && targetEnemy.IsAlive())
        {
            return targetEnemy.SourceShipData;
        }

        if (targetBase != null && targetBase.IsAlive)
        {
            return targetBase.SpawnShipData;
        }

        return null;
    }

    private static void ApplyTargetArcStyle(LineRenderer renderer, WeaponDataSO weaponData, ShipDataSO shipData)
    {
        if (renderer == null)
        {
            return;
        }

        float lineWidth = weaponData != null && weaponData.arcVisual != null
            ? Mathf.Max(0.005f, weaponData.arcVisual.lineWidth)
            : 0.03f;
        float alphaMultiplier = shipData != null ? Mathf.Clamp01(shipData.targetArcAlphaMultiplier) : 0.08f;
        Color arcColor = shipData != null ? shipData.targetArcColor : new Color(0.72f, 0.76f, 0.8f, 1f);
        arcColor.a = Mathf.Clamp01(arcColor.a * alphaMultiplier);
        int sortingOrder = weaponData != null && weaponData.arcVisual != null
            ? weaponData.arcVisual.sortingOrder - 6
            : 12;

        renderer.startWidth = lineWidth;
        renderer.endWidth = lineWidth;
        renderer.startColor = arcColor;
        renderer.endColor = arcColor;
        renderer.sortingOrder = sortingOrder;
    }

    private void LogTargetLocked(string targetName)
    {
        if (logMessage == null || string.IsNullOrWhiteSpace(targetName))
        {
            return;
        }

        if (targetName.IndexOf("WarpGate", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return;
        }

        if (string.Equals(lastTargetLockLogName, targetName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        lastTargetLockLogName = targetName;
        string prefix = localize != null ? localize("log_target_locked") : "Цель захвачена: ";
        logMessage(prefix + targetName, "info");
    }

    private Sprite GetTargetFrameSprite()
    {
        if (runtimeTargetFrameSprite != null)
        {
            return runtimeTargetFrameSprite;
        }

        if (targetFrameSourceSprite != null && targetFrameSourceSprite.texture != null)
        {
            Texture2D texture = targetFrameSourceSprite.texture;
            runtimeTargetFrameSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                targetFrameSourceSprite.pixelsPerUnit);
            runtimeTargetFrameSprite.name = "TargetFrame_Runtime";
            return runtimeTargetFrameSprite;
        }

        runtimeTargetFrameSprite = CreateGeneratedTargetFrameSprite();
        return runtimeTargetFrameSprite;
    }

    private static Sprite CreateGeneratedTargetFrameSprite()
    {
        const int size = 64;
        const int thickness = 5;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < thickness || x >= size - thickness || y < thickness || y >= size - thickness;
                bool cornerCutout = (x > thickness && x < size - thickness - 1 && y > thickness && y < size - thickness - 1);
                pixels[y * size + x] = border && !cornerCutout ? Color.white : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = "TargetFrame_Generated";
        return sprite;
    }

    private Material GetTargetingMaterial()
    {
        if (targetingMaterial != null)
        {
            return targetingMaterial;
        }

        Shader shader = Shader.Find("Sprites/Default");
        targetingMaterial = shader != null ? new Material(shader) : null;
        return targetingMaterial;
    }

    private Texture2D GetDashedLineTexture()
    {
        if (dashedLineTexture != null)
        {
            return dashedLineTexture;
        }

        dashedLineTexture = new Texture2D(2, 1, TextureFormat.RGBA32, false);
        dashedLineTexture.filterMode = FilterMode.Point;
        dashedLineTexture.wrapMode = TextureWrapMode.Repeat;
        dashedLineTexture.SetPixel(0, 0, Color.white);
        dashedLineTexture.SetPixel(1, 0, new Color(1f, 1f, 1f, 0f));
        dashedLineTexture.Apply();
        return dashedLineTexture;
    }

    private void ConfigureLineRenderer(
        LineRenderer renderer,
        Color color,
        float width,
        int sortingOrder,
        bool dashed,
        float dashSize,
        float gapSize,
        Vector3 start,
        Vector3 end)
    {
        if (renderer == null)
        {
            return;
        }

        renderer.gameObject.SetActive(true);
        renderer.startColor = color;
        renderer.endColor = color;
        renderer.startWidth = width;
        renderer.endWidth = width;
        renderer.sortingOrder = sortingOrder;
        renderer.SetPosition(0, start);
        renderer.SetPosition(1, end);

        if (renderer.material == null)
        {
            renderer.material = GetTargetingMaterial();
        }

        if (renderer.material == null)
        {
            return;
        }

        if (dashed)
        {
            renderer.textureMode = LineTextureMode.Tile;
            renderer.material.mainTexture = GetDashedLineTexture();
            float segment = Mathf.Max(0.01f, dashSize + gapSize);
            float lineLength = Vector3.Distance(start, end);
            renderer.material.mainTextureScale = new Vector2(Mathf.Max(1f, lineLength / segment), 1f);
        }
        else
        {
            renderer.textureMode = LineTextureMode.Stretch;
            renderer.material.mainTexture = null;
            renderer.material.mainTextureScale = Vector2.one;
        }
    }

    private static bool TryCalculateTargetBounds(Transform targetRoot, out Bounds bounds)
    {
        bounds = default;
        if (targetRoot == null)
        {
            return false;
        }

        SpriteRenderer[] renderers = targetRoot.GetComponentsInChildren<SpriteRenderer>(false);
        Bounds bodyBounds = default;
        Bounds fallbackBounds = default;
        bool hasBodyBounds = false;
        bool hasFallbackBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer renderer = renderers[i];
            if (renderer == null || renderer.sprite == null)
            {
                continue;
            }

            if (IsTargetHullRenderer(renderer))
            {
                if (!hasBodyBounds)
                {
                    bodyBounds = renderer.bounds;
                    hasBodyBounds = true;
                }
                else
                {
                    bodyBounds.Encapsulate(renderer.bounds);
                }
            }
            else if (!IsNonTargetBodyRenderer(renderer))
            {
                if (!hasFallbackBounds)
                {
                    fallbackBounds = renderer.bounds;
                    hasFallbackBounds = true;
                }
                else
                {
                    fallbackBounds.Encapsulate(renderer.bounds);
                }
            }
        }

        if (hasBodyBounds)
        {
            bounds = bodyBounds;
            return true;
        }

        if (hasFallbackBounds)
        {
            bounds = fallbackBounds;
            return true;
        }

        Collider2D[] colliders = targetRoot.GetComponentsInChildren<Collider2D>(false);
        bool hasColliderBounds = false;
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider2D collider = colliders[i];
            if (collider == null || IsNonTargetCollider(collider))
            {
                continue;
            }

            if (!hasColliderBounds)
            {
                bounds = collider.bounds;
                hasColliderBounds = true;
            }
            else
            {
                bounds.Encapsulate(collider.bounds);
            }
        }

        if (hasColliderBounds)
        {
            return true;
        }

        bounds = new Bounds(targetRoot.position, Vector3.one);
        return true;
    }

    private static bool IsNonTargetBodyRenderer(SpriteRenderer renderer)
    {
        string lowerName = renderer.name.ToLowerInvariant();
        return lowerName.Contains("target") ||
               lowerName.Contains("aura") ||
               lowerName.Contains("shield") ||
               lowerName.Contains("thruster") ||
               lowerName.Contains("engine_fire") ||
               lowerName.Contains("enginefire") ||
               lowerName.Contains("weapon") ||
               lowerName.Contains("mount") ||
               lowerName.Contains("muzzle") ||
               lowerName.Contains("slot");
    }

    private static bool IsTargetHullRenderer(SpriteRenderer renderer)
    {
        string lowerName = renderer.name.ToLowerInvariant();
        return lowerName.Contains("body") || lowerName.Contains("hull");
    }

    private static bool IsNonTargetCollider(Collider2D collider)
    {
        string lowerName = collider.gameObject.name.ToLowerInvariant();
        return lowerName.Contains("target") ||
               lowerName.Contains("aura") ||
               lowerName.Contains("shield") ||
               lowerName.Contains("weapon") ||
               lowerName.Contains("mount") ||
               lowerName.Contains("muzzle") ||
               lowerName.Contains("slot");
    }
}

