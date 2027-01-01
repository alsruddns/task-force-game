using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class InstalledStructure
    {
        internal Combatant Occupant { get; private set; }
        internal bool StationRunning { get; private set; }
        internal bool TankUsesWalkingPosition { get; set; }
        internal MapFloorRules.Footprint TankPlacement { get; set; }
        internal int TankSpecializationRank => Owner.Progression.SkillRank(GrowthSkill.R);
        internal float TankWalkingSpeed => tankSupport.WalkingSpeedAtSpecialization(TankSpecializationRank);

        internal bool AllowsTankWalkPoint(Vector3 point) => encounter.ContainsTankWalkPoint(point);

        internal void SyncTankSeatPosition()
        {
            if (Kind == InstallationKind.TrainingTankSupport && Occupant != null)
                transform.position = Occupant.transform.position;
        }

        internal void AssignSeat(Combatant actor)
        {
            Occupant = actor;
            actor.InstallationOwner.Navigation.OccupiedStation = this;
            if (Kind != InstallationKind.TrainingTankSupport) return;
            if (TankPlacement != null)
            {
                encounter.PlacementFloors.ReleasePlacement(TankPlacement);
                TankPlacement = null;
            }
            TankUsesWalkingPosition = true;
            SyncTankSeatPosition();
        }

        private void ReleaseSeat()
        {
            if (Occupant != null && Occupant.InstallationOwner.Navigation.OccupiedStation == this)
            {
                var navigation = Occupant.InstallationOwner.Navigation;
                if (Kind == InstallationKind.TrainingTankSupport)
                {
                    SyncTankSeatPosition();
                    Occupant.SetOrder(Order.Stop);
                    navigation.Stop();
                }
                navigation.OccupiedStation = null;
            }
            Occupant = null;
            StationRunning = false;
        }

        internal bool TryLeaveSeat(Combatant actor, Vector3 landing)
        {
            if (Occupant != actor || !actor.InstallationOwner.Navigation.Agent.Warp(landing)) return false;
            ReleaseSeat();
            return true;
        }

        internal void SetStationRunning(bool running) => StationRunning = running && Occupant != null && Energy > 0;

        private void ReleaseUnavailableOccupant()
        {
            if (Occupant != null && !Occupant.CanReceiveMatchEffects) ReleaseSeat();
        }

        private void AdvanceStation(float seconds)
        {
            ReleaseUnavailableOccupant();
            if (StationRunning)
            {
                Energy = System.Math.Max(0, Energy - seconds);
                if (Energy == 0) StationRunning = false;
            }
            else Energy = System.Math.Min(MaximumEnergy, Energy + seconds);
        }
    }

    public sealed partial class Encounter
    {
        private bool SupportsOccupiedStation => scheduledSeatQa || (IsProductionSurvival && ScheduledLoot == null);
        internal bool StationResourceQaEnabled => scheduledSeatQa;
        internal bool ContainsTankWalkPoint(Vector3 point) => supportMap.Bounds.Contains(MapRoute.Flat(point));

        internal bool CanBoardStation(Combatant actor, InstalledStructure value)
        {
            if (value == null || value.Occupant != null || !CanUseInstallation(actor, value)) return false;
            bool eligible = value.Kind switch
            {
                InstallationKind.OccupiedStation => SupportsOccupiedStation,
                InstallationKind.TrainingTankSupport => IsolatedRoleRoster &&
                    actor.ClassRole == DevelopmentRoleCatalog.TankSupportRoleId && squad.Contains(actor.InstallationOwner),
                _ => false
            };
            if (!eligible) return false;
            return actor.InstallationOwner.Navigation.IsReady && actor.InstallationOwner.Navigation.OccupiedStation == null &&
                (actor.transform.position - value.transform.position).sqrMagnitude <= PlacementReach * PlacementReach &&
                TryStationLanding(actor, value, out _);
        }

        internal bool ToggleStationSeat(Combatant actor, InstalledStructure value)
        {
            if (actor == null || value == null || MatchEnded || !value.Active) return false;
            if (value.Occupant == actor)
            {
                value.SyncTankSeatPosition();
                return actor.CanReceiveMatchEffects && TryStationLanding(actor, value, out var landing) &&
                    value.TryLeaveSeat(actor, landing);
            }
            if (!CanBoardStation(actor, value)) return false;
            actor.SetOrder(Order.Stop);
            actor.InstallationOwner.Navigation.CancelSprint();
            value.AssignSeat(actor);
            return true;
        }

        internal bool ToggleStationResource(Combatant actor, InstalledStructure value)
        {
            if (!StationResourceQaEnabled || actor == null || value?.Kind != InstallationKind.OccupiedStation || value.Occupant != actor ||
                !value.Active || !actor.CanReceiveMatchEffects)
                return false;
            value.SetStationRunning(!value.StationRunning);
            return true;
        }

        private bool TryStationLanding(Combatant actor, InstalledStructure value, out Vector3 landing)
        {
            Vector3 origin = actor.transform.position;
            return actor.InstallationOwner.Navigation.TrySpawnPosition(origin, .2f, out landing) &&
                SameSupportFloor(origin, landing) && SameSupportFloor(value.transform.position, landing);
        }
    }
}
