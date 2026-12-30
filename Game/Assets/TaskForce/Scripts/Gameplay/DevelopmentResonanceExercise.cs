using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        internal const string ResonanceExerciseRole = "advanced-weapons-specialist";
        internal const int ResonanceReferenceHp = 100;
        internal const double ResonanceEnergyPerSecond = 1;

        internal (int Limit, int Percent, bool Active)? ResonanceExercise
        {
            get
            {
                int rank = Progression.SkillRank(GrowthSkill.W);
                if (Member.RoleId != ResonanceExerciseRole || rank == 0) return null;
                int percent = Progression.SkillRank(GrowthSkill.Training) >= 4 ? 80 : 70;
                return (rank, percent, ReadSkill(GrowthSkill.W).Active);
            }
        }

        internal bool CanApplyResonanceExercise => ResonanceExercise is { Active: true } && Energy > 0 &&
            Health > 0 && !NewSkillsSuppressed && ReadSkill(GrowthSkill.W).Block == SkillResult.None;
    }

    public sealed partial class UnitCommand
    {
        internal SkillResult ApplyDevelopmentResonanceExercise(IReadOnlyList<Guid> chosen)
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member?.ResonanceExercise is not { } exercise ||
                !member.CanApplyResonanceExercise || selection.Selected[0].HasExtracted) return SkillResult.Blocked;
            if (chosen == null || chosen.Count == 0) return SkillResult.NoBenefit;
            if (chosen.Count > exercise.Limit) return SkillResult.InvalidTarget;

            var unique = new HashSet<Guid>();
            var markers = new List<DevelopmentBioMarker>(chosen.Count);
            foreach (var id in chosen)
            {
                if (!unique.Add(id) || trainingRoster.BioExercises.FindLivingMarker(id) is not { } marker)
                    return SkillResult.InvalidTarget;
                markers.Add(marker);
            }

            double change = DevelopmentRosterMember.ResonanceReferenceHp * exercise.Percent / 100d;
            foreach (var marker in markers) marker.Apply(change);
            return SkillResult.Applied;
        }
    }
}
