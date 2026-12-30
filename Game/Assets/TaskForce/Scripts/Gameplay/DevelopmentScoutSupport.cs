using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        private double scoutMarkerReadyAt, scoutLeapReadyAt;

        internal static SkillDefinition ScoutSupportSkill(GrowthSkill slot) =>
            slot == GrowthSkill.W ? ClassSkills.ReconRadar : ClassSkills.ReconLeap;

        private DevelopmentSkillStatus ReadScoutSupport(GrowthSkill slot, DevelopmentAction action)
        {
            if (!ScoutSupportSkill(slot).TryRank(Progression, out var rank)) return new(action, SkillResult.Locked);
            double remaining = ScoutSupportCooldown(slot);
            var block = (slot == GrowthSkill.R && !CanDevelopmentJump) || Health <= 0 ||
                Inventory.IsUsing || DevelopmentActionLocked ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced : remaining > 0 ? SkillResult.Cooldown :
                Energy < rank.Energy ? SkillResult.Energy : SkillResult.None;
            return new(action, block, remaining);
        }

        private double ScoutSupportCooldown(GrowthSkill slot) =>
            CheckpointNumber.Remaining(slot == GrowthSkill.W ? scoutMarkerReadyAt : scoutLeapReadyAt, clock);

        internal void SpendScoutSupport(GrowthSkill slot, SkillRankData rank)
        {
            RestoreDevelopmentEnergy(-rank.Energy);
            double readyAt = clock + LegacySupportCooldownDuration(rank);
            if (slot == GrowthSkill.W) scoutMarkerReadyAt = readyAt;
            else scoutLeapReadyAt = readyAt;
        }

        private bool RestoreScoutSupport(DevelopmentMemberSnapshot row)
        {
            if (!ValidCooldown(GrowthSkill.W, row.ScoutMarkerRemaining) || !ValidCooldown(GrowthSkill.R, row.ScoutLeapRemaining))
                return false;
            scoutMarkerReadyAt = row.ScoutMarkerRemaining;
            scoutLeapReadyAt = row.ScoutLeapRemaining;
            return true;

            bool ValidCooldown(GrowthSkill slot, double remaining) => CheckpointNumber.Time(remaining) &&
                (remaining == 0 || Member.RoleId == ClassSkills.Scout &&
                    ScoutSupportSkill(slot).TryRank(Progression, out var rank) && remaining <= rank.Cooldown);
        }
    }

    public sealed partial class UnitCommand
    {
        private const string ScoutMarkerPrefix = "qa16-scout:";
        private readonly List<(MapFloorRules.Footprint Footprint, double ExpiresAt)> developmentScoutFootprints = new();

        private static string ScoutMarkerOwner(int owner) => ScoutMarkerPrefix + owner.ToString(CultureInfo.InvariantCulture);
        internal static bool IsDevelopmentScoutMarker(string owner) =>
            owner?.StartsWith(ScoutMarkerPrefix, StringComparison.Ordinal) == true;

        internal static bool TryReadDevelopmentScoutMarkerOwner(string owner, out int id) =>
            int.TryParse(owner.AsSpan(ScoutMarkerPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out id) &&
            ScoutMarkerOwner(id) == owner;

        internal (int Active, double NextExpiry) DevelopmentScoutMarkers(int owner)
        {
            int count = 0;
            double next = double.PositiveInfinity;
            string key = ScoutMarkerOwner(owner);
            double now = trainingRoster.Clock;
            foreach (var marker in DevelopmentReveals)
            {
                if (marker.Owner != key || marker.ExpiresAt <= now) continue;
                count++;
                next = Math.Min(next, marker.ExpiresAt - now);
            }
            return (count, count == 0 ? 0 : next);
        }

        private bool TryPlaceDevelopmentScoutMarker(DevelopmentRosterMember member, SquadUnit unit, Vector3 point)
        {
            if (unit.HasExtracted || member.ReadSkill(GrowthSkill.W).Block != SkillResult.None ||
                !ClassSkills.ReconRadar.TryRank(member.Progression, out var rank) ||
                DevelopmentScoutMarkers(member.Member.Id).Active >= Encounter.ReconRadarLimit ||
                !Encounter.CanPlaceInstallationAt(DevelopmentSupplyFloors, unit.transform.position, point, trainingRoster.Clock))
                return false;
            var area = new FlareVision.RevealArea(point, rank.AreaRadius, trainingRoster.Clock + rank.Duration,
                planar: true, owner: ScoutMarkerOwner(member.Member.Id));
            if (!ReserveDevelopmentScoutMarker(area)) return false;
            trainingRoster.Reveals.Add(area);
            member.SpendScoutSupport(GrowthSkill.W, rank);
            return true;
        }

        private bool ReserveDevelopmentScoutMarker(FlareVision.RevealArea area)
        {
            double now = trainingRoster.Clock;

            if (DevelopmentSupplyFloors?.ReservePlacement(area.Center, now, area.ExpiresAt, out var footprint) != MapPlacementResult.Placed)
                return false;
            developmentScoutFootprints.RemoveAll(entry => entry.ExpiresAt <= now);
            developmentScoutFootprints.Add((footprint, area.ExpiresAt));
            return true;
        }

        private bool RestoreDevelopmentScoutMarkers()
        {
            foreach (var area in DevelopmentReveals)
                if (IsDevelopmentScoutMarker(area.Owner) && !ReserveDevelopmentScoutMarker(area)) return false;
            return true;
        }

        private void StopDevelopmentScoutMarkers()
        {
            var floors = DevelopmentSupplyFloors;
            foreach (var entry in developmentScoutFootprints)
                floors?.ReleasePlacement(entry.Footprint);
            developmentScoutFootprints.Clear();
        }

        private bool TryDevelopmentScoutLeap(DevelopmentRosterMember member, SquadUnit unit, Vector3 point)
        {
            var floors = DevelopmentSupplyFloors;
            var movement = unit.Navigation;
            var origin = unit.transform.position;
            if (unit.HasExtracted || member.ReadSkill(GrowthSkill.R).Block != SkillResult.None ||
                !ClassSkills.ReconLeap.TryRank(member.Progression, out var rank) || !DevelopmentPointInMap(point) ||
                (point - origin).sqrMagnitude > rank.Range * rank.Range || !movement.IsReady ||
                !movement.TrySpawnPosition(point, .2f, out var landing) || !floors.AllowsMoveSnap(point, landing) ||
                !floors.SupportsLanding(landing) || (landing - origin).sqrMagnitude > rank.Range * rank.Range ||
                !movement.Agent.Warp(landing)) return false;

            CancelSelectedDevelopmentItems();
            CancelDevelopmentBoarding(stop: false);
            movement.Stop();
            unit.SetSightFloor(floors.FloorAt(landing));
            member.SpendScoutSupport(GrowthSkill.R, rank);
            return true;
        }
    }
}
