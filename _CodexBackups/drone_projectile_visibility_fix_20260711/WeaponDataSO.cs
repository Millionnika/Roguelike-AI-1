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
        [Tooltip("Sorting Order дуги.")]
        public int sortingOrder = 18;

        public void ClampValues()
        {
            segments = Mathf.Max(16, segments);
            lineWidth = Mathf.Max(0.005f, lineWidth);
            alpha = Mathf.Clamp01(alpha);
        }
    }

    [Header("РћСЃРЅРѕРІРЅРѕРµ")]
    [Tooltip("Р РµР¶РёРј СЃС‚СЂРµР»СЊР±С‹ РѕСЂСѓР¶РёСЏ: СЃРЅР°СЂСЏРґ, hitscan, beam РёР»Рё СЂР°РєРµС‚Р°.")]
    public FireMode fireMode = FireMode.Projectile;
    [Tooltip("Р РµРґРєРѕСЃС‚СЊ РѕСЂСѓР¶РёСЏ РґР»СЏ С†РІРµС‚Р° СЂР°РјРєРё, tooltip Рё Р±СѓРґСѓС‰РёС… С‚Р°Р±Р»РёС† Р»СѓС‚Р°.")]
    public ModuleRarity rarity = ModuleRarity.Common;
    [Tooltip("РџСЂРѕС„РёР»СЊ СЂР°СЃРїСЂРµРґРµР»РµРЅРёСЏ СѓСЂРѕРЅР° РїРѕ СЃР»РѕСЏРј Р·Р°С‰РёС‚С‹. Р•СЃР»Рё РЅРµ Р·Р°РґР°РЅ, РїСЂРёРјРµРЅСЏРµС‚СЃСЏ РєР°СЃРєР°Рґ Shield -> Armor -> Hull.")]
    public DamageDistributionProfileSO damageProfile;
    [Tooltip("Р‘Р°Р·РѕРІС‹Р№ СѓСЂРѕРЅ Р·Р° РѕРґРёРЅ РІС‹СЃС‚СЂРµР» РґРѕ РјРѕРґРёС„РёРєР°С‚РѕСЂРѕРІ РєРѕСЂР°Р±Р»СЏ.")]
    [Min(0f)] public float damage = 28f;
    [Tooltip("РџРµСЂРµР·Р°СЂСЏРґРєР° РјРµР¶РґСѓ РІС‹СЃС‚СЂРµР»Р°РјРё РІ СЃРµРєСѓРЅРґР°С….")]
    [Min(0f)] public float cooldown = 0.45f;
    [Tooltip("Р‘Р°Р·РѕРІР°СЏ СЌС„С„РµРєС‚РёРІРЅР°СЏ РґР°Р»СЊРЅРѕСЃС‚СЊ РѕСЂСѓР¶РёСЏ.")]
    [Min(0f)] public float maxRange = 6f;
    [Tooltip("Р Р°Р·СЂРµС€РµРЅРЅС‹Р№ СЃРµРєС‚РѕСЂ РЅР°РІРµРґРµРЅРёСЏ РІ РіСЂР°РґСѓСЃР°С….")]
    [Range(0f, 360f)] public float firingAngle = 360f;
    [Tooltip("РЎР»СѓС‡Р°Р№РЅС‹Р№ СЂР°Р·Р±СЂРѕСЃ РІС‹СЃС‚СЂРµР»Р° РІ РіСЂР°РґСѓСЃР°С….")]
    [Range(0f, 45f)] public float spreadAngle = 0f;
    [Tooltip("РЎРєРѕСЂРѕСЃС‚СЊ РїРѕРІРѕСЂРѕС‚Р° РѕСЂСѓРґРёСЏ РІ РіСЂР°РґСѓСЃР°С… РІ СЃРµРєСѓРЅРґСѓ.")]
    [Min(1f)] public float aimTurnSpeed = 720f;
    [Tooltip("Р’РёР·СѓР°Р»СЊРЅС‹Р№ СЃРґРІРёРі РїРѕРІРѕСЂРѕС‚Р° СЃРЅР°СЂСЏРґР° РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ РЅР°РїСЂР°РІР»РµРЅРёСЏ РїРѕР»РµС‚Р°.")]
    [Range(-180f, 180f)] public float projectileRotationOffset = 90f;

    [Header("РЎРЅР°СЂСЏРґ")]
    [Tooltip("РџСЂРµС„Р°Р±, РєРѕС‚РѕСЂС‹Р№ СЃРїР°РІРЅРёС‚СЃСЏ РєР°Рє Р»РµС‚СЏС‰РёР№ СЃРЅР°СЂСЏРґ.")]
    public GameObject projectilePrefab;
    [Tooltip("Р‘Р°Р·РѕРІР°СЏ СЃРєРѕСЂРѕСЃС‚СЊ СЃРЅР°СЂСЏРґР°.")]
    [Min(0f)] public float projectileSpeed = 18f;
    [Tooltip("РњР°РєСЃРёРјР°Р»СЊРЅР°СЏ РґРёСЃС‚Р°РЅС†РёСЏ РїРѕР»РµС‚Р° СЃРЅР°СЂСЏРґР°.")]
    [Min(0f)] public float projectileMaxDistance = 8f;
    [Tooltip("Р’СЂРµРјСЏ Р¶РёР·РЅРё СЃРЅР°СЂСЏРґР° РІ СЃРµРєСѓРЅРґР°С….")]
    [Min(0f)] public float projectileLifetime = 2f;
    [Tooltip("Р’РёР·СѓР°Р»СЊРЅС‹Р№ РјР°СЃС€С‚Р°Р± СЃРЅР°СЂСЏРґР°.")]
    [Min(0.01f)] public float projectileVisualScale = 0.16f;

    [Header("Р Р°РєРµС‚Р°")]
    [Tooltip("РЎРєРѕСЂРѕСЃС‚СЊ РїРѕРІРѕСЂРѕС‚Р° СЂР°РєРµС‚С‹ Рє С†РµР»Рё (РіСЂР°Рґ/СЃРµРє).")]
    [Min(1f)] public float missileTurnSpeed = 240f;
    [Tooltip("Р Р°РґРёСѓСЃ РїРѕРёСЃРєР° С†РµР»Рё РґР»СЏ СЃР°РјРѕРЅР°РІРµРґРµРЅРёСЏ.")]
    [Min(0.1f)] public float missileSeekRadius = 18f;
    [Tooltip("Р Р°РґРёСѓСЃ РІР·СЂС‹РІР° СЂР°РєРµС‚С‹. 0 = Р±РµР· СѓСЂРѕРЅР° РїРѕ РѕР±Р»Р°СЃС‚Рё.")]
    [Min(0f)] public float missileExplosionRadius = 0f;
    [Tooltip("РњРЅРѕР¶РёС‚РµР»СЊ СѓСЂРѕРЅР° Сѓ РєСЂР°СЏ СЂР°РґРёСѓСЃР° РІР·СЂС‹РІР°. 1 = Р±РµР· РїР°РґРµРЅРёСЏ, 0 = РїРѕР»РЅС‹Р№ СЃРїР°Рґ Рє РєСЂР°СЋ.")]
    [Range(0f, 1f)] public float missileExplosionEdgeDamageMultiplier = 0.5f;
    [Tooltip("РђРјРїР»РёС‚СѓРґР° Р±РѕРєРѕРІРѕРіРѕ РєРѕР»РµР±Р°РЅРёСЏ С‚СЂР°РµРєС‚РѕСЂРёРё.")]
    [Min(0f)] public float missileWobbleAmplitude = 0.08f;
    [Tooltip("Р§Р°СЃС‚РѕС‚Р° Р±РѕРєРѕРІРѕРіРѕ РєРѕР»РµР±Р°РЅРёСЏ С‚СЂР°РµРєС‚РѕСЂРёРё.")]
    [Min(0f)] public float missileWobbleFrequency = 8f;
    [Tooltip("РћР±С‹С‡РЅРѕРµ СѓСЃРєРѕСЂРµРЅРёРµ СЂР°РєРµС‚С‹ РІ РїРѕР»РµС‚Рµ (РґР»СЏ С„Р°Р·С‹ СЂР°Р·РіРѕРЅР°/РїРѕРґРґРµСЂР¶Р°РЅРёСЏ).")]
    [Min(0f)] public float missileAcceleration = 0.6f;
    [Tooltip("РњРЅРѕР¶РёС‚РµР»СЊ СЃРєРѕСЂРѕСЃС‚Рё РЅР° СЃС‚Р°СЂС‚Рµ СЂР°РєРµС‚С‹ (РјРµРґР»РµРЅРЅС‹Р№ РІС‹Р»РµС‚).")]
    [Min(0.01f)] public float missileLaunchSpeedMultiplier = 0.35f;
    [Tooltip("Р”Р»РёС‚РµР»СЊРЅРѕСЃС‚СЊ РјРµРґР»РµРЅРЅРѕРіРѕ РІС‹Р»РµС‚Р° РїРѕСЃР»Рµ Р·Р°РїСѓСЃРєР°, СЃРµРє.")]
    [Min(0f)] public float missileLaunchDuration = 0.2f;
    [Tooltip("Р”Р»РёС‚РµР»СЊРЅРѕСЃС‚СЊ С„Р°Р·С‹ РїРѕС‡С‚Рё РѕСЃС‚Р°РЅРѕРІРєРё РґР»СЏ РґРѕРІРѕРґРєРё РЅР° С†РµР»СЊ, СЃРµРє.")]
    [Min(0f)] public float missileAimPauseDuration = 0.12f;
    [Tooltip("РњРЅРѕР¶РёС‚РµР»СЊ СЃРєРѕСЂРѕСЃС‚Рё РІ С„Р°Р·Рµ РґРѕРІРѕРґРєРё (0 = РїРѕР»РЅР°СЏ РѕСЃС‚Р°РЅРѕРІРєР°).")]
    [Min(0f)] public float missileAimPauseSpeedMultiplier = 0.05f;
    [Tooltip("РњРЅРѕР¶РёС‚РµР»СЊ РјР°РєСЃРёРјР°Р»СЊРЅРѕР№ СЃРєРѕСЂРѕСЃС‚Рё РІ С„Р°Р·Рµ СЂРµР·РєРѕРіРѕ СѓСЃРєРѕСЂРµРЅРёСЏ.")]
    [Min(0.1f)] public float missileBoostSpeedMultiplier = 2.8f;
    [Tooltip("РЈСЃРєРѕСЂРµРЅРёРµ РІ С„Р°Р·Рµ СЂРµР·РєРѕРіРѕ СЂС‹РІРєР° РїРѕСЃР»Рµ РґРѕРІРѕРґРєРё.")]
    [Min(0f)] public float missileBoostAcceleration = 42f;

    [Header("РЎРѕРІРјРµСЃС‚РёРјРѕСЃС‚СЊ")]
    [Tooltip("РЈСЃС‚Р°СЂРµРІС€РµРµ РїРѕР»Рµ СЃРєРѕСЂРѕСЃС‚СЂРµР»СЊРЅРѕСЃС‚Рё, РѕСЃС‚Р°РІР»РµРЅРѕ РґР»СЏ РѕР±СЂР°С‚РЅРѕР№ СЃРѕРІРјРµСЃС‚РёРјРѕСЃС‚Рё.")]
    public float fireRate = 0.45f;
    [Tooltip("Р Р°СЃС…РѕРґ СЌРЅРµСЂРіРёРё (capacitor) Р·Р° РѕРґРёРЅ РІС‹СЃС‚СЂРµР».")]
    public float capacitorPerShot = 9f;
    [Tooltip("РњРёРЅРёРјР°Р»СЊРЅС‹Р№ РєР»Р°СЃСЃ РєРѕСЂР°Р±Р»СЏ РґР»СЏ СѓСЃС‚Р°РЅРѕРІРєРё РѕСЂСѓР¶РёСЏ.")]
    public ShipClass requiredClass = ShipClass.Light;

    [Header("Р’РёР·СѓР°Р»")]
    [Tooltip("РРєРѕРЅРєР° РѕСЂСѓР¶РёСЏ РґР»СЏ UI.")]
    public Sprite icon;
    [Tooltip("РЎС‚Р°С‚РёС‡РЅС‹Р№ РІРёР·СѓР°Р» РЅР° СЃР»РѕС‚Рµ РѕСЂСѓР¶РёСЏ (РЅРµ РїСЂРµС„Р°Р± Р»РµС‚СЏС‰РµРіРѕ СЃРЅР°СЂСЏРґР°).")]
    public GameObject visualPrefab;    [Tooltip("Отдельный физический визуал для вражеских лазеров. Используется только дронами и не меняет урон оружия.")]
    public GameObject enemyProjectileVisualPrefab;

    [Tooltip("Визуальные настройки дуги этого оружия.")]
    public WeaponArcVisualSettings arcVisual = new WeaponArcVisualSettings();

    [Header("РљСЂРµРїР»РµРЅРёРµ РѕСЂСѓР¶РёСЏ")]
    [Tooltip("Р•СЃР»Рё РІРєР»СЋС‡РµРЅРѕ, СЌС‚РѕС‚ WeaponDataSO Р·Р°РґР°С‘С‚ РѕРґРёРЅР°РєРѕРІСѓСЋ РїРѕСЃР°РґРєСѓ РѕСЂСѓР¶РёСЏ РґР»СЏ РІСЃРµС… СЃР»РѕС‚РѕРІ С‚Р°РєРѕРіРѕ С‚РёРїР°.")]
    public bool applySharedMountPose = false;
    [Tooltip("РЎРјРµС‰РµРЅРёРµ pivot/РѕСЃРё РІСЂР°С‰РµРЅРёСЏ WeaponMount РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ WeaponSlot.")]
    public Vector3 mountLocalPosition = Vector3.zero;
    [Tooltip("РЎРјРµС‰РµРЅРёРµ РєР°СЂС‚РёРЅРєРё WeaponVisualInstance РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ WeaponMount.")]
    public Vector3 visualLocalPosition = Vector3.zero;
    [Tooltip("Р›РѕРєР°Р»СЊРЅС‹Р№ РїРѕРІРѕСЂРѕС‚ РєР°СЂС‚РёРЅРєРё WeaponVisualInstance РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ WeaponMount.")]
    public Vector3 visualLocalEulerAngles = Vector3.zero;
    [Tooltip("Р›РѕРєР°Р»СЊРЅС‹Р№ РјР°СЃС€С‚Р°Р± РєР°СЂС‚РёРЅРєРё WeaponVisualInstance.")]
    public Vector3 visualLocalScale = Vector3.one;
    [Tooltip("РџРѕР»РѕР¶РµРЅРёРµ С‚РѕС‡РєРё РІС‹Р»РµС‚Р° Muzzle РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ WeaponMount.")]
    public Vector3 muzzleLocalPosition = Vector3.up * 0.32f;
    [Tooltip("Р›РѕРєР°Р»СЊРЅС‹Р№ РїРѕРІРѕСЂРѕС‚ Muzzle РѕС‚РЅРѕСЃРёС‚РµР»СЊРЅРѕ WeaponMount.")]
    public Vector3 muzzleLocalEulerAngles = Vector3.zero;
    [Tooltip("РџСЂРµС„Р°Р± СЌС„С„РµРєС‚Р° РїРѕРїР°РґР°РЅРёСЏ. РЎРѕР·РґР°С‘С‚СЃСЏ РІ С‚РѕС‡РєРµ СѓСЃРїРµС€РЅРѕРіРѕ РїРѕРїР°РґР°РЅРёСЏ СЃРЅР°СЂСЏРґР°.")]
    public GameObject impactVfxPrefab;
    [Tooltip("РЎРєРѕР»СЊРєРѕ СЃРµРєСѓРЅРґ СЌС„С„РµРєС‚ РїРѕРїР°РґР°РЅРёСЏ Р¶РёРІС‘С‚ РїРµСЂРµРґ СѓРґР°Р»РµРЅРёРµРј РёР»Рё РІРѕР·РІСЂР°С‚РѕРј РІ РїСѓР».")]
    [Min(0f)] public float impactVfxLifetime = 0.75f;
    [Tooltip("РњР°СЃС€С‚Р°Р± СЌС„С„РµРєС‚Р° РїРѕРїР°РґР°РЅРёСЏ РїСЂРё СЃРѕР·РґР°РЅРёРё.")]
    [Min(0.01f)] public float impactVfxScale = 1f;
    [Tooltip("РџСЂРµС„Р°Р± СЃР»РµРґР° СЃРЅР°СЂСЏРґР°. РЎРѕР·РґР°С‘С‚СЃСЏ РЅР° СЃРЅР°СЂСЏРґРµ РїСЂРё РІС‹СЃС‚СЂРµР»Рµ Рё Р»РµС‚РёС‚ РІРјРµСЃС‚Рµ СЃ РЅРёРј.")]
    public GameObject projectileTrailPrefab;
    [Tooltip("РњР°СЃС€С‚Р°Р± СЃР»РµРґР° СЃРЅР°СЂСЏРґР°.")]
    [Min(0.01f)] public float projectileTrailScale = 1f;
    [Tooltip("Р•СЃР»Рё РІРєР»СЋС‡РµРЅРѕ, СЃР»РµРґ РѕС‚РґРµР»СЏРµС‚СЃСЏ РѕС‚ СЃРЅР°СЂСЏРґР° РїСЂРё РёСЃС‡РµР·РЅРѕРІРµРЅРёРё Рё РїР»Р°РІРЅРѕ РґРѕРіРѕСЂР°РµС‚.")]
    public bool detachTrailOnDespawn = true;
    [Tooltip("РЎРєРѕР»СЊРєРѕ СЃРµРєСѓРЅРґ РѕС‚РґРµР»С‘РЅРЅС‹Р№ СЃР»РµРґ Р¶РёРІС‘С‚ РїРѕСЃР»Рµ РёСЃС‡РµР·РЅРѕРІРµРЅРёСЏ СЃРЅР°СЂСЏРґР°.")]
    [Min(0f)] public float detachedTrailLifetime = 0.4f;

    [Header("Р—РІСѓРє")]
    [Tooltip("Р—РІСѓРєРѕРІРѕР№ РєР»РёРї РІС‹СЃС‚СЂРµР»Р°.")]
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
        arcVisual ??= new WeaponArcVisualSettings();
        arcVisual.ClampValues();
        if (visualLocalScale.x <= 0.0001f || visualLocalScale.y <= 0.0001f || visualLocalScale.z <= 0.0001f)
        {
            visualLocalScale = Vector3.one;
        }
    }
}
