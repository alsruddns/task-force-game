using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private readonly FlareVision radioSurveys = new();

        internal bool PlaceRadioSurvey(SquadUnit owner, Vector3 point, SkillRankData rank)
        {
            if (owner == null || MatchEnded || supportMap == null || !CheckpointNumber.Vector(point) ||
                !supportMap.Bounds.Contains(MapRoute.Flat(point))) return false;
            double now = Time.timeAsDouble;
            radioSurveys.RemoveExpired(now);
            radioSurveys.Add(new FlareVision.RevealArea(point, rank.AreaRadius, now + rank.Duration, planar: true, owner.UnitId));
            return true;
        }

        internal IReadOnlyList<FlareVision.RevealArea> ActiveRadioSurveys(double now)
        {
            radioSurveys.RemoveExpired(now);
            return radioSurveys.Areas;
        }

        internal double RadioSurveyRemaining(SquadUnit owner, double now)
        {
            double remaining = 0;
            foreach (var area in radioSurveys.Areas)
                if (area.Owner == owner.UnitId) remaining = Math.Max(remaining, area.ExpiresAt - now);
            return remaining;
        }

        internal static bool ValidRadioSurveyRadius(float radius, int learnedRank)
        {
            for (int level = 1; level <= learnedRank; level++)
                if (ClassSkills.RadioSurvey.TryGetRank(level, out var data) && data.AreaRadius == radius) return true;
            return false;
        }

        private (Guid Token, SquadUnit Source, SupplyCrate Crate, int Revision)? groundSupplyEffect;
        internal event Action<Guid, SquadUnit, Guid> GroundSupplyEffectRequested;

        internal Guid? RequestGroundSupplyEffect(SquadUnit source, SupplyCrate crate)
        {
            if (!CoreMatch || MatchEnded || !CanHandleInventory(source) || crate == null || crate.IsEmpty ||
                !supplyCrates.Contains(crate) || SupplyVisibility(crate) != SupplyMarkerVisibility.Normal) return null;

            var token = Guid.NewGuid();
            groundSupplyEffect = (token, source, crate, crate.Revision);
            GroundSupplyEffectRequested?.Invoke(token, source, crate.EntityId);
            return token;
        }

        internal SupplyCrate GroundSupplyEffectTarget(Guid token, SquadUnit source) =>
            groundSupplyEffect is { } pending && pending.Token == token && pending.Source == source &&
            pending.Crate.Revision == pending.Revision && !pending.Crate.IsEmpty ? pending.Crate : null;

        internal void CancelGroundSupplyEffect(Guid token)
        {
            if (groundSupplyEffect?.Token == token) groundSupplyEffect = null;
        }

        internal bool DeliverGroundSupplyEffect(Guid token, SquadUnit source, Guid targetId, DamageResult result)
        {
            if (groundSupplyEffect is not { } pending || pending.Token != token ||
                pending.Source != source || pending.Crate.EntityId != targetId) return false;

            var crate = GroundSupplyEffectTarget(token, source);
            groundSupplyEffect = null;
            return CoreMatch && !MatchEnded && Time.timeScale > 0 && CanHandleInventory(source) &&
                crate?.ReceiveResolvedDamage(result) == true;
        }

        // The caller supplies only the IDs already included in a resolved game effect.
        internal int DeliverGroundSupplyArea(ISet<Guid> affectedIds, DamageResult result)
        {
            if (!CoreMatch || MatchEnded || affectedIds == null || affectedIds.Count == 0) return 0;
            int removed = 0;
            foreach (var crate in supplyCrates)
                if (affectedIds.Contains(crate.EntityId) && crate.ReceiveResolvedDamage(result)) removed++;
            return removed;
        }

        internal int NotifyGroundSupplyArea(Func<Vector3, double> resolvedDamageAt)
        {
            if (resolvedDamageAt == null || !CoreMatch || MatchEnded) return 0;
            int removed = 0;
            foreach (var crate in supplyCrates)
            {
                if (crate.IsEmpty) continue;
                var result = new DamageResult(true, false, resolvedDamageAt(crate.Position), 0, 0);
                if (crate.ReceiveResolvedDamage(result)) removed++;
            }
            return removed;
        }

        internal SupplyMarkerVisibility SupplyVisibility(SupplyCrate crate)
        {
            if (crate.IsDestroyed) return SupplyMarkerVisibility.Hidden;
            if (supportFloors != null && supportFloors.FloorAt(crate.Position) > supportFloors.DisplayedFloor)
                return SupplyMarkerVisibility.Hidden;
            if (!CoreMatch || VisibleSupply(crate)) return SupplyMarkerVisibility.Normal;
            bool surveyed = crate.MatchesAutomaticPickup(AutomaticPickupOptions.ValidMask) &&
                radioSurveys.Covers(crate.Position, Time.timeAsDouble);
            return surveyed || DetectsSupplyWithRadar(crate) ? SupplyMarkerVisibility.Radar : SupplyMarkerVisibility.Hidden;
        }

        internal SupplyCrate PickSupply(Camera camera, Vector2 pointer) =>
            SupplyMarkers.Pick(camera, supplyCrates, pointer, SupplyVisibility);

        internal string DescribeSupportPickup(SquadUnit receiver, SupplyCrate crate) =>
            crate != null && CanHandleInventory(receiver) && SupplyVisibility(crate) == SupplyMarkerVisibility.Normal
                ? SupplyMarkers.DescribeSupportPickup(crate, receiver.Inventory) : null;

        internal const float AutomaticPickupRange = 6;
        internal static bool WithinAutomaticPickupRange(float squaredDistance) =>
            squaredDistance <= AutomaticPickupRange * AutomaticPickupRange;

        internal void CollectAlongRoute(SquadUnit receiver, uint allowed)
        {
            if (!CanHandleInventory(receiver) || receiver.Inventory.IsUsing) return;
            Vector3 origin = receiver.transform.position;
            SupplyCrate nearest = null;
            float closest = float.PositiveInfinity;
            foreach (var crate in supplyCrates)
            {
                float distance = (origin - crate.Position).sqrMagnitude;
                if (!WithinAutomaticPickupRange(distance) || distance >= closest ||
                    !crate.MatchesAutomaticPickup(allowed) ||
                    !OnSameSupplyFloor(origin, crate.Position) || !VisibleSupply(crate) ||
                    !receiver.Navigation.CanReachDirectly(crate.Position) || HasManualPickup(crate)) continue;
                nearest = crate;
                closest = distance;
            }
            // The same atomic loose-bundle transfer used by manual pickup owns capacity,
            // stack limits, and IDs. A full bag leaves the pile and current route intact.
            if (nearest?.TakeLoose(receiver.Inventory) == SupplyActionResult.InventoryFull)
                receiver.Navigation.CancelAutomaticPickupTravel();
        }

        private bool HasManualPickup(SupplyCrate crate)
        {
            foreach (var member in squad)
                if (member != null && member.SkillOrders?.ReservesSupply(crate) == true) return true;
            return false;
        }

        internal SupplyActionResult? CheckTargetedSupply(SquadUnit receiver, SupplyCrate crate, int expectedRevision)
        {
            if (!CanHandleInventory(receiver)) return SupplyActionResult.ActionBlocked;
            return crate == null || !supplyCrates.Contains(crate) || crate.IsEmpty || crate.Revision != expectedRevision
                ? SupplyActionResult.EmptyCrate : null;
        }

        private bool CanContactSupply(SquadUnit receiver, SupplyCrate crate, Vector3 origin) =>
            crate.InRange(origin) && OnSameSupplyFloor(origin, crate.Position) &&
            (!crate.RequiresGroundContact || receiver.Navigation.CanReachDirectly(crate.Position));

        internal SupplyActionResult TakeTargetedSupply(SquadUnit receiver, SupplyCrate crate, int expectedRevision)
        {
            if (CheckTargetedSupply(receiver, crate, expectedRevision) is { } rejected) return rejected;

            Vector3 position = receiver.transform.position;
            if (!CanContactSupply(receiver, crate, position))
                return SupplyActionResult.NoCrateInRange;

            return crate.Take(receiver.Inventory, true, position);
        }
    }
}
