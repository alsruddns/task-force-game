using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    internal enum InstallationWorkResult { Interrupted, Placed, Recovered }

    public sealed partial class Encounter
    {
        internal enum InstallationAction { Place, Recover, Repair }
        internal sealed class InstallationOrder
        {
            internal InstallationAction Action;
            internal ItemInstance Item;
            internal InstalledStructure Target;
            internal Vector3 Point;
            internal float Yaw;
            internal int Slot;
            internal double EndsAt;
            internal bool AutomaticRepair, Approaching;

            internal static InstallationOrder Place(int slot, ItemInstance item, Vector3 point, float yaw, double now) =>
                new() { Action = InstallationAction.Place, Item = item, Slot = slot, Point = point, Yaw = yaw,
                    EndsAt = now + item.Definition.Duration };

            internal static InstallationOrder Recover(InstalledStructure target, double now) =>
                new() { Action = InstallationAction.Recover, Target = target, EndsAt = now + target.RetrievalPolicy.preparationSeconds };
        }

        private readonly List<InstalledStructure> installations = new();
        private readonly List<(Vector3 Point, float Radius, float Rate, double ExpiresAt)> campfiresExpiredThisFrame = new();
        private int campfireExpiryFrame = -1;
        private readonly Dictionary<Combatant, InstallationOrder> installationOrders = new();
        private readonly List<Combatant> installationActors = new();
        private readonly HashSet<string> excludedNpcDestinationTypes = new(StringComparer.OrdinalIgnoreCase);
        internal IReadOnlyList<InstalledStructure> Installations => installations;

        private void ReadNpcDestinationExclusions(Map01Layout map)
        {
            if (map?.excludedNpcDestinationTypes == null) return;
            foreach (string id in map.excludedNpcDestinationTypes)
                if (!string.IsNullOrWhiteSpace(id)) excludedNpcDestinationTypes.Add(id.Trim());
        }

        internal bool IsNpcDestinationExcluded(InstalledStructure item) =>
            excludedNpcDestinationTypes.Contains(item.DestinationTypeId) ||
            excludedNpcDestinationTypes.Contains(item.Item?.Definition.Id);
        internal FacilityRetrievalPolicy FacilityRetrieval { get; private set; } = FacilityRetrievalPolicy.Default;
        private const float InstallationContact = UnitInventory.TransferDistance;
        internal const double InstallationRepairHealthPerSecond = 50;
        internal const double InstallationRepairEnergyPerSecond = 1;

        internal static double InstallationRepairDuration(InstalledStructure target, double availableEnergy, double seconds) =>
            Math.Min(seconds, Math.Min(availableEnergy / InstallationRepairEnergyPerSecond,
                (target.MaximumHealth - target.Health) / InstallationRepairHealthPerSecond));

        internal bool SuppressesNaturalEnergyRecoveryForRepair(Combatant actor) =>
            installationOrders.TryGetValue(actor, out var order) && order.Action == InstallationAction.Repair &&
            !order.Approaching && CanContinueInstallation(actor) && CanWorkOnRepair(actor, order.Target);
        internal const int BarricadeLimit = 3;
        internal const float PlacementReach = 1f;
        internal const int ReconRadarLimit = 2;
        internal MapFloorRules PlacementFloors => supportFloors;

        internal double InstallationDamageReductionAt(Vector3 point)
        {
            const float radius = ClassSkills.DefensivePositionRadius;
            foreach (var member in squadCombatants)
                if (member != null && member.isActiveAndEnabled && member.CanReceiveMatchEffects &&
                    member.ClassRole == ClassSkills.Engineer &&
                    member.InstallationOwner.Progression.SkillRank(GrowthSkill.Training) >= 4 &&
                    (member.transform.position - point).sqrMagnitude <= radius * radius)
                    return ClassSkills.DefensivePositionReduction;
            return 0;
        }

        internal static bool IsLandSupportKit(InstallationKind? kind) =>
            kind is InstallationKind.RestSite or InstallationKind.FieldInfirmary or InstallationKind.SupplyStorage;

        private bool CanContinueSupportPlacement(Combatant actor, InstallationOrder order, double now)
        {
            var inventory = actor.InstallationOwner?.Inventory;
            return inventory != null && !inventory.IsUsing && inventory.At(order.Slot) == order.Item &&
                CanTargetInstallation(actor, order.Point, order.Item.Definition.Installation, order.Yaw, now) &&
                (order.Approaching || CanWorkAtInstallation(actor.transform.position, order.Point,
                    order.Item.Definition.Installation, order.Yaw));
        }

        internal bool CanTargetInstallation(Combatant actor, Vector3 point, InstallationKind? kind, float yaw, double now) =>
            actor != null && actor.CanUseSkill && supportFloors != null && float.IsFinite(yaw) &&
            SameSupportFloor(actor.transform.position, point) &&
            (kind == InstallationKind.Barricade ? supportFloors.CheckBarricadePlacement(point, yaw, now) :
                supportFloors.CheckPlacement(point, now)) == MapPlacementResult.Placed;

        internal bool CanWorkAtInstallation(Vector3 origin, Vector3 point, InstallationKind? kind, float yaw)
        {
            if (supportFloors == null || !SameSupportFloor(origin, point)) return false;
            var closest = InstallationWorkEdge(point, kind, yaw, origin, outside: false);
            float reach = supportFloors.FacilityWorkReach;
            return MapRoute.Flat(origin - closest).sqrMagnitude <= reach * reach &&
                !Physics.Linecast(origin + Vector3.up * .45f, closest + Vector3.up * .45f,
                    LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore);
        }

        internal IEnumerable<Vector3> InstallationApproaches(Vector3 origin, Vector3 point, InstallationKind? kind, float yaw)
        {
            var direction = origin - point;
            direction.y = 0;
            if (direction.sqrMagnitude < .0001f) direction = Vector3.forward;
            for (int i = 0; i < 8; i++)
                yield return InstallationWorkEdge(point, kind, yaw,
                    point + Quaternion.Euler(0, 45 * i, 0) * direction, outside: true);
        }

        private Vector3 InstallationWorkEdge(Vector3 point, InstallationKind? kind, float yaw, Vector3 toward, bool outside)
        {
            float width = supportFloors.PlacementWidth;
            Vector2 half = kind == InstallationKind.Barricade
                ? new Vector2(.45f, .2f) * width : Vector2.one * (.325f * width);
            var rotation = Quaternion.Euler(0, yaw, 0);
            var direction = Quaternion.Inverse(rotation) * (toward - point);
            var nearest = new Vector3(Mathf.Clamp(direction.x, -half.x, half.x), 0,
                Mathf.Clamp(direction.z, -half.y, half.y));
            if (outside)
            {
                // Find the edge in this direction, then sample the adjacent walkable ground.
                var horizontal = new Vector3(direction.x, 0, direction.z).normalized;
                if (horizontal == Vector3.zero) horizontal = Vector3.forward;
                float scale = Mathf.Max(Mathf.Abs(horizontal.x) / half.x, Mathf.Abs(horizontal.z) / half.y);
                nearest = horizontal * (1 / scale + supportFloors.FacilityWorkReach * .55f);
            }
            return point + rotation * nearest;
        }

        internal static bool WithinInstallationPlacementReach(Vector3 origin, Vector3 point) =>
            (point - origin).sqrMagnitude <= PlacementReach * PlacementReach;

        internal static bool CanContinueSupportKitPlacement(UnitInventory inventory, Vector3 origin, InstallationOrder order) =>
            inventory != null && !inventory.IsUsing && inventory.At(order.Slot) == order.Item &&
            WithinInstallationPlacementReach(origin, order.Point);

        internal bool CanPlaceInstallation(Combatant actor, Vector3 point, InstallationKind? kind = null, float yaw = 0) =>
            actor.CanUseSkill && CanPlaceInstallationAt(supportFloors, actor.transform.position, point, Time.timeAsDouble, kind, yaw);

        internal static bool CanPlaceInstallationAt(MapFloorRules floors, Vector3 origin, Vector3 point, double now,
            InstallationKind? kind = null, float yaw = 0) =>
            floors != null && WithinInstallationPlacementReach(origin, point) &&
            floors.FloorAt(origin) == floors.FloorAt(point) &&
            (kind == InstallationKind.Barricade ? floors.CheckBarricadePlacement(point, yaw, now) :
                floors.CheckPlacement(point, now)) == MapPlacementResult.Placed;

        private sealed class RadioNetworkMarker
        {
            internal RadioNetworkCheckpoint State;
            internal double EndsAt;
            internal GameObject Marker;
            internal MapFloorRules.Footprint Footprint;
        }

        private readonly List<RadioNetworkMarker> radioNetworks = new();

        internal bool CanPlaceRadioNetwork(Combatant actor, Vector3 point, double now)
        {
            if (actor.ClassRole != ClassSkills.Radio || !CanTargetInstallation(actor, point, null, 0, now)) return false;
            return OwnedRadioNetworkRemaining(actor.InstallationOwner, now) <= 0;
        }

        internal double OwnedRadioNetworkRemaining(SquadUnit owner, double now)
        {
            foreach (var network in radioNetworks)
                if (network.State.owner == owner.UnitId && network.EndsAt > now) return network.EndsAt - now;
            return 0;
        }

        internal bool PlaceRadioNetwork(Combatant actor, Vector3 point, int rank, double now)
        {
            if (!CanPlaceRadioNetwork(actor, point, now) || !CanWorkAtInstallation(actor.transform.position, point, null, 0) ||
                !ClassSkills.RadioNetwork.TryGetRank(rank, out var data))
                return false;
            return CreateRadioNetwork(new RadioNetworkCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), owner = actor.InstallationOwner.UnitId,
                floor = supportFloors.FloorAt(point), rank = rank, position = point, remaining = data.Duration,
                health = data.InstallationHealth, maximumHealth = data.InstallationHealth,
                tuning = new RadioNetworkTuning { radius = data.AreaRadius, reduction = data.CooldownReduction, duration = data.Duration }
            }, now);
        }

        private bool CreateRadioNetwork(RadioNetworkCheckpoint state, double now)
        {
            double endsAt = now + state.remaining;
            if (!state.Valid || supportFloors == null || supportFloors.ReservePlacement(state.position, now, endsAt,
                    out var footprint) != MapPlacementResult.Placed) return false;

            // Legacy saves recorded the footprint and remaining time before tower HP existed.
            if (state.maximumHealth == 0)
                state.health = state.maximumHealth = ClassSkills.RadioNetworkHealth;
            state.tuning = state.EffectiveTuning;

            // Keep the existing support marker until its aura expires.
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Radio Network Marker";
            marker.GetComponent<Collider>().enabled = false;
            marker.transform.SetParent(transform, false);
            marker.transform.position = state.position + Vector3.up * .5f;
            float width = supportFloors.PlacementWidth * .45f;
            marker.transform.localScale = new Vector3(width, 1, width);
            marker.GetComponent<Renderer>().sharedMaterial = installationMaterial;
            radioNetworks.Add(new RadioNetworkMarker
            {
                State = state, EndsAt = endsAt, Footprint = footprint, Marker = marker
            });
            return true;
        }

        internal (float Reduction, double Remaining) RadioNetworkAt(Vector3 point, double now)
        {
            if (radioNetworks.Count == 0 || supportFloors?.TryResolveAreaFloor(point, out int floor) != true)
                return default;
            float reduction = 0;
            double remaining = 0;
            foreach (var network in radioNetworks)
            {
                if (now >= network.EndsAt || network.State.health <= 0 || network.State.floor != floor ||
                    (network.State.position - point).sqrMagnitude > network.State.tuning.radius * network.State.tuning.radius)
                    continue;

                float candidate = network.State.tuning.reduction;
                if (candidate < reduction) continue;
                remaining = candidate == reduction ? Math.Max(remaining, network.EndsAt - now) : network.EndsAt - now;
                reduction = candidate;
            }
            return (reduction, remaining);
        }

        private RadioNetworkCheckpoint[] CaptureRadioNetworks(double now)
        {
            var result = new List<RadioNetworkCheckpoint>(radioNetworks.Count);
            foreach (var network in radioNetworks)
            {
                if (now >= network.EndsAt) continue;
                var state = network.State;
                result.Add(new RadioNetworkCheckpoint
                {
                    id = state.id, owner = state.owner, floor = state.floor, rank = state.rank,
                    position = state.position, remaining = Math.Min(state.remaining, network.EndsAt - now),
                    health = state.health, maximumHealth = state.maximumHealth, tuning = state.tuning
                });
            }
            return result.ToArray();
        }

        private void AdvanceRadioNetworks(double now)
        {
            for (int index = radioNetworks.Count - 1; index >= 0; index--)
            {
                var network = radioNetworks[index];
                if (now < network.EndsAt) continue;
                supportFloors.ReleasePlacement(network.Footprint);
                Destroy(network.Marker);
                radioNetworks.RemoveAt(index);
            }
        }

        internal int SkillBarricadesOwned(SquadUnit owner)
        {
            int count = 0;
            foreach (var value in installations)
                if (value.Kind == InstallationKind.Barricade && value.Item == null && value.Owner == owner)
                    count++;
            return count;
        }

        internal int EngineerFacilitiesOwned(SquadUnit owner, InstallationKind kind)
        {
            int count = 0;
            foreach (var value in installations)
                if (value.Active && value.Kind == kind && value.Owner == owner) count++;
            return count;
        }

        internal bool CanPlaceEngineerFacility(Combatant actor, InstallationKind kind, Vector3 point, SkillRankData rank) =>
            actor.ClassRole == ClassSkills.Engineer && InstalledStructure.IsEngineerFacility(kind) &&
            rank.InstallationPreview is { } rules && CanTargetInstallation(actor, point, kind, 0, Time.timeAsDouble) &&
            EngineerFacilitiesOwned(actor.InstallationOwner, kind) < rules.SimultaneousLimit;

        internal bool PlaceEngineerFacility(Combatant actor, InstallationKind kind, Vector3 point, float yaw, SkillRankData rank) =>
            CanPlaceEngineerFacility(actor, kind, point, rank) && CanWorkAtInstallation(actor.transform.position, point, kind, yaw) &&
            CreateInstallation(actor, kind, point, yaw, rank.InstallationHealth);

        private readonly Dictionary<string, (DemolitionPlacementCheckpoint State, GameObject Root, MapFloorRules.Footprint Footprint)>
            demolitionPlacements = new(System.StringComparer.Ordinal);

        internal bool TrySelectDemolitionMarker(Combatant actor, Vector3 point, out SkillTarget target)
        {
            target = default;
            if (!IsolatedRoleRoster || MatchEnded || actor == null || !ClassSkills.HasMarkerRecovery(actor.ClassRole) ||
                supportFloors?.TryResolveAreaFloor(point, out int floor) != true) return false;

            float radius = supportFloors.PlacementWidth * .5f;
            float nearest = radius * radius;
            foreach (var marker in demolitionPlacements.Values)
            {
                if (marker.State.floor != floor) continue;
                float distance = (MapRoute.Flat(marker.State.position) - MapRoute.Flat(point)).sqrMagnitude;
                if (distance > nearest) continue;
                nearest = distance;
                target = new SkillTarget(marker.State.position, placementMarkerId: marker.State.id);
            }
            return target.PlacementMarkerId != null;
        }

        private static ItemDefinition RecoveredPlacementItem(DemolitionPlacementCheckpoint marker) =>
            marker.skill == ClassSkills.DemolitionPlacementWId
                ? ItemDefinition.RecoveredPlacementW : ItemDefinition.RecoveredPlacementE;

        internal bool CanRecoverDemolitionMarker(Combatant actor, SkillTarget target) =>
            !MatchEnded && target.PlacementMarkerId != null &&
            demolitionPlacements.TryGetValue(target.PlacementMarkerId, out var marker) &&
            marker.State.position == target.Point && SameSupportFloor(actor.transform.position, target.Point) &&
            actor.InstallationOwner.Inventory.CanStoreOne(RecoveredPlacementItem(marker.State));

        internal bool TryRecoverDemolitionMarker(Combatant actor, SkillTarget target)
        {
            float reach = ClassSkills.MarkerRecoveryReach;
            if ((actor.transform.position - target.Point).sqrMagnitude > reach * reach ||
                !demolitionPlacements.Remove(target.PlacementMarkerId, out var marker)) return false;

            var item = new ItemInstance(RecoveredPlacementItem(marker.State), restoredId: Guid.ParseExact(marker.State.id, "N"));
            if (!actor.InstallationOwner.Inventory.TryStore(item))
            {
                demolitionPlacements.Add(marker.State.id, marker);
                return false;
            }
            ClearPlacementMarker(marker.Root, marker.Footprint);
            return true;
        }

        private void ClearPlacementMarker(GameObject root, MapFloorRules.Footprint footprint)
        {
            supportFloors.ReleasePlacement(footprint);
            root.SetActive(false);
            Destroy(root);
        }

        internal bool TryPlaceDemolitionMarker(Combatant actor, string skillId, Vector3 point, float yaw)
        {
            double now = Time.timeAsDouble;
            if (MatchEnded || !ClassSkills.IsDemolitionPlacement(skillId) ||
                !CanTargetInstallation(actor, point, null, yaw, now) ||
                !CanWorkAtInstallation(actor.transform.position, point, null, yaw)) return false;

            return CreateDemolitionMarker(new DemolitionPlacementCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), owner = actor.InstallationOwner.UnitId, skill = skillId,
                position = point, yaw = yaw, floor = CheckpointFloor(point),
                rank = actor.InstallationOwner.Progression.SkillRank(ClassSkills.DemolitionPlacementSlot(skillId))
            }, now);
        }

        private bool CreateDemolitionMarker(DemolitionPlacementCheckpoint row, double now, bool restoring = false)
        {
            if (demolitionPlacements.ContainsKey(row.id) ||
                supportFloors?.ReservePlacement(row.position, now, double.PositiveInfinity, out var footprint,
                    yaw: row.yaw, restoring: restoring) != MapPlacementResult.Placed) return false;

            var shape = row.skill == ClassSkills.DemolitionPlacementWId ? PrimitiveType.Sphere : PrimitiveType.Cube;
            var root = CreateSupportCompanionRoot(row.skill, row.position, shape);
            root.transform.rotation = Quaternion.Euler(0, row.yaw, 0);
            demolitionPlacements.Add(row.id, (row, root, footprint));
            return true;
        }

        private readonly List<string> overlapMarkerIds = new();
        private readonly Queue<string> pendingAreaMarkerIds = new();
        private bool resolvingAreaMarkers;

        internal bool IsUsablePlacementMarker(string id) => id != null &&
            demolitionPlacements.TryGetValue(id, out var marker) &&
            marker.State is { skill: ClassSkills.DemolitionPlacementEId, rank: > 0 } &&
            MapSurfaceDisplayed(marker.State.position);

        internal bool CanUsePlacementMarker(SquadUnit unit, string id) =>
            IsUsablePlacementMarker(id) && unit != null && unit.UnitId == demolitionPlacements[id].State.owner &&
            unit.TryGetComponent<Combatant>(out var actor) && actor.CanUseSkill && !MatchEnded;

        internal bool TryUsePlacementMarker(SquadUnit unit, string id) =>
            CanUsePlacementMarker(unit, id) && ResolvePlacementMarker(id);

        internal void AdvancePlacementMarkerOverlaps()
        {
            if (!IsolatedRoleRoster || MatchEnded || demolitionPlacements.Count == 0) return;
            overlapMarkerIds.Clear();
            foreach (var marker in demolitionPlacements.Values)
                if (marker.State is { skill: ClassSkills.DemolitionPlacementWId, rank: > 0 })
                    overlapMarkerIds.Add(marker.State.id);

            foreach (string id in overlapMarkerIds)
            {
                if (!demolitionPlacements.TryGetValue(id, out var marker)) continue;
                var bounds = marker.Root.GetComponentInChildren<Renderer>().bounds;
                bool overlaps = false;
                foreach (var creature in Actors)
                {
                    if (creature == null || !creature.Enemy || !creature.Alive || creature.MonsterGrade < 3 ||
                        CheckpointFloor(creature.transform.position) != marker.State.floor) continue;
                    var body = creature.GetComponentInChildren<Collider>();
                    if (body == null || !bounds.Intersects(body.bounds)) continue;
                    overlaps = true;
                    break;
                }
                if (overlaps) ResolvePlacementMarker(id);
            }
        }

        internal void PublishAreaHealthOutcome(Vector3 center, float radius, int floor, GameDamageType? type)
        {
            if (!IsolatedRoleRoster || MatchEnded || type != GameDamageType.Explosive || demolitionPlacements.Count == 0) return;

            Vector2 origin = MapRoute.Flat(center);
            float squaredRadius = radius * radius;
            foreach (var marker in demolitionPlacements.Values)
                if (marker.State is { skill: ClassSkills.DemolitionPlacementEId, rank: > 0 } &&
                    marker.State.floor == floor &&
                    (MapRoute.Flat(marker.State.position) - origin).sqrMagnitude <= squaredRadius)
                    pendingAreaMarkerIds.Enqueue(marker.State.id);

            if (resolvingAreaMarkers) return;
            resolvingAreaMarkers = true;
            try
            {
                while (pendingAreaMarkerIds.TryDequeue(out string id)) ResolvePlacementMarker(id);
            }
            finally
            {
                pendingAreaMarkerIds.Clear();
                resolvingAreaMarkers = false;
            }
        }

        private bool ResolvePlacementMarker(string id)
        {
            if (MatchEnded || !demolitionPlacements.TryGetValue(id, out var marker) || marker.State.rank == 0) return false;
            var definition = SkillCatalog.Find(marker.State.skill);
            if (definition == null || !definition.TryGetRank(marker.State.rank, out var rank)) return false;
            var owner = squadCombatants.Find(actor => actor != null && actor.InstallationOwner.UnitId == marker.State.owner);
            if (owner == null) return false;

            demolitionPlacements.Remove(id);
            ClearPlacementMarker(marker.Root, marker.Footprint);
            owner.ApplyMonsterAreaHealthStatus(marker.State.position, marker.State.floor, rank.AreaRadius,
                owner.PlacementMarkerBaseHp(rank), definition.DamageClassification, resultEffectId: definition.Id,
                typedBonus: owner.CreatureLinkAreaHpBonus());
            return true;
        }

        internal bool CanPlaceSkillBarricade(Combatant actor, Vector3 point, float yaw = 0) =>
            CanTargetInstallation(actor, point, InstallationKind.Barricade, yaw, Time.timeAsDouble) &&
            SkillBarricadesOwned(actor.InstallationOwner) < BarricadeLimit;

        internal bool PlaceSkillBarricade(Combatant actor, Vector3 point, float yaw, int life) =>
            CanPlaceSkillBarricade(actor, point, yaw) && CanWorkAtInstallation(actor.transform.position, point, InstallationKind.Barricade, yaw) &&
            CreateInstallation(actor, InstallationKind.Barricade, point, yaw, life);

        internal bool BeginItemInstallation(Combatant actor, int slot, ItemInstance item, Vector3 point, float yaw, double now)
        {
            if (item?.Definition.Installation == null || actor.InstallationOwner?.Inventory?.At(slot) != item ||
                (item.Definition.Installation == InstallationKind.OccupiedStation && !SupportsOccupiedStation) ||
                !CanTargetInstallation(actor, point, item.Definition.Installation, yaw, now)) return false;
            var order = InstallationOrder.Place(slot, item, point, yaw, now);
            if (!CanWorkAtInstallation(actor.transform.position, point, item.Definition.Installation, yaw))
            {
                var command = GetComponent<UnitCommand>();
                if (command == null || !command.TryInstallationApproach(actor.InstallationOwner, point, item.Definition.Installation, yaw))
                    return false;
                actor.InstallationOwner.SkillOrders.Cancel();
                CancelInstallationOrder(actor, stopApproach: false);
                order.Approaching = true;
            }
            else actor.SetOrder(Order.Stop);
            installationOrders[actor] = order;
            return true;
        }

        internal (int Active, double NextExpiry) ReconRadarStatus(SquadUnit owner, double now)
        {
            int active = 0;
            double next = double.PositiveInfinity;
            foreach (var area in reconRadar.Areas)
            {
                if (area.Owner != owner.UnitId || area.ExpiresAt <= now) continue;
                active++;
                next = Math.Min(next, area.ExpiresAt);
            }
            return (active, active == 0 ? 0 : next - now);
        }

        internal InstalledStructure TankSupportFor(SquadUnit owner)
        {
            if (!IsolatedRoleRoster || owner == null) return null;
            foreach (var site in installations)
                if (site.Kind == InstallationKind.TrainingTankSupport && site.Active && site.Owner == owner) return site;
            return null;
        }

        internal bool CreateTankSupport(Combatant actor, Vector3 point) =>
            CreateInstallation(actor, InstallationKind.TrainingTankSupport, point, 0, ClassSkills.TankSupportRules.health);

        internal double OwnedSurveyFacilityRemaining(SquadUnit owner, double now)
        {
            foreach (var value in installations)
                if (value.Kind == InstallationKind.SurveyFacility && value.Owner == owner &&
                    value.Active && value.ExpiresAt > now) return value.ExpiresAt - now;
            return 0;
        }

        internal bool CanPlaceSurveyFacility(Combatant actor, Vector3 point, double now) =>
            IsolatedRoleRoster && !MatchEnded && CanTargetInstallation(actor, point, InstallationKind.SurveyFacility, 0, now) &&
            OwnedSurveyFacilityRemaining(actor.InstallationOwner, now) <= 0;

        internal bool PlaceSurveyFacility(Combatant actor, Vector3 point, float yaw, SkillRankData rank) =>
            CanPlaceSurveyFacility(actor, point, Time.timeAsDouble) &&
            CanWorkAtInstallation(actor.transform.position, point, InstallationKind.SurveyFacility, yaw) &&
            CreateInstallation(actor, InstallationKind.SurveyFacility, point, yaw, rank.InstallationHealth,
                revealRadius: rank.AreaRadius, remaining: rank.Duration);

        internal readonly struct SupportFacilityMarker
        {
            internal readonly Guid Id;
            internal readonly InstallationKind Kind;
            internal readonly Vector3 Point;

            internal SupportFacilityMarker(Guid id, InstallationKind kind, Vector3 point)
            {
                Id = id;
                Kind = kind;
                Point = point;
            }
        }

        internal void ReadSupportFacilityMarkers(List<SupportFacilityMarker> markers, double now)
        {
            markers.Clear();
            foreach (var site in installations)
            {
                if (!site.Active || site.ExpiresAt <= now ||
                    site.Kind is not (InstallationKind.RestSite or InstallationKind.FieldInfirmary or InstallationKind.SupplyStorage or
                        InstallationKind.Light or InstallationKind.Generator or InstallationKind.Campfire or InstallationKind.TrainingTankSupport or
                        InstallationKind.ReconRadar)) continue;
                var point = site.transform.position;
                if (supportFloors != null && !supportFloors.IsExplorationFloorDisplayed(point, supportFloors.FloorAt(point))) continue;
                markers.Add(new SupportFacilityMarker(site.EntityId, site.Kind, point));
            }
        }

        internal void ReadSurveyFacilityMarkers(List<Vector3> markers, double now)
        {
            markers.Clear();
            foreach (var value in installations)
                if (value.Kind == InstallationKind.SurveyFacility && value.Active && value.ExpiresAt > now &&
                    MapSurfaceDisplayed(value.transform.position))
                    markers.Add(value.transform.position);
        }

        // Survey signals feed only the map and world HUD, independently of creature visibility.
        internal bool TryReadSurveyConcealmentMarker(Combatant actor, double now, out Vector3 point)
        {
            point = default;
            if (!IsolatedRoleRoster || MatchEnded || actor == null || !actor.Alive || !actor.Enemy ||
                !actor.CreatureConcealed || actor.IsBuriedAbyssWorm || squadVision == null) return false;

            Vector3 position = actor.CreatureMarkerPosition;
            Vector2 location = MapRoute.Flat(position);
            foreach (var site in installations)
            {
                if (site.Kind != InstallationKind.SurveyFacility || !site.isActiveAndEnabled || !site.Active ||
                    site.ExpiresAt <= now || site.RevealRadius <= 0 ||
                    (MapRoute.Flat(site.transform.position) - location).sqrMagnitude > site.RevealRadius * site.RevealRadius ||
                    !SameSupportFloor(site.transform.position, position)) continue;

                if (!supportFloors.IsExplorationFloorDisplayed(position) || !CanExploreBaseMapPoint(position)) return false;
                point = position;
                return true;
            }
            return false;
        }

        internal void ReadSurveyConcealmentMarkers(List<Vector3> markers, double now)
        {
            markers.Clear();
            if (!IsolatedRoleRoster || MatchEnded) return;
            foreach (var actor in Actors)
                if (TryReadSurveyConcealmentMarker(actor, now, out var point))
                    markers.Add(point);
        }

        internal bool CanPlaceReconRadar(Combatant actor, Vector3 point) =>
            actor.ClassRole == ClassSkills.Scout && CanTargetInstallation(actor, point, InstallationKind.ReconRadar, 0, Time.timeAsDouble) &&
            ReconRadarStatus(actor.InstallationOwner, Time.timeAsDouble).Active < ReconRadarLimit;

        internal bool PlaceReconRadar(Combatant actor, Vector3 point, float yaw, SkillRankData rank) =>
            CanPlaceReconRadar(actor, point) && CanWorkAtInstallation(actor.transform.position, point, InstallationKind.ReconRadar, yaw) &&
            CreateInstallation(actor, InstallationKind.ReconRadar, point, yaw, rank.InstallationHealth,
                revealRadius: rank.AreaRadius, remaining: rank.Duration);

        private bool CreateInstallation(Combatant actor, InstallationKind kind, Vector3 point, float yaw,
            double maximumHealth, ItemInstance item = null, InstallationCheckpoint restored = null,
            float revealRadius = 0, double remaining = 0, UnitInventory storage = null)
        {
            double now = Time.timeAsDouble;
            bool radar = kind == InstallationKind.ReconRadar;
            bool campfire = kind == InstallationKind.Campfire;
            bool surveyFacility = kind == InstallationKind.SurveyFacility;
            bool tankSupport = kind == InstallationKind.TrainingTankSupport;
            double expiresAt = radar || campfire || surveyFacility
                ? now + (restored?.remaining ?? (campfire ? EquipmentContent.CampfireLifetime : remaining))
                : double.PositiveInfinity;
            if ((kind == InstallationKind.OccupiedStation && !SupportsOccupiedStation) || !float.IsFinite(yaw))
                return false;
            bool tankWalkingPosition = tankSupport && restored?.tankWalkingPosition == true;
            MapFloorRules.Footprint footprint = null;
            if (tankWalkingPosition)
            {
                var navigation = actor.InstallationOwner.Navigation;
                if (!navigation.TrySpawnPosition(point, .3f, out var sampled) ||
                    !supportFloors.AllowsMoveSnap(point, sampled)) return false;
            }
            else if (supportFloors.ReservePlacement(point, now, expiresAt, out footprint,
                barricade: kind == InstallationKind.Barricade, yaw: yaw, restoring: restored != null) != MapPlacementResult.Placed)
                return false;
            var root = new GameObject(kind.ToString());
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            float width = supportFloors.PlacementWidth;
            body.transform.localScale = kind == InstallationKind.Barricade ? new Vector3(width * .9f, 1, width * .4f) :
                new Vector3(width * .65f, 1, width * .65f);
            body.transform.localPosition = Vector3.up * .5f;
            var renderer = body.GetComponent<Renderer>();
            renderer.sharedMaterial = installationMaterial;
            var surface = new MaterialPropertyBlock();
            Color tint = kind switch
            {
                InstallationKind.Barricade => new Color(.60f, .63f, .70f),
                InstallationKind.RestSite or InstallationKind.FieldInfirmary => new Color(.32f, .71f, .47f),
                InstallationKind.Light or InstallationKind.Generator or InstallationKind.Campfire => new Color(.92f, .63f, .26f),
                InstallationKind.SupplyStorage => new Color(.66f, .47f, .27f),
                _ => new Color(.30f, .66f, .76f)
            };
            surface.SetColor("_BaseColor", tint);
            surface.SetColor("_Color", tint);
            renderer.SetPropertyBlock(surface);
            if (campfire) body.transform.localScale = new Vector3(width * .65f, .35f, width * .65f);
            if (kind == InstallationKind.Barricade)
            {
                var obstacle = root.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = body.transform.localPosition;
                obstacle.size = body.transform.localScale;
                obstacle.carving = true;
            }

            var built = root.AddComponent<InstalledStructure>();
            built.Initialize(this, kind, actor.InstallationOwner, item,
                restored?.baseMaximum ?? (InstalledStructure.FixedHealth(kind)
                    ? maximumHealth : maximumHealth * actor.InstallationHealthMultiplier),
                value =>
                {
                    if (value.WasDestroyed && item == null && kind == InstallationKind.Barricade &&
                        actor.HasTrait(CommonTrait.EngineerRebuild))
                        actor.InstallationOwner.SkillOrders.ReduceRemainingCooldown(
                            ClassSkills.EngineerBarricade, Time.timeAsDouble, .5);
                    if (value.Storage != null)
                        foreach (var items in value.Storage.DrainStorage())
                            supplyCrates.Add(new SupplyCrate(value.transform.position, items, equipmentPickupDistance, SupplySource.Dropped));
                    installations.Remove(value);
                    if (tankSupport && !MatchEnded && actor != null)
                        actor.InstallationOwner.SkillOrders.BeginSupportCooldown(ClassSkills.TankSupportSummon, Time.timeAsDouble);
                    if (radar) reconRadar.Remove(value.EntityId);
                    if (!value.TankUsesWalkingPosition) supportFloors.ReleasePlacement(footprint);
                    nextMarkerScan = 0;
                }, storage, recoveryMap: supportMap);
            installations.Add(built);
            if (campfire || surveyFacility || radar)
            {
                double lifetime = restored?.resources.Present == true ? restored.resources.lifetime :
                    campfire ? EquipmentContent.CampfireLifetime :
                    restored == null ? remaining : radar ? InstallationCheckpoint.LegacyRadarLifetime(restored.revealRadius)
                        : ClassSkills.SurveyFacilityRules.duration;
                built.SetExpiry(expiresAt, lifetime);
            }
            if (tankSupport)
            {
                built.InitializeTrainingTankSupport(ClassSkills.TankSupportRules, now, restored);
                built.TankPlacement = footprint;
                built.TankUsesWalkingPosition = tankWalkingPosition;
            }
            if (restored == null) Statistics?.InstallationWork(actor.InstallationOwner, placed: true);
            else built.RestoreInstallation(restored);
            if (surveyFacility)
            {
                float radius = restored?.revealRadius ?? revealRadius;
                // Saves from before the display feature carry zero instead of a radius snapshot.
                if (restored != null && radius == 0 &&
                    ClassSkills.SurveyFacility.TryRank(actor.InstallationOwner.Progression, out var learnedRank))
                    radius = learnedRank.AreaRadius;
                built.SetReveal(radius, expiresAt);
            }
            if (radar)
            {
                built.SetReveal(restored?.revealRadius ?? revealRadius, expiresAt);
                reconRadar.Add(new FlareVision.RevealArea(point, built.RevealRadius, expiresAt, true,
                    actor.InstallationOwner.UnitId, built.EntityId));
                nextMarkerScan = 0;
            }
            return true;
        }

        internal bool CanUseInstallation(Combatant actor, InstalledStructure value) => actor != null && actor.CanUseSkill &&
            actor.InstallationOwner?.HasExtracted == false &&
            value != null && value.Active && installations.Contains(value) && SameSupportFloor(actor.transform.position, value.transform.position) &&
            (actor.transform.position - value.transform.position).sqrMagnitude <= InstallationContact * InstallationContact;

        internal bool CanInteractWithInstallation(Combatant actor, InstalledStructure value) =>
            CanUseInstallation(actor, value) &&
            (value.Kind is not (InstallationKind.SupplyStorage or InstallationKind.RestSite or InstallationKind.FieldInfirmary) ||
                CanReachInstalledGround(actor.InstallationOwner.Navigation, value.transform.position));

        private bool CanReachInstalledGround(UnitNavigation navigation, Vector3 point) =>
            // Map01's baked walking surface can be .25 m above the authored ground.
            navigation.TrySpawnPosition(point, .3f, out var contact) && SameSupportFloor(point, contact) &&
            navigation.CanReachDirectly(contact);

        internal bool TransferInstallationStorage(Combatant actor, InstalledStructure value, bool deposit, int slot)
        {
            if (MatchEnded || value?.Storage == null || !CanInteractWithInstallation(actor, value)) return false;
            var bag = actor.InstallationOwner.Inventory;
            return deposit ? bag.TransferStorageItem(value.Storage, slot) : value.Storage.TransferStorageItem(bag, slot);
        }

        internal bool CanPlanRecovery(InstalledStructure value) => IsProductionSurvival && !MatchEnded &&
            value != null && value.Active && value.Item != null && value.Owner != null &&
            squad.Contains(value.Owner) && InstalledStructure.SupportsRecoveryPlanning(value.Kind);

        internal bool SetRecoveryPlanned(InstalledStructure value, bool planned)
        {
            if (!CanPlanRecovery(value) || !installations.Contains(value)) return false;
            value.RecoveryPlanned = planned;
            return true;
        }

        internal bool BeginRecovery(Combatant actor, InstalledStructure value, double now)
        {
            if (!CanInteractWithInstallation(actor, value) || !value.Recoverable ||
                !value.HasSupportRecoverySpace(actor.InstallationOwner.Inventory)) return false;
            actor.SetOrder(Order.Stop);
            installationOrders[actor] = InstallationOrder.Recover(value, now);
            return true;
        }

        private bool CanContinueRecovery(Combatant actor, InstalledStructure value) =>
            CanInteractWithInstallation(actor, value) &&
            (!InstalledStructure.SupportsRecoveryPlanning(value.Kind) ||
                (value.Recoverable && value.HasSupportRecoverySpace(actor.InstallationOwner.Inventory)));

        private bool IsAlliedRepairTarget(InstalledStructure value) =>
            value != null && value.Active && value.Owner != null && squad.Contains(value.Owner);

        private bool CanRepairInstallation(Combatant actor, InstalledStructure value) =>
            CanTargetManualRepair(actor, value) &&
            (actor.transform.position - value.transform.position).sqrMagnitude <= InstallationContact * InstallationContact;

        internal bool CanTargetManualRepair(Combatant actor, InstalledStructure value) =>
            IsAlliedRepairTarget(value) && IsRegisteredRepairTarget(value) && actor.CanUseSkill &&
            actor.InstallationOwner?.HasExtracted == false && actor.CanRepairInstallations && actor.Energy > 0 &&
            value.Health < value.MaximumHealth && SameSupportFloor(actor.transform.position, value.transform.position);

        internal bool CanWorkOnRepair(Combatant actor, InstalledStructure value) =>
            CanTargetManualRepair(actor, value) && CanWorkAtInstallation(actor.transform.position, value.transform.position,
                value.Kind, value.transform.eulerAngles.y);

        internal bool BeginRepair(Combatant actor, InstalledStructure value)
        {
            if (!CanWorkOnRepair(actor, value)) return false;
            installationOrders[actor] = new InstallationOrder { Action = InstallationAction.Repair, Target = value };
            return true;
        }

        internal bool CanBeginCharging(Combatant actor, InstalledStructure value) =>
            value?.Kind == InstallationKind.Generator && CanUseInstallation(actor, value) &&
            value.Energy > 0 && actor.Energy < actor.MaximumEnergy && !value.Charging.Contains(actor);

        internal bool BeginCharging(Combatant actor, InstalledStructure value)
        {
            if (!CanBeginCharging(actor, value)) return false;
            actor.SetOrder(Order.Stop);
            value.Charging.Add(actor);
            return true;
        }

        internal string InstallationActionLabel(Combatant actor)
        {
            if (actor == null) return null;
            if (installationOrders.TryGetValue(actor, out var order))
                return order.Action switch
                {
                    InstallationAction.Place => order.Approaching ? "InstallationApproaching" : "InventoryInstalling",
                    InstallationAction.Recover => "InstallationRecovering",
                    _ => order.Approaching ? "InstallationApproachingRepair" : "InstallationRepairing"
                };
            foreach (var value in installations)
                if (value.Charging.Contains(actor)) return "InstallationCharging";
            return null;
        }

        internal (bool Recovering, double Remaining)? SupportInstallationProgress(Combatant actor, double now)
        {
            if (actor == null || !installationOrders.TryGetValue(actor, out var order) ||
                order.Approaching || !ShowsSupportInstallationFeedback(order)) return null;
            return (order.Action == InstallationAction.Recover, Math.Max(0, order.EndsAt - now));
        }

        private static bool ShowsSupportInstallationFeedback(InstallationOrder order) =>
            (order.Action == InstallationAction.Place ? order.Item.Definition.Installation :
                order.Action == InstallationAction.Recover ? order.Target?.Kind : null) is
                InstallationKind.RestSite or InstallationKind.FieldInfirmary or InstallationKind.Campfire or InstallationKind.SupplyStorage;

        private static void ReportInstallationResult(Combatant actor, InstallationOrder order, InstallationWorkResult result)
        {
            if (ShowsSupportInstallationFeedback(order))
                actor.InstallationOwner?.ReportInstallationWork(result);
        }

        internal void CancelFacilityUse(InstalledStructure facility)
        {
            // Removal can occur while AdvanceInstallations is iterating its own actor list.
            List<Combatant> affected = null;
            foreach (var (actor, order) in installationOrders)
                if (order.Target == facility) (affected ??= new List<Combatant>()).Add(actor);
            if (affected != null)
                foreach (var actor in affected) CancelInstallationOrder(actor);

            foreach (var member in squad) member.SkillOrders.CancelFacilityRepair(facility);
        }

        internal bool CancelInstallationOrder(Combatant actor, bool stopApproach = true)
        {
            bool cancelled = installationOrders.Remove(actor, out var order);
            if (cancelled)
            {
                if (order.Approaching && stopApproach && actor.Current == Order.Move)
                    actor.ApplyOrder(Order.Stop, null);
                if (order.AutomaticRepair) actor.InstallationOwner.SkillOrders.MarkManualOrder();
                ReportInstallationResult(actor, order, InstallationWorkResult.Interrupted);
            }
            foreach (var value in installations) cancelled |= value.Charging.Remove(actor);
            return cancelled;
        }

        private static bool CanContinueInstallation(Combatant actor, bool approaching = false) => actor != null && actor.CanUseSkill &&
            actor.Current == (approaching ? Order.Move : Order.Stop) && actor.InstallationOwner?.HasExtracted == false;

        internal void AdvanceInstallations(double now, float seconds)
        {
            if (seconds <= 0) return;
            AdvanceRadioNetworks(now);
            for (int index = installations.Count - 1; index >= 0; index--)
            {
                var value = installations[index];
                if (value.Timed && value.ExpiresAt <= now)
                {
                    if (value.Kind == InstallationKind.Campfire && value.Active)
                    {
                        // Recovery updates may run after the installation has been removed this frame.
                        if (campfireExpiryFrame != Time.frameCount)
                        {
                            campfiresExpiredThisFrame.Clear();
                            campfireExpiryFrame = Time.frameCount;
                        }
                        var (radius, rate) = value.RecoveryArea;
                        campfiresExpiredThisFrame.Add((value.transform.position, radius, rate, value.ExpiresAt));
                    }
                    value.Remove();
                }
                else if (value.Kind == InstallationKind.TrainingTankSupport)
                    value.AdvanceTrainingTankSupport(now - seconds, seconds, value.Owner.Progression.SkillRank(GrowthSkill.Training));
                else value.ClampHealthToCurrentMaximum();
            }
            installationActors.Clear();
            installationActors.AddRange(installationOrders.Keys);
            foreach (var actor in installationActors)
            {
                if (!installationOrders.TryGetValue(actor, out var order)) continue;
                bool canContinue = order.Action switch
                {
                    InstallationAction.Place => CanContinueSupportPlacement(actor, order, now),
                    InstallationAction.Recover => CanContinueRecovery(actor, order.Target),
                    InstallationAction.Repair => order.AutomaticRepair
                        ? CanContinueAutomaticRepair(actor, order)
                        : CanWorkOnRepair(actor, order.Target),
                    _ => true
                };
                if (!CanContinueInstallation(actor, order.Approaching) || !canContinue)
                {
                    CancelInstallationOrder(actor);
                    continue;
                }

                if (order.Approaching)
                {
                    bool inContact = order.Action == InstallationAction.Repair ? CanWorkOnRepair(actor, order.Target)
                        : CanWorkAtInstallation(actor.transform.position, order.Point, order.Item.Definition.Installation, order.Yaw);
                    if (inContact)
                    {
                        actor.ApplyOrder(Order.Stop, null);
                        order.Approaching = false;
                        if (order.Item != null) order.EndsAt = now + order.Item.Definition.Duration;
                    }
                    else if (actor.InstallationOwner.Navigation.PathFinished(out _)) CancelInstallationOrder(actor);
                    continue;
                }

                if (order.Action == InstallationAction.Repair)
                {
                    if (!CanWorkOnRepair(actor, order.Target))
                    {
                        if (!order.AutomaticRepair || !StartAutomaticRepairApproach(actor, order))
                            CancelInstallationOrder(actor);
                        continue;
                    }
                    double availableEnergy = order.AutomaticRepair ? AutomaticRepairEnergy(actor) : actor.Energy;
                    double duration = InstallationRepairDuration(order.Target, availableEnergy, seconds);
                    if (duration <= 0 || !actor.TrySpendEnergy(InstallationRepairEnergyPerSecond * duration))
                        installationOrders.Remove(actor);
                    else
                    {
                        double before = order.Target.Health;
                        order.Target.Heal(InstallationRepairHealthPerSecond * duration);
                        Statistics?.InstallationWork(actor.InstallationOwner, placed: false, repaired: order.Target.Health - before);
                        if (order.AutomaticRepair && duration >= availableEnergy / InstallationRepairEnergyPerSecond)
                            CancelInstallationOrder(actor);
                    }
                    continue;
                }

                if (now < order.EndsAt) continue;
                installationOrders.Remove(actor);
                var result = InstallationWorkResult.Interrupted;
                if (order.Action == InstallationAction.Place)
                {
                    var item = order.Item;
                    if (actor.InstallationOwner.Inventory.TryUsePointItem(actor, order.Slot, item,
                            definition => CreateInstallation(actor, definition.Installation.Value, order.Point, order.Yaw, definition.Magnitude, item)))
                        result = InstallationWorkResult.Placed;
                }
                else if (order.Action == InstallationAction.Recover && CompleteRecovery(actor, order.Target))
                    result = InstallationWorkResult.Recovered;
                ReportInstallationResult(actor, order, result);
            }

            foreach (var value in installations)
            {
                value.Advance(seconds);
                if (value.Charging.Count > 0) AdvanceCharging(value, seconds);
            }
            foreach (var companion in repairCompanions.Values) companion.Advance(seconds);
        }

        private bool CanContinueCharging(Combatant actor, InstalledStructure value) =>
            CanUseInstallation(actor, value) && actor.Current == Order.Stop &&
            !actor.InstallationOwner.Inventory.IsUsing && actor.Energy < actor.MaximumEnergy;

        private void AdvanceCharging(InstalledStructure value, float seconds)
        {
            value.Charging.RemoveAll(actor => !CanContinueCharging(actor, value));
            double remaining = value.GeneratorChargeShare(seconds, 1);
            while (remaining > 0 && value.Charging.Count > 0)
            {
                int recipients = value.Charging.Count;
                double share = remaining / recipients;
                for (int index = recipients - 1; index >= 0; index--)
                {
                    var actor = value.Charging[index];
                    double missing = actor.MaximumEnergy - actor.Energy;
                    if (missing > share) continue;
                    double delivered = value.TransferEnergy(missing);
                    actor.ReceiveInstallationEnergy(delivered, value.Owner);
                    remaining -= delivered;
                    value.Charging.RemoveAt(index);
                }
                if (value.Charging.Count != recipients) continue;

                foreach (var actor in value.Charging)
                    actor.ReceiveInstallationEnergy(value.TransferEnergy(share), value.Owner);
                break;
            }
            if (value.Energy <= 0) value.Charging.Clear();
        }

        private static bool CompleteRecovery(Combatant actor, InstalledStructure value) =>
            value.TryRecoverTo(actor.InstallationOwner.Inventory);

        internal double CampfireRecoveryAt(Vector3 point, double now) =>
            InstallationRecoveryAt(InstallationKind.Campfire, point, now);

        internal double CampfireRecoveryDuring(Vector3 point, double start, double end, bool frameTimed)
        {
            if (MatchEnded || Weather == null ||
                (installations.Count == 0 && campfireExpiryFrame != Time.frameCount)) return 0;
            if (!frameTimed)
                return Weather.ActiveKind == WeatherKind.Snow ? CampfireRecoveryWhileSnowing(point, start, end) : 0;

            // Translate the recovery frame into the weather timeline, even if weather has not updated yet.
            double offset = Weather.Elapsed - weatherClockAnchor;
            double weatherStart = Math.Max(0, start + offset);
            double weatherEnd = end + offset;
            double recovered = 0;
            while (weatherStart < weatherEnd)
            {
                var (until, nextInterval) = Weather.SnowWindow(weatherStart);
                double activeEnd = Math.Min(until, weatherEnd);
                if (activeEnd > weatherStart)
                    recovered += CampfireRecoveryWhileSnowing(point, weatherStart - offset, activeEnd - offset);
                weatherStart = nextInterval;
            }
            return recovered;
        }

        private double CampfireRecoveryWhileSnowing(Vector3 point, double start, double end)
        {
            double recovered = 0;
            while (start < end)
            {
                float strongest = 0;
                double expiresAt = start;
                foreach (var campfire in installations)
                {
                    float rate = campfire.RecoveryRateAt(InstallationKind.Campfire, point, start);
                    Consider(campfire.transform.position, rate, campfire.ExpiresAt);
                }
                if (campfireExpiryFrame == Time.frameCount)
                    foreach (var fire in campfiresExpiredThisFrame)
                        if ((fire.Point - point).sqrMagnitude <= fire.Radius * fire.Radius)
                            Consider(fire.Point, fire.Rate, fire.ExpiresAt);
                if (strongest <= 0) break;

                double until = Math.Min(end, expiresAt);
                recovered += strongest * (until - start);
                start = until;

                void Consider(Vector3 source, float rate, double expiry)
                {
                    if (rate <= 0 || expiry <= start || rate < strongest ||
                        (rate == strongest && expiry <= expiresAt) || !SameSupportFloor(source, point)) return;
                    strongest = rate;
                    expiresAt = expiry;
                }
            }
            return recovered;
        }

        internal float InstallationRecoveryAt(InstallationKind kind, Vector3 point, double now) =>
            InstallationRecoverySourceAt(kind, point, now).Rate;

        internal bool CampfireWarming(InstalledStructure campfire, double now) =>
            FacilityRecoveryEnabled(InstallationKind.Campfire) &&
            campfire.RecoveryRateAt(InstallationKind.Campfire, campfire.transform.position, now) > 0;

        private bool FacilityRecoveryEnabled(InstallationKind kind) =>
            !MatchEnded && (kind != InstallationKind.Campfire || Weather?.ActiveKind == WeatherKind.Snow);

        internal (float Rate, SquadUnit Owner) InstallationRecoverySourceAt(InstallationKind kind, Vector3 point, double now)
        {
            if (!FacilityRecoveryEnabled(kind)) return default;
            (float Rate, SquadUnit Owner) strongest = default;
            foreach (var value in installations)
            {
                float rate = value.RecoveryRateAt(kind, point, now);
                if (rate > strongest.Rate && SameSupportFloor(value.transform.position, point))
                    strongest = (rate, value.Owner);
            }
            return strongest;
        }

        private static bool ExplorationLightCovers(Vector3 point, List<InstalledStructure> lights)
        {
            foreach (var light in lights)
                if (light.Illuminates(point)) return true;
            return false;
        }

        private bool InstallationLightCovers(Vector3 point)
        {
            foreach (var value in installations)
                if (value.Illuminates(point) && SameSupportFloor(value.transform.position, point)) return true;
            return false;
        }
    }
}
