using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal MapEvacuation Evacuation { get; private set; }
        internal bool MatchEnded => Evacuation?.Result != null;
        private TraitProfile settlementProfile;
        private bool isolatedSettlement, productionTimeline;
        internal bool AllowsIsolatedRoleFixtures => CoreMatch && (IsolatedRoleRoster || (Application.isEditor && isolatedSettlement));
        private string runId;
        internal string RunId => runId;
        internal bool IsProductionSurvival => productionTimeline;
        internal SurvivalMatchRecord CompletedSurvival { get; private set; }
        internal SurvivalSettlement Settlement { get; private set; }
        internal MatchStatistics Statistics { get; private set; }
        internal double StatisticsTime => Evacuation?.Elapsed ?? 0;

        internal string ReadRetryRoster(string teamName)
        {
            var members = new List<SquadFormation.Member>(squad.Count);
            var plans = new List<GrowthPlan>(squad.Count);
            SquadFormation.Member leader = null;
            foreach (var unit in squad)
            {
                members.Add(unit.DeploymentMember);
                plans.Add(unit.AutoGrowth?.Plan);
                if (unit.IsLeader) leader = unit.DeploymentMember;
            }
            return SquadGrowthPreset.Encode(teamName, members, leader, plans);
        }

        private void ConfigureSurvivalSettlement(TraitProfile profile, bool isolated, string restoredRunId = null)
        {
            runId = restoredRunId ?? System.Guid.NewGuid().ToString("N");
            Statistics = new MatchStatistics(squad);
            isolatedSettlement = isolated && profile is { IsRegularProfile: false };
            if (isolatedSettlement || TraitProfile.RegularProfileAllowed) settlementProfile = profile;
        }

        internal void StartMapEvacuation(Map01Layout map, MapEvacuationSettings settings = null)
        {
            var timeline = settings ?? map.evacuation;
            productionTimeline = settings == null;
            var chosen = SelectMapRescue(map, matchSeed);
            Evacuation = new MapEvacuation(timeline, chosen.Point, chosen.Id);
        }

        internal static (string Id, Vector3? Point) SelectMapRescue(Map01Layout map, int seed)
        {
            var candidates = new List<(string Id, Vector3 Point)>();
            var unique = new HashSet<Vector3>();
            for (int i = 0; i < map.rescueCandidates.Length; i++)
            {
                var candidate = map.rescueCandidates[i];
                if (map.Bounds.Contains(candidate) && MapRoute.TryGround(candidate, out var point) &&
                    unique.Add(point) && MapRoute.TryMeasure(MapRoute.Flat(map.formationStart), candidate, out _, out _))
                    candidates.Add((Map01Layout.RescueId(i), point));
            }

            if (candidates.Count == 0) return (null, null);
            var random = new System.Random(seed ^ RescueSeedSalt);
            var chosen = candidates[random.Next(candidates.Count)];
            return (chosen.Id, chosen.Point);
        }

        internal SkillResult BoardRescue(SquadUnit unit)
        {
            if (Time.timeScale <= 0 || Evacuation?.CanBoard != true || unit == null || unit.HasExtracted ||
                (!squad.Contains(unit) && unit != TemporaryRescueMember) ||
                unit.Navigation.OccupiedStation?.Kind == InstallationKind.TrainingTankSupport ||
                !unit.TryGetComponent<Combatant>(out var actor) || !actor.CanUseSkill)
                return SkillResult.Blocked;
            AnnounceRescueArrival();
            Vector3 boat = Evacuation.VisibleSite.Value;
            if (!ExtractionProgress.IsInside(unit.transform.position, boat, Evacuation.BoardingRadius) ||
                !CanReachSupport(unit.Navigation, boat)) return SkillResult.Moving;

            actor.SetOrder(Order.Stop);
            Statistics?.EndLife(unit, StatisticsTime);
            unit.HasExtracted = true;
            unit.gameObject.SetActive(false);
            ResolveMapEvacuation();
            return SkillResult.Applied;
        }

        private bool WaitingForTemporaryRescue => Evacuation?.CanBoard == true &&
            TemporaryRescueMember is { HasExtracted: false } rescued &&
            rescued.TryGetComponent<Combatant>(out var actor) && actor.Alive &&
            squad.Exists(unit => unit.HasExtracted);

        internal bool WaitingOnlyForTemporaryRescue => WaitingForTemporaryRescue && !HasLivingUnboardedOriginal();

        private bool HasLivingUnboardedOriginal()
        {
            for (int index = 0; index < squad.Count; index++)
                if (squadCombatants[index].CurrentHealth > 0 && !squad[index].HasExtracted) return true;
            return false;
        }

        internal void ResolveMapEvacuation()
        {
            var evacuation = Evacuation;
            if (evacuation == null || MatchEnded) return;
            // Keep the boarding window open for a living rescue member once an initial member has boarded.
            bool hasLivingUnboarded = HasLivingUnboardedOriginal() || WaitingForTemporaryRescue;
            var rescued = TemporaryRescueMember;
            var rescueActor = rescued == null ? null : rescued.GetComponent<Combatant>();
            if (hasLivingUnboarded && !evacuation.DeadlineReached) return;

            var roster = new List<EvacuationMemberResult>(squad.Count);
            for (int i = 0; i < squad.Count; i++)
                roster.Add(BuildEvacuationMember(squad[i], squadCombatants[i], i + 1));
            EvacuationMemberResult? rescueResult = rescueActor == null ? null :
                BuildEvacuationMember(rescued, rescueActor, squad.Count + 1);
            if (!evacuation.TryFinish(hasLivingUnboarded, roster, rescueResult)) return;
            if (runId != null)
            {
                CompletedSurvival = SurvivalMatchRecord.From(runId, Difficulty, evacuation.Result, SurvivalWaves, Roaming, evacuation.CloseSeconds);
                CompletedSurvival.balanceVersion = balanceVersion;
                CompletedSurvival.RecordObjectives(SideObjectives);
                CompletedSurvival.detailedStatistics = Statistics?.Freeze(evacuation.Result.Elapsed);
                if (isolatedSettlement || (productionTimeline && SurvivalWaves != null))
                    Settlement = settlementProfile?.Settle(CompletedSurvival);
                if (productionTimeline && GetComponent<UnitCommand>()?.PlayerSaves is { } saves)
                    saves.MarkClosed(runId);
            }
            SurvivalWaves?.Stop();
            Roaming?.Stop();
            Weather?.EndMatch();
            HideRegionalWeather();
            foreach (var actor in Actors)
                if (actor != null && actor.Alive) actor.SetOrder(Order.Stop);
        }

        private static EvacuationMemberResult BuildEvacuationMember(SquadUnit unit, Combatant actor, int fallbackId)
        {
            var member = unit.DeploymentMember;
            var state = unit.HasExtracted ? EvacuationMemberState.Extracted :
                actor.CurrentHealth <= 0 ? EvacuationMemberState.Dead : EvacuationMemberState.Missing;
            var progression = unit.Progression;
            return new EvacuationMemberResult(member?.Id ?? fallbackId, member?.RoleId ?? MatchCoreRules.DefaultRoleId,
                member?.RoleLabel ?? unit.name, state, progression.Level, progression.Experience, progression.PostCapExperience,
                unit.name, unit.UnitId, unit.IsLeader);
        }
    }
}
