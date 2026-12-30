using System;

namespace TaskForce.Rts
{
    // A dedicated, neutral QA target. It is never part of the map's unit selection or encounter.
    internal sealed class DevelopmentBurnExercise
    {
        internal const double TargetMaximumHealth = 2000;
        private DevelopmentBurn burn = new();
        private double clock;
        private double nextTick;
        internal double Health { get; private set; } = TargetMaximumHealth;
        internal (int Stacks, int PerSecond, double Remaining) Status => burn.Read(clock);

        internal bool Attach(DevelopmentRosterMember source)
        {
            bool alreadyActive = Status.Stacks > 0;
            if (Health <= 0 || source?.ApplyBurnExercise(burn, clock) != true) return false;
            if (!alreadyActive) nextTick = clock + 1;
            return true;
        }

        internal void Advance(double seconds)
        {
            if (!double.IsFinite(seconds) || seconds <= 0) return;
            var status = burn.Read(clock);
            double end = clock + seconds;
            if (status.Stacks > 0)
            {
                double lastTick = Math.Min(end, clock + status.Remaining);
                while (Health > 0 && nextTick <= lastTick)
                {
                    Health -= CombatDamage.Route(DamageKind.DirectHealth, status.ValuePerSecond, 0, Health).HealthLoss;
                    nextTick++;
                }
            }
            clock = end;
            if (Health <= 0 || Status.Stacks == 0)
            {
                burn = new DevelopmentBurn();
                nextTick = 0;
            }
        }

        internal DevelopmentBurnExerciseCheckpoint Capture() => new()
        {
            Health = Health, Status = burn.Capture(clock),
            TickRemaining = CheckpointNumber.Remaining(nextTick, clock)
        };

        internal static DevelopmentBurnExercise Restore(DevelopmentBurnExerciseCheckpoint saved)
        {
            if (saved == null || !CheckpointNumber.Time(saved.Health) || saved.Health > TargetMaximumHealth ||
                !CheckpointNumber.Time(saved.TickRemaining) || saved.TickRemaining > 1) return null;
            var state = DevelopmentBurn.Restore(saved.Status, 0);
            if (state == null) return null;
            bool active = state.Read(0).Stacks > 0;
            if (active != (saved.TickRemaining > 0) || (active && saved.Health <= 0)) return null;
            return new DevelopmentBurnExercise { Health = saved.Health, nextTick = saved.TickRemaining, burn = state };
        }
    }

    internal sealed class DevelopmentBurnExerciseCheckpoint
    {
        internal double Health, TickRemaining;
        internal DevelopmentBurnCheckpoint Status;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal bool ApplyBurnExercise(DevelopmentBurn effect, double statusClock) =>
            Member.RoleId == "pyro-specialist" && vitals?.ApplyBurnState(effect, clock, statusClock) == true;
    }
}
