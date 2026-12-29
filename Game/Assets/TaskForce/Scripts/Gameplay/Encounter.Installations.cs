using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    internal enum InstallationWorkResult { Interrupted, Placed, Recovered }

    public sealed partial class Encounter
    {
        private enum InstallationAction { Place, Recover, Repair }
        private sealed class InstallationOrder
        {
            internal InstallationAction Action;
            internal ItemInstance Item;
            internal InstalledStructure Target;
            internal Vector3 Point;
            internal float Yaw;
            internal int Slot;
            internal double EndsAt;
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
        internal const double InstallationRecoverySeconds = 2;
        private const float InstallationContact = UnitInventory.TransferDistance;
        private const int BarricadeLimit = 3;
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

        internal bool CanPlaceInstallation(Combatant actor, Vector3 point) => actor.CanUseSkill &&
            supportFloors != null && (point - actor.transform.position).sqrMagnitude <= PlacementReach * PlacementReach &&
            SameSupportFloor(actor.transform.position, point) &&
            supportFloors.CheckPlacement(point, Time.timeAsDouble) == MapPlacementResult.Placed;

        internal bool CanPlaceSkillBarricade(Combatant actor, Vector3 point)
        {
            if (!CanPlaceInstallation(actor, point)) return false;
            int count = 0;
            foreach (var value in installations)
                if (value.Kind == InstallationKind.Barricade && value.Item == null && value.Owner == actor.InstallationOwner)
                    count++;
            return count < BarricadeLimit;
        }

        internal bool PlaceSkillBarricade(Combatant actor, Vector3 point, float yaw, int life) =>
            CanPlaceSkillBarricade(actor, point) && CreateInstallation(actor, InstallationKind.Barricade, point, yaw, life);

        internal bool BeginItemInstallation(Combatant actor, int slot, ItemInstance item, Vector3 point, float yaw, double now)
        {
            if (item?.Definition.Installation == null || actor.InstallationOwner?.Inventory?.At(slot) != item ||
                (item.Definition.Installation == InstallationKind.OccupiedStation && !scheduledSeatQa) ||
                !CanPlaceInstallation(actor, point) || !float.IsFinite(yaw)) return false;
            actor.SetOrder(Order.Stop);
            installationOrders[actor] = new InstallationOrder
            {
                Action = InstallationAction.Place, Item = item, Slot = slot, Point = point, Yaw = yaw,
                EndsAt = now + item.Definition.Duration
            };
            return true;
        }

        internal bool CanPlaceReconRadar(Combatant actor, Vector3 point)
        {
            if (!CanPlaceInstallation(actor, point)) return false;
            double now = Time.timeAsDouble;
            int count = 0;
            foreach (var area in reconRadar.Areas)
                if (area.Owner == actor.InstallationOwner.UnitId && area.ExpiresAt > now &&
                    ++count >= ReconRadarLimit) return false;
            return true;
        }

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
            double expiresAt = radar || campfire
                ? now + (restored?.remaining ?? (campfire ? EquipmentContent.CampfireLifetime : remaining))
                : double.PositiveInfinity;
            if ((kind == InstallationKind.OccupiedStation && !scheduledSeatQa) ||
                !float.IsFinite(yaw) || supportFloors.ReservePlacement(point, now, expiresAt,
                    out var footprint) != MapPlacementResult.Placed) return false;
            var root = new GameObject(kind.ToString());
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            float width = supportFloors.PlacementWidth;
            body.transform.localScale = kind == InstallationKind.Barricade ? new Vector3(width * .9f, 1, width * .4f) :
                new Vector3(width * .65f, 1, width * .65f);
            body.transform.localPosition = Vector3.up * .5f;
            body.GetComponent<Renderer>().sharedMaterial = installationMaterial;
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
                radar ? maximumHealth : maximumHealth * actor.InstallationHealthMultiplier,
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
                    if (radar) reconRadar.Remove(value.EntityId);
                    supportFloors.ReleasePlacement(footprint);
                    nextMarkerScan = 0;
                }, storage);
            installations.Add(built);
            if (campfire) built.SetExpiry(expiresAt);
            if (restored == null) Statistics?.InstallationWork(actor.InstallationOwner, placed: true);
            else built.RestoreInstallation(restored);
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

        internal bool TransferInstallationStorage(Combatant actor, InstalledStructure value, bool deposit, int slot)
        {
            if (MatchEnded || value?.Storage == null || !CanUseInstallation(actor, value)) return false;
            var bag = actor.InstallationOwner.Inventory;
            return deposit ? bag.TransferStorageItem(value.Storage, slot) : value.Storage.TransferStorageItem(bag, slot);
        }

        internal bool BeginRecovery(Combatant actor, InstalledStructure value, double now)
        {
            if (!CanUseInstallation(actor, value) || !value.Recoverable) return false;
            actor.SetOrder(Order.Stop);
            installationOrders[actor] = new InstallationOrder { Action = InstallationAction.Recover, Target = value, EndsAt = now + InstallationRecoverySeconds };
            return true;
        }

        internal bool BeginRepair(Combatant actor, InstalledStructure value)
        {
            if (!CanUseInstallation(actor, value) || !actor.CanRepairInstallations || value.Health >= value.MaximumHealth)
                return false;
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
            if (cancelled) ReportInstallationResult(actor, order, InstallationWorkResult.Interrupted);
            foreach (var value in installations) cancelled |= value.Charging.Remove(actor);
            return cancelled;
        }

        private static bool CanContinueInstallation(Combatant actor) => actor != null && actor.CanUseSkill &&
            actor.Current == Order.Stop && actor.InstallationOwner?.HasExtracted == false;

        internal void AdvanceInstallations(double now, float seconds)
        {
            if (seconds <= 0) return;
            for (int index = installations.Count - 1; index >= 0; index--)
            {
                var value = installations[index];
                if (value.Timed && value.ExpiresAt <= now) value.Remove();
                else value.ClampHealthToCurrentMaximum();
            }
            installationActors.Clear();
            installationActors.AddRange(installationOrders.Keys);
            foreach (var actor in installationActors)
            {
                if (!installationOrders.TryGetValue(actor, out var order)) continue;
                if (!CanContinueInstallation(actor) ||
                    (order.Action != InstallationAction.Place && !CanUseInstallation(actor, order.Target)))
                {
                    installationOrders.Remove(actor);
                    ReportInstallationResult(actor, order, InstallationWorkResult.Interrupted);
                    continue;
                }

                if (order.Action == InstallationAction.Repair)
                {
                    double duration = Math.Min(seconds, Math.Min(actor.Energy, (order.Target.MaximumHealth - order.Target.Health) / 50));
                    if (duration <= 0 || !actor.TrySpendEnergy(duration)) installationOrders.Remove(actor);
                    else
                    {
                        double before = order.Target.Health;
                        order.Target.Heal(50 * duration);
                        Statistics?.InstallationWork(actor.InstallationOwner, placed: false, repaired: order.Target.Health - before);
                    }
                    continue;
                }

                if (now < order.EndsAt) continue;
                installationOrders.Remove(actor);
                var result = InstallationWorkResult.Interrupted;
                if (order.Action == InstallationAction.Place && CanPlaceInstallation(actor, order.Point))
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
        }

        private void AdvanceCharging(InstalledStructure value, float seconds)
        {
            value.Charging.RemoveAll(actor => !CanUseInstallation(actor, value) || actor.InstallationOwner.HasExtracted ||
                actor.Current != Order.Stop || actor.Energy >= actor.MaximumEnergy);
            if (value.Charging.Count == 0) return;
            double share = Math.Min(value.Energy, 10 * seconds) / value.Charging.Count;
            foreach (var actor in value.Charging)
                actor.ReceiveInstallationEnergy(value.TransferEnergy(Math.Min(share, actor.MaximumEnergy - actor.Energy)), value.Owner);
            if (value.Energy <= 0) value.Charging.Clear();
        }

        private static bool CompleteRecovery(Combatant actor, InstalledStructure value)
        {
            if (!value.Recoverable) return false;
            if (value.Item != null)
            {
                var item = value.Item;
                if (!actor.InstallationOwner.Inventory.TryStore(item)) return false;
                item.InstallationHealth = Math.Min(value.Health, value.BaseMaximumHealth);
                item.InstallationMaximum = value.BaseMaximumHealth;
                item.InstallationEnergy = value.Energy;
            }
            value.Remove();
            return true;
        }

        internal double CampfireRecoveryAt(Vector3 point, double now) =>
            InstallationRecoveryAt(InstallationKind.Campfire, point, now);

        internal float InstallationRecoveryAt(InstallationKind kind, Vector3 point, double now)
        {
            if (MatchEnded || (kind == InstallationKind.Campfire && Weather?.ActiveKind != WeatherKind.Snow)) return 0;
            var (radius, rate) = EquipmentContent.InstallationRecovery(kind);
            if (rate == 0) return 0;
            foreach (var value in installations)
                if (value.Kind == kind && value.Active && value.ExpiresAt > now &&
                    (value.transform.position - point).sqrMagnitude <= radius * radius)
                    return rate;
            return 0;
        }

        private bool InstallationLightCovers(Vector3 point)
        {
            foreach (var value in installations)
                if (value.Illuminates(point) && SameSupportFloor(value.transform.position, point)) return true;
            return false;
        }
    }
}
