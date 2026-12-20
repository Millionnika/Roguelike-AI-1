using UnityEngine;

[CreateAssetMenu(menuName = "Roguelike/Weapon Data", fileName = "WeaponData")]
public sealed class WeaponDataSO : ScriptableObject
{
    [System.Serializable]
    public sealed class WeaponArcVisualSettings
    {
        [Tooltip("Показывать дугу этого оружия в бою.")]
        public bool enabled = true;
        [Tooltip("Количество сегментов дуги.")]
        [Min(16)] public int segments = 72;
        [Tooltip("Толщина линии дуги.")]
        [Min(0.005f)] public float lineWidth = 0.03f;
        [Tooltip("Базовый цвет дуги.")]
        public Color color = new Color(0.5f, 0.95f, 1f, 1f);
        [Tooltip("Прозрачность дуги.")]
        [Range(0f, 1f)] public float alpha = 0.5f;
        [Tooltip("Порядок отрисовки дуги.")]
        public int sortingOrder = 18;

        public void ClampValues()
        {
            segments = Mathf.Max(16, segments);
            lineWidth = Mathf.Max(0.005f, lineWidth);
            alpha = Mathf.Clamp01(alpha);
        }
    }

    [Header("Основные параметры")]
    [Tooltip("Режим стрельбы: снаряд, hitscan, луч или ракета.")]
    public FireMode fireMode = FireMode.Projectile;
    [Tooltip("Редкость оружия для рамки, подсказки и таблиц добычи.")]
    public ModuleRarity rarity = ModuleRarity.Common;
    [Tooltip("Профиль распределения урона по слоям защиты.")]
    public DamageDistributionProfileSO damageProfile;
    [Tooltip("Базовый урон одного выстрела до модификаторов корабля.")]
    [Min(0f)] public float damage = 28f;
    [Tooltip("Перезарядка между выстрелами в секундах.")]
    [Min(0f)] public float cooldown = 0.45f;
    [Tooltip("Базовая эффективная дальность оружия.")]
    [Min(0f)] public float maxRange = 6f;
    [Tooltip("Разрешённый сектор наведения в градусах.")]
    [Range(0f, 360f)] public float firingAngle = 360f;
    [Tooltip("Случайный разброс выстрела в градусах.")]
    [Range(0f, 45f)] public float spreadAngle = 0f;
    [Tooltip("Скорость поворота оружия в градусах в секунду.")]
    [Min(1f)] public float aimTurnSpeed = 720f;
    [Tooltip("Визуальный поворот снаряда относительно направления полёта.")]
    [Range(-180f, 180f)] public float projectileRotationOffset = 90f;

    [Header("Снаряд")]
    [Tooltip("Префаб летящего снаряда для режима Projectile или Missile.")]
    public GameObject projectilePrefab;
    [Tooltip("Базовая скорость снаряда.")]
    [Min(0f)] public float projectileSpeed = 18f;
    [Tooltip("Максимальная дистанция полёта снаряда.")]
    [Min(0f)] public float projectileMaxDistance = 8f;
    [Tooltip("Время жизни снаряда в секундах.")]
    [Min(0f)] public float projectileLifetime = 2f;
    [Tooltip("Масштаб визуала снаряда при создании.")]
    [Min(0.01f)] public float projectileVisualScale = 0.16f;

    [Header("Ракета")]
    [Tooltip("Скорость поворота ракеты к цели в градусах в секунду.")]
    [Min(1f)] public float missileTurnSpeed = 240f;
    [Tooltip("Радиус поиска цели для самонаведения.")]
    [Min(0.1f)] public float missileSeekRadius = 18f;
    [Tooltip("Радиус взрыва ракеты. 0 означает отсутствие урона по области.")]
    [Min(0f)] public float missileExplosionRadius = 0f;
    [Tooltip("Множитель урона на краю радиуса взрыва.")]
    [Range(0f, 1f)] public float missileExplosionEdgeDamageMultiplier = 0.5f;
    [Tooltip("Амплитуда бокового колебания траектории.")]
    [Min(0f)] public float missileWobbleAmplitude = 0.08f;
    [Tooltip("Частота бокового колебания траектории.")]
    [Min(0f)] public float missileWobbleFrequency = 8f;
    [Tooltip("Обычное ускорение ракеты в полёте.")]
    [Min(0f)] public float missileAcceleration = 0.6f;
    [Tooltip("Множитель скорости на старте ракеты.")]
    [Min(0.01f)] public float missileLaunchSpeedMultiplier = 0.35f;
    [Tooltip("Длительность медленного вылета после запуска, в секундах.")]
    [Min(0f)] public float missileLaunchDuration = 0.2f;
    [Tooltip("Длительность фазы доводки на цель, в секундах.")]
    [Min(0f)] public float missileAimPauseDuration = 0.12f;
    [Tooltip("Множитель скорости в фазе доводки.")]
    [Min(0f)] public float missileAimPauseSpeedMultiplier = 0.05f;
    [Tooltip("Множитель максимальной скорости в фазе резкого ускорения.")]
    [Min(0.1f)] public float missileBoostSpeedMultiplier = 2.8f;
    [Tooltip("Ускорение в фазе резкого рывка после доводки.")]
    [Min(0f)] public float missileBoostAcceleration = 42f;

    [Header("Совместимость")]
    [Tooltip("Устаревшее поле скорострельности, оставлено для обратной совместимости.")]
    public float fireRate = 0.45f;
    [Tooltip("Расход энергии за один выстрел.")]
    public float capacitorPerShot = 9f;
    [Tooltip("Минимальный класс корабля для установки оружия.")]
    public ShipClass requiredClass = ShipClass.Light;
    [Min(1)] public int slotSize = 1;

    [Header("Визуал")]
    [Tooltip("Иконка оружия для интерфейса.")]
    public Sprite icon;
    [Tooltip("Статичный визуал на слоте оружия, не префаб летящего снаряда.")]
    public GameObject visualPrefab;
    [Tooltip("Физический визуал для вражеских лазеров. Используется дронами и не меняет урон.")]
    public GameObject enemyProjectileVisualPrefab;
    [Tooltip("Визуальные настройки дуги этого оружия.")]
    public WeaponArcVisualSettings arcVisual = new WeaponArcVisualSettings();

    [Header("Крепление оружия")]
    [Tooltip("Задать одинаковую посадку оружия для всех слотов этого типа.")]
    public bool applySharedMountPose = false;
    [Tooltip("Смещение pivot/оси вращения WeaponMount относительно WeaponSlot.")]
    public Vector3 mountLocalPosition = Vector3.zero;
    [Tooltip("Смещение картинки WeaponVisualInstance относительно WeaponMount.")]
    public Vector3 visualLocalPosition = Vector3.zero;
    [Tooltip("Локальный поворот картинки WeaponVisualInstance относительно WeaponMount.")]
    public Vector3 visualLocalEulerAngles = Vector3.zero;
    [Tooltip("Локальный масштаб картинки WeaponVisualInstance.")]
    public Vector3 visualLocalScale = Vector3.one;
    [Tooltip("Положение точки вылета Muzzle относительно WeaponMount.")]
    public Vector3 muzzleLocalPosition = Vector3.up * 0.32f;
    [Tooltip("Локальный поворот Muzzle относительно WeaponMount.")]
    public Vector3 muzzleLocalEulerAngles = Vector3.zero;
    [Tooltip("Префаб эффекта успешного попадания снаряда.")]
    public GameObject impactVfxPrefab;
    [Tooltip("Сколько секунд эффект попадания живёт.")]
    [Min(0f)] public float impactVfxLifetime = 0.75f;
    [Tooltip("Масштаб эффекта попадания при создании.")]
    [Min(0.01f)] public float impactVfxScale = 1f;
    [Tooltip("Префаб следа снаряда.")]
    public GameObject projectileTrailPrefab;
    [Tooltip("Масштаб следа снаряда.")]
    [Min(0.01f)] public float projectileTrailScale = 1f;
    [Tooltip("Отделять след от снаряда при его исчезновении.")]
    public bool detachTrailOnDespawn = true;
    [Tooltip("Сколько секунд отделённый след живёт после исчезновения снаряда.")]
    [Min(0f)] public float detachedTrailLifetime = 0.4f;

    [Header("Shot VFX")]
    [Tooltip("Physical prefab spawned at the weapon muzzle when this weapon fires.")]
    public GameObject muzzleVfxPrefab;
    [Tooltip("How long the muzzle effect remains in the scene.")]
    [Min(0f)] public float muzzleVfxLifetime = 0.22f;
    [Tooltip("Scale applied to the muzzle effect prefab.")]
    [Min(0.01f)] public float muzzleVfxScale = 1f;

    [Header("Sound")]
    [Tooltip("Audio clip played when this weapon fires.")]
    public AudioClip fireSound;

    private void OnValidate()
    {
        aimTurnSpeed = Mathf.Max(1f, aimTurnSpeed);
        missileLaunchSpeedMultiplier = Mathf.Max(0.01f, missileLaunchSpeedMultiplier);
        missileLaunchDuration = Mathf.Max(0f, missileLaunchDuration);
        missileAimPauseDuration = Mathf.Max(0f, missileAimPauseDuration);
        missileAimPauseSpeedMultiplier = Mathf.Max(0f, missileAimPauseSpeedMultiplier);
        missileBoostSpeedMultiplier = Mathf.Max(0.1f, missileBoostSpeedMultiplier);
        missileBoostAcceleration = Mathf.Max(0f, missileBoostAcceleration);
        missileExplosionRadius = Mathf.Max(0f, missileExplosionRadius);
        missileExplosionEdgeDamageMultiplier = Mathf.Clamp01(missileExplosionEdgeDamageMultiplier);
        impactVfxLifetime = Mathf.Max(0f, impactVfxLifetime);
        impactVfxScale = Mathf.Max(0.01f, impactVfxScale);
        projectileTrailScale = Mathf.Max(0.01f, projectileTrailScale);
        detachedTrailLifetime = Mathf.Max(0f, detachedTrailLifetime);
        muzzleVfxLifetime = Mathf.Max(0f, muzzleVfxLifetime);
        muzzleVfxScale = Mathf.Max(0.01f, muzzleVfxScale);
        arcVisual ??= new WeaponArcVisualSettings();
        arcVisual.ClampValues();
        if (visualLocalScale.x <= 0.0001f || visualLocalScale.y <= 0.0001f || visualLocalScale.z <= 0.0001f)
        {
            visualLocalScale = Vector3.one;
        }
    }
}
