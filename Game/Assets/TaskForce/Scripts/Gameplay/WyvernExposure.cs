using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum WyvernExposureState { None, Active, IndoorStatePending, OverlapPending }

    internal readonly struct WyvernExposure
    {
        internal WyvernExposureState State { get; }
        internal int Sources { get; }
        internal bool WeatherOverlap { get; }
        internal double HealthPerSecond => State == WyvernExposureState.Active ? Map01MonsterDesignCatalog.StormWyvernHealthPerSecond : 0;

        private WyvernExposure(WyvernExposureState state, int sources, bool weatherOverlap)
        {
            State = state;
            Sources = sources;
            WeatherOverlap = weatherOverlap;
        }

        internal static WyvernExposure Read(IReadOnlyList<WyvernStormArea> areas, Vector3 point,
            bool ordinarySquadMember, bool? indoors, bool weatherContact)
        {
            if (!ordinarySquadMember || indoors == true || !CheckpointNumber.Vector(point)) return default;
            var sources = new HashSet<Guid>();
            foreach (var area in areas)
                if (area.SourceId != Guid.Empty && area.ContainsHorizontalPoint(point))
                    sources.Add(area.SourceId);

            int count = sources.Count;
            if (count == 0) return default;
            var state = count > 1 || weatherContact ? WyvernExposureState.OverlapPending :
                indoors.HasValue ? WyvernExposureState.Active : WyvernExposureState.IndoorStatePending;
            return new WyvernExposure(state, count, weatherContact);
        }

        internal void Advance(double seconds, Action<double> applyEnvironmentHealth)
        {
            if (State != WyvernExposureState.Active || !double.IsFinite(seconds) || seconds <= 0) return;
            double amount = HealthPerSecond * seconds;
            if (double.IsFinite(amount)) applyEnvironmentHealth(amount);
        }
    }
}
