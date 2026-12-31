using System;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentSourceBuffCheckpoint
    {
        internal int Rank;
        internal double Remaining, Cooldown, TimerW, TimerR;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private SupportEffectWindow sourceBuffWindow;
        private int sourceBuffRank;
        private double sourceBuffReadyAt, practiceTimerW, practiceTimerR;

        internal double SourceBuffRemaining => sourceBuffWindow.Remaining(clock);
        internal int SourceBuffPercent => SourceBuffRemaining > 0 ? Design.SourceBuff.values[sourceBuffRank - 1] : 0;
        internal double PracticeTimerW => practiceTimerW;
        internal double PracticeTimerR => practiceTimerR;
        private bool HasPracticeTimers => practiceTimerW > 0 || practiceTimerR > 0;

        private DevelopmentSkillStatus ReadSourceBuff()
        {
            var action = DevelopmentAction.SourceBuff;
            if (Progression.SkillRank(GrowthSkill.E) == 0) return new(action, SkillResult.Locked);
            var rules = Design.SourceBuff;
            double cooldown = CheckpointNumber.Remaining(sourceBuffReadyAt, clock);
            bool active = SourceBuffRemaining > 0;
            var block = Health <= 0 || PracticeInactive || DevelopmentActionLocked || Inventory.IsUsing ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced : cooldown > 0 ? SkillResult.Cooldown :
                active ? SkillResult.Blocked : rules.UsesPracticeTimers && !HasPracticeTimers ? SkillResult.NoBenefit :
                Energy < QuoteDevelopmentSupport(rules.cost).Cost ? SkillResult.Energy : SkillResult.None;
            return new(action, block, cooldown, active);
        }

        internal void StartSourceBuff()
        {
            var rules = Design.SourceBuff;
            SpendDevelopmentSupport(rules.cost);
            sourceBuffRank = Progression.SkillRank(GrowthSkill.E);
            sourceBuffWindow = SupportEffectWindow.Start(clock, rules.duration);
            sourceBuffReadyAt = clock + rules.cooldown * SupportCooldownFactor;
            Inventory.CancelAutomaticRecovery();
        }

        internal bool StartPracticeTimer(GrowthSkill slot)
        {
            if (Design?.SourceBuff is not { UsesPracticeTimers: true } rules) return false;
            if (slot == GrowthSkill.W && practiceTimerW == 0)
            {
                practiceTimerW = rules.practiceW;
                return true;
            }
            if (slot == GrowthSkill.R && practiceTimerR == 0)
            {
                practiceTimerR = rules.practiceR;
                return true;
            }
            return false;
        }

        internal bool ResetPracticeTimers()
        {
            if (!HasPracticeTimers) return false;
            practiceTimerW = 0;
            practiceTimerR = 0;
            return true;
        }

        private void AdvanceSourceBuff(double seconds)
        {
            if (!HasPracticeTimers) return;
            var rules = Design.SourceBuff;
            double extra = sourceBuffRank > 0 ? sourceBuffWindow.RecoveryDuring(clock, clock + seconds,
                rules.duration, rules.values[sourceBuffRank - 1] / 100d) : 0;
            double progress = seconds + extra;
            practiceTimerW = Math.Max(0, practiceTimerW - progress);
            practiceTimerR = Math.Max(0, practiceTimerR - progress);
        }

        private DevelopmentSourceBuffCheckpoint CaptureSourceBuff()
        {
            double remaining = SourceBuffRemaining;
            double cooldown = CheckpointNumber.Remaining(sourceBuffReadyAt, clock);
            if (remaining == 0 && cooldown == 0 && !HasPracticeTimers) return null;
            return new DevelopmentSourceBuffCheckpoint
            {
                Rank = remaining > 0 ? sourceBuffRank : 0, Remaining = remaining, Cooldown = cooldown,
                TimerW = practiceTimerW, TimerR = practiceTimerR
            };
        }

        private bool RestoreSourceBuff(DevelopmentSourceBuffCheckpoint saved)
        {
            if (saved == null) return true;
            if (Design?.SourceBuff is not { } rules || !CheckpointNumber.Time(saved.Remaining) || saved.Remaining > rules.duration ||
                !CheckpointNumber.Time(saved.Cooldown) || saved.Cooldown > rules.cooldown ||
                !CheckpointNumber.Time(saved.TimerW) || saved.TimerW > rules.practiceW ||
                !CheckpointNumber.Time(saved.TimerR) || saved.TimerR > rules.practiceR) return false;

            int learned = Progression.SkillRank(GrowthSkill.E);
            if ((saved.Remaining > 0 ? saved.Rank < 1 || saved.Rank > learned : saved.Rank != 0) ||
                (saved.Cooldown > 0 && learned == 0)) return false;
            sourceBuffRank = saved.Rank;
            sourceBuffWindow = SupportEffectWindow.Restore(clock, saved.Remaining);
            sourceBuffReadyAt = clock + saved.Cooldown;
            practiceTimerW = saved.TimerW;
            practiceTimerR = saved.TimerR;
            return true;
        }
    }

    public sealed partial class UnitCommand
    {
        internal SkillResult UseDevelopmentSourceBuff()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || DevelopmentSkillMember is not { } member ||
                selection.Selected[0].HasExtracted) return SkillResult.Blocked;
            var status = member.ReadSkill(GrowthSkill.E);
            if (status.Action != DevelopmentAction.SourceBuff) return SkillResult.Unsupported;
            if (status.Block != SkillResult.None) return status.Block;
            ClearDevelopmentPointAim();
            member.StartSourceBuff();
            return SkillResult.Applied;
        }

        internal bool ChangeDevelopmentPracticeTimers(GrowthSkill? slot)
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || developmentPanel?.InvestmentOpen == true ||
                DevelopmentSkillMember is not { Health: > 0, PracticeInactive: false } member ||
                selection.Selected[0].HasExtracted) return false;
            return slot.HasValue ? member.StartPracticeTimer(slot.Value) : member.ResetPracticeTimers();
        }
    }
}
