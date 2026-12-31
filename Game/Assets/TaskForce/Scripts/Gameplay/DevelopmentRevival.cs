using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        private double revivalReadyAt;
        internal bool PracticeInactive { get; private set; }
        internal int? RevivalTarget { get; private set; }
        private double revivalEndsAt;
        private int revivalRank;
        internal bool TryPendingRevival(out SkillRankData rank) => ClassSkills.Resurrection.TryGetRank(revivalRank, out rank);
        internal double RevivalRemaining => CheckpointNumber.Remaining(revivalEndsAt, clock);
        private double RevivalCooldown => CheckpointNumber.Remaining(revivalReadyAt, clock);

        internal bool MarkInactiveForPractice()
        {
            if (Health <= 0 || (!CanExerciseRecovery && !HasLegacySupportResources)) return false;
            CancelDevelopmentItem();
            CancelRevival();
            CancelRadioPreparation();
            logistics?.CancelSupply();
            developmentInjuries.Clear();
            ClearReceivedMedicEffects();
            ClearShieldCapacityExercise();
            developmentActionLockUntil = mobilityUntil = healthUntil = 0;
            medicalWindow = default;
            vitals?.ClearRevivalEffects();
            support?.ClearRevivalEffects();
            developmentTraits?.ClearLastStandBuff();
            RestoreDevelopmentHealth(-Health);
            SetHealthEnhancement(0);
            RestoreDevelopmentEnergy(-Energy);
            PracticeInactive = true;
            return true;
        }

        internal bool ReviveTrainingMember(int percent)
        {
            if (!PracticeInactive || Health != 0) return false;
            RestoreDevelopmentHealth(MaximumHealth * (percent / 100d));
            armorShield.Reset(armorShield.Maximum);
            armorShield.Reduce(armorShield.Current, clock);
            PracticeInactive = false;
            ApplyNavigationStats();
            return true;
        }

        internal void PrepareRevival(int target, SkillRankData rank)
        {
            RevivalTarget = target;
            revivalRank = Progression.SkillRank(GrowthSkill.R);
            revivalEndsAt = clock + rank.Preparation;
        }

        internal bool CancelRevival()
        {
            if (!RevivalTarget.HasValue) return false;
            RevivalTarget = null;
            revivalRank = 0;
            revivalEndsAt = 0;
            return true;
        }

        internal void CompleteRevival(SkillRankData rank)
        {
            SpendDevelopmentSupport(rank.Energy);
            revivalReadyAt = clock + LegacySupportCooldownDuration(rank);
            CancelRevival();
        }

        private bool RestoreRevival(DevelopmentMemberSnapshot saved)
        {
            if (saved.PracticeInactive && (Health != 0 || Energy != 0 || saved.Moving || saved.Sprint || Inventory.IsUsing ||
                (!CanExerciseRecovery && !HasLegacySupportResources))) return false;
            if (!CheckpointNumber.Time(saved.RevivalCooldown) || !CheckpointNumber.Time(saved.RevivalRemaining) ||
                (!saved.RevivalTarget.HasValue && (saved.RevivalRemaining != 0 || saved.RevivalRank != 0))) return false;
            if (saved.RevivalCooldown > 0 || saved.RevivalTarget.HasValue)
            {
                if (Member.RoleId != ClassSkills.Medic ||
                    !ClassSkills.Resurrection.TryRank(Progression, out _) || saved.RevivalCooldown > MaxRevivalCooldown ||
                    (saved.RevivalTarget.HasValue && (saved.RevivalCooldown > 0 ||
                        saved.RevivalRank > Progression.SkillRank(GrowthSkill.R) ||
                        !ClassSkills.Resurrection.TryGetRank(saved.RevivalRank, out var rank) || saved.RevivalRemaining > rank.Preparation ||
                        saved.PracticeInactive || saved.Moving || saved.Sprint || Inventory.IsUsing || Health <= 0)))
                    return false;
            }
            PracticeInactive = saved.PracticeInactive;
            RevivalTarget = saved.RevivalTarget;
            revivalRank = saved.RevivalRank;
            revivalReadyAt = clock + saved.RevivalCooldown;
            revivalEndsAt = clock + saved.RevivalRemaining;
            return true;
        }

        private static double MaxRevivalCooldown => ClassSkills.Resurrection.TryGetRank(1, out var rank) ? rank.Cooldown : 0;
    }

    public sealed partial class UnitCommand
    {
        internal bool DevelopmentRevivalAiming => DevelopmentSupportAiming &&
            supportAim.Value.Action == DevelopmentAction.Revival;

        internal bool MarkSelectedDevelopmentInactive()
        {
            if (DevelopmentTrainingPaused || DevelopmentSkillMember is not { } state) return false;
            var unit = selection.Selected[0];
            if (!state.MarkInactiveForPractice()) return false;
            state.QueuedMoves.Clear();
            ClearDevelopmentPointAim();
            CancelSelectedDevelopmentItems();
            CancelDevelopmentBoarding(stop: true);
            unit.Navigation.Stop();
            unit.Navigation.CancelSprint();
            unit.gameObject.SetActive(false);
            return true;
        }

        internal SkillResult ConfirmDevelopmentRevival(int targetId)
        {
            if (!DevelopmentRevivalAiming || DevelopmentTrainingPaused) return SkillResult.Blocked;
            var caster = DevelopmentSkillMember;
            var status = caster.ReadSkill(GrowthSkill.R);
            if (status.Block != SkillResult.None) return status.Block;
            if (!ClassSkills.Resurrection.TryRank(caster.Progression, out var rank)) return SkillResult.Locked;
            var target = trainingUnits.Find(unit => unit.DeploymentMember.Id == targetId);
            var casterUnit = selection.Selected[0];
            if (!CanRestoreDevelopmentUnit(casterUnit, target, rank.Range, out _) ||
                trainingUnits.Any(unit => trainingRoster.StateFor(unit.DeploymentMember).RevivalTarget == targetId))
                return SkillResult.InvalidTarget;
            casterUnit.Navigation.Stop();
            casterUnit.Navigation.CancelSprint();
            supportAim = null;
            caster.PrepareRevival(targetId, rank);
            return SkillResult.Preparing;
        }

        private bool CanRestoreDevelopmentUnit(SquadUnit caster, SquadUnit target, float range, out Vector3 spawn)
        {
            spawn = default;
            if (target == null || target.HasExtracted || target.isActiveAndEnabled ||
                !trainingRoster.StateFor(target.DeploymentMember).PracticeInactive) return false;
            Vector3 origin = caster.transform.position, point = target.transform.position;
            return (point - origin).sqrMagnitude <= range * range && SameDevelopmentInventoryFloor(origin, point) &&
                caster.Navigation.CanReachDirectly(point) && target.Navigation.TrySpawnPosition(point, .2f, out spawn) &&
                SameDevelopmentInventoryFloor(point, spawn);
        }

        internal bool CancelSelectedDevelopmentRevival() => DevelopmentSkillMember?.CancelRevival() == true;

        internal void AdvanceDevelopmentRevival()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused) return;
            foreach (var unit in trainingUnits)
            {
                var caster = trainingRoster.StateFor(unit.DeploymentMember);
                if (caster.RevivalTarget is not int targetId) continue;
                var target = trainingUnits.Find(candidate => candidate.DeploymentMember.Id == targetId);
                if (!unit.isActiveAndEnabled || unit.HasExtracted || caster.Health <= 0 || caster.DevelopmentActionLocked ||
                    unit.Navigation.HasDestination || unit.Inventory.IsUsing ||
                    !caster.TryPendingRevival(out var rank) || caster.Energy < caster.QuoteDevelopmentSupport(rank.Energy).Cost ||
                    !CanRestoreDevelopmentUnit(unit, target, rank.Range, out var spawn))
                {
                    caster.CancelRevival();
                    continue;
                }
                if (caster.RevivalRemaining > 0) continue;

                Vector3 oldPoint = target.transform.position;
                target.transform.position = spawn;
                target.gameObject.SetActive(true);
                if (!target.Navigation.IsReady || !trainingRoster.StateFor(target.DeploymentMember).ReviveTrainingMember(rank.RevivalPercent))
                {
                    target.gameObject.SetActive(false);
                    target.transform.position = oldPoint;
                    caster.CancelRevival();
                    continue;
                }
                target.Navigation.ResetStamina();
                target.SetSightFloor(DevelopmentSupplyFloors?.FloorAt(spawn) ?? 1);
                caster.CompleteRevival(rank);
            }
        }
    }
}
