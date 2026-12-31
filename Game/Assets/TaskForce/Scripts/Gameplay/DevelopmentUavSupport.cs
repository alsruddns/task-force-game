using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentUavSupportCheckpoint
    {
        internal Guid Id;
        internal Vector3 Center;
        internal int Rank;
        internal double Remaining, Cooldown;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal SquadUnit TrainingSupportUnit { get; set; }
        private FlareVision.RevealArea? uavSurvey;
        private int uavSurveyRank;
        private double uavReadyAt;

        internal double UavSupportDuration
        {
            get
            {
                int rank = Progression.SkillRank(GrowthSkill.Q);
                return Design.UavSupport.duration + (rank > 0 ? Design.UavSupport.qDurationBonus[rank - 1] : 0);
            }
        }

        internal double UavSupportCooldownDuration => (Design.UavSupport.cooldown -
            (Progression.SkillRank(GrowthSkill.Training) >= 4 ? Design.UavSupport.b4CooldownReduction : 0)) * SupportCooldownFactor;

        internal FlareVision.RevealArea? ActiveUavSurvey(double now) =>
            uavSurvey is { } area && now < area.ExpiresAt ? area : null;

        private DevelopmentSkillStatus ReadUavSurvey()
        {
            var action = DevelopmentAction.UavSurvey;
            if (Progression.SkillRank(GrowthSkill.W) == 0) return new(action, SkillResult.Locked);
            double cooldown = CheckpointNumber.Remaining(uavReadyAt, clock);
            bool active = ActiveUavSurvey(clock).HasValue;
            var block = Health <= 0 || PracticeInactive || DevelopmentActionLocked || Inventory.IsUsing ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced : active ? SkillResult.Blocked : cooldown > 0 ? SkillResult.Cooldown :
                Energy < QuoteDevelopmentSupport(Design.UavSupport.cost).Cost ? SkillResult.Energy : SkillResult.None;
            return new(action, block, cooldown, active);
        }

        internal void StartUavSupport(Vector3 center, double now)
        {
            var rules = Design.UavSupport;
            SpendDevelopmentSupport(rules.cost);
            uavSurveyRank = Progression.SkillRank(GrowthSkill.W);
            uavSurvey = new FlareVision.RevealArea(center, rules.radius[uavSurveyRank - 1], now + UavSupportDuration, planar: true);
            Inventory.CancelAutomaticRecovery();
        }

        internal void FinishExpiredUavSupport(double now)
        {
            if (uavSurvey is not { } area || now < area.ExpiresAt) return;
            uavSurvey = null;
            uavSurveyRank = 0;
            uavReadyAt = area.ExpiresAt + UavSupportCooldownDuration;
        }

        private DevelopmentUavSupportCheckpoint CaptureUavSupport(double now)
        {
            var area = ActiveUavSurvey(now);
            double remaining = area.HasValue ? area.Value.ExpiresAt - now : 0;
            double cooldown = CheckpointNumber.Remaining(uavReadyAt, now);
            if (remaining == 0 && cooldown == 0) return null;
            return new DevelopmentUavSupportCheckpoint
            {
                Id = area?.Id ?? Guid.Empty, Center = area?.Center ?? default, Rank = area.HasValue ? uavSurveyRank : 0,
                Remaining = remaining, Cooldown = cooldown
            };
        }

        private bool RestoreUavSupport(DevelopmentUavSupportCheckpoint saved, HashSet<Guid> ids, Func<Vector3, bool> validPoint)
        {
            if (saved == null) return true;
            int learned = Progression.SkillRank(GrowthSkill.W);
            if (Design?.UavSupport is not { } rules || learned == 0 ||
                !CheckpointNumber.Time(saved.Remaining) || saved.Remaining > UavSupportDuration ||
                !CheckpointNumber.Time(saved.Cooldown) || saved.Cooldown > rules.cooldown)
                return false;

            if (saved.Remaining > 0)
            {
                if (saved.Cooldown != 0 || saved.Rank < 1 || saved.Rank > learned ||
                    saved.Id == Guid.Empty || !ids.Add(saved.Id) || !validPoint(saved.Center)) return false;
                uavSurveyRank = saved.Rank;
                uavSurvey = new FlareVision.RevealArea(saved.Center, rules.radius[saved.Rank - 1],
                    saved.Remaining, planar: true, id: saved.Id);
            }
            else if (saved.Rank != 0 || saved.Id != Guid.Empty) return false;
            uavReadyAt = saved.Cooldown;
            return true;
        }
    }

    internal sealed partial class DevelopmentRoster
    {
        internal IEnumerable<FlareVision.RevealArea> ActiveUavSurveys()
        {
            if (!ExpandedRoster) yield break;
            foreach (var state in states.Values)
                if (state.ActiveUavSurvey(Clock) is { } area)
                    yield return area;
        }

        internal bool UavSupportCovers(Vector3 point)
        {
            foreach (var area in ActiveUavSurveys())
                if (area.Covers(point, Clock)) return true;
            return false;
        }

        private void FinishExpiredUavSupport(double now)
        {
            if (!ExpandedRoster) return;
            foreach (var state in states.Values) state.FinishExpiredUavSupport(now);
        }

        private double UavSupportStep(double now, double seconds)
        {
            foreach (var state in states.Values)
                if (state.ActiveUavSurvey(now) is { } area)
                    seconds = Math.Min(seconds, area.ExpiresAt - now);
            return seconds;
        }

        private static bool CanReceiveUavSupport(DevelopmentRosterMember state) =>
            state is { Health: > 0, PracticeInactive: false } &&
            state.TrainingSupportUnit is { isActiveAndEnabled: true, HasExtracted: false };

        internal double UavSupportRecoveryAt(DevelopmentRosterMember recipient, double now)
        {
            if (!ExpandedRoster || !CanReceiveUavSupport(recipient)) return 0;
            double best = 0;
            Vector3 point = recipient.TrainingSupportUnit.transform.position;
            foreach (var source in states.Values)
            {
                if (source == recipient || source.Design?.UavSupport is not { } rules ||
                    !source.ActiveUavSurvey(now).HasValue || source.Progression.SkillRank(GrowthSkill.Training) < 3 ||
                    !CanReceiveUavSupport(source)) continue;
                if ((source.TrainingSupportUnit.transform.position - point).sqrMagnitude <= rules.b3Radius * rules.b3Radius)
                    best = Math.Max(best, rules.b3EnergyRecovery);
            }
            return best;
        }
    }

    public sealed partial class UnitCommand
    {
        internal IEnumerable<FlareVision.RevealArea> DevelopmentUavSurveys() =>
            trainingRoster?.ActiveUavSurveys() ?? Array.Empty<FlareVision.RevealArea>();

        internal double DevelopmentUavRecovery(DevelopmentRosterMember member) =>
            trainingRoster?.UavSupportRecoveryAt(member, trainingRoster.Clock) ?? 0;

        internal SkillResult UseDevelopmentUavSupport()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || DevelopmentSkillMember is not { } member ||
                selection.Selected[0].HasExtracted) return SkillResult.Blocked;
            var status = member.ReadSkill(GrowthSkill.W);
            if (status.Action != DevelopmentAction.UavSurvey) return SkillResult.Unsupported;
            if (status.Block != SkillResult.None) return status.Block;

            var center = selection.Selected[0].transform.position;
            if (!DevelopmentPointInMap(center)) return SkillResult.InvalidTarget;
            ClearDevelopmentPointAim();
            member.StartUavSupport(center, trainingRoster.Clock);
            return SkillResult.Applied;
        }
    }
}
