using UnityEngine;

namespace SpaceFrontier.Player
{
    public sealed class PlayerStats
    {
        private const float DefaultEnergyShare = 1f / 3f;
        private const float PassiveCapacitorRegenPerSecond = 1f;
        private const float CapacitorPulseBaseAmount = 4f;
        private const float EnergyMultiplierPerShare = 1.25f;
        private const float EnergyMultiplierMin = 0.75f;
        private const float EnergyMultiplierMax = 1.5f;

        public float MaxShield = 400f;
        public float Shield = 400f;
        public float MaxArmor = 300f;
        public float Armor = 300f;
        public float MaxHull = 200f;
        public float Hull = 200f;

        public float MaxCapacitor = 1000f;
        public float Capacitor = 1000f;
        public float CapacitorRechargeTime = 120f;
        public float CapacitorRechargeRate = 1.2f;

        public int Level = 1;
        public int Experience;
        public int ExperienceToNext = 100;

        public float BonusWeaponDamage;
        public float BonusWeaponRange;
        public float BonusPickupRange;
        public float BonusMissileExplosionRadius;
        public int ExtraProjectileCount;

        private float baseDamageMultiplier = 1f;
        private float baseSpeedMultiplier = 1f;
        private float baseRepairMultiplier = 1f;
        private float baseShieldRegenPerSecond = 12f;
        private float baseArmorRegenPerSecond = 8f;
        private float baseHullRegenPerSecond = 3.5f;

        private float weaponEnergyMultiplier = 1f;
        private float shieldEnergyMultiplier = 1f;
        private float engineEnergyMultiplier = 1f;
        private float capacitorPulseTimer;

        public float WeaponEnergyShare { get; private set; } = DefaultEnergyShare;
        public float ShieldEnergyShare { get; private set; } = DefaultEnergyShare;
        public float EngineEnergyShare { get; private set; } = DefaultEnergyShare;

        public float DamageMultiplier
        {
            get => baseDamageMultiplier * weaponEnergyMultiplier;
            set => baseDamageMultiplier = value / Mathf.Max(0.01f, weaponEnergyMultiplier);
        }

        public float SpeedMultiplier
        {
            get => baseSpeedMultiplier * engineEnergyMultiplier;
            set => baseSpeedMultiplier = value / Mathf.Max(0.01f, engineEnergyMultiplier);
        }

        public float RepairMultiplier
        {
            get => baseRepairMultiplier * shieldEnergyMultiplier;
            set => baseRepairMultiplier = value / Mathf.Max(0.01f, shieldEnergyMultiplier);
        }

        public float ShieldRegenPerSecond
        {
            get => baseShieldRegenPerSecond * shieldEnergyMultiplier;
            set => baseShieldRegenPerSecond = value / Mathf.Max(0.01f, shieldEnergyMultiplier);
        }

        public float ArmorRegenPerSecond
        {
            get => baseArmorRegenPerSecond * shieldEnergyMultiplier;
            set => baseArmorRegenPerSecond = value / Mathf.Max(0.01f, shieldEnergyMultiplier);
        }

        public float HullRegenPerSecond
        {
            get => baseHullRegenPerSecond;
            set => baseHullRegenPerSecond = Mathf.Max(0f, value);
        }

        public float CapacitorPercent => MaxCapacitor <= 0f ? 0f : Capacitor / MaxCapacitor;
        public float ShieldPercent => MaxShield <= 0f ? 0f : Shield / MaxShield;
        public float ArmorPercent => MaxArmor <= 0f ? 0f : Armor / MaxArmor;
        public float HullPercent => MaxHull <= 0f ? 0f : Hull / MaxHull;

        public void ResetEnergyDistribution()
        {
            SetEnergyDistribution(DefaultEnergyShare, DefaultEnergyShare, DefaultEnergyShare);
        }

        public void SetEnergyDistribution(float weaponShare, float shieldShare, float engineShare)
        {
            float weapon = Mathf.Max(0f, weaponShare);
            float shield = Mathf.Max(0f, shieldShare);
            float engine = Mathf.Max(0f, engineShare);
            float total = weapon + shield + engine;

            if (total <= 0.0001f)
            {
                weapon = shield = engine = DefaultEnergyShare;
                total = 1f;
            }

            WeaponEnergyShare = weapon / total;
            ShieldEnergyShare = shield / total;
            EngineEnergyShare = engine / total;

            weaponEnergyMultiplier = CalculateEnergyMultiplier(WeaponEnergyShare);
            shieldEnergyMultiplier = CalculateEnergyMultiplier(ShieldEnergyShare);
            engineEnergyMultiplier = CalculateEnergyMultiplier(EngineEnergyShare);
        }

        public void UpdateCapacitor(float deltaTime)
        {
            if (deltaTime <= 0f || MaxCapacitor <= 0f)
            {
                return;
            }

            if (Capacitor >= MaxCapacitor)
            {
                capacitorPulseTimer = 0f;
                return;
            }

            // Пассивная генерация остаётся всегда, но теперь она очень мягкая.
            Capacitor = Mathf.Min(MaxCapacitor, Capacitor + PassiveCapacitorRegenPerSecond * deltaTime);
            if (Capacitor >= MaxCapacitor)
            {
                capacitorPulseTimer = 0f;
                return;
            }

            // Основной импульс реактора срабатывает раз в цикл и зависит от текущего мультипликатора.
            capacitorPulseTimer += deltaTime;
            float pulseInterval = Mathf.Max(0.1f, CapacitorRechargeTime);
            while (capacitorPulseTimer >= pulseInterval)
            {
                capacitorPulseTimer -= pulseInterval;
                float pulseAmount = CapacitorPulseBaseAmount * Mathf.Max(0.1f, CapacitorRechargeRate);
                Capacitor = Mathf.Min(MaxCapacitor, Capacitor + pulseAmount);
                if (Capacitor >= MaxCapacitor)
                {
                    capacitorPulseTimer = 0f;
                    break;
                }
            }
        }

        public void UpdatePassiveRecovery(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            // Мёртвый корабль не должен самовосстанавливаться регеном.
            if (Hull <= 0f)
            {
                return;
            }

            float repairScale = Mathf.Max(0.1f, RepairMultiplier);
            if (Shield < MaxShield)
            {
                Shield = Mathf.Min(MaxShield, Shield + ShieldRegenPerSecond * repairScale * deltaTime);
            }

            if (Armor < MaxArmor)
            {
                Armor = Mathf.Min(MaxArmor, Armor + ArmorRegenPerSecond * repairScale * deltaTime);
            }

            if (Hull < MaxHull)
            {
                Hull = Mathf.Min(MaxHull, Hull + HullRegenPerSecond * repairScale * deltaTime);
            }
        }

        public bool ConsumeCapacitor(float amount)
        {
            if (Capacitor < amount)
            {
                return false;
            }

            Capacitor -= amount;
            return true;
        }

        public void HealShield(float amount)
        {
            Shield = Mathf.Min(MaxShield, Shield + amount);
        }

        public void HealArmor(float amount)
        {
            Armor = Mathf.Min(MaxArmor, Armor + amount);
        }

        public bool IsAlive()
        {
            return Hull > 0f;
        }

        public void AddExperience(int amount)
        {
            Experience += amount;
        }

        private static float CalculateEnergyMultiplier(float share)
        {
            float centeredShare = share - DefaultEnergyShare;
            float multiplier = 1f + centeredShare * EnergyMultiplierPerShare;
            return Mathf.Clamp(multiplier, EnergyMultiplierMin, EnergyMultiplierMax);
        }
    }
}
