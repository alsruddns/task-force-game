using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal SurvivalObjectives SideObjectives { get; private set; }
        private SquadUnit rescueMemberSlot;
        internal SquadUnit TemporaryRescueMember { get; private set; }

        private void PrepareRescueMember(UnitSelection selection)
        {
            if (selection.Units.Count == 0) return;
            var template = selection.Units[0];
            rescueMemberSlot = template.CreateDeploymentSlot(SurvivalObjectiveRules.RescueRoleId, template.transform.position);
            rescueMemberSlot.gameObject.SetActive(false);
        }

        private SquadUnit OpenRescueMemberSlot(string unitId, Vector3 point, int floor)
        {
            var unit = rescueMemberSlot;
            if (unit == null || TemporaryRescueMember != null ||
                !unit.Navigation.TrySpawnPosition(point, .35f, out var landing) ||
                (supportFloors != null && supportFloors.FloorAt(landing) != floor)) return null;

            unit.AssignDeploymentId(unitId);
            unit.transform.position = landing;
            unit.SetSightFloor(floor);
            unit.gameObject.SetActive(true);
            if (!unit.Navigation.IsReady)
            {
                unit.gameObject.SetActive(false);
                return null;
            }

            TemporaryRescueMember = unit;
            checkpointSelection.Register(unit);
            return unit;
        }

        private bool JoinRescueMember(SurvivalObjectives.Site site, Vector3 fallback)
        {
            if (TemporaryRescueMember != null) return true;
            string unitId = SurvivalObjectiveRules.RescueMemberId(RunId);
            var unit = OpenRescueMemberSlot(unitId, site.Point, site.Floor) ??
                OpenRescueMemberSlot(unitId, fallback, site.Floor);
            if (unit == null) return false;
            int memberId = 1;
            foreach (var existing in squad)
                memberId = System.Math.Max(memberId, (existing.DeploymentMember?.Id ?? 0) + 1);
            unit.DeploymentMember = new SquadFormation.Member(memberId, SurvivalObjectiveRules.RescueRoleId,
                UiText.Get("RescuedMemberRole"), Rank.Unspecified);
            unit.Inventory = UnitInventory.CreateDevelopmentPack(SurvivalObjectiveRules.RescueRoleId);
            unit.Progression = MatchCoreRules.NewProgression(matchGrowth);
            unit.AutoGrowth = new AutoGrowth(unit.DeploymentMember.Growth, unit.Progression,
                (_, _) => InvestmentResult.Inactive);
            var actor = unit.gameObject.AddComponent<Combatant>();
            actor.Initialize(this, unit.Navigation);
            squadCombatants.Add(actor);
            Actors.Add(actor);
            return true;
        }
        internal string PendingRescueMemberId => SideObjectives?.PendingRescueMemberId(RunId, MatchEnded);
        internal float ResearchPowerMultiplier => !MatchEnded && SideObjectives?.Completed(SurvivalObjectiveRules.Research) == true
            ? SurvivalObjectiveRules.ResearchPower : 1;

        private bool ObjectiveRevealed(SurvivalObjectives.Site site) => !MatchEnded &&
            site != null && site.Available(StatisticsTime) && CanExploreMapPoint(site.Point);

        internal bool ObjectiveVisible(SurvivalObjectives.Site site) => ObjectiveRevealed(site) &&
            (supportFloors == null || supportFloors.IsExplorationFloorDisplayed(site.Point, site.Floor));

        internal bool CanInteractWithObjective(SquadUnit member, SurvivalObjectives.Site site) =>
            !MatchEnded && Time.timeScale > 0 && site != null && CanHandleInventory(member) &&
            member.GetComponent<Combatant>().CanUseSkill && site.Available(StatisticsTime) &&
            (member.transform.position - site.Point).sqrMagnitude <= equipmentPickupDistance * equipmentPickupDistance &&
            CanReachSupport(member.Navigation, site.Point) && ObjectiveRevealed(site);

        internal bool InteractWithObjective(SquadUnit member, SurvivalObjectives.Site site)
        {
            if (SideObjectives == null || !CanInteractWithObjective(member, site)) return false;
            foreach (var configured in SideObjectives.Sites)
                if (ReferenceEquals(configured, site))
                {
                    if (site.Id == SurvivalObjectiveRules.Rescue && !JoinRescueMember(site, member.transform.position))
                        return false;
                    if (!site.Complete(StatisticsTime)) return false;
                    AnnounceMission(MissionDialogueEvent.ObjectiveComplete);
                    return true;
                }
            return false;
        }

        internal float ObjectiveContactRange => equipmentPickupDistance;

        internal SurvivalObjectives.Site ResolveObjectiveOrder(string id, Vector3 point)
        {
            if (SideObjectives == null || MatchEnded) return null;
            foreach (var site in SideObjectives.Sites)
                if (site.Id == id && site.Point == point && site.Available(StatisticsTime)) return site;
            return null;
        }

        internal SkillResult TryObjectiveContact(SquadUnit member, SurvivalObjectives.Site site)
        {
            if (site?.Completed == true) return SkillResult.NoBenefit;
            if (site == null || ResolveObjectiveOrder(site.Id, site.Point) != site)
                return SkillResult.InvalidTarget;
            if (Time.timeScale <= 0 || !CanHandleInventory(member) || !member.GetComponent<Combatant>().CanUseSkill)
                return SkillResult.Blocked;
            if (site.Id == SurvivalObjectiveRules.Research && !member.IsSelected) return SkillResult.Cancelled;
            if (!CanInteractWithObjective(member, site)) return SkillResult.Moving;
            return InteractWithObjective(member, site) ? SkillResult.Applied : SkillResult.InvalidTarget;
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
