using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class GrowthPlan
    {
        internal const int Levels = MatchGrowthPolicy.MaximumLevel;
        internal const int Skip = 0;

        [SerializeField] private bool enabled;
        [SerializeField] private int[] ap = new int[Levels];
        [SerializeField] private int[] sp = new int[Levels];

        internal bool Enabled { get => enabled; set => enabled = value; }
        internal int Choice(bool skill, int step) => (skill ? sp : ap)[step];
        internal void SetChoice(bool skill, int step, int choice) => (skill ? sp : ap)[step] = choice;

        internal bool IsValid => TrackValid(ap, GrowthInvestment.AttributeCount) &&
            TrackValid(sp, GrowthInvestment.SkillCount);

        private static bool TrackValid(int[] track, int count) =>
            track != null && track.Length == Levels && Array.TrueForAll(track, choice => choice >= Skip && choice <= count);

        internal GrowthPlan Copy() => new()
        {
            enabled = enabled, ap = (int[])ap.Clone(), sp = (int[])sp.Clone()
        };
    }

    internal sealed class AutoGrowth
    {
        private readonly UnitProgression progress;
        private readonly Func<bool, int, InvestmentResult> invest;
        private readonly Func<bool, int, InvestmentResult> check;
        private readonly bool[][] spent = { new bool[GrowthPlan.Levels], new bool[GrowthPlan.Levels] };
        private bool applying;

        internal GrowthPlan Plan { get; }
        internal (int Level, InvestmentResult Reason)? AttributeHold { get; private set; }
        internal (int Level, InvestmentResult Reason)? SkillHold { get; private set; }

        internal AutoGrowth(GrowthPlan source, UnitProgression progress, Func<bool, int, InvestmentResult> invest,
            SquadMemberCheckpoint restored = null)
            : this(source, progress, invest, restored?.spentAp, restored?.spentSp) { }

        internal AutoGrowth(GrowthPlan source, UnitProgression progress, Func<bool, int, InvestmentResult> invest,
            bool[] restoredAp, bool[] restoredSp, Func<bool, int, InvestmentResult> check = null)
        {
            Plan = source?.Copy() ?? new GrowthPlan();
            this.progress = progress;
            this.invest = invest;
            this.check = check ?? CheckInvestment;
            progress.LevelAdvanced += Apply;
            if (restoredAp == null) Apply();
            else
            {
                Array.Copy(restoredAp, spent[0], GrowthPlan.Levels);
                Array.Copy(restoredSp, spent[1], GrowthPlan.Levels);
                if (Plan.Enabled)
                {
                    AttributeHold = ApplyTrack(false, investPoints: false);
                    SkillHold = ApplyTrack(true, investPoints: false);
                }
            }
        }

        internal bool[] CaptureSpent(bool skill) => (bool[])spent[skill ? 1 : 0].Clone();

        internal bool Spent(bool skill, int step) => spent[skill ? 1 : 0][step];

        internal void RecordManual(bool skill, int choice)
        {
            var completed = spent[skill ? 1 : 0];
            for (int step = 0; step < GrowthPlan.Levels && step < progress.Level; step++)
            {
                int scheduled = Plan.Choice(skill, step);
                if (completed[step] || scheduled != choice + 1) continue;
                // A manual point can cover a reached row while an earlier automatic row is held.
                completed[step] = true;
                break;
            }
            Apply();
        }

        internal bool ApplyPreset(GrowthPlan preset)
        {
            if (preset?.IsValid != true) return false;
            Plan.Enabled = preset.Enabled;
            for (int step = 0; step < GrowthPlan.Levels; step++)
            {
                if (!Spent(false, step)) Plan.SetChoice(false, step, preset.Choice(false, step));
                if (!Spent(true, step)) Plan.SetChoice(true, step, preset.Choice(true, step));
            }
            Apply();
            return true;
        }

        internal void Apply()
        {
            if (applying) return;
            applying = true;
            try
            {
                AttributeHold = Plan.Enabled ? ApplyTrack(false) : null;
                SkillHold = Plan.Enabled ? ApplyTrack(true) : null;
            }
            finally { applying = false; }
        }

        private (int, InvestmentResult)? ApplyTrack(bool skill, bool investPoints = true)
        {
            var completed = spent[skill ? 1 : 0];
            for (int step = 0; step < GrowthPlan.Levels && step < progress.Level; step++)
            {
                int choice = Plan.Choice(skill, step);
                if (choice == GrowthPlan.Skip || completed[step]) continue;
                var result = investPoints ? invest(skill, choice - 1) : check(skill, choice - 1);
                if (result != InvestmentResult.Applied) return (step + 1, result);
                if (!investPoints) return null;
                completed[step] = true;
            }
            return null;
        }

        private InvestmentResult CheckInvestment(bool skill, int choice) => skill
            ? progress.CheckSkill((GrowthSkill)choice, progress.SkillRank((GrowthSkill)choice))
            : progress.CheckAttribute((GrowthAttribute)choice, progress.AttributeRank((GrowthAttribute)choice));
    }
}
