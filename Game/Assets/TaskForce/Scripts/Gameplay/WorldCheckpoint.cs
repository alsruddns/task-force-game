using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum MonsterSpawnSource { Independent, Wave, Roaming, IndependentDirect, HiveSummon, SilenceEvent, FixedTree }
    internal enum SupplySource { Fixed, Farm, Dropped, RadioSupport, ScheduledFarmQa, InitialSuppliesQa, LogisticsGear, LuckyDrawQa }
    internal enum SupplyStorage { Treatment, Equipment, Loose }

    [Serializable]
    internal sealed class CreatureLinkCheckpoint
    {
        public string owner, creature;
        public int rank;

        internal bool Valid => rank is >= 1 and <= GrowthInvestment.Limit &&
            Guid.TryParseExact(creature, "N", out var id) && id != Guid.Empty;
    }

    [Serializable]
    internal sealed class DemolitionPlacementCheckpoint
    {
        public string id, owner, skill;
        public Vector3 position;
        public float yaw;
        // Older saves only contained recoverable, inactive markers.
        public int floor, rank;

        internal bool Valid => ClassSkills.IsDemolitionPlacement(skill) && floor > 0 &&
            rank is >= 0 and <= GrowthInvestment.Limit &&
            CheckpointNumber.Vector(position) && float.IsFinite(yaw);
    }

    [Serializable]
    internal sealed class WorldCheckpoint
    {
        internal const int LegacyVersion = 1, NeutralArrayVersion = 2, CurrentVersion = 3, DirectWaveVersion = 4;
        public int version;
        public MonsterCheckpoint[] monsters;
        public NeutralCreatureCheckpoint[] neutralCreatures;
        internal bool SupportedVersion => version is LegacyVersion or NeutralArrayVersion or CurrentVersion or DirectWaveVersion;
        public SupplyCheckpoint[] supplies;
        public InstallationCheckpoint[] installations;
        public DemolitionPlacementCheckpoint[] demolitionPlacements;
        public EnvironmentPartCheckpoint[] environmentParts;
        public TreeVariantCheckpoint[] treeVariants;
        public MonsterDefeatFieldCheckpoint[] monsterDefeatFields;
        public TerrainContaminationCheckpoint terrainContamination;
        public PyroBurnStatusCheckpoint[] pyroBurns;
        public CreatureLinkCheckpoint[] creatureLinks;
        // Keep the original serialized key for saves made before fields were shared.
        public TimedCreatureAreaCheckpoint[] infiltrationFields;
        public RevealCheckpoint[] flares, radar, radioSurveys, supplyScans;
        public RadioNetworkCheckpoint[] radioNetworks;
        public StaticSupportCheckpoint[] staticSupport;
        public NeutralManaCheckpoint[] manaPractice;
        public RepairCompanionCheckpoint[] repairCompanions;
        public CargoCompanionCheckpoint[] cargoCompanions;
        public SilenceAuraMarker silenceAura;
        public SilenceEntityCheckpoint silenceEntity;
        public FarmCheckpoint farm;
        public ScheduledLootCheckpoint scheduledLoot;

        internal bool Valid(MapMatchCheckpoint match)
        {
            if (!match.includesSquad || monsters == null || supplies == null || installations == null ||
                flares == null || radar == null || farm?.Valid != true || !silenceAura.Valid || !silenceEntity.Valid) return false;
            var units = new HashSet<string>(match.squad.AllMembers.Select(member => member.unitId), StringComparer.Ordinal);
            var ids = new HashSet<Guid>();
            if (!match.squad.RegisterItemIds(ids)) return false;
            if ((version == NeutralArrayVersion) != (neutralCreatures is { Length: > 0 })) return false;
            if (neutralCreatures != null)
                foreach (var creature in neutralCreatures)
                    if (!creature.Valid || !WorldIdentity.Add(creature.id, ids)) return false;
            if (silenceEntity.Present && (silenceAura.active || silenceEntity.sequence != match.silenceEvent.requests ||
                !WorldIdentity.Add(silenceEntity.id, ids))) return false;
            if (environmentParts != null)
                foreach (var part in environmentParts)
                    if (part?.Valid != true || !WorldIdentity.Add(part.id, ids)) return false;

            if (treeVariants != null)
                foreach (var tree in treeVariants)
                    if (tree?.Valid != true || !WorldIdentity.Add(tree.id, ids) ||
                        (tree.disruption.Present && match.kind != MapMatchCheckpoint.IsolatedRosterKind)) return false;

            WaveGradeCounts aliveWave = default;
            int aliveRoam = 0;
            bool hasDirect = false, hasDirectWave = false, hasSilence = silenceEntity.Present;
            foreach (var row in monsters)
            {
                if (row?.Valid != true || !WorldIdentity.Add(row.id, ids) ||
                    (row.disruption.Present && match.kind != MapMatchCheckpoint.IsolatedRosterKind) ||
                    (!string.IsNullOrEmpty(row.targetUnit) && !units.Contains(row.targetUnit))) return false;
                if (row.source == MonsterSpawnSource.SilenceEvent)
                {
                    if (hasSilence || silenceAura.active || row.silenceSequence != match.silenceEvent.requests) return false;
                    hasSilence = true;
                }
                hasDirect |= row.source == MonsterSpawnSource.IndependentDirect;
                hasDirectWave |= row.UsesDirectWaveMovement;
                if (row.source == MonsterSpawnSource.Wave)
                {
                    switch (row.grade)
                    {
                        case 1: aliveWave.level1++; break;
                        case 2: aliveWave.level2++; break;
                        case 3: aliveWave.level3++; break;
                        case 4: aliveWave.level4++; break;
                    }
                }
                if (row.source == MonsterSpawnSource.Roaming) aliveRoam++;
            }
            if ((version == DirectWaveVersion) != hasDirectWave ||
                (!hasDirectWave && (version == CurrentVersion) != hasDirect) ||
                (hasDirectWave && !match.waves.liveAirEnabled) ||
                !aliveWave.Equals(match.waves.generated.Subtract(match.waves.defeated)) ||
                aliveRoam != match.roaming.spawned - match.roaming.defeated) return false;

            if (monsterDefeatFields != null)
                foreach (var field in monsterDefeatFields)
                    if (field?.Valid != true || !WorldIdentity.Add(field.sourceId, ids)) return false;

            if (pyroBurns != null)
            {
                var targets = new HashSet<string>(StringComparer.Ordinal);
                foreach (var burn in pyroBurns)
                    if (match.kind != MapMatchCheckpoint.IsolatedRosterKind || burn?.Valid != true ||
                        !units.Contains(burn.owner) || !targets.Add(burn.target)) return false;
            }

            if (creatureLinks != null)
            {
                var linkedOwners = new HashSet<string>(StringComparer.Ordinal);
                foreach (var link in creatureLinks)
                    if (match.kind != MapMatchCheckpoint.IsolatedRosterKind || link?.Valid != true ||
                        !units.Contains(link.owner) || !linkedOwners.Add(link.owner)) return false;
            }

            if (infiltrationFields != null)
                foreach (var field in infiltrationFields)
                    if (field?.Valid != true || (!field.InventorySmoke && match.kind != MapMatchCheckpoint.IsolatedRosterKind) ||
                        !units.Contains(field.owner) || !WorldIdentity.Add(field.id, ids)) return false;

            if (demolitionPlacements != null)
                foreach (var marker in demolitionPlacements)
                    if (match.kind != MapMatchCheckpoint.IsolatedRosterKind || marker?.Valid != true ||
                        !units.Contains(marker.owner) || !WorldIdentity.Add(marker.id, ids)) return false;

            foreach (var row in supplies)
            {
                if (row?.Valid != true || !WorldIdentity.Add(row.id, ids)) return false;
                foreach (var item in row.items)
                    if (!ItemCheckpoint.RegisterIds(item, ids)) return false;
            }
            foreach (var row in installations)
            {
                if (row?.Valid != true || row.kind == InstallationKind.StaticExplorationSupport ||
                    !WorldIdentity.Add(row.id, ids) || !units.Contains(row.owner) ||
                    (row.usesItem && !ItemCheckpoint.RegisterIds(row.item, ids))) return false;
                if (row.storage != null)
                    foreach (var slot in row.storage)
                        foreach (var item in slot.items)
                            if (!ItemCheckpoint.RegisterIds(item, ids)) return false;
            }
            if (installations.Where(row => row.kind == InstallationKind.ReconRadar)
                .GroupBy(row => row.owner).Any(group => group.Count() > Encounter.ReconRadarLimit)) return false;
            if (repairCompanions != null)
            {
                var placedIds = installations.Select(row => row.id).ToHashSet(StringComparer.Ordinal);
                if (staticSupport != null)
                    foreach (var marker in staticSupport)
                        if (!string.IsNullOrEmpty(marker?.id)) placedIds.Add(marker.id);
                foreach (var row in repairCompanions)
                    if (row?.Valid != true || !WorldIdentity.Add(row.id, ids) || !units.Contains(row.owner) ||
                        (!string.IsNullOrEmpty(row.installation) && !placedIds.Contains(row.installation))) return false;
                if (repairCompanions.GroupBy(row => row.owner, StringComparer.Ordinal)
                    .Any(group => group.Count() > Encounter.SupportCompanionRoleLimit)) return false;
            }
            if (cargoCompanions != null)
            {
                foreach (var row in cargoCompanions)
                {
                    if (row?.Valid != true || !WorldIdentity.Add(row.id, ids) || !units.Contains(row.owner)) return false;
                    foreach (var slot in row.slots)
                    {
                        if (slot?.items == null) return false;
                        foreach (var item in slot.items)
                            if (!ItemCheckpoint.RegisterIds(item, ids)) return false;
                    }
                }
                if (cargoCompanions.GroupBy(row => row.owner, StringComparer.Ordinal)
                    .Any(group => group.Count() > Encounter.SupportCompanionRoleLimit)) return false;
            }
            if (radar.Any(area => area?.source == RevealSource.InventoryIllumination)) return false;
            foreach (var area in flares.Concat(radar))
                if (area?.Valid != true || !WorldIdentity.Add(area.id, ids) ||
                    (!string.IsNullOrEmpty(area.owner) && !units.Contains(area.owner))) return false;
            if (radioNetworks != null)
                foreach (var row in radioNetworks)
                    if (row?.Valid != true || !WorldIdentity.Add(row.id, ids) || !units.Contains(row.owner)) return false;
            if (radioSurveys != null)
                foreach (var row in radioSurveys)
                    if (row?.Valid != true || row.source != RevealSource.General || !row.planar ||
                        row.remaining > ClassSkills.RadioSurveyDuration ||
                        string.IsNullOrEmpty(row.owner) || !units.Contains(row.owner) || !WorldIdentity.Add(row.id, ids))
                        return false;
            if (manaPractice != null)
                foreach (var marker in manaPractice)
                    if (match.kind != MapMatchCheckpoint.IsolatedRosterKind || marker?.Valid != true ||
                        !WorldIdentity.Add(marker.id, ids)) return false;
            if (staticSupport != null)
            {
                var supportOwners = new HashSet<string>(StringComparer.Ordinal);
                foreach (var marker in staticSupport)
                    if (marker == null || match.kind != MapMatchCheckpoint.IsolatedRosterKind ||
                        string.IsNullOrEmpty(marker.owner) || !units.Contains(marker.owner) || !supportOwners.Add(marker.owner) ||
                        !WorldIdentity.Add(marker.id, ids) || !CheckpointNumber.Vector(marker.position) ||
                        !CheckpointNumber.Time(marker.remaining) || marker.remaining <= 0 || !marker.ValidTuning ||
                        !marker.ValidHealth || !marker.ValidMovement) return false;
            }
            if (supplyScans != null)
            {
                var scanOwners = new HashSet<string>(StringComparer.Ordinal);
                foreach (var row in supplyScans)
                    if (row?.Valid != true || row.source != RevealSource.General || !row.planar || row.remaining <= 0 ||
                        string.IsNullOrEmpty(row.owner) || !units.Contains(row.owner) || !scanOwners.Add(row.owner) ||
                        !WorldIdentity.Add(row.id, ids)) return false;
            }
            return true;
        }
    }

    [Serializable]
    internal sealed class RadioNetworkCheckpoint
    {
        public string id, owner;
        public int rank, floor;
        public Vector3 position;
        public double remaining, health;
        public int maximumHealth;
        [System.Runtime.Serialization.OptionalField] public RadioNetworkTuning tuning;

        // Saves written before the tuning snapshot used these approved rank values.
        private bool HasTuning => !tuning.Equals(default(RadioNetworkTuning));
        internal RadioNetworkTuning EffectiveTuning => HasTuning ? tuning
            : new RadioNetworkTuning { radius = 30 + 30 * rank, duration = 20 + 10 * rank, reduction = .1f };

        internal bool Valid => rank is >= 1 and <= 4 && floor > 0 && CheckpointNumber.Vector(position) &&
            EffectiveTuning.Valid && CheckpointNumber.Time(remaining) && remaining > 0 && remaining <= EffectiveTuning.duration &&
            (maximumHealth == 0 ? health == 0 : maximumHealth > 0 && health > 0 && health <= maximumHealth &&
                (HasTuning || maximumHealth == ClassSkills.RadioNetworkHealth));
    }

    [Serializable]
    internal struct RadioNetworkTuning
    {
        public float radius, reduction;
        public double duration;

        internal bool Valid => float.IsFinite(radius) && radius > 0 && float.IsFinite(reduction) &&
            reduction is > 0 and <= 1 && CheckpointNumber.Time(duration) && duration > 0;
    }

    internal static class WorldIdentity
    {
        internal static bool Add(string text, HashSet<Guid> ids) =>
            Guid.TryParseExact(text, "N", out var id) && id != Guid.Empty && ids.Add(id);
    }

    [Serializable]
    internal struct CreatureResourceCheckpoint
    {
        public int version, maximumHealth, maximumMana, manaRecoveryPerSecond;
        [System.Runtime.Serialization.OptionalField] public int hunterMobilityManaCost, hunterMobilityCooldownSeconds;

        internal CreatureResourceCheckpoint(int maximumHealth, MonsterManaProfile mana, bool hunter = false)
        {
            version = 1;
            this.maximumHealth = maximumHealth;
            maximumMana = mana.Maximum;
            manaRecoveryPerSecond = mana.RecoveryPerSecond;
            hunterMobilityManaCost = hunter ? mana.Cost : 0;
            hunterMobilityCooldownSeconds = hunter ? mana.Cooldown : 0;
        }

        internal bool HasHunterMobility => hunterMobilityManaCost != 0 || hunterMobilityCooldownSeconds != 0;
        internal bool Present => version != 0 || maximumHealth != 0 || maximumMana != 0 ||
            manaRecoveryPerSecond != 0 || HasHunterMobility;
        internal bool Valid => version == 1 && maximumHealth > 0 && maximumMana >= 0 &&
            manaRecoveryPerSecond >= 0 && (maximumMana > 0 || manaRecoveryPerSecond == 0) &&
            (!HasHunterMobility || (maximumMana > 0 && hunterMobilityManaCost > 0 &&
                hunterMobilityCooldownSeconds >= Map01MonsterDesignCatalog.HunterMobilityDuration));

        internal MonsterManaProfile ApplyTo(MonsterManaProfile definition)
        {
            var profile = definition.WithResources(maximumMana, manaRecoveryPerSecond);
            return HasHunterMobility ? profile.WithAbility(hunterMobilityManaCost, hunterMobilityCooldownSeconds) : profile;
        }
    }

    [Serializable]
    internal sealed class MonsterCheckpoint
    {
        public string id, definition, region, targetUnit;
        public MonsterSpawnSource source;
        public MonsterHabitat habitat;
        public float heightOffset;
        public int floor, grade, generation, targetGeneration, miniBossHealth, wave;
        public string spawnPoint, hiveSummonOwner;
        public bool usesCatalog, hiveSummonArmed;
        public long silenceSequence;
        public double hiveSummonRemaining;
        public bool monsterManaRecorded;
        public double monsterMana;
        public CreatureResourceCheckpoint resources;
        public Vector3 position, facing, destination;
        public bool hasDestination, stopped;
        public Order order;
        public double health, maximum, shield, shieldMaximum, shieldDelay;
        public double attackRemaining, repathRemaining, holdRemaining, stun, suppression, patrol;
        public double vulnerability, vulnerabilityRemaining, healthLossMoveRemaining, creatureIdleSeconds;
        // Older saves stored this state only for Reapers.
        public double creatureLeapRemaining, reaperLeapRemaining;
        public double hunterMobilityRemaining, hunterMobilityCooldown, titanSlowCooldown;
        public double alphaFrenzyRemaining, alphaFrenzyCooldown;
        public CreatureDisruptionCheckpoint disruption;
        public bool abyssWormSurfaced;
        public double abyssWormEmergenceRemaining;
        internal bool ValidAbyssWormState => (!abyssWormSurfaced && abyssWormEmergenceRemaining == 0) ||
            (UsesDirectWaveMovement && usesCatalog && habitat == MonsterHabitat.Underground &&
                definition == Map01MonsterDesignCatalog.AbyssWormId &&
                AbyssWormEmergence.ValidSnapshot(abyssWormEmergenceRemaining, abyssWormSurfaced));
        internal bool ValidAlphaFrenzy => alphaFrenzyRemaining == 0 && alphaFrenzyCooldown == 0 ||
            (usesCatalog && definition == Map01MonsterDesignCatalog.AlphaPredatorId &&
                AlphaPredatorFrenzy.ValidSnapshot(alphaFrenzyRemaining, alphaFrenzyCooldown));
        internal bool ValidMonsterMana
        {
            get
            {
                var entry = usesCatalog ? MonsterCatalog.Live.FindEncounterDefinition(definition) : null;
                var profile = entry?.ManaProfile ?? default;
                if (resources.Present)
                {
                    if (entry == null || !resources.Valid || resources.maximumHealth != maximum ||
                        (resources.HasHunterMobility && definition != Map01MonsterDesignCatalog.HunterId) ||
                        monsterManaRecorded != (resources.maximumMana > 0)) return false;
                    profile = resources.ApplyTo(profile);
                }
                return MonsterMana.ValidSnapshot(profile, monsterManaRecorded, monsterMana);
            }
        }
        internal double RemainingCreatureLeap => creatureLeapRemaining > 0 ? creatureLeapRemaining : reaperLeapRemaining;
        public float suppressionFraction;
        public Rect regionBounds;
        public RandomCheckpoint patrolRandom;
        internal bool UsesDirectWaveMovement => source == MonsterSpawnSource.Wave &&
            habitat is MonsterHabitat.Air or MonsterHabitat.Underground;
        internal bool UsesDirectMovement => source == MonsterSpawnSource.IndependentDirect || UsesDirectWaveMovement;

        internal bool Valid => ValidAbyssWormState &&
            (!disruption.Present || (usesCatalog && source != MonsterSpawnSource.IndependentDirect && disruption.Valid)) &&
            (UsesDirectWaveMovement ? ValidDirectWave :
            UsesDirectMovement ? ValidDirect : habitat == MonsterHabitat.Ground && heightOffset == 0 && ValidMatchCreature);

        private bool ValidDirectWave => usesCatalog && (order is Order.Stop or Order.Hunt) && !stopped && miniBossHealth == 0 &&
            (string.IsNullOrEmpty(targetUnit) ? targetGeneration == 0 : order == Order.Hunt && targetGeneration > 0) &&
            heightOffset == SandboxCreatureCheckpoint.HeightOffset(habitat) && DirectMovement.Valid && ValidMatchCreature;

        private bool ValidDirect => creatureLeapRemaining == 0 && reaperLeapRemaining == 0 && usesCatalog && floor == 0 && generation == 1 && miniBossHealth == 0 &&
            wave == 0 && string.IsNullOrEmpty(spawnPoint) && string.IsNullOrEmpty(region) &&
            string.IsNullOrEmpty(targetUnit) && targetGeneration == 0 && order == Order.Stop &&
            shield == 0 && shieldMaximum == 0 && vulnerability == 0 && vulnerabilityRemaining == 0 &&
            !monsterManaRecorded && monsterMana == 0 && alphaFrenzyRemaining == 0 && alphaFrenzyCooldown == 0 && healthLossMoveRemaining == 0 && creatureIdleSeconds == 0 && ValidHiveSummon && ValidSilenceEvent && ValidHunterMobility && titanSlowCooldown == 0 &&
            !stopped && DirectMovement.Valid &&
            NeutralCreatureCheckpoint.TryDefinition(definition, out var entry) &&
            grade == entry.Grade && (resources.Present
                ? resources.Valid && resources.maximumHealth == maximum && resources.maximumMana == 0
                : maximum == entry.Health) &&
            double.IsFinite(health) && health > 0 && health <= maximum;

        internal NeutralCreatureCheckpoint DirectMovement => new()
        {
            id = id, definition = definition, habitat = habitat, anchor = position, destination = destination,
            heightOffset = heightOffset, moving = hasDestination
        };

        internal static MonsterCheckpoint FromDirectMovement(
            NeutralCreatureCheckpoint move, MonsterDefinition entry, double health, int maximumHealth) => new()
        {
            id = move.id, definition = move.definition, source = MonsterSpawnSource.IndependentDirect,
            usesCatalog = true, habitat = move.habitat, grade = entry.Grade, generation = 1,
            position = move.anchor, destination = move.destination, heightOffset = move.heightOffset,
            hasDestination = move.moving, health = health, maximum = maximumHealth,
            resources = new CreatureResourceCheckpoint(maximumHealth, default)
        };

        private bool ValidHiveSummon =>
            (hiveSummonArmed ? usesCatalog && source == MonsterSpawnSource.Wave && CheckpointNumber.Time(hiveSummonRemaining) :
                hiveSummonRemaining == 0) &&
            (source == MonsterSpawnSource.HiveSummon ? usesCatalog && grade == 2 && hiveSummonOwner != id &&
                Guid.TryParseExact(hiveSummonOwner, "N", out var owner) && owner != Guid.Empty : string.IsNullOrEmpty(hiveSummonOwner));

        private bool ValidSilenceEvent => source == MonsterSpawnSource.SilenceEvent
            ? usesCatalog && definition == Map01MonsterDesignCatalog.SilenceId && grade == 4 &&
                silenceSequence > 0 && miniBossHealth == 0 && (order is Order.Stop or Order.Move) &&
                string.IsNullOrEmpty(targetUnit) && targetGeneration == 0
            : silenceSequence == 0 && definition != Map01MonsterDesignCatalog.SilenceId;

        private bool ValidCreatureLeap => CheckpointNumber.Time(creatureLeapRemaining) && CheckpointNumber.Time(reaperLeapRemaining) &&
            (reaperLeapRemaining == 0 || (definition == Map01MonsterDesignCatalog.ReaperId && creatureLeapRemaining == 0)) &&
            (RemainingCreatureLeap == 0 || (usesCatalog && habitat == MonsterHabitat.Ground &&
                Map01MonsterDesignCatalog.LeapMovement(definition) is { } leap &&
                RemainingCreatureLeap <= leap.Cooldown + .000001));

        private bool ValidHunterMobility => CheckpointNumber.Time(hunterMobilityRemaining) && CheckpointNumber.Time(hunterMobilityCooldown) &&
            (hunterMobilityCooldown == 0 ? hunterMobilityRemaining == 0 :
                usesCatalog && definition == Map01MonsterDesignCatalog.HunterId && habitat == MonsterHabitat.Ground &&
                hunterMobilityCooldown <= (resources.HasHunterMobility
                    ? resources.hunterMobilityCooldownSeconds : Map01MonsterDesignCatalog.HunterMobilityCooldown) + .000001 &&
                hunterMobilityRemaining <= Map01MonsterDesignCatalog.HunterMobilityDuration + .000001 &&
                hunterMobilityRemaining <= hunterMobilityCooldown);

        private bool ValidMatchCreature => source != MonsterSpawnSource.FixedTree && ValidHiveSummon && ValidSilenceEvent && floor > 0 && grade is >= 1 and <= 4 && generation > 0 && targetGeneration >= 0 && miniBossHealth >= 0 &&
            !string.IsNullOrWhiteSpace(definition) && Enum.IsDefined(typeof(Order), order) &&
            Enum.IsDefined(typeof(MonsterSpawnSource), source) && CheckpointNumber.Vector(position) &&
            CheckpointNumber.Vector(facing) && CheckpointNumber.Vector(destination) && CheckpointNumber.Time(maximum) &&
            CheckpointNumber.Time(health) && health > 0 && health <= maximum &&
            CheckpointNumber.Time(shield) && CheckpointNumber.Time(shieldMaximum) && shield <= shieldMaximum &&
            CheckpointNumber.Time(shieldDelay) && CheckpointNumber.Time(attackRemaining) &&
            CheckpointNumber.Time(repathRemaining) && CheckpointNumber.Time(holdRemaining) &&
            CheckpointNumber.Time(stun) && CheckpointNumber.Time(suppression) && CheckpointNumber.Time(patrol) &&
            (vulnerabilityRemaining == 0 ? vulnerability == 0 : usesCatalog && CheckpointNumber.Time(vulnerabilityRemaining) &&
                vulnerabilityRemaining <= ClassSkills.SniperVulnerabilityDuration && ClassSkills.IsSniperVulnerabilityFraction(vulnerability)) &&
            CheckpointNumber.Time(healthLossMoveRemaining) && CheckpointNumber.Time(creatureIdleSeconds) &&
            ValidMonsterMana && ValidAlphaFrenzy && ValidCreatureLeap && ValidHunterMobility && CheckpointNumber.Time(titanSlowCooldown) &&
            (titanSlowCooldown == 0 || (usesCatalog && definition == Map01MonsterDesignCatalog.TitanId &&
                habitat == MonsterHabitat.Ground && titanSlowCooldown <= Map01MonsterDesignCatalog.TitanSlowCooldown + .000001)) &&
            (usesCatalog || (healthLossMoveRemaining == 0 && creatureIdleSeconds == 0)) &&
            float.IsFinite(suppressionFraction) && suppressionFraction is >= 0 and <= 1 &&
            (source == MonsterSpawnSource.Wave ? wave > 0 && !string.IsNullOrEmpty(spawnPoint) :
                wave == 0 && string.IsNullOrEmpty(spawnPoint)) &&
            (source == MonsterSpawnSource.Roaming ? !string.IsNullOrEmpty(region) && patrolRandom.Valid :
                string.IsNullOrEmpty(region));
    }

    internal sealed class SupplyBundleQuantities
    {
        [Serializable]
        internal struct Entry
        {
            public string id;
            public int quantity;
        }

        private readonly Dictionary<string, int> values;

        internal SupplyBundleQuantities(IEnumerable<(string Id, int Quantity)> entries) =>
            values = entries.ToDictionary(entry => entry.Id, entry => entry.Quantity, StringComparer.Ordinal);

        private SupplyBundleQuantities(Dictionary<string, int> values) => this.values = values;

        internal int Get(string id) => values.GetValueOrDefault(id);

        internal Entry[] Capture() => values.OrderBy(row => row.Key, StringComparer.Ordinal)
            .Select(row => new Entry { id = row.Key, quantity = row.Value }).ToArray();

        internal SupplyBundleQuantities Restore(Entry[] saved)
        {
            // A missing snapshot keeps the legacy policy and its existing validation.
            if (saved == null || saved.Length == 0) return this;
            if (saved.Length != values.Count) return null;
            var restored = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in saved)
                if (string.IsNullOrEmpty(entry.id) || !values.TryGetValue(entry.id, out int configured) ||
                    entry.quantity < 1 || entry.quantity > Math.Max(100, configured) ||
                    !restored.TryAdd(entry.id, entry.quantity)) return null;
            return new SupplyBundleQuantities(restored);
        }
    }

    [Serializable]
    internal sealed class SupplyCheckpoint
    {
        public string id;
        public int floor, revision;
        [System.Runtime.Serialization.OptionalField] public int generatedQuantity, initialBoxCount;
        public Vector3 position;
        public float pickupDistance;
        public SupplySource source;
        public SupplyStorage storage;
        public ItemCheckpoint[] items;
        internal bool Valid => floor > 0 && revision >= 0 && CheckpointNumber.Vector(position) &&
            float.IsFinite(pickupDistance) && pickupDistance > 0 &&
            Enum.IsDefined(typeof(SupplySource), source) && Enum.IsDefined(typeof(SupplyStorage), storage) &&
            items is { Length: > 0 } && generatedQuantity >= 0 &&
            (storage == SupplyStorage.Loose ? generatedQuantity == 0 || MatchesGeneratedBundleSize(generatedQuantity) :
                items.Length == 1 && generatedQuantity <= 1) &&
            initialBoxCount is >= 0 and <= UnitInventory.BoxCapacity &&
            (initialBoxCount == 0 || source == SupplySource.InitialSuppliesQa && storage == SupplyStorage.Loose &&
                items.All(item => item?.definition == "ammo.box"));

        // Each revision of a surviving loose bundle represents at least one collected item.
        internal bool MatchesGeneratedBundleSize(int quantity) => (generatedQuantity == 0 || generatedQuantity == quantity) &&
            (revision == 0 ? items.Length == quantity : items.Length + (long)revision <= quantity);
    }

    [Serializable]
    internal struct InstallationResourceCheckpoint
    {
        public int version;
        public long baseHealthBits;
        public double energyCapacity, lifetime, manaRecovery;
        [System.Runtime.Serialization.OptionalField] public float recoveryRadius, recoveryRate;

        internal bool HasRecovery => recoveryRadius != 0 || recoveryRate != 0;

        internal InstallationResourceCheckpoint(double baseHealth, double energyCapacity, double lifetime, double manaRecovery)
        {
            version = 1;
            baseHealthBits = BitConverter.DoubleToInt64Bits(baseHealth);
            this.energyCapacity = energyCapacity;
            this.lifetime = lifetime;
            this.manaRecovery = manaRecovery;
            recoveryRadius = recoveryRate = 0;
        }

        internal bool Present => version != 0 || baseHealthBits != 0 || energyCapacity != 0 || lifetime != 0 || manaRecovery != 0;

        internal static bool Supports(InstallationKind kind) => Encounter.IsLandSupportKit(kind) ||
            kind is InstallationKind.Light or InstallationKind.Generator or InstallationKind.Campfire or
                InstallationKind.SurveyFacility or InstallationKind.TrainingTankSupport or InstallationKind.ReconRadar;

        internal bool Valid(InstallationKind kind, double baseMaximum) =>
            version == 1 && Supports(kind) && CheckpointNumber.Time(baseMaximum) && baseMaximum > 0 &&
            baseHealthBits == BitConverter.DoubleToInt64Bits(baseMaximum) &&
            (!HasRecovery || (float.IsFinite(recoveryRate) && recoveryRate > 0 &&
                (kind == InstallationKind.Generator ? recoveryRadius == 0 :
                    FacilityRecoverySettings.HasAreaRecovery(kind) && float.IsFinite(recoveryRadius) && recoveryRadius > 0))) &&
            CheckpointNumber.Time(energyCapacity) && CheckpointNumber.Time(lifetime) &&
            (kind is InstallationKind.Campfire or InstallationKind.SurveyFacility or InstallationKind.ReconRadar
                ? lifetime > 0 : lifetime == 0) &&
            (kind is InstallationKind.Light or InstallationKind.Generator or InstallationKind.TrainingTankSupport
                ? energyCapacity > 0 : energyCapacity == 0) &&
            (kind == InstallationKind.TrainingTankSupport ? CheckpointNumber.Time(manaRecovery) : manaRecovery == 0);
    }

    [Serializable]
    internal sealed class InstallationCheckpoint : ISerializationCallbackReceiver
    {
        public string id, owner, occupant;
        public InstallationKind kind;
        public int floor;
        public Vector3 position;
        public float yaw;
        public double health, maximum, baseMaximum, energy, remaining;
        [System.Runtime.Serialization.OptionalField] public InstallationResourceCheckpoint resources;
        [SerializeField] private long healthBits, maximumBits, baseMaximumBits;
        public float revealRadius;
        [System.Runtime.Serialization.OptionalField] public int tankRepairRank;
        [System.Runtime.Serialization.OptionalField] public double tankRepairRemaining;
        [System.Runtime.Serialization.OptionalField] public RecoveryTuning tankRecovery;
        public bool lightOn, usesItem, stationRunning, recoveryPlanned;
        [System.Runtime.Serialization.OptionalField] public bool tankWalkingPosition;
        public ItemCheckpoint item;
        public string[] charging;
        public InventorySlotCheckpoint[] storage;
        internal bool Valid => kind == InstallationKind.TrainingTankSupport
            ? ValidTrainingTankSupport(ClassSkills.TankSupportRules, GrowthInvestment.Limit)
            : ValidInstallation(TimerStateValid);

        internal bool ValidTrainingSignal(DevelopmentSignalRules rules) => kind == InstallationKind.ReconRadar &&
            !usesItem && item == null && baseMaximum == rules.health && maximum == rules.health &&
            rules.radius.Contains(revealRadius) && CheckpointNumber.Time(remaining) && remaining > 0 &&
            remaining <= rules.duration && ValidInstallation(timerValid: true);

        internal bool ValidTrainingTankSupport(DevelopmentTankSupportRules rules, int learnedRepairRank) =>
            kind == InstallationKind.TrainingTankSupport && !usesItem && string.IsNullOrEmpty(item?.id) &&
            (resources.Present ? maximum == baseMaximum : baseMaximum == rules.health && maximum == rules.health) &&
            CheckpointNumber.Time(tankRepairRemaining) &&
            (tankRecovery.Present ? tankRecovery.ValidFor(tankRepairRemaining) : tankRepairRemaining <= rules.repairDuration) &&
            (tankRepairRemaining > 0 ? tankRepairRank >= 1 && tankRepairRank <= learnedRepairRank : tankRepairRank == 0) &&
            ValidInstallation(TimerStateValid, rules.mana);

        private bool ValidInstallation(bool timerValid, int? tankMana = null) => floor > 0 && CheckpointNumber.Vector(position) && float.IsFinite(yaw) &&
            !string.IsNullOrEmpty(owner) && Enum.IsDefined(typeof(InstallationKind), kind) &&
            (!resources.Present || resources.Valid(kind, baseMaximum)) &&
            ((!tankRecovery.Present && !tankWalkingPosition) || kind == InstallationKind.TrainingTankSupport) && HealthStateValid &&
            CheckpointNumber.Time(energy) &&
            energy <= (resources.Present ? resources.energyCapacity : tankMana ?? InstalledStructure.EnergyCapacity(kind)) &&
            (!lightOn || (kind == InstallationKind.Light && energy > 0)) &&
            (InstalledStructure.IsEngineerFacility(kind) ? !usesItem && baseMaximum == ClassSkills.EngineerFacilityHealth &&
                maximum == ClassSkills.EngineerFacilityHealth : usesItem || kind is InstallationKind.Barricade or InstallationKind.ReconRadar ||
                    (kind == InstallationKind.TrainingTankSupport && tankMana.HasValue) || kind == InstallationKind.SurveyFacility) &&
            charging != null &&
            timerValid && StorageStateValid && SeatStateValid &&
            (!recoveryPlanned || (usesItem && InstalledStructure.SupportsRecoveryPlanning(kind))) &&
            (charging.Length == 0 || kind == InstallationKind.Generator) && charging.Distinct(StringComparer.Ordinal).Count() == charging.Length;

        // Keep the numeric field readable by older saves and preserve the original double alongside it.
        // Unity's JSON path can move the numeric value by one representable step.
        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            healthBits = EncodeHealth(health);
            maximumBits = EncodeHealth(maximum);
            baseMaximumBits = EncodeHealth(baseMaximum);
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            health = DecodeHealth(health, healthBits);
            maximum = DecodeHealth(maximum, maximumBits);
            baseMaximum = DecodeHealth(baseMaximum, baseMaximumBits);
        }

        private static long EncodeHealth(double value) =>
            double.IsFinite(value) && value > 0 ? BitConverter.DoubleToInt64Bits(value) : 0;

        private static double DecodeHealth(double numeric, long bits)
        {
            if (bits == 0) return numeric;

            double exact = BitConverter.Int64BitsToDouble(bits);
            return CheckpointNumber.Time(numeric) && double.IsFinite(exact) && exact > 0 &&
                Math.Abs(bits - EncodeHealth(numeric)) <= 1 ? exact : double.NaN;
        }

        private bool SeatStateValid => kind switch
        {
            InstallationKind.OccupiedStation => !stationRunning || (!string.IsNullOrEmpty(occupant) && energy > 0),
            InstallationKind.TrainingTankSupport => !stationRunning,
            _ => string.IsNullOrEmpty(occupant) && !stationRunning
        };

        private bool StorageStateValid => kind == InstallationKind.SupplyStorage
            ? usesItem && storage?.Length == UnitInventory.StorageSlots && storage.All(slot => slot?.items != null)
            : storage == null || storage.Length == 0;

        internal bool LegacyCampfireHealth => !resources.Present && kind == InstallationKind.Campfire && usesItem &&
            health == 0 && maximum == 0 && baseMaximum == 0;

        private bool HealthStateValid => LegacyCampfireHealth ||
            CheckpointNumber.Time(maximum) && CheckpointNumber.Time(baseMaximum) && baseMaximum > 0 &&
                maximum >= baseMaximum && CheckpointNumber.Time(health) && health > 0 && health <= maximum &&
                (resources.Present || kind != InstallationKind.Campfire || baseMaximum == EquipmentContent.CampfireHealth ||
                    baseMaximum == EquipmentContent.CampfireHealth * ClassSkills.EngineerInstallationHealthMultiplier);

        private bool TimerStateValid => kind == InstallationKind.Campfire
            ? revealRadius == 0 && CheckpointNumber.Time(remaining) && remaining > 0 &&
                remaining <= (resources.Present ? resources.lifetime : EquipmentContent.CampfireLifetime) + .000001
            : kind == InstallationKind.SurveyFacility ? SurveyFacilityStateValid : RadarStateValid;

        private bool SurveyFacilityStateValid
        {
            get
            {
                var rules = ClassSkills.SurveyFacilityRules;
                return !usesItem && float.IsFinite(revealRadius) && revealRadius >= 0 &&
                    (resources.Present ? maximum == baseMaximum : baseMaximum == rules.health && maximum == rules.health) &&
                    CheckpointNumber.Time(remaining) && remaining > 0 &&
                    remaining <= (resources.Present ? resources.lifetime : rules.duration) + .000001;
            }
        }

        internal static double LegacyRadarLifetime(float radius) =>
            radius switch { 300 => 120, 400 => 130, 500 => 150, 600 => 180, _ => 0 };

        private bool RadarStateValid => kind != InstallationKind.ReconRadar ? remaining == 0 && revealRadius == 0 :
            !usesItem && maximum == baseMaximum && float.IsFinite(revealRadius) && revealRadius > 0 &&
            CheckpointNumber.Time(remaining) && remaining > 0 &&
            (resources.Present ? remaining <= resources.lifetime + .000001 :
                baseMaximum == 150 && LegacyRadarLifetime(revealRadius) > 0 && remaining <= LegacyRadarLifetime(revealRadius) + .000001);
    }

    [Serializable]
    internal sealed class RevealCheckpoint
    {
        public string id, owner;
        public Vector3 point;
        public float radius;
        public double remaining;
        public bool planar;
        public RevealSource source;
        public float movementSlow;
        internal bool Valid => source is RevealSource.General or RevealSource.InventoryIllumination &&
            float.IsFinite(movementSlow) && movementSlow is >= 0 and <= 1 &&
            (movementSlow == 0 || source == RevealSource.InventoryIllumination) &&
            (source != RevealSource.InventoryIllumination || planar) && CheckpointNumber.Vector(point) && float.IsFinite(radius) && radius > 0 &&
            CheckpointNumber.Time(remaining) && remaining > 0;
    }

    [Serializable]
    internal sealed class FarmCheckpoint
    {
        public FarmTierPolicy tierPolicy;
        public FarmCatalogWeights catalogWeights;
        public SupplyBundleQuantities.Entry[] bundleQuantities;
        [System.Runtime.Serialization.OptionalField] public int[] basicSupplyWeights;
        public int cycles, next, levelThree, generators, guaranteed, spawned, consumables, missing, unplaced;
        public int basicSupplyVersion, installationVersion, installationPlaced, installationSkippedReserved;
        public int otherEquipmentVersion, otherEquipmentPlaced;
        public int specialSupplyVersion, specialPlaced, specialSkippedUnavailable, specialSkippedFuel, specialUnplaced;
        public int equipmentVersion, armorPlaced, equipmentReserved, armorUnplaced;
        public int displayEquipmentPlaced, displayEquipmentUnplaced;
        public ScheduledLootCheckpoint.ItemSuccess[] displayEquipmentTierThree, deliveredGearTierThree;
        public int partsReservationVersion, partsTierOneReserved, partsTierTwoReserved, partsTierThreeReserved;
        public int lightFramesPlaced, advancedOpticsPlaced, partsUnplaced, otherPartsPlaced;
        public ScheduledLootCheckpoint.ItemSuccess[] armorTierThree;
        public ScheduledLootCheckpoint.ItemSuccess[] otherEquipmentTierThree;
        public FarmLootLedger lootLedger;
        public RandomCheckpoint choice, position;
        internal bool Valid => cycles >= 0 && next >= 0 && levelThree >= 0 && generators >= 0 && guaranteed >= 0 &&
            spawned >= 0 && consumables >= 0 && consumables <= spawned && consumables <= guaranteed &&
            missing >= 0 && unplaced >= 0 && choice.Valid && position.Valid;
    }

    internal sealed class RestoredWorld
    {
        internal readonly Dictionary<string, RestoredMonster> Monsters = new(StringComparer.Ordinal);
        internal readonly Dictionary<string, SupplyCrate> Supplies = new(StringComparer.Ordinal);
        internal readonly Dictionary<string, RestoredInstallation> Installations = new(StringComparer.Ordinal);
        internal readonly List<(CargoCompanionCheckpoint State, UnitInventory Inventory)> CargoCompanions = new();
        internal FlareVision Flares, Radar, RadioSurveys, SupplyScans;
        internal TerrainContamination TerrainContamination;
        internal FarmSession Farm;
        internal ScheduledLootSession ScheduledLoot;
        internal CheckpointRandom FarmPosition;
    }

    internal sealed class RestoredMonster
    {
        internal readonly MonsterCheckpoint State;
        internal readonly MonsterDefinition Definition;
        internal readonly CombatShield Shield;
        internal readonly CheckpointRandom PatrolRandom;
        internal RestoredMonster(MonsterCheckpoint state, MonsterDefinition definition, double now)
        {
            State = state;
            Definition = definition;
            if (state.source == MonsterSpawnSource.IndependentDirect) return;
            Shield = CombatShield.FromCheckpoint(state.shieldMaximum, state.shield, state.shieldDelay, now);
            if (state.source == MonsterSpawnSource.Roaming) PatrolRandom = CheckpointRandom.FromCheckpoint(state.patrolRandom);
        }
    }

    internal sealed class RestoredInstallation
    {
        internal readonly InstallationCheckpoint State;
        internal readonly RestoredSquadMember Owner;
        internal readonly ItemInstance Item;
        internal readonly UnitInventory Storage;
        internal RestoredInstallation(InstallationCheckpoint state, RestoredSquadMember owner, ItemInstance item,
            UnitInventory storage)
        {
            State = state;
            Owner = owner;
            Item = item;
            Storage = storage;
        }

        internal bool Illuminates(Vector3 point) =>
            State.kind == InstallationKind.Light && State.lightOn &&
            InstalledStructure.InLight(State.position, Quaternion.Euler(0, State.yaw, 0) * Vector3.forward, point);
    }
}
