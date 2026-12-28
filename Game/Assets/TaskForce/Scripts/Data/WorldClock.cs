using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class WorldTimeSettings
    {
        [Min(1)] public int daylightSeconds = 180;
        [Min(1)] public int nighttimeSeconds = 420;
    }

    [Serializable]
    internal struct WorldTimeState
    {
        internal const int CurrentVersion = 1;
        public int version;
        public double cycleSeconds;
        public bool permanentNight;

        internal WorldTimeState(double cycleSeconds, bool permanentNight = false)
        {
            version = CurrentVersion;
            this.cycleSeconds = cycleSeconds;
            this.permanentNight = permanentNight;
        }
    }

    internal sealed class WorldClock
    {
        private readonly double daylightSeconds, duration;
        private WorldTimeState state;

        internal WorldClock(WorldTimeSettings settings, System.Random random, bool permanentNight = false)
        {
            if (settings == null || settings.daylightSeconds <= 0 || settings.nighttimeSeconds <= 0)
                throw new ArgumentException("Invalid world time settings.", nameof(settings));
            daylightSeconds = settings.daylightSeconds;
            duration = daylightSeconds + settings.nighttimeSeconds;
            state = new WorldTimeState(random.NextDouble() * duration, permanentNight);
        }

        internal WorldClock PreviewCopy() => (WorldClock)MemberwiseClone();
        internal WorldTimeState Snapshot => state;
        internal bool IsNight => state.permanentNight || state.cycleSeconds >= daylightSeconds;
        internal double? SecondsToTransition => state.permanentNight ? null : (IsNight ? duration : daylightSeconds) - state.cycleSeconds;

        internal bool TryRestore(WorldTimeState saved)
        {
            if (saved.version != WorldTimeState.CurrentVersion || !double.IsFinite(saved.cycleSeconds) ||
                saved.cycleSeconds < 0 || saved.cycleSeconds >= duration) return false;
            state = saved;
            return true;
        }

        internal void Advance(double simulationSeconds)
        {
            if (double.IsFinite(simulationSeconds) && simulationSeconds > 0)
                state.cycleSeconds = (state.cycleSeconds + simulationSeconds % duration) % duration;
        }
    }
}
