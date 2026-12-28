using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal SurvivalObjectives SideObjectives { get; private set; }
        internal float ResearchPowerMultiplier => !MatchEnded && SideObjectives?.Completed(SurvivalObjectiveRules.Research) == true
            ? SurvivalObjectiveRules.ResearchPower : 1;

        internal bool ObjectiveVisible(SurvivalObjectives.Site site) => !MatchEnded &&
            site.Available(StatisticsTime) && (supportFloors == null || site.Floor <= supportFloors.DisplayedFloor) &&
            CanSquadSee(site.Point);

        internal bool CanInteractWithObjective(SquadUnit member, SurvivalObjectives.Site site) =>
            !MatchEnded && Time.timeScale > 0 && site != null && CanHandleInventory(member) &&
            member.GetComponent<Combatant>().CanUseSkill && site.Available(StatisticsTime) &&
            CanReachSupport(member.Navigation, site.Point) &&
            (member.transform.position - site.Point).sqrMagnitude <= equipmentPickupDistance * equipmentPickupDistance;

        internal bool InteractWithObjective(SquadUnit member, SurvivalObjectives.Site site)
        {
            if (SideObjectives == null || !CanInteractWithObjective(member, site)) return false;
            foreach (var configured in SideObjectives.Sites)
                if (ReferenceEquals(configured, site))
                {
                    if (!site.Complete(StatisticsTime)) return false;
                    AnnounceMission(MissionDialogueEvent.ObjectiveComplete);
                    return true;
                }
            return false;
        }

        internal SurvivalObjectives.Site PickObjective(Camera camera, Vector2 pointer)
        {
            if (SideObjectives == null) return null;
            foreach (var site in SideObjectives.Sites)
                if (ObjectiveVisible(site) && RescueMarker.Contains(camera, site.Point, pointer)) return site;
            return null;
        }

        private void DrawSideObjectives(Camera camera)
        {
            if (SideObjectives == null) return;
            foreach (var site in SideObjectives.Sites)
                if (ObjectiveVisible(site))
                    RescueMarker.Draw(camera, site.Point, equipmentPickupDistance, false, SurvivalObjectiveRules.Label(site.Id));
        }
    }
}
