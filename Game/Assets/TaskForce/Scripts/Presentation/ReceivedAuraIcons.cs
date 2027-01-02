using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Flags]
    internal enum ReceivedAura
    {
        None = 0, Health = 1, Energy = 2, Movement = 4, Sight = 8, Cooldown = 16, Stamina = 32, Defense = 64,
        Silence = 128, MarksmanCritical = 256, FireEffect = 512, ExplosiveEffect = 1024,
        LeaderCriticalStat = 2048, LeaderMagazineStat = 4096, WyvernStorm = 8192
    }

    // Icons describe active effects. Runtime sources retain their own priorities.
    internal static class ReceivedAuraIcons
    {
        internal static readonly (ReceivedAura Effect, string Badge, string LabelKey)[] Badges =
        {
            (ReceivedAura.Health, "[HP+]", "ReceivedAuraHealth"),
            (ReceivedAura.Energy, "[MP+]", "ReceivedAuraEnergy"),
            (ReceivedAura.Movement, "[MOV+]", "ReceivedAuraMovement"),
            (ReceivedAura.Sight, "[VIS+]", "ReceivedAuraSight"),
            (ReceivedAura.Cooldown, "[CD−]", "ReceivedAuraCooldown"),
            (ReceivedAura.Stamina, "[STA+]", "ReceivedAuraStamina"),
            (ReceivedAura.Defense, "[DEF+]", "ReceivedAuraDefense"),
            (ReceivedAura.Silence, "[SIL]", "ReceivedAuraSilence"),
            (ReceivedAura.MarksmanCritical, "[CR]", "ReceivedAuraMarksman"),
            (ReceivedAura.FireEffect, "[FI]", "ReceivedAuraFire"),
            (ReceivedAura.ExplosiveEffect, "[EX]", "ReceivedAuraExplosive"),
            (ReceivedAura.LeaderCriticalStat, "[LC]", "ReceivedAuraLeaderCriticalStat"),
            (ReceivedAura.LeaderMagazineStat, "[MC]", "ReceivedAuraLeaderMagazineStat"),
            (ReceivedAura.WyvernStorm, "[HP-]", "ReceivedAuraWyvernStorm")
        };

        internal static ReceivedAura ReadMatch(Combatant actor, UnitNavigation navigation, Encounter encounter, double now)
        {
            if (!actor.isActiveAndEnabled || !actor.CanReceiveMatchEffects) return ReceivedAura.None;
            var point = actor.transform.position;
            bool healthArea = actor.MedicRecoveryAt(now).Rate > 0 || (encounter != null &&
                (encounter.CampfireRecoveryAt(point, now) > 0 ||
                encounter.InstallationRecoveryAt(InstallationKind.FieldInfirmary, point, now) > 0));
            var leader = actor.ActiveLeaderAura;
            var state = Read(leader, actor.RadioNetworkEffectAt(now).Reduction,
                healthArea, !actor.NaturalHealthRecoveryBlocked,
                navigation is { IsSprinting: false, CanRestoreStamina: true } && actor.RestSiteRecovery > 0,
                actor.ReceivesLeaderDefense(leader), silenced: actor.ActiveSkillSuppressed,
                receivingEnergy: actor.ReceivedEnergyAuraAt(now) > 0);
            if (actor.NaturalEnergyRecoveryBlocked) state &= ~ReceivedAura.Energy;
            if (actor.StimulantMovementAt(now).Bonus > 0) state |= ReceivedAura.Movement;
            if (leader.FireEffectBonus > 0) state |= ReceivedAura.FireEffect;
            if (leader.ExplosiveEffectBonus > 0) state |= ReceivedAura.ExplosiveEffect;
            if (encounter?.ReceivesWyvernStorm(actor) == true) state |= ReceivedAura.WyvernStorm;
            if (leader.CriticalChanceStatBonus > 0) state |= ReceivedAura.LeaderCriticalStat;
            if (leader.MagazineCapacityStatBonus > 0) state |= ReceivedAura.LeaderMagazineStat;
            return actor.ReceivedMarksmanAuraAt(now) > 0 ? state | ReceivedAura.MarksmanCritical : state;
        }

        internal static string DescribeMatch((ReceivedAura Effect, string Badge, string LabelKey) badge, Combatant actor,
            Encounter encounter, double now)
        {
            if (badge.Effect == ReceivedAura.WyvernStorm)
                return UiText.Get(badge.LabelKey, Map01MonsterDesignCatalog.StormWyvernHealthPerSecond);

            string details = UiText.Get(badge.LabelKey);
            var leader = actor.ActiveLeaderAura;
            Vector3 point = actor.transform.position;
            switch (badge.Effect)
            {
                case ReceivedAura.Health:
                    if (leader.HealthRecovery > 0) AddLeader("LeaderAuraEffect.HealthRecovery", leader.HealthRecovery);
                    double campfire = encounter.CampfireRecoveryAt(point, now);
                    if (campfire > 0) Add(UiText.Get("InstallationCampfire"), UiText.Get("LeaderAuraEffect.HealthRecovery", campfire));
                    double infirmary = encounter.InstallationRecoveryAt(InstallationKind.FieldInfirmary, point, now);
                    if (infirmary > 0) Add(UiText.Get("InstallationFieldInfirmary"), UiText.Get("LeaderAuraEffect.HealthRecovery", infirmary));
                    var medical = actor.MedicRecoveryAt(now);
                    if (medical.Rate > 0) Add(UiText.Get(ClassSkills.InfectionTreatment.LabelKey),
                        UiText.Get("SkillMedicRecoveryActive", medical.Rate, Math.Ceiling(medical.Remaining)));
                    break;
                case ReceivedAura.Energy:
                    var support = encounter.StaticSupportEnergyEffectAt(actor.InstallationOwner, now);
                    if (support.Rate > leader.EnergyRecovery)
                        Add(UiText.Get("SkillStaticSupportRemaining", Math.Ceiling(support.Remaining)),
                            UiText.Get("LeaderAuraEffect.EnergyRecovery", support.Rate));
                    else AddLeader("LeaderAuraEffect.EnergyRecovery", leader.EnergyRecovery);
                    break;
                case ReceivedAura.Movement:
                    if (leader.Movement > 0) AddLeader("LeaderAuraEffect.Movement", leader.Movement);
                    var stimulant = actor.StimulantMovementAt(now);
                    if (stimulant.Bonus > 0) Add(UiText.Get("SkillStimulant"),
                        UiText.Get("SkillStimulantMovementActive", stimulant.Bonus, Math.Ceiling(stimulant.Remaining)));
                    break;
                case ReceivedAura.Sight:
                    AddLeader("AuraSightValue", leader.Sight);
                    break;
                case ReceivedAura.Cooldown:
                    var network = actor.RadioNetworkEffectAt(now);
                    if (network.Reduction > leader.CooldownReduction)
                        details += "\n" + UiText.Get("SkillNetworkRemaining", network.Reduction * 100, Math.Ceiling(network.Remaining));
                    else AddLeader("AuraCooldownValue", leader.CooldownReduction * 100);
                    break;
                case ReceivedAura.Stamina:
                    Add(UiText.Get("InstallationRestSite"), UiText.Get("AuraStaminaValue", actor.RestSiteRecovery));
                    break;
                case ReceivedAura.Defense:
                    AddLeader("AuraDefenseValue", leader.Defense);
                    break;
                case ReceivedAura.MarksmanCritical:
                    var marksman = actor.ReceivedMarksmanAuraStateAt(now);
                    if (marksman.Present)
                        details += "\n" + UiText.Get("ReceivedAuraMarksmanStrongest", marksman.fraction * 100,
                            Math.Ceiling(marksman.remaining));
                    break;
                case ReceivedAura.LeaderMagazineStat:
                    AddLeader("LeaderAuraEffect.MagazineCapacity", leader.MagazineCapacityStatBonus);
                    break;
                case ReceivedAura.LeaderCriticalStat:
                    AddLeader("LeaderAuraEffect.CriticalChancePoints", leader.CriticalChanceStatBonus * 100);
                    break;
                case ReceivedAura.FireEffect:
                    AddLeader("LeaderAuraEffect.FirePercent", leader.FireEffectBonus * 100);
                    break;
                case ReceivedAura.ExplosiveEffect:
                    AddLeader("LeaderAuraEffect.ExplosivePercent", leader.ExplosiveEffectBonus * 100);
                    break;
            }
            return details;

            void Add(string source, string effect) => details += "\n" + UiText.Get("AuraSourceValue", source, effect);
            void AddLeader(string effectKey, double value) =>
                Add(UiText.Get("LeaderAuraStatus", UiText.Role(leader.Role, leader.Role)), UiText.Get(effectKey, value));
        }

        internal static ReceivedAura ReadTraining(DevelopmentRoster roster, DevelopmentRosterMember member, SquadUnit unit)
        {
            if (member.Health <= 0 || member.PracticeInactive || unit == null || !unit.isActiveAndEnabled || unit.HasExtracted)
                return ReceivedAura.None;

            var point = unit.transform.position;
            bool healthArea = roster.InstallationRecoveryAt(InstallationKind.FieldInfirmary, point) > 0 ||
                (roster.Environment?.Weather.ActiveKind == WeatherKind.Snow &&
                    roster.InstallationRecoveryAt(InstallationKind.Campfire, point) > 0);
            return Read(member.DevelopmentLeaderAura, member.RadioCooldownReduction, healthArea, true,
                unit.Navigation is { IsSprinting: false, CanRestoreStamina: true } &&
                    roster.InstallationRecoveryAt(InstallationKind.RestSite, point) > 0,
                silenced: member.NewSkillsSuppressed, receivingEnergy: roster.UavSupportRecoveryAt(member, roster.Clock) > 0);
        }

        internal static ReceivedAura Read(LeaderAura leader, float networkReduction, bool healthArea = false,
            bool healthAllowed = true, bool recoveringStamina = false, bool receivingDefense = false, bool silenced = false,
            bool receivingEnergy = false)
        {
            var result = ReceivedAura.None;
            if (healthAllowed && (leader.HealthRecovery > 0 || healthArea)) result |= ReceivedAura.Health;
            if (leader.EnergyRecovery > 0 || receivingEnergy) result |= ReceivedAura.Energy;
            if (leader.Movement > 0) result |= ReceivedAura.Movement;
            if (leader.Sight > 0) result |= ReceivedAura.Sight;
            if (leader.CooldownReduction > 0 || networkReduction > 0) result |= ReceivedAura.Cooldown;
            if (recoveringStamina) result |= ReceivedAura.Stamina;
            if (receivingDefense) result |= ReceivedAura.Defense;
            if (silenced) result |= ReceivedAura.Silence;
            return result;
        }
    }
}
