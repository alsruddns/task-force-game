using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        private double manaExerciseReadyAt;
        private double ManaExerciseCooldown => CheckpointNumber.Remaining(manaExerciseReadyAt, clock);
        private int ManaExerciseBaseEnergy => ElectronicSupportBaseEnergy(Design.Signal.manaExercise.energy);

        private DevelopmentSkillStatus ReadManaExercise()
        {
            var action = DevelopmentAction.ManaExercise;
            if (Progression.SkillRank(GrowthSkill.E) == 0) return new(action, SkillResult.Locked);
            var block = Health <= 0 || PracticeInactive || DevelopmentActionLocked || Inventory.IsUsing ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced : ManaExerciseCooldown > 0 ? SkillResult.Cooldown :
                Energy < QuoteDevelopmentSupport(ManaExerciseBaseEnergy).Cost ? SkillResult.Energy : SkillResult.None;
            return new(action, block, ManaExerciseCooldown);
        }

        internal void CompleteManaExercise()
        {
            SpendDevelopmentSupport(ManaExerciseBaseEnergy);
            manaExerciseReadyAt = clock + Design.Signal.manaExercise.cooldown * SupportCooldownFactor;
            Inventory.CancelAutomaticRecovery();
        }

        private bool RestoreManaExerciseCooldown(double remaining)
        {
            if (!CheckpointNumber.Time(remaining) || (remaining > 0 && (Design?.Signal?.manaExercise is not { } rules ||
                Progression.SkillRank(GrowthSkill.E) == 0 || remaining > rules.cooldown))) return false;
            manaExerciseReadyAt = clock + remaining;
            return true;
        }
    }

    public sealed partial class UnitCommand
    {
        internal bool BeginDevelopmentManaPracticeMarker(string profile)
        {
            var member = DevelopmentSkillMember;
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || member?.Design?.Signal?.manaExercise == null ||
                !DevelopmentBioMarker.IsManaPracticeProfile(profile)) return false;
            ClearDevelopmentPointAim();
            bioMarkerAim = (member, 1, false, false, profile);
            return true;
        }

        internal SkillResult UseDevelopmentManaExercise()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || DevelopmentSkillMember is not { } member ||
                selection.Selected[0].HasExtracted) return SkillResult.Blocked;
            var status = member.ReadSkill(GrowthSkill.E);
            if (status.Action != DevelopmentAction.ManaExercise) return SkillResult.Unsupported;
            if (status.Block != SkillResult.None) return status.Block;

            var origin = MapRoute.Flat(selection.Selected[0].transform.position);
            var rules = member.Design.Signal.manaExercise;
            int amount = rules.drain[member.Progression.SkillRank(GrowthSkill.E) - 1];
            bool changed = false;
            foreach (var marker in DevelopmentBioMarkers)
            {
                if (marker.ManaProfile == null || (MapRoute.Flat(marker.Point) - origin).sqrMagnitude > rules.radius * rules.radius)
                    continue;
                changed |= marker.TryReducePracticeMana(amount);
            }
            if (!changed) return SkillResult.NoBenefit;

            ClearDevelopmentPointAim();
            member.CompleteManaExercise();
            return SkillResult.Applied;
        }
    }
}
