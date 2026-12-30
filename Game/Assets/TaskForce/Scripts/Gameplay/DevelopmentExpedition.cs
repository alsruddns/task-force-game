using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal sealed class DevelopmentExpedition
    {
        private readonly HashSet<int> boarded = new(), approaching = new();
        internal MapEvacuation Rescue { get; }
        internal int BoardedCount => boarded.Count;
        internal DevelopmentExpeditionRecord Record { get; private set; }

        private DevelopmentExpedition(MapEvacuation rescue) => Rescue = rescue;

        internal static DevelopmentExpedition Start(Map01Layout map, DevelopmentEnvironment environment)
        {
            var site = Encounter.SelectMapRescue(map, environment.Capture().Seed);
            return site.Point.HasValue ? new DevelopmentExpedition(new MapEvacuation(map.evacuation, site.Point, site.Id)) : null;
        }

        internal bool HasBoarded(int member) => boarded.Contains(member);
        internal bool IsApproaching(int member) => approaching.Contains(member);
        internal void TrackApproach(int member) => approaching.Add(member);
        internal bool CancelApproach(int member) => approaching.Remove(member);

        internal bool Board(int member)
        {
            if (!Rescue.CanBoard || !boarded.Add(member)) return false;
            approaching.Remove(member);
            return true;
        }

        internal void Resolve(DevelopmentRoster roster)
        {
            if (Rescue.Result != null) return;
            if (!Rescue.DeadlineReached && roster.Formation.Members.Any(member =>
                !HasBoarded(member.Id) && roster.StateFor(member).Health > 0)) return;

            var result = roster.Formation.Members.Select(member =>
            {
                var state = roster.StateFor(member);
                var progress = state.Progression;
                var outcome = HasBoarded(member.Id) ? EvacuationMemberState.Extracted :
                    state.Health <= 0 ? EvacuationMemberState.Dead : EvacuationMemberState.Missing;
                return new EvacuationMemberResult(member.Id, member.RoleId, member.RoleLabel, outcome, progress.Level,
                    progress.Experience, progress.PostCapExperience, member.Name, leader: member == roster.Formation.Leader);
            }).ToArray();
            if (!Rescue.TryFinish(false, result)) return;
            approaching.Clear();
            Record = new DevelopmentExpeditionRecord(Rescue.Result, roster);
        }

        internal DevelopmentExpeditionCheckpoint Capture() => new()
        {
            Rescue = Rescue.Snapshot,
            Boarded = boarded.OrderBy(id => id).ToArray(),
            Approaching = approaching.OrderBy(id => id).ToArray()
        };

        internal static DevelopmentExpedition Restore(DevelopmentExpeditionCheckpoint saved, Map01Layout map,
            DevelopmentRoster roster, IReadOnlyList<DevelopmentMemberSnapshot> members)
        {
            if (saved?.Boarded == null || saved.Approaching == null || !CheckpointNumber.Time(saved.Rescue.elapsed) ||
                saved.Rescue.version != MapEvacuationState.CurrentVersion || !saved.Rescue.hasSite ||
                saved.Rescue.elapsed > map.evacuation.closeSeconds) return null;
            var run = Start(map, roster.Environment);
            if (run == null) return null;
            var initial = run.Rescue.Snapshot;
            if (saved.Rescue.siteId != initial.siteId || !CheckpointNumber.Vector(saved.Rescue.site) ||
                (saved.Rescue.site - initial.site).sqrMagnitude > .000001f || saved.Rescue.settings is not { Valid: true } timeline ||
                timeline.revealSeconds != initial.settings.revealSeconds || timeline.arrivalSeconds != initial.settings.arrivalSeconds ||
                timeline.closeSeconds != initial.settings.closeSeconds || timeline.boardingRadius != initial.settings.boardingRadius)
                return null;

            run.Rescue.Advance(saved.Rescue.elapsed);
            if ((saved.Boarded.Length != 0 && saved.Rescue.elapsed < timeline.arrivalSeconds) ||
                (saved.Approaching.Length != 0 && (!run.Rescue.CanBoard || saved.Rescue.ended))) return null;

            foreach (int id in saved.Boarded)
                if (!members.Any(row => row.Id == id && !row.Moving && !row.Sprint) || !run.boarded.Add(id)) return null;
            foreach (int id in saved.Approaching)
                if (run.HasBoarded(id) || !members.Any(row => row.Id == id) || !run.approaching.Add(id)) return null;

            run.Resolve(roster);
            return (run.Rescue.Result != null) == saved.Rescue.ended ? run : null;
        }
    }

    [Serializable]
    internal sealed class DevelopmentExpeditionCheckpoint
    {
        internal MapEvacuationState Rescue;
        internal int[] Boarded, Approaching;
    }
}
