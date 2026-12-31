using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentSupplyScanCheckpoint
    {
        internal Vector3 Center;
        internal int Rank;
        internal double Remaining, Cooldown;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private Vector3 supplyScanCenter;
        private int supplyScanRank;
        private double supplyScanExpiresAt, supplyScanReadyAt;

        internal double SupplyScanDuration => Design.SupplyScan.DurationAtTrainingRank(Progression.SkillRank(GrowthSkill.Training));

        private double SupplyScanCooldown => CheckpointNumber.Remaining(supplyScanReadyAt, clock);
        private double SupplyScanRemaining => CheckpointNumber.Remaining(supplyScanExpiresAt, clock);

        internal (Vector2 Center, float RadiusSquared)? SupplyScanArea
        {
            get
            {
                if (SupplyScanRemaining <= 0) return null;
                float radius = Design.SupplyScan.radius[supplyScanRank - 1];
                return (MapRoute.Flat(supplyScanCenter), radius * radius);
            }
        }

        private DevelopmentSkillStatus ReadSupplyScan()
        {
            var action = DevelopmentAction.SupplyScan;
            if (Progression.SkillRank(GrowthSkill.E) < 1) return new(action, SkillResult.Locked);
            double remaining = SupplyScanCooldown;
            var block = Health <= 0 || PracticeInactive || DevelopmentActionLocked || Inventory.IsUsing
                ? SkillResult.Blocked : NewSkillsSuppressed ? SkillResult.Silenced :
                remaining > 0 ? SkillResult.Cooldown : Energy < QuoteDevelopmentSupport(Design.SupplyScan.energy).Cost
                    ? SkillResult.Energy : SkillResult.None;
            return new(action, block, remaining, SupplyScanRemaining > 0);
        }

        internal void ApplySupplyScan(Vector3 center)
        {
            var rules = Design.SupplyScan;
            SpendDevelopmentSupport(rules.energy);
            supplyScanCenter = center;
            supplyScanRank = Progression.SkillRank(GrowthSkill.E);
            supplyScanExpiresAt = clock + SupplyScanDuration;
            supplyScanReadyAt = clock + rules.cooldown * SupportCooldownFactor;
            Inventory.CancelAutomaticRecovery();
        }

        private DevelopmentSupplyScanCheckpoint CaptureSupplyScan()
        {
            double remaining = SupplyScanRemaining;
            double cooldown = SupplyScanCooldown;
            if (remaining == 0 && cooldown == 0) return null;
            return new DevelopmentSupplyScanCheckpoint
            {
                Center = remaining > 0 ? supplyScanCenter : default,
                Rank = remaining > 0 ? supplyScanRank : 0,
                Remaining = remaining,
                Cooldown = cooldown
            };
        }

        private bool RestoreSupplyScan(DevelopmentSupplyScanCheckpoint saved, Func<Vector3, bool> validPoint)
        {
            if (saved == null) return true;
            int learned = Progression.SkillRank(GrowthSkill.E);
            if (Design?.SupplyScan is not { } rules || learned < 1 || !CheckpointNumber.Time(saved.Cooldown) ||
                saved.Cooldown > rules.cooldown || !CheckpointNumber.Time(saved.Remaining) || saved.Remaining > SupplyScanDuration ||
                (saved.Remaining > 0 ? saved.Rank < 1 || saved.Rank > learned || !validPoint(saved.Center) : saved.Rank != 0))
                return false;

            supplyScanCenter = saved.Center;
            supplyScanRank = saved.Rank;
            supplyScanExpiresAt = clock + saved.Remaining;
            supplyScanReadyAt = clock + saved.Cooldown;
            return true;
        }
    }

    public sealed partial class UnitCommand
    {
        internal SkillResult UseDevelopmentSupplyScan()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused ||
                DevelopmentSkillMember is not { } member || selection.Selected[0].HasExtracted)
                return SkillResult.Blocked;
            var status = member.ReadSkill(GrowthSkill.E);
            if (status.Action != DevelopmentAction.SupplyScan) return SkillResult.Unsupported;
            if (status.Block != SkillResult.None) return status.Block;
            var center = selection.Selected[0].transform.position;
            if (!DevelopmentPointInMap(center)) return SkillResult.InvalidTarget;

            ClearDevelopmentPointAim();
            member.ApplySupplyScan(center);
            return SkillResult.Applied;
        }

        internal IEnumerable<SupplyCrate> DevelopmentScannedSupplies()
        {
            if (!DevelopmentTrainingActive) yield break;

            List<(Vector2 Center, float RadiusSquared)> areas = null;
            foreach (var unit in trainingUnits)
                if (trainingRoster.StateFor(unit.DeploymentMember)?.SupplyScanArea is { } area)
                    (areas ??= new()).Add(area);
            if (areas == null) yield break;

            foreach (var crates in DevelopmentGroundSupplyLists())
            foreach (var crate in crates)
            {
                if (crate.IsEmpty || !DevelopmentSupplySurfaceDisplayed(crate.Position)) continue;
                var point = MapRoute.Flat(crate.Position);
                foreach (var area in areas)
                {
                    if ((point - area.Center).sqrMagnitude > area.RadiusSquared) continue;
                    yield return crate;
                    break;
                }
            }
        }
    }
}
