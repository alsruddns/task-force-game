using System;

namespace TaskForce.Rts
{
    // A dedicated, neutral QA target, separate from regular map units and encounters.
    internal sealed class DevelopmentBurnExercise
    {
        internal const double TargetMaximumHealth = 2000;
        private DevelopmentBurnTicker ticker = new();
        internal double Health { get; private set; } = TargetMaximumHealth;
        internal (int Stacks, int PerSecond, double Remaining) Status => ticker.Status;

        internal bool Attach(DevelopmentRosterMember source) => Health > 0 && ticker.Attach(source, 1);

        internal void Advance(double seconds) =>
            Health = ticker.Advance(seconds, Health);

        internal DevelopmentBurnExerciseCheckpoint Capture() => new()
        {
            Health = Health, Status = ticker.Capture(out var tickRemaining), TickRemaining = tickRemaining
        };

        internal static DevelopmentBurnExercise Restore(DevelopmentBurnExerciseCheckpoint saved)
        {
            if (saved == null || !CheckpointNumber.Time(saved.Health) || saved.Health > TargetMaximumHealth) return null;
            var state = DevelopmentBurnTicker.Restore(saved.Status, saved.TickRemaining, saved.Health);
            return state == null ? null : new DevelopmentBurnExercise { Health = saved.Health, ticker = state };
        }
    }

    internal sealed class DevelopmentBurnTicker
    {
        private DevelopmentBurn burn = new();
        private double clock, nextTick;
        internal (int Stacks, int PerSecond, double Remaining) Status => burn.Read(clock);

        internal bool Attach(DevelopmentRosterMember source, int stacks)
        {
            bool alreadyActive = Status.Stacks > 0;
            if (source?.ApplyBurnExercise(burn, clock, stacks) != true) return false;
            if (!alreadyActive) nextTick = clock + 1;
            return true;
        }

        internal double Advance(double seconds, double health)
        {
            if (!double.IsFinite(seconds) || seconds <= 0) return health;
            var status = Status;
            double end = clock + seconds;
            if (status.Stacks > 0)
            {
                double lastTick = Math.Min(end, clock + status.Remaining);
                while (health > 0 && nextTick <= lastTick)
                {
                    health = DevelopmentExerciseHealth.AfterLoss(health, status.PerSecond);
                    nextTick++;
                }
            }
            clock = end;
            if (health <= 0 || Status.Stacks == 0)
            {
                burn = new DevelopmentBurn();
                nextTick = 0;
            }
            return health;
        }

        internal DevelopmentBurnCheckpoint Capture(out double tickRemaining)
        {
            tickRemaining = CheckpointNumber.Remaining(nextTick, clock);
            return burn.Capture(clock);
        }

        internal static DevelopmentBurnTicker Restore(DevelopmentBurnCheckpoint saved, double tickRemaining, double health)
        {
            if (!CheckpointNumber.Time(tickRemaining) || tickRemaining > 1) return null;
            var state = DevelopmentBurn.Restore(saved, 0);
            if (state == null) return null;
            bool active = state.Read(0).Stacks > 0;
            if (active != (tickRemaining > 0) || (active && health <= 0)) return null;
            return new DevelopmentBurnTicker { nextTick = tickRemaining, burn = state };
        }

        internal DevelopmentBurnTicker Copy(double health) =>
            Restore(Capture(out double tickRemaining), tickRemaining, health);
    }

    internal sealed class DevelopmentBurnExerciseCheckpoint
    {
        internal double Health, TickRemaining;
        internal DevelopmentBurnCheckpoint Status;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal bool ApplyBurnExercise(DevelopmentBurn effect, double statusClock, int stacks) =>
            Member.RoleId == "pyro-specialist" && vitals?.ApplyBurnState(effect, clock, statusClock, stacks) == true;
    }
}
