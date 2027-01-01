using UnityEngine;

namespace TaskForce.Rts
{
    internal readonly struct LeaderAura
    {
        internal const float Radius = 200;
        // Self-application is pending design. The preview grants the aura to other squad members.
        internal const bool IncludeLeaderInPreview = false;
        internal readonly string Role;
        internal readonly float BasicDamage, HealthRecovery, SkillDamage;
        internal readonly float EnergyRecovery, Movement;
        internal readonly double InstallationHealth, FireEffectBonus, ExplosiveEffectBonus;
        internal readonly double CriticalChanceStatBonus;
        internal readonly int MagazineCapacityStatBonus;
        internal readonly float CriticalChance, CriticalDamage, Sight, CooldownReduction, ReloadReduction, Defense;

        private LeaderAura(string role, float basicDamage = 0, float healthRecovery = 0, float skillDamage = 0,
            double installationHealth = 0, float criticalChance = 0, float criticalDamage = 0, float sight = 0,
            float cooldownReduction = 0, float reloadReduction = 0, float defense = 0,
            float energyRecovery = 0, float movement = 0, double fireEffectBonus = 0, double explosiveEffectBonus = 0,
            double criticalChanceStatBonus = 0, int magazineCapacityStatBonus = 0)
        {
            Role = role;
            BasicDamage = basicDamage;
            HealthRecovery = healthRecovery;
            SkillDamage = skillDamage;
            InstallationHealth = installationHealth;
            CriticalChance = criticalChance;
            CriticalDamage = criticalDamage;
            Sight = sight;
            CooldownReduction = cooldownReduction;
            ReloadReduction = reloadReduction;
            Defense = defense;
            EnergyRecovery = energyRecovery;
            Movement = movement;
            FireEffectBonus = fireEffectBonus;
            ExplosiveEffectBonus = explosiveEffectBonus;
            CriticalChanceStatBonus = criticalChanceStatBonus;
            MagazineCapacityStatBonus = magazineCapacityStatBonus;
        }

        internal static LeaderAura ForRole(string role) => role switch
        {
            ClassSkills.Rifleman => new(role, basicDamage: .20f),
            ClassSkills.Medic => new(role, healthRecovery: 1.5f),
            "javelin" => new(role, skillDamage: .20f),
            ClassSkills.Engineer => new(role, installationHealth: .10),
            ClassSkills.Sniper => new(role, criticalChance: .05f, criticalDamage: .20f),
            ClassSkills.Scout => new(role, sight: 50),
            ClassSkills.Radio => new(role, cooldownReduction: .05f),
            ClassSkills.MachineGunner => new(role, reloadReduction: .10f),
            ClassSkills.Riot => new(role, defense: 5),
            _ => default
        };

        internal static LeaderAura ForDevelopmentRole(string role)
        {
            if (DevelopmentRoleCatalog.Find(role) is not { } design) return ForRole(role);
            var (effect, amount) = design.ApprovedLeaderAura;
            return effect switch
            {
                DevelopmentLeaderEffect.HealthRecovery => new(role, healthRecovery: amount),
                DevelopmentLeaderEffect.EnergyRecovery => new(role, energyRecovery: amount),
                DevelopmentLeaderEffect.Movement => new(role, movement: amount),
                DevelopmentLeaderEffect.FirePercent => new(role, fireEffectBonus: amount / 100d),
                DevelopmentLeaderEffect.ExplosivePercent => new(role, explosiveEffectBonus: amount / 100d),
                DevelopmentLeaderEffect.CriticalChancePoints => new(role, criticalChanceStatBonus: amount / 100d),
                DevelopmentLeaderEffect.MagazineCapacity => new(role, magazineCapacityStatBonus: Mathf.RoundToInt(amount)),
                _ => default
            };
        }

        internal double TypedHpEffectBonus(GameDamageType? type) => type switch
        {
            GameDamageType.Fire => FireEffectBonus,
            GameDamageType.Explosive => ExplosiveEffectBonus,
            _ => 0
        };

        internal static bool Covers(Vector3 source, Vector3 recipient) =>
            (source - recipient).sqrMagnitude <= Radius * Radius;
    }
}
