using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [System.Serializable]
    internal sealed class StaticSupportCheckpoint
    {
        public string id, owner;
        public Vector3 position, destination;
        public bool hasDestination, endsOnArrival;
        public int floor;
        public double remaining, duration;
        [System.Runtime.Serialization.OptionalField] public double health, maximumHealth;
        public float radius;

        internal bool ValidMovement => floor >= 0 && (!endsOnArrival || hasDestination) &&
            (!hasDestination || (floor > 0 && CheckpointNumber.Vector(destination)));
        internal bool LegacyHealth => health == 0 && maximumHealth == 0;
        internal bool ValidHealth => LegacyHealth || (double.IsFinite(maximumHealth) && maximumHealth > 0 &&
            double.IsFinite(health) && health > 0 && health <= maximumHealth);

        internal bool LegacyTuning => radius == 0 && duration == 0;
        internal bool ValidTuning => LegacyTuning ||
            (float.IsFinite(radius) && radius > 0 && double.IsFinite(duration) && duration > 0 &&
                remaining <= duration + .000001);
    }

    [Serializable]
    internal sealed class NeutralManaCheckpoint
    {
        public string id, profile;
        public Vector3 position;
        public double current;

        internal bool Valid => MonsterManaProfile.IsPracticeProfile(profile) && CheckpointNumber.Vector(position) &&
            MonsterMana.ValidSnapshot(MonsterManaProfile.For(profile), MonsterManaProfile.For(profile).Maximum > 0, current);
    }

    internal sealed class NeutralManaPractice
    {
        internal Guid Id { get; }
        internal Vector3 Position { get; }
        internal string Profile { get; }
        internal double Current => mana.Current;
        internal int Maximum => mana.Profile.Maximum;
        private MonsterMana mana;

        internal NeutralManaPractice(Guid id, Vector3 position, string profile)
        {
            Id = id;
            Position = position;
            Profile = profile;
            mana = new MonsterMana(MonsterManaProfile.For(profile));
        }

        internal void Recover(double seconds) => mana.Recover(seconds);
        internal bool Reduce(double amount) => mana.TryReduce(amount);
        internal bool Restore(double current) => mana.Restore(Maximum > 0, current);
    }

    public sealed partial class Encounter
    {
        private readonly List<NeutralManaPractice> manaPractice = new();
        internal IReadOnlyList<NeutralManaPractice> ManaPracticeMarkers => manaPractice;

        internal bool TryAddNeutralManaPractice(Vector3 point, string profile)
        {
            if (!IsolatedRoleRoster || MatchEnded || !MonsterManaProfile.IsPracticeProfile(profile) ||
                !IsManaPracticePoint(point)) return false;
            manaPractice.Add(new NeutralManaPractice(Guid.NewGuid(), point, profile));
            return true;
        }

        private bool IsManaPracticePoint(Vector3 point) => supportFloors != null &&
            supportFloors.TryResolveAreaFloor(point, out _);

        internal (int Count, double Current, int Maximum) ManaPracticeStatus(Vector3 origin, float radius)
        {
            int count = 0, maximum = 0;
            double current = 0;
            foreach (var marker in manaPractice)
            {
                if (!InManaPracticeRange(marker.Position, origin, radius)) continue;
                count++;
                current += marker.Current;
                maximum += marker.Maximum;
            }
            return (count, current, maximum);
        }

        internal bool HasManaInReductionArea(Vector3 origin, float radius)
        {
            foreach (var actor in Actors)
                if (HasCreatureManaInArea(actor, origin, radius)) return true;
            foreach (var marker in manaPractice)
                if (marker.Current > 0 && InManaPracticeRange(marker.Position, origin, radius)) return true;
            return false;
        }

        internal bool ReduceManaInArea(Vector3 origin, float radius, int amount)
        {
            bool changed = false;
            foreach (var actor in Actors)
                if (HasCreatureManaInArea(actor, origin, radius)) changed |= actor.TryReduceMonsterMana(amount);
            foreach (var marker in manaPractice)
                if (InManaPracticeRange(marker.Position, origin, radius)) changed |= marker.Reduce(amount);
            return changed;
        }

        private bool HasCreatureManaInArea(Combatant actor, Vector3 origin, float radius) =>
            actor != null && actor.isActiveAndEnabled && actor.Monster != null && actor.MonsterManaStatus.Current > 0 &&
            InManaPracticeRange(actor.transform.position, origin, radius) && SameSupportFloor(origin, actor.transform.position);

        private static bool InManaPracticeRange(Vector3 point, Vector3 origin, float radius) =>
            (MapRoute.Flat(point) - MapRoute.Flat(origin)).sqrMagnitude <= radius * radius;

        internal void AdvanceManaPractice(double seconds)
        {
            foreach (var marker in manaPractice) marker.Recover(seconds);
        }

        private NeutralManaCheckpoint[] CaptureManaPractice()
        {
            if (manaPractice.Count == 0) return null;
            var rows = new NeutralManaCheckpoint[manaPractice.Count];
            for (int i = 0; i < rows.Length; i++)
            {
                var marker = manaPractice[i];
                rows[i] = new NeutralManaCheckpoint
                {
                    id = marker.Id.ToString("N"), profile = marker.Profile, position = marker.Position, current = marker.Current
                };
            }
            return rows;
        }
        private readonly List<(Combatant Owner, Combatant Target, Guid TargetId, int Rank, float Radius)> creatureLinks = new();

        private int CreatureLinkIndex(SquadUnit owner) => owner == null
            ? -1 : creatureLinks.FindIndex(link => link.Owner.InstallationOwner == owner);

        private static bool CreatureLinkTargetValid(Combatant target, Guid id) =>
            target != null && target.CanReceiveMatchEffects && target.WorldEntityId == id;

        internal bool HasCreatureLink(SquadUnit owner)
        {
            int index = CreatureLinkIndex(owner);
            return index >= 0 && CreatureLinkTargetValid(creatureLinks[index].Target, creatureLinks[index].TargetId);
        }

        internal bool TryAddCreatureLink(Combatant owner, Combatant target, int rank)
        {
            if (CreatureLinkIndex(owner.InstallationOwner) >= 0 ||
                !ClassSkills.CreatureLink.TryGetRank(rank, out _)) return false;

            if (!target.TryGetComponent<Collider>(out var body)) body = target.GetComponentInChildren<Collider>();
            var extents = body != null ? body.bounds.extents : Vector3.zero;
            float radius = Mathf.Max(extents.x, extents.z);
            if (radius <= 0 && target.GetComponentInChildren<Renderer>() is { } model)
            {
                extents = model.bounds.extents;
                radius = Mathf.Max(extents.x, extents.z);
            }
            if (radius <= 0) return false;
            creatureLinks.Add((owner, target, target.WorldEntityId, rank, radius));
            InvalidateExplorationShade();
            return true;
        }

        internal bool TryCompleteCreatureLink(Combatant owner, double now)
        {
            int index = CreatureLinkIndex(owner.InstallationOwner);
            if (index < 0) return false;

            var link = creatureLinks[index];
            bool valid = CreatureLinkTargetValid(link.Target, link.TargetId) &&
                ClassSkills.CreatureLink.TryGetRank(link.Rank, out _);
            EndCreatureLink(index, now);
            if (!valid) return false;

            ClassSkills.CreatureLink.TryGetRank(link.Rank, out var rank);
            Vector3 point = link.Target.CreatureMarkerPosition;
            var classification = ClassSkills.CreatureLink.DamageClassification;
            owner.ApplyMonsterAreaHealthStatus(point, CheckpointFloor(point), rank.AreaRadius,
                rank.AreaHealthLoss, classification, resultEffectId: ClassSkills.CreatureLinkId,
                typedBonus: owner.CreatureLinkAreaHpBonus());
            return true;
        }

        private void EndCreatureLink(int index, double now)
        {
            var link = creatureLinks[index];
            creatureLinks.RemoveAt(index);
            if (!MatchEnded)
                link.Owner.InstallationOwner.SkillOrders.BeginSupportCooldown(ClassSkills.CreatureLink, now);
            InvalidateExplorationShade();
        }

        private void EndCreatureLinksFor(Combatant target, double now)
        {
            for (int i = creatureLinks.Count - 1; i >= 0; i--)
                if (creatureLinks[i].Target == target) EndCreatureLink(i, now);
        }

        private void AdvanceCreatureLinks(double now)
        {
            for (int i = creatureLinks.Count - 1; i >= 0; i--)
                if (!CreatureLinkTargetValid(creatureLinks[i].Target, creatureLinks[i].TargetId)) EndCreatureLink(i, now);
        }

        internal Vector3? VisibleCreatureLinkPoint(SquadUnit owner)
        {
            int index = CreatureLinkIndex(owner);
            if (index < 0) return null;
            var link = creatureLinks[index];
            if (!CreatureLinkTargetValid(link.Target, link.TargetId)) return null;
            Vector3 point = link.Target.CreatureMarkerPosition;
            return MapSurfaceDisplayed(point) ? point : null;
        }

        private bool CreatureLinkCovers(Vector3 point)
        {
            if (MatchEnded) return false;
            foreach (var link in creatureLinks)
            {
                if (!CreatureLinkTargetValid(link.Target, link.TargetId)) continue;
                Vector3 center = link.Target.CreatureMarkerPosition;
                var sight = new SquadVision.ObserverSight(center, CheckpointFloor(center), link.Radius);
                if (squadVision.CanSeeFromExplorationObserver(point, sight)) return true;
            }
            return false;
        }

        private void CopyCreatureLinkSight(List<SquadVision.ObserverSight> observers)
        {
            foreach (var link in creatureLinks)
            {
                if (!CreatureLinkTargetValid(link.Target, link.TargetId)) continue;
                Vector3 point = link.Target.CreatureMarkerPosition;
                observers.Add(new SquadVision.ObserverSight(point, CheckpointFloor(point), link.Radius));
            }
        }

        private CreatureLinkCheckpoint[] CaptureCreatureLinks()
        {
            if (creatureLinks.Count == 0) return null;
            var rows = new CreatureLinkCheckpoint[creatureLinks.Count];
            for (int i = 0; i < rows.Length; i++)
            {
                var link = creatureLinks[i];
                rows[i] = new CreatureLinkCheckpoint
                {
                    owner = link.Owner.InstallationOwner.UnitId, creature = link.TargetId.ToString("N"), rank = link.Rank
                };
            }
            return rows;
        }

        private bool RestoreCreatureLinks(CreatureLinkCheckpoint[] saved, IReadOnlyDictionary<string, Combatant> allies)
        {
            if (saved == null) return true;
            foreach (var row in saved)
            {
                var id = Guid.ParseExact(row.creature, "N");
                var target = Actors.Find(actor => actor != null && actor.Enemy && actor.WorldEntityId == id);
                if (!CreatureLinkTargetValid(target, id) || !TryAddCreatureLink(allies[row.owner], target, row.rank)) return false;
            }
            return true;
        }

        private readonly List<(InstalledStructure Site, SquadVision.ObserverSight Sight, double Duration, double ExpiresAt,
            Vector3? Destination, bool EndsOnArrival)> staticSupport = new();

        internal bool IsStaticSupportOnDisplayedMap(Guid id, double now)
        {
            foreach (var marker in staticSupport)
                if (marker.Site.EntityId == id && marker.Site.Active && marker.ExpiresAt > now)
                    return supportFloors?.IsExplorationFloorDisplayed(marker.Sight.Origin, marker.Sight.Floor) == true;
            return false;
        }

        internal bool CanEndStaticSupportOnArrival(Guid id, double now) =>
            IsStaticSupportOnDisplayedMap(id, now) &&
            staticSupport.Exists(marker => marker.Site.EntityId == id && !marker.EndsOnArrival &&
                marker.Site.Owner != null && !marker.Site.Owner.HasExtracted &&
                marker.Site.Owner.Progression.SkillRank(GrowthSkill.R) == GrowthInvestment.Limit);

        internal bool TryMoveStaticSupport(Guid id, Vector2 mapPoint, double now, bool endOnArrival = false)
        {
            if (!IsolatedRoleRoster || MatchEnded || supportFloors == null ||
                !supportFloors.TryDisplayedTerrainSurface(mapPoint, out var destination, out int floor)) return false;

            int index = staticSupport.FindIndex(marker => marker.Site.EntityId == id);
            if (index < 0 || !IsStaticSupportOnDisplayedMap(id, now)) return false;
            var marker = staticSupport[index];
            if (marker.Sight.Floor != floor || marker.Site.Owner == null || marker.Site.Owner.HasExtracted ||
                marker.EndsOnArrival || (endOnArrival && !CanEndStaticSupportOnArrival(id, now))) return false;

            marker.Destination = !endOnArrival && destination == marker.Sight.Origin ? null : destination;
            marker.EndsOnArrival = endOnArrival;
            staticSupport[index] = marker;
            return true;
        }

        internal void AdvanceStaticSupportMovement(double now, double delta)
        {
            if (MatchEnded || delta <= 0) return;
            float moveSpeed = ClassSkills.StaticSupportRules.movementReference * WalkingMetersPerSecondPerStat;
            for (int i = 0; i < staticSupport.Count; i++)
            {
                var marker = staticSupport[i];
                if (!marker.Site.Active || marker.Destination is not Vector3 destination) continue;

                double seconds = Math.Min(delta, marker.ExpiresAt - (now - delta));
                if (seconds <= 0) continue;
                Vector3 previousPosition = marker.Sight.Origin;
                Vector3 point = Vector3.MoveTowards(previousPosition, destination, moveSpeed * (float)seconds);
                marker.Site.transform.position = point;
                marker.Sight = new SquadVision.ObserverSight(point, marker.Sight.Floor, marker.Sight.Radius);
                if (point == destination)
                {
                    if (marker.EndsOnArrival)
                    {
                        double arrival = now - delta + Vector3.Distance(previousPosition, point) / moveSpeed;
                        var owner = marker.Site.Owner?.GetComponent<Combatant>();
                        RemoveStaticSupport(marker.Site, arrival);
                        marker.Site.Remove();
                        i--;
                        if (owner != null)
                        {
                            var rules = ClassSkills.StaticSupportRules;
                            owner.ApplyMonsterAreaHealthStatus(point, marker.Sight.Floor, rules.finaleRadius,
                                rules.finaleHealthLoss, new GameDamageClassification(GameDamageType.Explosive,
                                    GameDamageSource.Skill, shape: GameDamageShape.Area));
                        }
                        continue;
                    }
                    marker.Destination = null;
                    InvalidateExplorationShade();
                }
                staticSupport[i] = marker;
            }
        }

        internal InstalledStructure FindStaticSupport(Guid id)
        {
            foreach (var marker in staticSupport)
                if (marker.Site.Active && marker.Site.EntityId == id) return marker.Site;
            return null;
        }

        private bool IsRegisteredRepairTarget(InstalledStructure site) =>
            site != null && (installations.Contains(site) ||
                site.Kind == InstallationKind.StaticExplorationSupport && ClassSkills.StaticSupportRules.machineRepairReference &&
                FindStaticSupport(site.EntityId) == site);

        private IEnumerable<InstalledStructure> AutomaticRepairCandidates()
        {
            foreach (var site in installations)
                if (site.SupportsAutomaticRepair) yield return site;
            if (ClassSkills.StaticSupportRules.machineRepairReference)
                foreach (var marker in staticSupport)
                    if (marker.Site.Active) yield return marker.Site;
        }

        internal InstalledStructure PickStaticSupportForRepair(Ray ray, float distanceLimit)
        {
            InstalledStructure closest = null;
            foreach (var marker in staticSupport)
            {
                if (supportFloors == null || marker.Sight.Floor > supportFloors.DisplayedFloor ||
                    !IsRegisteredRepairTarget(marker.Site)) continue;
                var bounds = new Bounds(marker.Sight.Origin + Vector3.up, Vector3.one);
                if (!bounds.IntersectRay(ray, out float distance) || distance >= distanceLimit) continue;
                distanceLimit = distance;
                closest = marker.Site;
            }
            return closest;
        }

        internal bool TrySupportSummonPoint(SquadUnit owner, double now, out Vector3 point)
        {
            point = default;
            if (!IsolatedRoleRoster || MatchEnded || owner == null || supportFloors == null ||
                !supportFloors.TryFrontSupportPlacement(owner.transform, now, out point)) return false;
            float spacing = supportFloors.PlacementWidth;
            foreach (var marker in staticSupport)
                if (marker.ExpiresAt > now && SameSupportFloor(marker.Sight.Origin, point) &&
                    (MapRoute.Flat(marker.Sight.Origin - point)).sqrMagnitude < spacing * spacing) return false;
            return true;
        }

        internal bool PlaceStaticSupport(SquadUnit owner, float radius)
        {
            double now = Time.timeAsDouble;
            if (StaticSupportRemaining(owner, now) > 0 || !TrySupportSummonPoint(owner, now, out var point)) return false;
            double duration = ClassSkills.StaticSupportRules.DurationAtSkillRank(owner.Progression.SkillRank(GrowthSkill.Q));
            AddStaticSupport(Guid.NewGuid(), owner, point, radius, duration, now + duration);
            return true;
        }

        private InstalledStructure AddStaticSupport(Guid id, SquadUnit owner, Vector3 position, float radius, double duration,
            double expiresAt, StaticSupportCheckpoint saved = null)
        {
            double maximum = saved is { LegacyHealth: false } ? saved.maximumHealth : ClassSkills.StaticSupportRules.healthReference;
            var root = CreateSupportCompanionRoot("Static exploration support", position, PrimitiveType.Sphere);
            var site = root.AddComponent<InstalledStructure>();
            site.Initialize(this, InstallationKind.StaticExplorationSupport, owner, null, maximum,
                value => RemoveStaticSupport(value, Time.timeAsDouble));
            site.RestoreStaticSupportHealth(id, saved is { LegacyHealth: false } ? saved.health : maximum);
            site.SetExpiry(expiresAt);
            int floor = saved is { floor: > 0 } ? saved.floor : supportFloors?.FloorAt(position) ?? 1;
            var sight = new SquadVision.ObserverSight(position, floor, radius);
            staticSupport.Add((site, sight, duration, expiresAt,
                saved is { hasDestination: true } ? saved.destination : null, saved?.endsOnArrival ?? false));
            InvalidateExplorationShade();
            return site;
        }

        private void RemoveStaticSupport(InstalledStructure site, double now)
        {
            int index = staticSupport.FindIndex(marker => marker.Site == site);
            if (index < 0) return;
            double endedAt = Math.Min(now, staticSupport[index].ExpiresAt);
            staticSupport.RemoveAt(index);
            InvalidateExplorationShade();
            site.Owner?.SkillOrders?.BeginSupportCooldown(ClassSkills.StaticSupport, endedAt);
        }

        internal bool StaticSupportCoversExploration(Vector3 point, double now)
        {
            if (MatchEnded) return false;
            foreach (var marker in staticSupport)
                if (marker.ExpiresAt > now && squadVision.CanSeeFromExplorationObserver(point, marker.Sight))
                    return true;
            return false;
        }

        private readonly List<(SquadUnit Owner, double ExpiresAt)> staticSupportExpiredThisFrame = new();
        private int staticSupportExpiryFrame = -1;

        internal void AdvanceStaticSupport(double now)
        {
            for (int i = staticSupport.Count - 1; i >= 0; i--)
            {
                var marker = staticSupport[i];
                if (marker.ExpiresAt > now) continue;
                if (staticSupportExpiryFrame != Time.frameCount)
                {
                    staticSupportExpiredThisFrame.Clear();
                    staticSupportExpiryFrame = Time.frameCount;
                }
                staticSupportExpiredThisFrame.Add((marker.Site.Owner, marker.ExpiresAt));
                RemoveStaticSupport(marker.Site, marker.ExpiresAt);
                marker.Site.Remove();
            }
        }

        internal double StaticSupportRemaining(SquadUnit owner, double now)
        {
            foreach (var marker in staticSupport)
                if (marker.Site.Owner == owner) return CheckpointNumber.Remaining(marker.ExpiresAt, now);
            return 0;
        }

        internal double StaticSupportEnergyRecoveryAt(SquadUnit recipient, double now) =>
            StaticSupportEnergyEffectAt(recipient, now).Rate;

        internal (double Rate, double Remaining) StaticSupportEnergyEffectAt(SquadUnit recipient, double now,
            bool includeExpiredThisFrame = false)
        {
            if (!IsolatedRoleRoster || MatchEnded ||
                recipient == null || !recipient.isActiveAndEnabled || recipient.HasExtracted) return default;
            bool readExpired = includeExpiredThisFrame && staticSupportExpiryFrame == Time.frameCount;
            if (staticSupport.Count == 0 && !readExpired) return default;

            var rules = ClassSkills.StaticSupportRules;
            double best = 0, remaining = 0;
            foreach (var marker in staticSupport)
                Consider(marker.Site.Owner, marker.ExpiresAt);
            if (readExpired)
                foreach (var marker in staticSupportExpiredThisFrame)
                    Consider(marker.Owner, marker.ExpiresAt);
            return (best, remaining);

            void Consider(SquadUnit owner, double expiresAt)
            {
                if (expiresAt <= now || owner == null || owner == recipient || !owner.isActiveAndEnabled ||
                    owner.HasExtracted || !owner.TryGetComponent<Combatant>(out var source) || !source.Alive) return;
                double rate = rules.EnergyRecoveryAt(owner.Progression.SkillRank(GrowthSkill.Training),
                    owner.transform.position, recipient.transform.position);
                if (rate <= 0 || rate < best) return;
                remaining = rate == best ? Math.Max(remaining, expiresAt - now) : expiresAt - now;
                best = rate;
            }
        }

        internal void ReadStaticSupportDetails(List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)> results,
            double now, bool displayedSurfaceOnly = false)
        {
            results.Clear();
            if (MatchEnded) return;
            foreach (var marker in staticSupport)
                if (marker.ExpiresAt > now && marker.Site.Owner != null &&
                    (!displayedSurfaceOnly ||
                        supportFloors?.IsExplorationFloorDisplayed(marker.Sight.Origin, marker.Sight.Floor) == true))
                    results.Add((marker.Site.EntityId, marker.Site.Owner, marker.Sight.Origin, marker.Sight.Radius, marker.ExpiresAt - now));
        }

        internal void ReadStaticSupportMarkers(List<Vector3> points, double now)
        {
            points.Clear();
            foreach (var marker in staticSupport)
                if (marker.ExpiresAt > now &&
                    supportFloors?.IsExplorationFloorDisplayed(marker.Sight.Origin, marker.Sight.Floor) == true)
                    points.Add(marker.Sight.Origin);
        }

        private StaticSupportCheckpoint[] CaptureStaticSupport(double now)
        {
            if (staticSupport.Count == 0) return null;
            var rows = new StaticSupportCheckpoint[staticSupport.Count];
            for (int i = 0; i < rows.Length; i++)
            {
                var marker = staticSupport[i];
                rows[i] = new StaticSupportCheckpoint
                {
                    id = marker.Site.EntityId.ToString("N"), owner = marker.Site.Owner.UnitId, position = marker.Sight.Origin,
                    radius = marker.Sight.Radius, duration = marker.Duration, remaining = marker.ExpiresAt - now,
                    health = marker.Site.Health, maximumHealth = marker.Site.BaseMaximumHealth,
                    floor = marker.Sight.Floor, hasDestination = marker.Destination.HasValue, endsOnArrival = marker.EndsOnArrival,
                    destination = marker.Destination.GetValueOrDefault()
                };
            }
            return rows;
        }
        private readonly FlareVision radioSurveys = new();
        private readonly FlareVision supplyScans = new();

        internal bool StartSupplyScan(SquadUnit owner, SkillRankData rank)
        {
            if (!IsolatedRoleRoster || MatchEnded || owner == null || supportMap == null) return false;
            var center = owner.transform.position;
            if (!CheckpointNumber.Vector(center) || !supportMap.Bounds.Contains(MapRoute.Flat(center))) return false;
            double now = Time.timeAsDouble;
            supplyScans.RemoveExpired(now);
            for (int i = supplyScans.Areas.Count - 1; i >= 0; i--)
                if (supplyScans.Areas[i].Owner == owner.UnitId) supplyScans.Remove(supplyScans.Areas[i].Id);
            double duration = ClassSkills.SupplyScanRules.DurationAtTrainingRank(owner.Progression.SkillRank(GrowthSkill.Training));
            supplyScans.Add(new FlareVision.RevealArea(center, rank.AreaRadius, now + duration,
                planar: true, owner.UnitId));
            return true;
        }

        internal void ReadSupplyScanMarkers(List<Vector3> markers, double now)
        {
            markers.Clear();
            supplyScans.RemoveExpired(now);
            if (supplyScans.Areas.Count == 0) return;
            foreach (var crate in supplyCrates)
                if (!crate.IsEmpty && supplyScans.Covers(crate.Position, now) &&
                    MapSurfaceDisplayed(crate.Position))
                    markers.Add(crate.Position);
        }

        internal double SupplyScanRemaining(SquadUnit owner, double now)
        {
            foreach (var area in supplyScans.Areas)
                if (area.Owner == owner.UnitId && area.ExpiresAt > now) return area.ExpiresAt - now;
            return 0;
        }

        private static bool ValidSupplyScan(RevealCheckpoint row, UnitProgression progress)
        {
            double duration = ClassSkills.SupplyScanRules.DurationAtTrainingRank(progress.SkillRank(GrowthSkill.Training));
            if (row.remaining > duration) return false;
            int learnedRank = progress.SkillRank(GrowthSkill.E);
            for (int level = 1; level <= learnedRank; level++)
                if (ClassSkills.SupplyScan.TryGetRank(level, out var data) && data.AreaRadius == row.radius) return true;
            return false;
        }

        internal bool PlaceRadioSurvey(SquadUnit owner, Vector3 point, SkillRankData rank)
        {
            if (owner == null || MatchEnded || supportMap == null || !CheckpointNumber.Vector(point) ||
                !supportMap.Bounds.Contains(MapRoute.Flat(point))) return false;
            double now = Time.timeAsDouble;
            radioSurveys.RemoveExpired(now);
            radioSurveys.Add(new FlareVision.RevealArea(point, rank.AreaRadius, now + rank.Duration, planar: true, owner.UnitId));
            InvalidateExplorationShade();
            return true;
        }

        internal IReadOnlyList<FlareVision.RevealArea> ActiveRadioSurveys(double now)
        {
            int previousCount = radioSurveys.Areas.Count;
            radioSurveys.RemoveExpired(now);
            if (radioSurveys.Areas.Count != previousCount) InvalidateExplorationShade();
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

        internal SupplyActionResult CompleteGroundSupplyClear(SquadUnit source, SupplyCrate crate, int revision)
        {
            if (!CoreMatch || MatchEnded) return SupplyActionResult.ActionBlocked;
            if (CheckTargetedSupply(source, crate, revision) is { } rejected) return rejected;

            Vector3 origin = source.transform.position;
            if (!crate.InRange(origin) || !OnSameSupplyFloor(origin, crate.Position) ||
                !source.Navigation.CanReachDirectly(crate.Position)) return SupplyActionResult.NoCrateInRange;
            if (SupplyVisibility(crate) != SupplyMarkerVisibility.Normal) return SupplyActionResult.EmptyCrate;

            // A valid completed order clears the bundle with one positive result. It has no HP pool.
            var result = new DamageResult(true, false, 1, 0, 0);
            return crate.ReceiveResolvedDamage(result) ? SupplyActionResult.GroundSupplyCleared : SupplyActionResult.EmptyCrate;
        }

        // The caller supplies only the IDs already included in a resolved game effect.
        internal int DeliverGroundSupplyArea(ISet<Guid> affectedIds, DamageResult result) =>
            affectedIds == null || affectedIds.Count == 0 ? 0 :
                RemoveGroundSupplyArea(crate => affectedIds.Contains(crate.EntityId), result);

        internal void ApplyFantasyGroundSupplyArea(Vector2 center, int floor, float radiusSquared, double amount,
            Func<Vector3, bool> blocked)
        {
            var floors = PlacementFloors;
            if (floors == null) return;
            ApplyFantasyGroundSupplyArea(amount, point => (MapRoute.Flat(point) - center).sqrMagnitude <= radiusSquared &&
                floors.FloorAt(point) == floor && blocked?.Invoke(point) != true);
        }

        internal void ApplyFantasyGroundSupplyArea(double amount, Func<Vector3, bool> includes) =>
            RemoveGroundSupplyArea(crate => includes(crate.Position), new DamageResult(true, false, amount, 0, 0));

        private int RemoveGroundSupplyArea(Func<SupplyCrate, bool> includes, DamageResult result) =>
            RemoveGroundSupplyArea(crate => includes(crate) ? result : default);

        private int RemoveGroundSupplyArea(Func<SupplyCrate, DamageResult> resolve)
        {
            if (!CoreMatch || MatchEnded) return 0;
            int removed = 0;
            for (int index = supplyCrates.Count - 1; index >= 0; index--)
            {
                var crate = supplyCrates[index];
                if (crate.IsEmpty || !crate.ReceiveResolvedDamage(resolve(crate))) continue;
                supplyCrates.RemoveAt(index);
                SupplyMarkerRemovalRevision++;
                foreach (var member in squad)
                    member?.SkillOrders?.DiscardDestroyedSupplyOrders(crate);
                removed++;
            }
            return removed;
        }

        internal int NotifyGroundSupplyArea(Func<Vector3, double> resolvedDamageAt)
        {
            return resolvedDamageAt == null ? 0 : RemoveGroundSupplyArea(crate =>
                new DamageResult(true, false, resolvedDamageAt(crate.Position), 0, 0));
        }

        private bool MapSurfaceDisplayed(Vector3 point) => supportFloors?.IsExplorationFloorDisplayed(point) ?? true;

        internal SupplyMarkerVisibility SupplyVisibility(SupplyCrate crate)
        {
            if (crate.IsEmpty || !MapSurfaceDisplayed(crate.Position)) return SupplyMarkerVisibility.Hidden;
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
            // Manual and automatic pickup share stack and ownership checks. A full bag leaves the pile intact.
            if (nearest != null && CollectSquadSupply(receiver, nearest, alongRoute: true) == SupplyActionResult.InventoryFull)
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

            return CollectSquadSupply(receiver, crate);
        }

        private SupplyActionResult CollectSquadSupply(SquadUnit receiver, SupplyCrate crate, bool alongRoute = false)
        {
            // Displaced armor is player-owned gear dropped at the pickup point, not part of the generated supply.
            System.Action<ItemInstance> dropArmor = crate.Source != SupplySource.Dropped && crate.Equipment?.Kind == ItemKind.Armor
                ? armor => supplyCrates.Add(new SupplyCrate(crate.Position, armor, crate.PickupDistance, SupplySource.Dropped))
                : null;
            var result = alongRoute ? crate.TakeLoose(receiver.Inventory, RecordAcquisition, allowPartial: true) :
                crate.Take(receiver.Inventory, receiver.GetComponent<Combatant>().Alive,
                    receiver.transform.position, RecordAcquisition, placeReplacement: dropArmor, allowPartial: true);
            if (crate.IsEmpty && supplyCrates.Remove(crate)) SupplyMarkerRemovalRevision++;
            return result;

            void RecordAcquisition(ItemInstance item) => Statistics?.CountAcquisition(receiver, item);
        }
    }
}
