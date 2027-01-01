using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class MapEvacuationSettings
    {
        internal const float DefaultRevealSeconds = 2700, DefaultArrivalSeconds = 3000, DefaultCloseSeconds = 3300;
        [Min(0)] public float revealSeconds = DefaultRevealSeconds;
        [Min(.01f)] public float arrivalSeconds = DefaultArrivalSeconds;
        [Min(.01f)] public float closeSeconds = DefaultCloseSeconds;
        [Min(.01f)] public float boardingRadius = SurvivalSettings.PrototypeBoardingRadius;

        internal bool Valid => float.IsFinite(revealSeconds) && float.IsFinite(arrivalSeconds) &&
            ValidCloseSeconds(closeSeconds) && float.IsFinite(boardingRadius) && revealSeconds >= 0 &&
            revealSeconds < arrivalSeconds && arrivalSeconds < closeSeconds && boardingRadius > 0;

        internal static bool ValidCloseSeconds(float seconds) => float.IsFinite(seconds) && seconds > 0 && seconds <= int.MaxValue;
    }

    internal enum EvacuationPhase { Hidden, Incoming, Boarding, Ended }
    internal enum EvacuationOutcome { All, Partial, Failed }
    internal enum EvacuationMemberState { Extracted, Dead, Missing }

    internal readonly struct EvacuationMemberResult
    {
        internal readonly int MemberId;
        internal readonly long Level;
        internal readonly string RoleId, RoleLabel, Name, UnitId;
        internal readonly bool Leader;
        internal readonly EvacuationMemberState State;
        internal readonly decimal Experience, PostCapExperience;

        internal EvacuationMemberResult(int memberId, string roleId, string roleLabel, EvacuationMemberState state,
            long level, decimal experience, decimal postCapExperience, string name = null, string unitId = null,
            bool leader = false)
        {
            MemberId = memberId;
            RoleId = roleId;
            RoleLabel = roleLabel;
            Name = name;
            UnitId = unitId;
            Leader = leader;
            State = state;
            Level = level;
            Experience = experience;
            PostCapExperience = postCapExperience;
        }
    }

    internal sealed class EvacuationResult
    {
        internal EvacuationOutcome Outcome { get; }
        internal double Elapsed { get; }
        internal IReadOnlyList<EvacuationMemberResult> Members { get; }
        internal int Extracted { get; }
        internal EvacuationMemberResult? TemporaryRescue { get; }
        internal int Dead { get; }
        internal int Missing => Members.Count - Extracted - Dead;

        internal EvacuationResult(double elapsed, IReadOnlyList<EvacuationMemberResult> roster,
            EvacuationMemberResult? temporaryRescue = null)
        {
            Elapsed = elapsed;
            TemporaryRescue = temporaryRescue;
            var members = new EvacuationMemberResult[roster.Count];
            for (int i = 0; i < members.Length; i++)
            {
                var member = roster[i];
                members[i] = member;
                if (member.State == EvacuationMemberState.Extracted) Extracted++;
                if (member.State == EvacuationMemberState.Dead) Dead++;
            }
            Members = Array.AsReadOnly(members);
            Outcome = Extracted == 0 ? EvacuationOutcome.Failed :
                Extracted == members.Length ? EvacuationOutcome.All : EvacuationOutcome.Partial;
        }
    }

    internal sealed class MapEvacuation
    {
        private readonly double reveal, arrival, close;
        private readonly Vector3? site;
        private readonly string siteId;
        internal float BoardingRadius { get; }
        internal float CloseSeconds => (float)close;
        internal double Elapsed { get; private set; }
        internal EvacuationResult Result { get; private set; }

        internal MapEvacuation(MapEvacuationSettings settings, Vector3? site, string siteId)
        {
            if (settings?.Valid != true) throw new ArgumentException("Invalid extraction timeline.");
            reveal = settings.revealSeconds;
            arrival = settings.arrivalSeconds;
            close = settings.closeSeconds;
            BoardingRadius = settings.boardingRadius;
            this.site = site;
            this.siteId = siteId;
        }

        internal MapEvacuationState Snapshot => new()
        {
            version = MapEvacuationState.CurrentVersion, elapsed = Elapsed, ended = Result != null,
            hasSite = site.HasValue, site = site.GetValueOrDefault(), siteId = siteId,
            settings = new MapEvacuationSettings
            {
                revealSeconds = (float)reveal, arrivalSeconds = (float)arrival,
                closeSeconds = (float)close, boardingRadius = BoardingRadius
            }
        };

        internal EvacuationPhase Phase => Result != null ? EvacuationPhase.Ended :
            Elapsed < reveal ? EvacuationPhase.Hidden : Elapsed < arrival ? EvacuationPhase.Incoming : EvacuationPhase.Boarding;
        internal Vector3? VisibleSite => Phase is EvacuationPhase.Incoming or EvacuationPhase.Boarding ? site : null;
        internal string VisibleSiteId => VisibleSite.HasValue ? siteId : null;
        internal bool CanBoard => site.HasValue && Phase == EvacuationPhase.Boarding && !DeadlineReached;
        internal bool DeadlineReached => Elapsed >= close;
        internal double TimeUntilClose => Math.Max(0, close - Elapsed);
        internal double SecondsLeft => Math.Max(0, (Phase switch
        {
            EvacuationPhase.Hidden => reveal,
            EvacuationPhase.Incoming => arrival,
            EvacuationPhase.Boarding => close,
            _ => Elapsed
        }) - Elapsed);

        internal double Advance(double simulationSeconds)
        {
            if (Result != null || !double.IsFinite(simulationSeconds) || simulationSeconds <= 0) return 0;
            double previous = Elapsed;
            Elapsed = Math.Min(close, Elapsed + simulationSeconds);
            return Elapsed - previous;
        }

        internal bool TryFinish(bool hasLivingUnboarded, IReadOnlyList<EvacuationMemberResult> roster,
            EvacuationMemberResult? temporaryRescue = null)
        {
            if (Result != null || (hasLivingUnboarded && !DeadlineReached)) return false;
            Result = new EvacuationResult(Elapsed, roster, temporaryRescue);
            return true;
        }
    }
}
