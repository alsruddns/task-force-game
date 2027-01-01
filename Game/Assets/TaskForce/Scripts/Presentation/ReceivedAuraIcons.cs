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
            bool healthArea = encounter != null && (encounter.CampfireRecoveryAt(point, now) > 0 ||
                encounter.InstallationRecoveryAt(InstallationKind.FieldInfirmary, point, now) > 0);
            var leader = actor.ActiveLeaderAura;
            var state = Read(leader, actor.RadioNetworkEffectAt(now).Reduction,
                healthArea, !actor.NaturalHealthRecoveryBlocked,
                navigation != null && !navigation.IsSprinting && actor.RestSiteRecovery > 0,
                actor.ReceivesLeaderDefense(leader), silenced: actor.ActiveSkillSuppressed,
                receivingEnergy: actor.ReceivedEnergyAuraAt(now) > 0);
            if (leader.FireEffectBonus > 0) state |= ReceivedAura.FireEffect;
            if (leader.ExplosiveEffectBonus > 0) state |= ReceivedAura.ExplosiveEffect;
            if (encounter?.ReceivesWyvernStorm(actor) == true) state |= ReceivedAura.WyvernStorm;
            if (leader.CriticalChanceStatBonus > 0) state |= ReceivedAura.LeaderCriticalStat;
            if (leader.MagazineCapacityStatBonus > 0) state |= ReceivedAura.LeaderMagazineStat;
            return actor.ReceivedMarksmanAuraAt(now) > 0 ? state | ReceivedAura.MarksmanCritical : state;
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
                unit.Navigation != null && !unit.Navigation.IsSprinting &&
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
