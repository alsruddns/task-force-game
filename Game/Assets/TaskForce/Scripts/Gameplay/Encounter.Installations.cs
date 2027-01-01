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
            internal bool AutomaticRepair;

            internal static InstallationOrder Place(int slot, ItemInstance item, Vector3 point, float yaw, double now) =>
                new() { Action = InstallationAction.Place, Item = item, Slot = slot, Point = point, Yaw = yaw,
                    EndsAt = now + item.Definition.Duration };

            internal static InstallationOrder Recover(InstalledStructure target, double now) =>
                new() { Action = InstallationAction.Recover, Target = target, EndsAt = now + target.RetrievalPolicy.preparationSeconds };
        }

        private readonly List<InstalledStructure> installations = new();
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

        internal static double InstallationRepairDuration(InstalledStructure target, double availableEnergy, double seconds) =>
            Math.Min(seconds, Math.Min(availableEnergy, (target.MaximumHealth - target.Health) / InstallationRepairHealthPerSecond));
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

        private static bool IsOrdinarySupportPlacement(InstallationKind? kind) => IsLandSupportKit(kind) ||
            kind is InstallationKind.Barricade or InstallationKind.Light or InstallationKind.Generator or InstallationKind.Campfire;

        private bool CanContinueOrdinarySupportPlacement(Combatant actor, InstallationOrder order, double now) =>
            CanContinueSupportKitPlacement(actor.InstallationOwner?.Inventory, actor.transform.position, order) &&
            CanPlaceInstallationAt(supportFloors, actor.transform.position, order.Point, now,
                order.Item.Definition.Installation, order.Yaw);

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
            internal SkillRankData Rank;
            internal double EndsAt;
            internal GameObject Marker;
            internal MapFloorRules.Footprint Footprint;
        }

        private readonly List<RadioNetworkMarker> radioNetworks = new();

        internal bool CanPlaceRadioNetwork(Combatant actor, Vector3 point, double now)
        {
            if (actor.ClassRole != ClassSkills.Radio || !CanPlaceInstallation(actor, point)) return false;
            string owner = actor.InstallationOwner.UnitId;
            foreach (var network in radioNetworks)
                if (network.State.owner == owner && network.EndsAt > now) return false;
            return true;
        }

        internal bool PlaceRadioNetwork(Combatant actor, Vector3 point, int rank, double now)
        {
            if (!CanPlaceRadioNetwork(actor, point, now) || !ClassSkills.RadioNetwork.TryGetRank(rank, out var data))
                return false;
            return CreateRadioNetwork(new RadioNetworkCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), owner = actor.InstallationOwner.UnitId,
                floor = supportFloors.FloorAt(point), rank = rank, position = point, remaining = data.Duration,
                health = data.InstallationHealth, maximumHealth = data.InstallationHealth
            }, now);
        }

        private bool CreateRadioNetwork(RadioNetworkCheckpoint state, double now)
        {
            double endsAt = now + state.remaining;
            if (!ClassSkills.RadioNetwork.TryGetRank(state.rank, out var rank) ||
                supportFloors == null || supportFloors.ReservePlacement(state.position, now, endsAt,
                    out var footprint) != MapPlacementResult.Placed) return false;

            // Legacy saves recorded the footprint and remaining time before tower HP existed.
            if (state.maximumHealth == 0)
                state.health = state.maximumHealth = rank.InstallationHealth;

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
                State = state, Rank = rank, EndsAt = endsAt, Footprint = footprint, Marker = marker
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
                    (network.State.position - point).sqrMagnitude > network.Rank.AreaRadius * network.Rank.AreaRadius)
                    continue;

                float candidate = network.Rank.CooldownReduction;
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
                    health = state.health, maximumHealth = state.maximumHealth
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
            rank.InstallationPreview is { } rules && CanPlaceInstallation(actor, point) &&
            EngineerFacilitiesOwned(actor.InstallationOwner, kind) < rules.SimultaneousLimit;

        internal bool PlaceEngineerFacility(Combatant actor, InstallationKind kind, Vector3 point, float yaw, SkillRankData rank) =>
            CanPlaceEngineerFacility(actor, kind, point, rank) &&
            CreateInstallation(actor, kind, point, yaw, rank.InstallationHealth);

        internal bool CanPlaceSkillBarricade(Combatant actor, Vector3 point, float yaw = 0) =>
            CanPlaceInstallation(actor, point, InstallationKind.Barricade, yaw) && SkillBarricadesOwned(actor.InstallationOwner) < BarricadeLimit;

        internal bool PlaceSkillBarricade(Combatant actor, Vector3 point, float yaw, int life) =>
            CanPlaceSkillBarricade(actor, point, yaw) && CreateInstallation(actor, InstallationKind.Barricade, point, yaw, life);

        internal bool BeginItemInstallation(Combatant actor, int slot, ItemInstance item, Vector3 point, float yaw, double now)
        {
            if (item?.Definition.Installation == null || actor.InstallationOwner?.Inventory?.At(slot) != item ||
                (item.Definition.Installation == InstallationKind.OccupiedStation && !SupportsOccupiedStation) ||
                !CanPlaceInstallation(actor, point, item.Definition.Installation, yaw) || !float.IsFinite(yaw)) return false;
            actor.SetOrder(Order.Stop);
            installationOrders[actor] = InstallationOrder.Place(slot, item, point, yaw, now);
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

        internal bool CanPlaceSurveyFacility(Combatant actor, Vector3 point, double now)
        {
            if (!IsolatedRoleRoster || MatchEnded || supportFloors == null || !CheckpointNumber.Vector(point)) return false;
            var origin = actor.transform.position;
            float reach = ClassSkills.SurveyFacilityRules.reach;
            if ((point - origin).sqrMagnitude > reach * reach || supportFloors.FloorAt(point) != supportFloors.FloorAt(origin) ||
                supportFloors.CheckPlacement(point, now) != MapPlacementResult.Placed) return false;
            foreach (var value in installations)
                if (value.Kind == InstallationKind.SurveyFacility && value.Owner == actor.InstallationOwner &&
                    value.Active && value.ExpiresAt > now) return false;
            return true;
        }

        internal bool PlaceSurveyFacility(Combatant actor, Vector3 point, float yaw, SkillRankData rank) =>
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
                        InstallationKind.Light or InstallationKind.Generator or InstallationKind.Campfire or InstallationKind.TrainingTankSupport)) continue;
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
                    supportFloors.FloorAt(value.transform.position) <= supportFloors.DisplayedFloor)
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
            CanPlaceInstallation(actor, point) &&
            ReconRadarStatus(actor.InstallationOwner, Time.timeAsDouble).Active < ReconRadarLimit;

        internal bool PlaceReconRadar(Combatant actor, Vector3 point, float yaw, SkillRankData rank) =>
            CanPlaceReconRadar(actor, point) &&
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
            if (campfire || surveyFacility)
            {
                double lifetime = restored?.resources.Present == true ? restored.resources.lifetime :
                    campfire ? EquipmentContent.CampfireLifetime :
                    restored == null ? remaining : ClassSkills.SurveyFacilityRules.duration;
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
            (!InstalledStructure.SupportsRecoveryPlanning(value.Kind) || value.Recoverable);

        private bool IsAlliedRepairTarget(InstalledStructure value) =>
            value != null && value.Active && value.Owner != null && squad.Contains(value.Owner);

        private bool CanRepairInstallation(Combatant actor, InstalledStructure value) =>
            IsAlliedRepairTarget(value) && CanUseInstallation(actor, value) && actor.CanRepairInstallations &&
            actor.Energy > 0 && value.Health < value.MaximumHealth;

        internal bool BeginRepair(Combatant actor, InstalledStructure value)
        {
            if (!CanRepairInstallation(actor, value)) return false;
            installationOrders[actor] = new InstallationOrder { Action = InstallationAction.Repair, Target = value };
            return true;
        }

        internal bool BeginCharging(Combatant actor, InstalledStructure value)
        {
            if (!CanUseInstallation(actor, value) || value.Kind != InstallationKind.Generator ||
                value.Energy <= 0 || actor.Energy >= actor.MaximumEnergy) return false;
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
                    InstallationAction.Place => "InventoryInstalling",
                    InstallationAction.Recover => "InstallationRecovering",
                    _ => "InstallationRepairing"
                };
            foreach (var value in installations)
                if (value.Charging.Contains(actor)) return "InstallationCharging";
            return null;
        }

        internal (bool Recovering, double Remaining)? SupportInstallationProgress(Combatant actor, double now)
        {
            if (actor == null || !installationOrders.TryGetValue(actor, out var order) ||
                !ShowsSupportInstallationFeedback(order)) return null;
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

        internal bool CancelInstallationOrder(Combatant actor)
        {
            bool cancelled = installationOrders.Remove(actor, out var order);
            if (cancelled)
            {
                if (order.AutomaticRepair) actor.InstallationOwner.SkillOrders.MarkManualOrder();
                ReportInstallationResult(actor, order, InstallationWorkResult.Interrupted);
            }
            foreach (var value in installations) cancelled |= value.Charging.Remove(actor);
            return cancelled;
        }

        private static bool CanContinueInstallation(Combatant actor) => actor != null && actor.CanUseSkill &&
            actor.Current == Order.Stop && actor.InstallationOwner?.HasExtracted == false;

        internal void AdvanceInstallations(double now, float seconds)
        {
            if (seconds <= 0) return;
            AdvanceRadioNetworks(now);
            for (int index = installations.Count - 1; index >= 0; index--)
            {
                var value = installations[index];
                if (value.Timed && value.ExpiresAt <= now) value.Remove();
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
                    InstallationAction.Place when IsOrdinarySupportPlacement(order.Item?.Definition.Installation) =>
                        CanContinueOrdinarySupportPlacement(actor, order, now),
                    InstallationAction.Recover => CanContinueRecovery(actor, order.Target),
                    InstallationAction.Repair => order.AutomaticRepair
                        ? CanContinueAutomaticRepair(actor, order.Target)
                        : CanRepairInstallation(actor, order.Target),
                    _ => true
                };
                if (!CanContinueInstallation(actor) || !canContinue)
                {
                    installationOrders.Remove(actor);
                    ReportInstallationResult(actor, order, InstallationWorkResult.Interrupted);
                    continue;
                }

                if (order.Action == InstallationAction.Repair)
                {
                    double availableEnergy = order.AutomaticRepair ? AutomaticRepairEnergy(actor) : actor.Energy;
                    double duration = InstallationRepairDuration(order.Target, availableEnergy, seconds);
                    if (duration <= 0 || !actor.TrySpendEnergy(duration)) installationOrders.Remove(actor);
                    else
                    {
                        double before = order.Target.Health;
                        order.Target.Heal(InstallationRepairHealthPerSecond * duration);
                        Statistics?.InstallationWork(actor.InstallationOwner, placed: false, repaired: order.Target.Health - before);
                    }
                    continue;
                }

                if (now < order.EndsAt) continue;
                installationOrders.Remove(actor);
                var result = InstallationWorkResult.Interrupted;
                if (order.Action == InstallationAction.Place && CanPlaceInstallation(actor, order.Point, order.Item.Definition.Installation, order.Yaw))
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
            if (value.Charging.Count == 0) return;
            double share = value.GeneratorChargeShare(seconds, value.Charging.Count);
            foreach (var actor in value.Charging)
                actor.ReceiveInstallationEnergy(value.TransferEnergy(Math.Min(share, actor.MaximumEnergy - actor.Energy)), value.Owner);
            if (value.Energy <= 0) value.Charging.Clear();
            else value.Charging.RemoveAll(actor => actor.Energy >= actor.MaximumEnergy);
        }

        private static bool CompleteRecovery(Combatant actor, InstalledStructure value) =>
            value.TryRecoverTo(actor.InstallationOwner.Inventory);

        internal double CampfireRecoveryAt(Vector3 point, double now) =>
            InstallationRecoveryAt(InstallationKind.Campfire, point, now);

        internal float InstallationRecoveryAt(InstallationKind kind, Vector3 point, double now) =>
            InstallationRecoverySourceAt(kind, point, now).Rate;

        internal (float Rate, SquadUnit Owner) InstallationRecoverySourceAt(InstallationKind kind, Vector3 point, double now)
        {
            if (MatchEnded || (kind == InstallationKind.Campfire && Weather?.ActiveKind != WeatherKind.Snow)) return default;
            (float Rate, SquadUnit Owner) strongest = default;
            foreach (var value in installations)
            {
                float rate = value.RecoveryRateAt(kind, point, now);
                if (rate > strongest.Rate) strongest = (rate, value.Owner);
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
