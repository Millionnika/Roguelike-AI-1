using UnityEngine;

namespace SpaceFrontier.Player
{
    public sealed class PlayerStats
    {
        private const float DefaultEnergyShare = 1f / 3f;
        private const float PassiveCapacitorRegenPerSecond = 1f;
        private const float CapacitorPulseBaseAmount = 4f;
        private const float LowCapacitorPulseBoost = 1f;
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
        public int BonusPierceCount;
        public int BonusRicochetCount;
        public int BonusChainTargets;
        public float BonusAttackSpeedPercent;
        public float BonusSkillCooldownReduction;
        public float BonusSkillPowerMultiplier = 1f;
        public float BonusSkillRadiusMultiplier = 1f;
        public float BonusCritChance;
        public float BonusCritMultiplier = 1.8f;
        public bool SynergyStasisAmplify;
        public bool SynergyEmpShieldSiphon;

        private float baseDamageMultiplier = 1f;
        private float baseSpeedMultiplier = 1f;
        private float baseRepairMultiplier = 1f;
        private float baseShieldRegenPerSecond = 26f;
        private float baseArmorRegenPerSecond = 24f;
        private float baseHullRegenPerSecond = 6.5f;

        private float weaponEnergyMultiplier = 1f;
        private float shieldEnergyMultiplier = 1f;
        private float engineEnergyMultiplier = 1f;
        private float capacitorPulseTimer;

        public float WeaponEnergyShare { get; private set; } = DefaultEnergyShare;
        public float ShieldEnergyShare { get; private set; } = DefaultEnergyShare;
        public float EngineEnergyShare { get; private set; } = DefaultEnergyShare;

        public float DamageMultiplier
        {
            get => baseDamageMultiplier * weaponEnergyMultiplier * HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier();
            set => baseDamageMultiplier = value / Mathf.Max(0.01f, weaponEnergyMultiplier);
        }

        public float SpeedMultiplier
        {
            get => baseSpeedMultiplier * engineEnergyMultiplier * HomeSectorUpgradeService.GetPlayerSpeedMultiplier();
            set => baseSpeedMultiplier = value / Mathf.Max(0.01f, engineEnergyMultiplier);
        }

        public float RepairMultiplier
        {
            get => baseRepairMultiplier * shieldEnergyMultiplier * HomeSectorUpgradeService.GetBaseDefenseMultiplier();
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

            // РџР°СЃСЃРёРІРЅР°СЏ РіРµРЅРµСЂР°С†РёСЏ РѕСЃС‚Р°С‘С‚СЃСЏ РІСЃРµРіРґР°, РЅРѕ С‚РµРїРµСЂСЊ РѕРЅР° РѕС‡РµРЅСЊ РјСЏРіРєР°СЏ.
            Capacitor = Mathf.Min(MaxCapacitor, Capacitor + PassiveCapacitorRegenPerSecond * deltaTime);
            if (Capacitor >= MaxCapacitor)
            {
                capacitorPulseTimer = 0f;
                return;
            }

            float missingEnergy = 1f - CapacitorPercent;
            float lowCapacitorFactor = 1f + Mathf.Clamp01(missingEnergy) * LowCapacitorPulseBoost;

            // РћСЃРЅРѕРІРЅРѕР№ РёРјРїСѓР»СЊСЃ СЂРµР°РєС‚РѕСЂР° СѓСЃРєРѕСЂСЏРµС‚СЃСЏ, РєРѕРіРґР° СЌРЅРµСЂРіРёРё РјР°Р»Рѕ, С‡С‚РѕР±С‹ РјРѕРґСѓР»СЊ РЅРµ "РїСЂРѕРІР°Р»РёРІР°Р»СЃСЏ" РІ РЅРѕР»СЊ.
            capacitorPulseTimer += deltaTime;
            float pulseInterval = Mathf.Max(0.1f, CapacitorRechargeTime * 0.5f / lowCapacitorFactor);
            while (capacitorPulseTimer >= pulseInterval)
            {
                capacitorPulseTimer -= pulseInterval;
                float pulseAmount = CapacitorPulseBaseAmount * Mathf.Max(0.1f, CapacitorRechargeRate) * lowCapacitorFactor * 1.5f;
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

            // РњС‘СЂС‚РІС‹Р№ РєРѕСЂР°Р±Р»СЊ РЅРµ РґРѕР»Р¶РµРЅ СЃР°РјРѕРІРѕСЃСЃС‚Р°РЅР°РІР»РёРІР°С‚СЊСЃСЏ СЂРµРіРµРЅРѕРј.
            if (Hull <= 0f)
            {
                return;
            }

            float repairScale = Mathf.Max(0.1f, RepairMultiplier);
            if (Shield < MaxShield)
            {
                float sRate = Mathf.Max(ShieldRegenPerSecond, MaxShield * 0.0065f) * repairScale;
                Shield = Mathf.Min(MaxShield, Shield + sRate * deltaTime);
            }

            if (Armor < MaxArmor)
            {
                float aRate = Mathf.Max(ArmorRegenPerSecond, MaxArmor * 0.0022f) * repairScale;
                Armor = Mathf.Min(MaxArmor, Armor + aRate * deltaTime);
            }

            if (Hull < MaxHull)
            {
                float hRate = Mathf.Max(HullRegenPerSecond, MaxHull * 0.0008f) * repairScale;
                Hull = Mathf.Min(MaxHull, Hull + hRate * deltaTime);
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







