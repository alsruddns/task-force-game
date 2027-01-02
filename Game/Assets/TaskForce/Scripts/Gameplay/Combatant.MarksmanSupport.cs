using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct MarksmanTimedBonus
    {
        public double duration, remaining, fraction;
        public float range;

        internal bool Present => duration != 0 || remaining != 0 || fraction != 0 || range != 0;
        internal bool Valid => CheckpointNumber.Time(duration) && duration > 0 &&
            CheckpointNumber.Time(remaining) && remaining > 0 && remaining <= duration + .000001 &&
            float.IsFinite(range) && range > 0 && double.IsFinite(fraction) && fraction is > 0 and <= 1;

        internal static MarksmanTimedBonus FromRank(SkillRankData rank, bool focus) => new()
        {
            duration = rank.Duration,
            remaining = rank.Duration,
            range = focus ? rank.Range : rank.AreaRadius,
            fraction = focus ? rank.ActionSpeedBonus : rank.CriticalChanceBonus
        };

        internal MarksmanTimedBonus Capture(SupportEffectWindow window, double now)
        {
            double left = window.Remaining(now);
            return left > 0 ? new MarksmanTimedBonus
                { duration = duration, remaining = left, range = range, fraction = fraction } : default;
        }
    }

    public sealed partial class Combatant
    {
        private bool marksmanRearEffectRequested;

        internal bool MarksmanRearEffectActive => marksmanRearEffectRequested && CanEnableMarksmanRearEffect;
        private bool CanEnableMarksmanRearEffect => CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.MarksmanRoleId) &&
            ClassRank(GrowthSkill.W) > 0 && Energy > 0;
        internal bool CanToggleMarksmanRearEffect => marksmanRearEffectRequested || CanEnableMarksmanRearEffect;

        internal void ToggleMarksmanRearEffect()
        {
            if (CanToggleMarksmanRearEffect) marksmanRearEffectRequested = !marksmanRearEffectRequested;
        }

        internal void ConsumeMarksmanRearEffect(HealthEffectResult result, Guid primaryId, Vector3 point)
        {
            if (!MarksmanRearEffectActive || !result.IsPrimaryBasicHealthLoss ||
                result.SourceEntityId != squadMember.UnitId ||
                !ClassSkills.MarksmanRearEffect.TryRank(progression, out var rank) ||
                !MapRoute.TryAreaCorridor(point, point + (point - transform.position),
                    rank.Range, rank.AreaWidth, out var end, out var side)) return;

            Vector2 origin = MapRoute.Flat(point);
            Vector2 segment = MapRoute.Flat(end) - origin;
            float lengthSquared = segment.sqrMagnitude;
            float halfWidthSquared = side.sqrMagnitude;
            double amount = -result.HealthDelta * rank.SecondaryHealthFraction;
            var skill = ClassSkills.MarksmanRearEffect;
            foreach (var creature in encounter.Actors.ToArray())
            {
                if (!IsValidMonsterStatusTarget(creature) || creature.WorldEntityId == primaryId) continue;

                Vector3 position = creature.transform.position;
                Vector2 offset = MapRoute.Flat(position) - origin;
                float along = Vector2.Dot(offset, segment) / lengthSquared;
                if (along <= 0 || along > 1 || (offset - along * segment).sqrMagnitude > halfWidthSquared ||
                    !encounter.SameSupportFloor(point, position)) continue;

                Guid targetId = creature.WorldEntityId;
                double before = creature.Health;
                creature.ReceiveDirectHealthDamage(amount, origin: MatchDamageOrigin.Status,
                    classification: skill.DamageClassification);
                encounter.PublishHealthEffectResult(squadMember.UnitId, targetId.ToString("N"), skill.Id,
                    skill.DamageClassification, creature.Health - before, primaryEventId: result.EventId,
                    activationId: result.EventId);
            }
        }

        private MarksmanTimedBonus marksmanFocus, marksmanAura;
        private SupportEffectWindow marksmanFocusWindow, marksmanAuraWindow;

        internal MarksmanTimedBonus MarksmanFocusAt(double now) =>
            CanReceiveMatchEffects ? marksmanFocus.Capture(marksmanFocusWindow, now) : default;

        internal (float Range, double Critical) MarksmanMastery =>
            encounter?.IsolatedRoleRoster == true && ClassRole == DevelopmentRoleCatalog.MarksmanRoleId &&
            ClassRank(GrowthSkill.Training) >= ClassSkills.MarksmanMasteryRank ? SkillCatalog.MarksmanTraining : default;

        internal bool TryApplyMarksmanBonus(SkillRankData rank, bool focus)
        {
            if (!CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.MarksmanRoleId)) return false;
            var bonus = MarksmanTimedBonus.FromRank(rank, focus);
            if (!bonus.Valid) return false;
            var window = SupportEffectWindow.Start(UnityEngine.Time.timeAsDouble, bonus.duration);
            if (focus)
            {
                marksmanFocus = bonus;
                marksmanFocusWindow = window;
            }
            else
            {
                marksmanAura = bonus;
                marksmanAuraWindow = window;
            }
            return true;
        }

        internal double ReceivedMarksmanAuraAt(double now) => ReceivedMarksmanAuraStateAt(now).fraction;

        internal MarksmanTimedBonus ReceivedMarksmanAuraStateAt(double now)
        {
            if (encounter?.IsolatedRoleRoster != true || !CanReceiveMatchEffects) return default;
            var point = MapRoute.Flat(transform.position);
            MarksmanTimedBonus strongest = default;
            foreach (var source in encounter.SquadCombatants)
            {
                if (source == null || !source.isActiveAndEnabled || !source.CanReceiveMatchEffects) continue;
                var aura = source.marksmanAura;
                if (aura.fraction < strongest.fraction ||
                    (MapRoute.Flat(source.transform.position) - point).sqrMagnitude > aura.range * aura.range)
                    continue;
                var active = aura.Capture(source.marksmanAuraWindow, now);
                if (active.Present && (active.fraction > strongest.fraction || active.remaining > strongest.remaining))
                    strongest = active;
            }
            return strongest;
        }

        private void RestoreMarksmanBonuses(SquadMemberCheckpoint saved, double now)
        {
            marksmanFocus = saved.marksmanFocus;
            marksmanAura = saved.marksmanAura;
            marksmanFocusWindow = SupportEffectWindow.Restore(now, marksmanFocus.remaining);
            marksmanAuraWindow = SupportEffectWindow.Restore(now, marksmanAura.remaining);
        }

        private static bool ValidMarksmanBonuses(SquadMemberCheckpoint saved, UnitProgression progress, bool isolatedFixture)
        {
            if (!saved.marksmanFocus.Present && !saved.marksmanAura.Present) return true;
            return isolatedFixture && saved.life == SquadLife.Active && saved.role == DevelopmentRoleCatalog.MarksmanRoleId &&
                (!saved.marksmanFocus.Present || (saved.marksmanFocus.Valid && progress.SkillRank(GrowthSkill.E) > 0)) &&
                (!saved.marksmanAura.Present || (saved.marksmanAura.Valid && progress.SkillRank(GrowthSkill.R) > 0));
        }
    }
}
