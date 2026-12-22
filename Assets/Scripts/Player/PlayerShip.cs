using UnityEngine;

namespace SpaceFrontier.Player
{
    public sealed class PlayerShip
    {
        public Transform Transform;
        public float Speed = 6.2f;
        public float Acceleration = 10f;
        public float Drag = 1.15f;
        public float RotationResponsiveness = 8f;
        public Vector2 Velocity;
        public bool MoveCommandActive;
        public Vector3 MoveCommandTarget;
        public bool SuppressMovementRotation;
        public float AutopilotMoveSpeedMultiplier = 1f;
        public float SectorMovementMultiplier = 1f;

        public PlayerStats Stats { get; } = new PlayerStats();

        public SpriteRenderer BodyRenderer { get; set; }
        public SpriteRenderer AuraRenderer { get; set; }
        public SpriteRenderer ThrusterRenderer { get; set; }
        public Transform VisualRoot { get; set; }
        public ShipShieldVisual ShieldVisual { get; set; }
        public ShipThrusterEffect ThrusterEffect { get; set; }
        public Quaternion BaseBodyLocalRotation { get; set; } = Quaternion.identity;
        public Quaternion BaseVisualRootLocalRotation { get; set; } = Quaternion.identity;
        public Vector3 BaseVisualRootLocalPosition { get; set; } = Vector3.zero;
        public ShipDamageReceiver DamageReceiver { get; set; }
        public TeamMember TeamMember { get; set; }
        public Color BaseBodyColor { get; set; } = Color.white;
        public Color BaseAuraColor { get; set; } = Color.white;
        public float HitFlashTimer { get; set; }
        public float ThrusterPulse { get; set; }
        public float BankRollDeg { get; set; }
        public float PrevHeadingDeg { get; set; }
        public bool HasPrevHeading { get; set; }
        public float DodgeVisualTimer { get; set; }
        public float DodgeVisualDuration { get; set; } = 0.34f;
        public float DodgeVisualDistance { get; set; } = 0.28f;
        public Vector2 DodgeVisualDirection { get; set; } = Vector2.right;
        public float DodgePhysicalTimer { get; set; }
        public float DodgePhysicalDuration { get; set; } = 0.72f;
        public float DodgePhysicalDistance { get; set; } = 0.85f;
        public float DodgePhysicalAppliedDistance { get; set; }
        public Vector2 DodgePhysicalDirection { get; set; } = Vector2.right;

        public float DamageMultiplier
        {
            get => Stats.DamageMultiplier;
            set => Stats.DamageMultiplier = value;
        }

        public float SpeedMultiplier
        {
            get => Stats.SpeedMultiplier;
            set => Stats.SpeedMultiplier = value;
        }

        public float RepairMultiplier
        {
            get => Stats.RepairMultiplier;
            set => Stats.RepairMultiplier = value;
        }

        public float MaxShield
        {
            get => Stats.MaxShield;
            set => Stats.MaxShield = value;
        }

        public float Shield
        {
            get => Stats.Shield;
            set => Stats.Shield = value;
        }

        public float MaxArmor
        {
            get => Stats.MaxArmor;
            set => Stats.MaxArmor = value;
        }

        public float Armor
        {
            get => Stats.Armor;
            set => Stats.Armor = value;
        }

        public float MaxHull
        {
            get => Stats.MaxHull;
            set => Stats.MaxHull = value;
        }

        public float Hull
        {
            get => Stats.Hull;
            set => Stats.Hull = value;
        }

        public float MaxCapacitor
        {
            get => Stats.MaxCapacitor;
            set => Stats.MaxCapacitor = value;
        }

        public float Capacitor
        {
            get => Stats.Capacitor;
            set => Stats.Capacitor = value;
        }

        public float CapacitorRechargeTime
        {
            get => Stats.CapacitorRechargeTime;
            set => Stats.CapacitorRechargeTime = value;
        }

        public float CapacitorRechargeRate
        {
            get => Stats.CapacitorRechargeRate;
            set => Stats.CapacitorRechargeRate = value;
        }

        public float ShieldRegenPerSecond
        {
            get => Stats.ShieldRegenPerSecond;
            set => Stats.ShieldRegenPerSecond = value;
        }

        public float ArmorRegenPerSecond
        {
            get => Stats.ArmorRegenPerSecond;
            set => Stats.ArmorRegenPerSecond = value;
        }

        public float HullRegenPerSecond
        {
            get => Stats.HullRegenPerSecond;
            set => Stats.HullRegenPerSecond = value;
        }

        public float WeaponEnergyShare => Stats.WeaponEnergyShare;
        public float ShieldEnergyShare => Stats.ShieldEnergyShare;
        public float EngineEnergyShare => Stats.EngineEnergyShare;

        public float BonusWeaponDamage
        {
            get => Stats.BonusWeaponDamage;
            set => Stats.BonusWeaponDamage = Mathf.Max(0f, value);
        }

        public float BonusWeaponRange
        {
            get => Stats.BonusWeaponRange;
            set => Stats.BonusWeaponRange = Mathf.Max(0f, value);
        }

        public float BonusPickupRange
        {
            get => Stats.BonusPickupRange;
            set => Stats.BonusPickupRange = Mathf.Max(0f, value);
        }

        public float BonusMissileExplosionRadius
        {
            get => Stats.BonusMissileExplosionRadius;
            set => Stats.BonusMissileExplosionRadius = Mathf.Max(0f, value);
        }

        public int ExtraProjectileCount
        {
            get => Stats.ExtraProjectileCount;
            set => Stats.ExtraProjectileCount = Mathf.Max(0, value);
        }

        public int BonusPierceCount
        {
            get => Stats.BonusPierceCount;
            set => Stats.BonusPierceCount = Mathf.Max(0, value);
        }

        public int BonusRicochetCount
        {
            get => Stats.BonusRicochetCount;
            set => Stats.BonusRicochetCount = Mathf.Max(0, value);
        }

        public int BonusChainTargets
        {
            get => Stats.BonusChainTargets;
            set => Stats.BonusChainTargets = Mathf.Max(0, value);
        }

        public float BonusAttackSpeedPercent
        {
            get => Stats.BonusAttackSpeedPercent;
            set => Stats.BonusAttackSpeedPercent = Mathf.Max(0f, value);
        }

        public int Level
        {
            get => Stats.Level;
            set => Stats.Level = value;
        }

        public int Experience
        {
            get => Stats.Experience;
            set => Stats.Experience = value;
        }

        public int ExperienceToNext
        {
            get => Stats.ExperienceToNext;
            set => Stats.ExperienceToNext = value;
        }

        public float CapacitorPercent => Stats.CapacitorPercent;
        public float ShieldPercent => Stats.ShieldPercent;
        public float ArmorPercent => Stats.ArmorPercent;
        public float HullPercent => Stats.HullPercent;

        public void SetVisuals(Color bodyColor, Color auraColor)
        {
            BaseBodyColor = bodyColor;
            BaseAuraColor = auraColor;

            if (BodyRenderer != null)
            {
                BodyRenderer.color = bodyColor;
            }

            if (AuraRenderer != null)
            {
                AuraRenderer.color = auraColor;
            }
        }

        public void UpdateCapacitor(float deltaTime)
        {
            Stats.UpdateCapacitor(deltaTime);
        }

        public void UpdatePassiveRecovery(float deltaTime)
        {
            Stats.UpdatePassiveRecovery(deltaTime);
        }

        public void SetEnergyDistribution(float weaponShare, float shieldShare, float engineShare)
        {
            Stats.SetEnergyDistribution(weaponShare, shieldShare, engineShare);
        }

        public void ResetEnergyDistribution()
        {
            Stats.ResetEnergyDistribution();
        }

        public bool ConsumeCapacitor(float amount)
        {
            return Stats.ConsumeCapacitor(amount);
        }

        public void HealShield(float amount)
        {
            Stats.HealShield(amount);
        }

        public void HealArmor(float amount)
        {
            Stats.HealArmor(amount);
        }

        public bool IsAlive()
        {
            return Stats.IsAlive();
        }

        public void AddExperience(int amount)
        {
            Stats.AddExperience(amount);
        }
    }
}
