using System;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct DaylightSchedule
    {
        public float sunriseStartHour, sunriseEndHour, sunsetStartHour, sunsetEndHour;

        internal static DaylightSchedule Default => new()
        {
            sunriseStartHour = 5, sunriseEndHour = 7, sunsetStartHour = 17, sunsetEndHour = 19
        };

        internal bool IsMissing => sunriseStartHour == 0 && sunriseEndHour == 0 && sunsetStartHour == 0 && sunsetEndHour == 0;
        internal bool Valid => sunriseStartHour >= 0 && sunriseStartHour < sunriseEndHour &&
            sunriseEndHour <= sunsetStartHour && sunsetStartHour < sunsetEndHour && sunsetEndHour <= 24;
        internal DaylightSchedule WithDefault() => IsMissing ? Default : this;
    }

    [Serializable]
    internal struct WorldTimeState
    {
        internal const int LegacyVersion = 1, CurrentVersion = 2;
        internal const double LegacyDaySeconds = 180, LegacyCycleSeconds = 600;
        public int version;
        [System.Runtime.Serialization.OptionalField] public int dayLengthSeconds;
        [System.Runtime.Serialization.OptionalField] public DaylightSchedule daylightSchedule;
        [System.Runtime.Serialization.OptionalField] public ExplorationVisionTuning explorationVision;
        internal int DayLengthSeconds => dayLengthSeconds == 0 ? WorldClock.CycleSeconds : dayLengthSeconds;
        public double cycleSeconds;
        public bool permanentNight;

        // Older diagnostics supply offsets from the start of the legacy daytime.
        internal WorldTimeState(double legacyCycleSeconds, bool permanentNight = false)
        {
            version = LegacyVersion;
            dayLengthSeconds = 0;
            daylightSchedule = default;
            explorationVision = default;
            cycleSeconds = legacyCycleSeconds;
            this.permanentNight = permanentNight;
        }

        internal static WorldTimeState At(double cycleSeconds, bool permanentNight = false,
            int dayLengthSeconds = WorldClock.CycleSeconds, DaylightSchedule daylightSchedule = default,
            ExplorationVisionTuning explorationVision = default) =>
            new()
            {
                version = CurrentVersion, cycleSeconds = cycleSeconds, permanentNight = permanentNight,
                dayLengthSeconds = dayLengthSeconds == WorldClock.CycleSeconds ? 0 : dayLengthSeconds,
                daylightSchedule = daylightSchedule, explorationVision = explorationVision
            };

        internal bool SupportedVersion => version is LegacyVersion or CurrentVersion;
        internal bool ValidOffset => double.IsFinite(cycleSeconds) && cycleSeconds >= 0 && dayLengthSeconds >= 0 &&
            (version == LegacyVersion
                ? dayLengthSeconds == 0 && daylightSchedule.IsMissing && explorationVision.IsMissing && cycleSeconds < LegacyCycleSeconds
                : (daylightSchedule.IsMissing || daylightSchedule.Valid) &&
                    (explorationVision.IsMissing || explorationVision.Valid) && cycleSeconds < DayLengthSeconds);
    }

    internal sealed class WorldClock
    {
        internal const int CycleSeconds = 900;
        internal const int MinutesPerDay = 24 * 60;
        private WorldTimeState state;

        internal WorldClock(Random random, bool permanentNight = false, int dayLengthSeconds = CycleSeconds,
            DaylightSchedule daylightSchedule = default, ExplorationVisionTuning explorationVision = default)
        {
            if (dayLengthSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(dayLengthSeconds));
            var schedule = daylightSchedule.WithDefault();
            if (!schedule.Valid) throw new ArgumentException("Invalid daylight transition hours.", nameof(daylightSchedule));
            if (!explorationVision.IsMissing && !explorationVision.Valid)
                throw new ArgumentException("Invalid terrain exploration ranges.", nameof(explorationVision));
            state = WorldTimeState.At(random.NextDouble() * dayLengthSeconds, permanentNight, dayLengthSeconds,
                schedule, explorationVision);
        }

        internal static double AtHour(double hour) => hour * (CycleSeconds / 24d);
        internal int DayLengthSeconds => state.DayLengthSeconds;
        internal double SecondsAtHour(double hour) => hour * (DayLengthSeconds / 24d);
        internal WorldClock PreviewCopy() => (WorldClock)MemberwiseClone();
        internal WorldTimeState Snapshot => state;
        internal int MinuteOfDay
        {
            get
            {
                int minute = (int)(state.cycleSeconds * MinutesPerDay / DayLengthSeconds);
                // Verify the minute against the actual boundary after floating-point rounding.
                if (state.cycleSeconds < SecondsAtMinute(minute)) return minute - 1;
                if (minute < MinutesPerDay - 1 && state.cycleSeconds >= SecondsAtMinute(minute + 1)) return minute + 1;
                return minute;
            }
        }

        internal bool IsNight => state.permanentNight ||
            state.cycleSeconds < SecondsAtMinute(6 * 60) || state.cycleSeconds >= SecondsAtMinute(18 * 60);

        private double SecondsAtMinute(int minute) => (double)DayLengthSeconds * minute / MinutesPerDay;

        internal float Daylight
        {
            get
            {
                var schedule = state.daylightSchedule;
                double sunriseStart = SecondsAtHour(schedule.sunriseStartHour);
                double sunriseEnd = SecondsAtHour(schedule.sunriseEndHour);
                double sunsetStart = SecondsAtHour(schedule.sunsetStartHour);
                double sunsetEnd = SecondsAtHour(schedule.sunsetEndHour);
                if (state.permanentNight || state.cycleSeconds < sunriseStart || state.cycleSeconds >= sunsetEnd) return 0;
                if (state.cycleSeconds < sunriseEnd)
                    return SmoothTransition(state.cycleSeconds - sunriseStart, sunriseEnd - sunriseStart);
                if (state.cycleSeconds < sunsetStart) return 1;
                return SmoothTransition(sunsetEnd - state.cycleSeconds, sunsetEnd - sunsetStart);
            }
        }

        private static float SmoothTransition(double seconds, double duration)
        {
            double t = seconds / duration;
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
            saved.daylightSchedule = saved.daylightSchedule.WithDefault();
            if (saved.explorationVision.IsMissing && !state.explorationVision.IsMissing)
                saved.explorationVision = ExplorationVisionTuning.Default;
            state = saved;
            return true;
        }

        internal void Advance(double simulationSeconds)
        {
            if (double.IsFinite(simulationSeconds) && simulationSeconds > 0)
                state.cycleSeconds = (state.cycleSeconds + simulationSeconds % DayLengthSeconds) % DayLengthSeconds;
        }
    }
}
