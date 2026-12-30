using System;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct WorldTimeState
    {
        internal const int LegacyVersion = 1, CurrentVersion = 2;
        internal const double LegacyDaySeconds = 180, LegacyCycleSeconds = 600;
        public int version;
        public double cycleSeconds;
        public bool permanentNight;

        // Older diagnostics supply offsets from the start of the legacy daytime.
        internal WorldTimeState(double legacyCycleSeconds, bool permanentNight = false)
        {
            version = LegacyVersion;
            cycleSeconds = legacyCycleSeconds;
            this.permanentNight = permanentNight;
        }

        internal static WorldTimeState At(double cycleSeconds, bool permanentNight = false) =>
            new() { version = CurrentVersion, cycleSeconds = cycleSeconds, permanentNight = permanentNight };

        internal bool SupportedVersion => version is LegacyVersion or CurrentVersion;
        internal bool ValidOffset => double.IsFinite(cycleSeconds) && cycleSeconds >= 0 &&
            cycleSeconds < (version == LegacyVersion ? LegacyCycleSeconds : WorldClock.CycleSeconds);
    }

    internal sealed class WorldClock
    {
        internal const double CycleSeconds = 900;
        internal const int MinutesPerDay = 24 * 60;
        private WorldTimeState state;

        internal WorldClock(Random random, bool permanentNight = false)
        {
            state = WorldTimeState.At(random.NextDouble() * CycleSeconds, permanentNight);
        }

        internal static double AtHour(double hour) => hour * (CycleSeconds / 24);
        internal WorldClock PreviewCopy() => (WorldClock)MemberwiseClone();
        internal WorldTimeState Snapshot => state;
        internal int MinuteOfDay => Math.Min(MinutesPerDay - 1, (int)(state.cycleSeconds / (CycleSeconds / MinutesPerDay)));
        internal bool IsNight => state.permanentNight || state.cycleSeconds < AtHour(6) || state.cycleSeconds >= AtHour(18);

        internal float Daylight
        {
            get
            {
                if (state.permanentNight || state.cycleSeconds < AtHour(5) || state.cycleSeconds >= AtHour(19)) return 0;
                if (state.cycleSeconds < AtHour(7)) return SmoothTransition(state.cycleSeconds - AtHour(5));
                if (state.cycleSeconds < AtHour(17)) return 1;
                return SmoothTransition(AtHour(19) - state.cycleSeconds);
            }
        }

        private static float SmoothTransition(double seconds)
        {
            double t = seconds / AtHour(2);
            return (float)(t * t * (3 - 2 * t));
        }

        internal bool TryRestore(WorldTimeState saved)
        {
            if (!saved.SupportedVersion || !saved.ValidOffset) return false;
            if (saved.version == WorldTimeState.LegacyVersion)
            {
                double offset = saved.cycleSeconds;
                bool day = offset < WorldTimeState.LegacyDaySeconds;
                double fraction = day ? offset / WorldTimeState.LegacyDaySeconds :
                    (offset - WorldTimeState.LegacyDaySeconds) / (WorldTimeState.LegacyCycleSeconds - WorldTimeState.LegacyDaySeconds);
                double mapped = (AtHour(day ? 6 : 18) + fraction * AtHour(12)) % CycleSeconds;
                double end = AtHour(day ? 18 : 6);
                // Floating-point rounding at the last legacy instant can land on the next phase boundary.
                if (mapped == end)
                    mapped = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(end) - 1);
                saved = WorldTimeState.At(mapped, saved.permanentNight);
            }
            state = saved;
            return true;
        }

        internal void Advance(double simulationSeconds)
        {
            if (double.IsFinite(simulationSeconds) && simulationSeconds > 0)
                state.cycleSeconds = (state.cycleSeconds + simulationSeconds % CycleSeconds) % CycleSeconds;
        }
    }
}
