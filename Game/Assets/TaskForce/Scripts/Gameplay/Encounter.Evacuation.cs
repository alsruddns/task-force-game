using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal MapEvacuation Evacuation { get; private set; }
        internal bool MatchEnded => Evacuation?.Result != null;

        internal void StartMapEvacuation(Map01Layout map, MapEvacuationSettings settings = null)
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

            if (candidates.Count == 0)
            {
                Evacuation = new MapEvacuation(settings ?? map.evacuation, null, null);
                return;
            }

            var random = new System.Random(matchSeed ^ 0x2c71aa2);
            var chosen = candidates[random.Next(candidates.Count)];
            Evacuation = new MapEvacuation(settings ?? map.evacuation, chosen.Point, chosen.Id);
        }

        internal SkillResult BoardRescue(SquadUnit unit)
        {
            if (Time.timeScale <= 0 || Evacuation?.CanBoard != true || unit == null || unit.HasExtracted ||
                !squad.Contains(unit) || !unit.TryGetComponent<Combatant>(out var actor) || !actor.CanUseSkill)
                return SkillResult.Blocked;
            Vector3 boat = Evacuation.VisibleSite.Value;
            if (!ExtractionProgress.IsInside(unit.transform.position, boat, Evacuation.BoardingRadius) ||
                !CanReachSupport(unit.Navigation, boat)) return SkillResult.Moving;

            actor.SetOrder(Order.Stop);
            unit.HasExtracted = true;
            unit.gameObject.SetActive(false);
            ResolveMapEvacuation();
            return SkillResult.Applied;
        }

        internal void ResolveMapEvacuation()
        {
            var evacuation = Evacuation;
            if (evacuation == null || MatchEnded) return;
            bool hasLivingUnboarded = false;
            foreach (var actor in squadCombatants)
                if (actor.CurrentHealth > 0 && actor.GetComponent<SquadUnit>().HasExtracted == false)
                {
                    hasLivingUnboarded = true;
                    break;
                }
            if (hasLivingUnboarded && !evacuation.DeadlineReached) return;

            var roster = new List<EvacuationMemberResult>(squad.Count);
            for (int i = 0; i < squad.Count; i++)
            {
                var unit = squad[i];
                var member = unit.DeploymentMember;
                var actor = squadCombatants[i];
                var state = unit.HasExtracted ? EvacuationMemberState.Extracted :
                    actor.CurrentHealth <= 0 ? EvacuationMemberState.Dead : EvacuationMemberState.Missing;
                var progression = unit.Progression;
                roster.Add(new EvacuationMemberResult(member?.Id ?? i + 1, member?.RoleId ?? MatchCoreRules.DefaultRoleId,
                    member?.RoleLabel ?? unit.name, state, progression.Level, progression.Experience, progression.PostCapExperience));
            }
            if (!evacuation.TryFinish(hasLivingUnboarded, roster)) return;
            SurvivalWaves?.Stop();
            Roaming?.Stop();
            Weather?.EndMatch();
            HideRegionalWeather();
            foreach (var actor in Actors)
                if (actor != null && actor.Alive) actor.SetOrder(Order.Stop);
        }
    }
}
