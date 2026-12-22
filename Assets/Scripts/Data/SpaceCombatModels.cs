using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal enum ModuleType
{
    Empty,
    Weapon,
    ShieldRep,
    ArmorRep,
    Afterburner,
    Reactor,
    ShipAbility
}

public enum ModuleCategory
{
    Weapon,
    Defense,
    Engine,
    Utility
}

public enum ModuleRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Prototype
}

internal enum EnemyCombatPhase
{
    Attack,
    Flanking
}

internal sealed class EnemyShip
{
    public bool IsElite;
    public bool IsDrone;
    public bool IsKamikazeVariant;
    public bool ForceDirectAttack;
    public bool IsBoss;
    public BossAbilityController BossAbility;
    public EnemyCombatPhase CombatPhase = EnemyCombatPhase.Attack;
    public float PhaseTimer;
    public float FlankDirection = 1f;
    public float ManeuverTurnCooldown;
    public float DesiredCourseOffsetDeg;
    public string Id;
    public string Type;
    public Transform Transform;
    public Vector2 Velocity;
    public SpriteRenderer BodyRenderer;
    public SpriteRenderer ShieldRenderer;
    public ShipShieldVisual ShieldVisual;
    public SpriteRenderer TargetRenderer;
    public SpriteRenderer ThrusterRenderer;
    public ShipThrusterEffect ThrusterEffect;
    public EnemyRoleVisual RoleVisual;
    public Quaternion BaseBodyLocalRotation = Quaternion.identity;
    public float BankRollDeg;
    public float PrevHeadingDeg;
    public bool HasPrevHeading;
    public float OrbitDistance;
    public float OrbitAngle;
    public float OrbitSpeed;
    public float RetreatDistance;
    public float ReengageDistance;
    public float DistanceResponsiveness;
    public float RetreatSpeedMultiplier;
    public float PrimaryWeaponRange;
    public float WeaponRangeHoldFactor = 0.8f;
    public float HoldDistanceTolerance;
    public float OutOfRangeApproachFactor = 0.95f;
    public float LowDurabilityRetreatThreshold = 0.35f;
    public float LowDurabilityRetreatDistanceBonus = 1.2f;
    public float LowDurabilityRetreatSpeedMultiplier = 1.35f;
    public float StrafeJitterAmplitude = 0.22f;
    public float StrafeJitterFrequency = 1.35f;
    public float StrafeJitterPhase;
    public bool KamikazeEnabled;
    public bool IsKamikaze;
    public float KamikazeHealthThreshold = 0.5f;
    public float KamikazeImpactRadius;
    public float KamikazeImpactDamage;
    public float KamikazeApproachMultiplier = 1f;
    public float EliteSkillTimer;
    public float EliteSkillCooldown;
    public float EliteSkillRange;
    public float EliteSkillRadius;
    public float EliteSkillDamage;
    public float AttackCooldown;
    public float AttackTimer;
    public float Damage;
    public int ScoreValue;
    public int ScrapDropAmount;
    public float PlayerDamageContributed;
    public float TotalDamageContributed;
    public float DriftSpeed;
    public float SectorMovementMultiplier = 1f;
    public float HitFlashTimer;
    public float AttackFlashTimer;
    public float StunTimer;
    public float SlowTimer;
    public float SlowMultiplier = 1f;
    public float AfterburnerRetreatTimer;
    public float BurnoutSlowTimer;
    public bool HasTriggeredLowHpAfterburner;
    public bool Retreating;
    public bool PatrolUntilAggro;
    public bool AggroTriggered;
    public Vector3 PatrolCenter;
    public float PatrolRadius;
    public float PatrolAngle;
    public float PatrolAngularSpeed;
    public float PatrolAggroRadius;
    public Vector3 PatrolVelocity;
    public float PatrolAcceleration = 3.2f;
    public float PatrolTurnSpeed = 120f;
    public float PatrolMoveSmoothTime = 0.32f;
    public Color BaseBodyColor = Color.white;
    public Color BaseShieldColor = Color.white;

    public float MaxShield;
    public float Shield;
    public float MaxArmor;
    public float Armor;
    public float MaxHull;
    public float Hull;
    public ShipDamageReceiver DamageReceiver;
    public TeamMember TeamMember;
    public float WeaponDamageMultiplier = 1f;
    public readonly List<WeaponInstance> WeaponInstances = new List<WeaponInstance>();
    public GameObject Prefab;
    public ShipDataSO SourceShipData;

    public float ShieldPercent => MaxShield <= 0f ? 0f : Shield / MaxShield;
    public float ArmorPercent => MaxArmor <= 0f ? 0f : Armor / MaxArmor;
    public float HullPercent => MaxHull <= 0f ? 0f : Hull / MaxHull;

    public bool IsAlive()
    {
        return Hull > 0f;
    }

}

internal sealed class ModuleState
{
    public string Name;
    public string KeyLabel;
    public ModuleType Type;
    public bool Active;
    public float WeaponTimer;
    public float CapPerSecond;
    public float CapPerShot;
    public float RateOfFire;
    public float Damage;
    public float OptimalRange;
    public float FalloffRange;
    public float RepairPerSecond;
    public float SpeedBonus;
    public float CooldownDuration;
    public float CooldownRemaining;
    public float EffectDuration;
    public float EffectRemaining;
    public WeaponDataSO WeaponData;
    public ModuleDataSO SourceModuleData;
    public ShipAbilityType ShipAbility;
    public Sprite Icon;

    public Image SlotImage;
    public Image SlotIcon;
    public Image CooldownOverlay;
    public TMP_Text SlotTitle;
    public TMP_Text SlotKey;
    public TMP_Text CooldownText;

    public string LastVisualName;
    public Sprite LastVisualIcon;
    public bool LastVisualActive;
    public bool LastVisualOnCooldown;
    public int LastVisualCooldownSeconds = int.MinValue;
    public float LastVisualCooldownFill = -1f;
    public bool LastVisualShowArmedState;
}

public sealed class ShipEquipmentState
{
    public const int InventoryColumns = 10;
    public const int InventoryRows = 5;
    public const int InventoryCapacity = InventoryColumns * InventoryRows;

    public ShipDataSO ShipData;
    public readonly List<WeaponDataSO> InstalledWeapons = new List<WeaponDataSO>();
    public readonly List<ModuleDataSO> InstalledModules = new List<ModuleDataSO>();
    public readonly List<ModuleDataSO> OwnedModules = new List<ModuleDataSO>();
    public readonly List<WeaponDataSO> OwnedWeapons = new List<WeaponDataSO>();
    public readonly List<Transform> WeaponMuzzles = new List<Transform>();
    public readonly List<WeaponInstance> RuntimeWeapons = new List<WeaponInstance>();
    public readonly List<float> WeaponTimers = new List<float>();
    public float WeaponEnergyShare = 0.34f;
    public float ShieldEnergyShare = 0.33f;
    public float EngineEnergyShare = 0.33f;

    public void ConfigureSlots(int weaponSlotCount, int moduleSlotCount)
    {
        int sanitizedWeaponSlots = Mathf.Max(0, weaponSlotCount);
        int sanitizedModuleSlots = Mathf.Max(0, moduleSlotCount);

        Resize(InstalledWeapons, sanitizedWeaponSlots);
        Resize(WeaponMuzzles, sanitizedWeaponSlots);
        Resize(RuntimeWeapons, sanitizedWeaponSlots);
        Resize(WeaponTimers, sanitizedWeaponSlots);
        Resize(InstalledModules, sanitizedModuleSlots);
    }

    public void SetEnergyDistribution(float weaponShare, float shieldShare, float engineShare)
    {
        float weapon = Mathf.Max(0f, weaponShare);
        float shield = Mathf.Max(0f, shieldShare);
        float engine = Mathf.Max(0f, engineShare);
        float total = weapon + shield + engine;

        if (total <= 0.0001f)
        {
            weapon = shield = engine = 1f;
            total = 3f;
        }

        WeaponEnergyShare = weapon / total;
        ShieldEnergyShare = shield / total;
        EngineEnergyShare = engine / total;
    }

    public void ResetEnergyDistribution()
    {
        SetEnergyDistribution(1f, 1f, 1f);
    }

    private static void Resize<T>(List<T> list, int targetCount)
    {
        while (list.Count < targetCount)
        {
            list.Add(default(T));
        }

        while (list.Count > targetCount)
        {
            list.RemoveAt(list.Count - 1);
        }
    }
}

internal enum PerkCategory
{
    Offense = 0,
    Defense = 1,
    Reactor = 2,
    Systems = 3
}

internal sealed class PerkChoice
{
    public string Label;
    public string Description;
    public PerkCategory Category;
    public Action Apply;
}

internal sealed class EnemyRow
{
    public TMP_Text RootText;
    public Image ShieldFill;
    public Image ArmorFill;
    public Image HullFill;
    public RectTransform RootTransform;
    public EnemyShip Enemy;
}

internal sealed class ShipCardView
{
    public RectTransform Rect;
    public Image Background;
    public TMP_Text Title;
    public TMP_Text Stats;
}

internal sealed class UiButtonView
{
    public string Id;
    public RectTransform Rect;
    public Image Background;
    public TMP_Text Label;
}

internal sealed class StarVisual
{
    public Transform Transform;
    public SpriteRenderer Renderer;
    public float BaseAlpha;
    public float TwinkleSpeed;
    public float TwinkleOffset;
}

[Serializable]
public sealed class BackgroundLayerConfig
{
    public GameObject prefab;
    [Range(0f, 1f)] public float parallaxFactor = 0.2f;
    [Min(8f)] public float tileSize = 36f;
    [Range(1, 3)] public int gridRadius = 1;
}
