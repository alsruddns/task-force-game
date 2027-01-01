using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class SurvivalObjectiveRules
    {
        internal const string Rescue = "alpha-team-rescue", Research = "research-recovery", Facility = "facility-objective";
        internal const int StartSecond = 300, LastStartSecond = 2100, RequiredForNextMap = 3;
        internal const float ResearchPower = 1.10f;
        internal const int RescueAidLevel = 1, RescueAidHealth = 150, RescueAidEnergy = 30, RescueAidCooldown = 45;
        internal const float RescueAidRange = 1f;
        internal const string RescueRoleId = "temporary-rescued-member", RescueAidSkillId = "rescue-emergency-aid";
        internal static string RescueMemberId(string runId) => $"{runId}:{Rescue}";
        internal static MatchCoreRules.RoleStats RescueMemberStats => new(250, 200, 3f);
        internal static bool IsKnown(string id) => id is Rescue or Research or Facility;
        internal static bool IsPlayable(string id) => id is Rescue or Research;
        internal static bool ValidCompleted(string[] ids) => ids == null ||
            (ids.Length <= RequiredForNextMap && ids.All(IsKnown) && ids.Distinct(StringComparer.Ordinal).Count() == ids.Length);

        internal static int ExperienceFor(string[] ids) => ids == null ? 0 :
            ids.Sum(id => id == Research ? 40 : 30) + (ids.Length == RequiredForNextMap ? 50 : 0);

        internal static string Label(string id) => id == Rescue ? "ObjectiveAlphaRescue" :
            id == Research ? "ObjectiveResearch" : "ObjectiveFacility";
    }

    internal sealed class SurvivalObjectives
    {
        internal sealed class Site
        {
            internal readonly string Id, Region;
            internal readonly Vector3 Point;
            internal readonly int Floor, AvailableAt;
            internal bool Completed { get; private set; }

            internal Site(string id, string region, Vector3 point, int floor, int availableAt)
            {
                Id = id;
                Region = region;
                Point = point;
                Floor = floor;
                AvailableAt = availableAt;
            }

            internal bool Available(double elapsed) => !Completed && elapsed >= AvailableAt;

            internal bool Complete(double elapsed)
            {
                if (!Available(elapsed)) return false;
                Completed = true;
                return true;
            }
        }

        internal IReadOnlyList<Site> Sites { get; }
        internal SurvivalObjectives(IEnumerable<Site> sites) => Sites = sites.ToArray();

        internal bool Completed(string id) => Sites.Any(site => site.Id == id && site.Completed);
        internal string[] Capture() => Sites.Where(site => site.Completed).Select(site => site.Id).ToArray();

        private string reservedRun, reservedMember;

        // The existing checkpoint already preserves the run ID and completed objective IDs.
        internal string PendingRescueMemberId(string runId, bool matchEnded)
        {
            if (matchEnded || string.IsNullOrEmpty(runId)) return null;
            if (runId == reservedRun) return reservedMember;
            if (!Guid.TryParseExact(runId, "N", out var id) || id == Guid.Empty ||
                !Completed(SurvivalObjectiveRules.Rescue)) return null;
            reservedRun = runId;
            return reservedMember = SurvivalObjectiveRules.RescueMemberId(id.ToString("N"));
        }

        internal bool TryRestore(string[] ids, double elapsed)
        {
            if (!SurvivalObjectiveRules.ValidCompleted(ids)) return false;
            if (ids == null) return true;
            foreach (var id in ids)
                if (!Sites.Any(site => site.Id == id && site.AvailableAt <= elapsed)) return false;
            foreach (var site in Sites)
                if (ids.Contains(site.Id, StringComparer.Ordinal)) site.Complete(elapsed);
            return true;
        }

        internal static bool ValidPoint(Map01Layout map, Map01Layout.ObjectivePoint point) =>
            SurvivalObjectiveRules.IsPlayable(point.id) && point.floor >= 1 &&
            map != null && map.TryGetRegion(point.region, out var region) && point.floor <= region.floors &&
            CheckpointNumber.Vector(point.position) && map.Bounds.Contains(MapRoute.Flat(point.position));

        internal static SurvivalObjectives FromMap(Map01Layout map, int seed)
        {
            var placements = new MapSupplyPlacement(map);
            var sites = new List<Site>();
            var random = new System.Random(seed ^ 0x153b210);
            foreach (var group in (map.objectivePoints ?? Array.Empty<Map01Layout.ObjectivePoint>())
                .Where(point => ValidPoint(map, point)).GroupBy(point => point.id).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                var candidates = new List<(Map01Layout.ObjectivePoint Definition, Vector3 Point)>();
                foreach (var point in group)
                    if (placements.TryResolve(point.position, point.floor, out var position) &&
                        !sites.Any(site => site.Point == position) && !candidates.Any(value => value.Point == position))
                        candidates.Add((point, position));
                if (candidates.Count == 0) continue;
                var candidate = candidates[random.Next(candidates.Count)];
                int seconds = random.Next(SurvivalObjectiveRules.StartSecond, SurvivalObjectiveRules.LastStartSecond + 1);
                sites.Add(new Site(candidate.Definition.id, candidate.Definition.region, candidate.Point,
                    candidate.Definition.floor, seconds));
            }
            return new SurvivalObjectives(sites);
        }
    }
}
