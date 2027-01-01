using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class FarmSessionTests
    {
        [Test]
        public void SupplyLedgerCountsOutcomesAndDoesNotInventEarlierHistory()
        {
            var policy = new FarmPolicy();
            var older = new FarmSession(policy, 7, 123, approvedBasicSupply: true);
            var fresh = new FarmSession(policy, 7, 123, approvedBasicSupply: true);
            fresh.BeginLootLedger(true, 2, 4);
            int resolved = 0;
            Assert.That(older.NextLootRoundSeconds, Is.Zero);
            older.Advance(0, Resolve, Place);
            Assert.That(older.NextLootRoundSeconds, Is.EqualTo(210));
            var legacyCheckpoint = older.Capture(new CheckpointRandom(123));
            // JsonUtility can materialize this default object when the old file omitted the ledger.
            legacyCheckpoint.lootLedger = new FarmLootLedger();
            var restored = fresh.RestorePreview(legacyCheckpoint);
            Assert.That(restored.NextLootRoundSeconds, Is.EqualTo(210));
            var initial = restored.LootLedgerSnapshot();
            Assert.That(initial.firstRecordedCycle, Is.EqualTo(1));
            Assert.That(initial.fixedKnown, Is.False);
            Assert.That(initial.scheduled[(int)LootGroup.Basic].Attempts, Is.Zero);
            resolved = 0;
            Assert.That(restored.Advance(209.99, Resolve, Place), Is.False);
            Assert.That(restored.NextLootRoundSeconds, Is.EqualTo(210));
            restored.Advance(210, Resolve, Place);
            Assert.That(restored.NextLootRoundSeconds, Is.EqualTo(420));
            var snapshot = restored.LootLedgerSnapshot();
            var basic = snapshot.scheduled[(int)LootGroup.Basic];
            Assert.That(basic.Attempts, Is.EqualTo(70));
            Assert.That(basic.piles, Is.EqualTo(1));
            Assert.That(basic.units, Is.EqualTo(1));
            Assert.That(basic.noPosition, Is.EqualTo(1));
            Assert.That(basic.skipped, Is.EqualTo(68));
            var saved = restored.Capture(new CheckpointRandom(123));
            Assert.That(fresh.RestorePreview(saved), Is.Not.Null);
            saved.lootLedger.scheduled[(int)LootGroup.Basic].piles++;
            Assert.That(fresh.RestorePreview(saved), Is.Null);

            FarmSession.Candidate? Resolve(FarmSession.Roll roll, int level, Random choices) =>
                roll.Group == "consumables" && roll.Quantity == 1 && resolved++ < 2
                    ? new FarmSession.Candidate(EquipmentContent.Find("energy"), 1) : null;

            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate candidate) =>
                resolved == 1 ? FarmPlacement.Spawned : FarmPlacement.NoPosition;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ApprovedPartsFillAvailableTiersAndFallBackAfterCaps(bool advancedOptic)
        {
            var policy = new FarmPolicy();
            var version = advancedOptic ? FarmPartsVersion.AdvancedOptic : FarmPartsVersion.Approved;
            var session = new FarmSession(policy, 7, 123, partsVersion: version);
            var positions = new CheckpointRandom(321);
            session.BeginLootLedger(true, 0, 0);
            var placements = new List<(int Seconds, int Requested, int Tier, string Id)>();

            session.Advance(1800, Resolve, Place);
            Assert.That(placements.Count, Is.EqualTo(45));
            Assert.That(placements.Where(row => row.Seconds < 900).All(row => row.Id == "optic.basic"), Is.True);
            Assert.That(placements.Where(row => row.Requested == 2).Select(row => row.Id).Distinct(),
                Is.EquivalentTo(new[] { "optic.scope", "magazine.extended" }));
            Assert.That(session.PartsReserved, Is.Zero);

            session.Advance(1890, Resolve, Place);
            var checkpoint = session.Capture(positions);
            Assert.That(checkpoint.lightFramesPlaced, Is.EqualTo(2));
            Assert.That(checkpoint.otherPartsPlaced, Is.EqualTo(53));
            if (!advancedOptic) Assert.That(checkpoint.advancedOpticsPlaced, Is.Zero);
            var latest = new FarmSession(policy, 7, 123, partsVersion: FarmPartsVersion.ApprovedGrips);
            var resumed = latest.RestorePreview(checkpoint);
            Assert.That(resumed, Is.Not.Null);
            Assert.That(resumed.Advance(1890, Resolve, Place), Is.False);
            resumed.Advance(2100, Resolve, Place);
            Assert.That(placements.Count, Is.EqualTo(65));
            Assert.That(placements.Any(row => row.Id is EquipmentContent.BasicGripId or EquipmentContent.AdvancedGripId),
                Is.False, "Older approved pools must keep their saved selection rules.");
            Assert.That(placements.Count(row => row.Tier == 3), Is.EqualTo(advancedOptic ? 4 : 2));
            Assert.That(placements.Count(row => row.Id == EquipmentContent.AdvancedOpticId), Is.EqualTo(advancedOptic ? 2 : 0));
            var finished = resumed.Capture(positions);
            Assert.That(finished.advancedOpticsPlaced, Is.EqualTo(advancedOptic ? 2 : 0));
            finished.advancedOpticsPlaced = 3;
            Assert.That(latest.RestorePreview(finished), Is.Null);
            Assert.That(placements.Any(row => row.Seconds == 2100 && row.Requested == 3 && row.Tier == 2), Is.True);
            Assert.That(resumed.PartsReserved, Is.Zero);
            Assert.That(resumed.LootLedgerSnapshot().scheduled[(int)LootGroup.Parts].units, Is.EqualTo(65));
            checkpoint.otherPartsPlaced++;
            Assert.That(session.RestorePreview(checkpoint), Is.Null);

            static FarmSession.Candidate? Resolve(FarmSession.Roll roll, int level, Random _)
            {
                var id = roll.Category == "optic" ? "optic.basic" :
                    roll.Category == "magazine-part" && level >= 2 ? "magazine.extended" : null;
                return id == null ? null : new FarmSession.Candidate(EquipmentContent.Find(id), id == "optic.basic" ? 1 : 2);
            }

            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate candidate)
            {
                Assert.That(roll.Group, Is.EqualTo("approved-parts"));
                Assert.That(roll.Quantity, Is.EqualTo(1));
                Assert.That(candidate.Level, Is.LessThanOrEqualTo(roll.Level));
                placements.Add((roll.Seconds, roll.Level, candidate.Level, candidate.Definition.Id));
                return FarmPlacement.Spawned;
            }
        }

        [Test]
        public void UtilityPartsAppearByTierWithoutChangingTheSavedLegacyPool()
        {
            var policy = new FarmPolicy();
            var prior = new FarmSession(policy, 7, 123, partsVersion: FarmPartsVersion.ApprovedGrips);
            var previous = new FarmSession(policy, 7, 123, partsVersion: FarmPartsVersion.DisplayUtilityParts);
            var latest = new FarmSession(policy, 7, 123, partsVersion: FarmPartsVersion.ShotgunAmmoPart);
            var rows = new List<(int Seconds, string Id, int Tier)>();
            latest.Advance(899, (_, _, _) => null, Record);
            Assert.That(rows.Any(row => row.Id == EquipmentContent.QuickReloadPartId && row.Tier == 1), Is.True);
            Assert.That(rows.Any(row => row.Id == EquipmentContent.CommonAmmoPartId), Is.False);
            latest.Advance(2520, (_, _, _) => null, Record);
            Assert.That(rows.Any(row => row.Id == EquipmentContent.CommonAmmoPartId && row.Tier == 2 && row.Seconds >= 900), Is.True);
            Assert.That(rows.Any(row => row.Id == EquipmentContent.ShotgunAmmoPartId && row.Tier == 2 && row.Seconds >= 900), Is.True);
            Assert.That(rows.Any(row => row.Id is "modifier.ammo-energy" or "modifier.ammo-flame"), Is.False);
            rows.Clear();
            var previousRestored = latest.RestorePreview(previous.Capture(new CheckpointRandom(1)));
            Assert.That(previousRestored, Is.Not.Null);
            previousRestored.Advance(2520, (_, _, _) => null, Record);
            Assert.That(rows.Any(row => row.Id == EquipmentContent.CommonAmmoPartId), Is.True);
            Assert.That(rows.Any(row => row.Id == EquipmentContent.ShotgunAmmoPartId), Is.False);
            Assert.That(latest.RestorePreview(latest.Capture(new CheckpointRandom(1))), Is.Not.Null);

            prior.Advance(899, (_, _, _) => null, Record);
            var restored = latest.RestorePreview(prior.Capture(new CheckpointRandom(1)));
            Assert.That(restored, Is.Not.Null);
            rows.Clear();
            restored.Advance(2520, (_, _, _) => null, Record);
            Assert.That(rows.Any(row => row.Id is EquipmentContent.QuickReloadPartId or EquipmentContent.CommonAmmoPartId), Is.False);

            FarmPlacement Record(FarmSession.Roll roll, FarmSession.Candidate item)
            {
                rows.Add((roll.Seconds, item.Definition.Id, item.Level));
                return FarmPlacement.Spawned;
            }
        }

        [Test]
        public void ApprovedLightFrameCountsOnlySuccessfulTierThreePlacementsAcrossResume()
        {
            var policy = new FarmPolicy();
            var session = new FarmSession(policy, 7, 123, partsVersion: FarmPartsVersion.FrameOnly);
            var positions = new CheckpointRandom(321);
            session.BeginLootLedger(true, 0, 0);
            int frameRequests = 0;
            session.Advance(1800, Resolve, Place);
            Assert.That(frameRequests, Is.Zero);
            Assert.That(session.PartsReserved, Is.EqualTo(45));

            session.Advance(1890, Resolve, Place);
            var checkpoint = session.Capture(positions);
            Assert.That(checkpoint.partsReservationVersion, Is.EqualTo(2));
            Assert.That(checkpoint.partsUnplaced, Is.EqualTo(1));
            Assert.That(checkpoint.lightFramesPlaced, Is.InRange(1, 2));

            var resumed = session.RestorePreview(checkpoint);
            Assert.That(resumed, Is.Not.Null);
            Assert.That(resumed.Advance(1890, Resolve, Place), Is.False);
            resumed.Advance(4200, Resolve, Place);
            var result = resumed.LootLedgerSnapshot().scheduled[(int)LootGroup.Parts];
            Assert.That(frameRequests, Is.EqualTo(3));
            Assert.That(result.Attempts, Is.EqualTo(165));
            Assert.That(result.piles, Is.EqualTo(2));
            Assert.That(result.units, Is.EqualTo(2));
            Assert.That(result.noPosition, Is.EqualTo(1));
            Assert.That(result.skipped, Is.EqualTo(162));
            Assert.That(result.noCandidate, Is.EqualTo(162));
            Assert.That(resumed.LevelThreeCount, Is.Zero);
            var capped = resumed.Capture(positions);
            Assert.That(session.RestorePreview(capped), Is.Not.Null);
            var counters = capped.lootLedger.scheduled;
            int partsIndex = (int)LootGroup.Parts;
            counters[partsIndex].noCandidate = 0; // Missing field in a pre-breakdown save.
            Assert.That(session.RestorePreview(capped), Is.Not.Null);
            counters[partsIndex].noCandidate = counters[partsIndex].skipped + 1;
            Assert.That(session.RestorePreview(capped), Is.Null);
            counters[partsIndex] = result;
            capped.lightFramesPlaced++;
            Assert.That(session.RestorePreview(capped), Is.Null);

            static FarmSession.Candidate? Resolve(FarmSession.Roll roll, int tier, Random choices)
            {
                if (roll.Category != "stock-frame" || tier < 2) return null;
                choices.Next(1);
                return new FarmSession.Candidate(EquipmentContent.Find(EquipmentContent.LightFrameId), 2);
            }

            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate candidate)
            {
                Assert.That(roll.Seconds, Is.GreaterThanOrEqualTo(1890));
                Assert.That(roll.Category, Is.EqualTo(EquipmentContent.LightFrameId));
                Assert.That(roll.Quantity, Is.EqualTo(1));
                Assert.That(candidate.Level, Is.EqualTo(3));
                Assert.That(candidate.Definition.StackLimit, Is.EqualTo(1));
                return ++frameRequests == 1 ? FarmPlacement.NoPosition : FarmPlacement.Spawned;
            }
        }

        [Test]
        public void ReservedPartsTrackRequestedTiersAndLeaveLegacyRollsUnchanged()
        {
            var policy = new FarmPolicy();
            var legacy = new FarmSession(policy, 7, 123);
            var fresh = new FarmSession(policy, 7, 123, partsVersion: FarmPartsVersion.Reservations);
            var legacyRolls = new List<string>();
            var freshRolls = new List<string>();
            legacy.Advance(1890, (roll, _, _) => Observe(roll, legacyRolls), (_, _) => FarmPlacement.Unsupported);
            fresh.Advance(840, (roll, _, _) => Observe(roll, freshRolls), (_, _) => FarmPlacement.Unsupported);
            Assert.That(fresh.PartsTierOneReserved, Is.EqualTo(25));
            Assert.That(fresh.PartsTierTwoReserved + fresh.PartsTierThreeReserved, Is.Zero);
            fresh.Advance(1800, (roll, _, _) => Observe(roll, freshRolls), (_, _) => FarmPlacement.Unsupported);
            Assert.That(fresh.PartsReserved, Is.EqualTo(45));
            Assert.That(fresh.PartsTierTwoReserved, Is.GreaterThan(0));
            Assert.That(fresh.PartsTierThreeReserved, Is.Zero);

            var state = fresh.Capture(new CheckpointRandom(123));
            var resumed = legacy.RestorePreview(state);
            Assert.That(resumed, Is.Not.Null);
            Assert.That(resumed.Advance(1889.99, (_, _, _) => null, (_, _) => FarmPlacement.Unsupported), Is.False);
            Assert.That(resumed.Advance(1890, (roll, _, _) => Observe(roll, freshRolls), (_, _) => FarmPlacement.Unsupported), Is.True);
            Assert.That(resumed.PartsReserved, Is.EqualTo(55));
            Assert.That(resumed.PartsTierThreeReserved, Is.GreaterThan(0));
            Assert.That(freshRolls, Is.EqualTo(legacyRolls));
            var oldSave = fresh.RestorePreview(legacy.Capture(new CheckpointRandom(123)));
            Assert.That(oldSave.UsesPartsReservationLedger, Is.False);
            Assert.That(oldSave.PartsReserved, Is.Zero);
            state.partsTierThreeReserved++;
            Assert.That(legacy.RestorePreview(state), Is.Null);

            static FarmSession.Candidate? Observe(FarmSession.Roll roll, List<string> rows)
            {
                rows.Add($"{roll.Seconds}/{roll.Group}/{roll.Category}");
                return null;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ApprovedArmorUsesTimeTiersAndPersistsIndependentSuccessfulCaps(bool shockGuard)
        {
            var policy = new FarmPolicy();
            var version = shockGuard ? FarmEquipmentVersion.ShockGuard : FarmEquipmentVersion.Approved;
            var fresh = new FarmSession(policy, 7, 123, equipmentVersion: version);
            var placed = new List<(string Id, int Tier, int Seconds)>();
            bool denyFirst = true;
            fresh.Advance(2100, Resolve, Place);
            Assert.That(fresh.ArmorUnplaced, Is.EqualTo(1));
            Assert.That(fresh.ArmorPlaced + fresh.EquipmentReserved + fresh.ArmorUnplaced, Is.EqualTo(120));
            Assert.That(placed.Where(row => row.Seconds < 900).All(row => row.Tier == 1), Is.True);
            Assert.That(placed.Where(row => row.Seconds < 1800).All(row => row.Tier < 3), Is.True);
            Assert.That(placed.Any(row => row.Seconds >= 900 && row.Seconds < 1800 && row.Tier == 2), Is.True);
            var state = fresh.Capture(new CheckpointRandom(123));
            var legacy = new FarmSession(policy, 7, 123);
            legacy.Advance(0, (_, _, _) => null, Place);
            var restoredLegacy = fresh.RestorePreview(legacy.Capture(new CheckpointRandom(123)));
            Assert.That(restoredLegacy.Advance(210, (_, _, _) => null, Place), Is.True);
            Assert.That(restoredLegacy.EquipmentReserved + restoredLegacy.ArmorPlaced, Is.Zero);

            var latest = new FarmSession(policy, 7, 123, equipmentVersion: FarmEquipmentVersion.ShockGuard);
            var restored = latest.RestorePreview(state);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Advance(2100, Resolve, Place), Is.False);
            Assert.That(restored.Advance(8400, Resolve, Place), Is.True);
            var expected = new List<(string Id, int Count)> { ("armor.special-suit", 2), ("armor.heavy", 2) };
            if (shockGuard) expected.Add((InventoryCatalog.ShockGuardId, 2));
            Assert.That(placed.Where(row => row.Tier == 3).GroupBy(row => row.Id).Select(group => (group.Key, group.Count())),
                Is.EquivalentTo(expected));
            var completed = restored.Capture(new CheckpointRandom(123));
            Assert.That(completed.equipmentVersion, Is.EqualTo((int)version));
            if (shockGuard)
            {
                completed.equipmentVersion = (int)FarmEquipmentVersion.Approved;
                Assert.That(latest.RestorePreview(completed), Is.Null);
            }
            Assert.That(placed.Any(row => row.Seconds >= 8190 && row.Tier < 3), Is.True);
            Assert.That(restored.LevelThreeCount, Is.Zero);
            state.armorPlaced++;
            Assert.That(legacy.RestorePreview(state), Is.Null);

            static FarmSession.Candidate? Resolve(FarmSession.Roll roll, int level, Random choices)
            {
                if (roll.Group != FarmSession.ApprovedArmorGroup) return null;
                var item = roll.Category == "armor.basic" ? InventoryCatalog.StartingArmor(new CombatArmor()) :
                    InventoryCatalog.FindPickup(roll.Category);
                return new FarmSession.Candidate(item, item.Level);
            }

            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate candidate)
            {
                Assert.That(roll.Quantity, Is.EqualTo(1));
                if (denyFirst)
                {
                    denyFirst = false;
                    return FarmPlacement.NoPosition;
                }
                placed.Add((candidate.Definition.Id, candidate.Level, roll.Seconds));
                return FarmPlacement.Spawned;
            }
        }

        [Test]
        public void AutomaticCatalogLootPreservesOldArmorDrawsAndPerIdLimitAcrossContinue()
        {
            var policy = new FarmPolicy();
            var prior = new FarmSession(policy, 7, 123, equipmentVersion: FarmEquipmentVersion.ShockGuard);
            var latest = new FarmSession(policy, 7, 123, equipmentVersion: FarmEquipmentVersion.AutomaticDisplay);
            var oldArmor = new List<(int Seconds, string Id)>();
            var newArmor = new List<(int Seconds, string Id)>();
            var first = new List<(int Seconds, string Id)>();
            prior.Advance(8400, Resolve, RecordInto(new(), oldArmor));
            latest.Advance(1799, Resolve, RecordInto(first, newArmor));
            Assert.That(first, Is.Not.Empty);
            Assert.That(first.All(row => row.Id is "primary.vesper" or "primary.rook"), Is.True);
            Assert.That(first.All(row => row.Seconds >= 900), Is.True);
            var saved = latest.Capture(new CheckpointRandom(1));
            var restored = latest.RestorePreview(saved);
            Assert.That(restored, Is.Not.Null);
            var second = new List<(int Seconds, string Id)>();
            restored.Advance(8400, Resolve, RecordInto(second, newArmor));
            Assert.That(newArmor, Is.EqualTo(oldArmor));
            Assert.That(first.Concat(second).Select(row => row.Id).Distinct(),
                Is.EquivalentTo(new[] { "primary.vesper", "primary.rook", "primary.aegis", "primary.swift" }));
            Assert.That(second.Count(row => row.Id == "primary.aegis"), Is.EqualTo(2));
            Assert.That(second.Count(row => row.Id == "primary.swift"), Is.EqualTo(2));
            Assert.That(second.All(row => row.Seconds >= 1800), Is.True);
            var finished = restored.Capture(new CheckpointRandom(1));
            Assert.That(latest.RestorePreview(finished), Is.Not.Null);
            finished.displayEquipmentTierThree[0].count = 3;
            Assert.That(latest.RestorePreview(finished), Is.Null);

            var oldSave = latest.RestorePreview(prior.Capture(new CheckpointRandom(1)));
            var oldAfterContinue = new List<(int Seconds, string Id)>();
            Assert.That(oldSave.Advance(8820, Resolve, RecordInto(oldAfterContinue, new())), Is.True);
            Assert.That(oldAfterContinue, Is.Empty);

            static FarmSession.Candidate? Resolve(FarmSession.Roll roll, int level, Random _)
            {
                if (roll.Group != FarmSession.ApprovedArmorGroup) return null;
                var item = roll.Category == "armor.basic" ? InventoryCatalog.StartingArmor(new CombatArmor()) :
                    InventoryCatalog.FindPickup(roll.Category);
                return new FarmSession.Candidate(item, item.Level);
            }

            static Func<FarmSession.Roll, FarmSession.Candidate, FarmPlacement> RecordInto(
                List<(int Seconds, string Id)> displays, List<(int Seconds, string Id)> armors) =>
                (roll, candidate) =>
                {
                    (candidate.Definition.Kind == ItemKind.CatalogPreview ? displays : armors)
                        .Add((roll.Seconds, candidate.Definition.Id));
                    return FarmPlacement.Spawned;
                };
        }

        [Test]
        public void PrecisionCatalogKeepsAutomaticDrawsAndRestoresIndependentCaps()
        {
            var policy = new FarmPolicy();
            var prior = new FarmSession(policy, 7, 123, equipmentVersion: FarmEquipmentVersion.AutomaticDisplay);
            var latest = new FarmSession(policy, 7, 123, equipmentVersion: FarmEquipmentVersion.PrecisionDisplay);
            var priorRolls = new List<(int Seconds, string Id, PrimaryClass Category)>();
            var newRolls = new List<(int Seconds, string Id, PrimaryClass Category)>();
            latest.Advance(1799, (_, _, _) => null, Record(newRolls));
            var resumed = latest.RestorePreview(latest.Capture(new CheckpointRandom(1)));
            Assert.That(resumed, Is.Not.Null);
            resumed.Advance(12000, (_, _, _) => null, Record(newRolls));

            var firstPhase = new List<(int Seconds, string Id, PrimaryClass Category)>();
            prior.Advance(1799, (_, _, _) => null, Record(firstPhase));
            var oldResume = latest.RestorePreview(prior.Capture(new CheckpointRandom(1)));
            Assert.That(oldResume, Is.Not.Null);
            oldResume.Advance(12000, (_, _, _) => null, Record(priorRolls));
            Assert.That(newRolls.Where(row => row.Category == PrimaryClass.Rifle), Is.EqualTo(firstPhase.Concat(priorRolls)));

            var precision = newRolls.Where(row => row.Category == PrimaryClass.Precision).ToArray();
            Assert.That(precision.Select(row => row.Id).Distinct(), Is.EquivalentTo(
                new[] { "primary.falcon", "primary.specter", "primary.horizon", "primary.sentinel" }));
            Assert.That(precision.All(row => row.Seconds >= 900), Is.True);
            Assert.That(precision.All(row => row.Seconds >= 1800 || FindTier(row.Id) == 2), Is.True);
            Assert.That(precision.Where(row => FindTier(row.Id) == 3).GroupBy(row => row.Id).Select(group => group.Count()),
                Is.EquivalentTo(new[] { 2, 2 }));

            var finished = resumed.Capture(new CheckpointRandom(1));
            Assert.That(latest.RestorePreview(finished), Is.Not.Null);
            finished.equipmentVersion = (int)FarmEquipmentVersion.AutomaticDisplay;
            Assert.That(latest.RestorePreview(finished), Is.Null);

            static int FindTier(string id) => InventoryCatalog.FindPickup(id).Level;
            static Func<FarmSession.Roll, FarmSession.Candidate, FarmPlacement> Record(
                List<(int Seconds, string Id, PrimaryClass Category)> rows) => (roll, item) =>
            {
                rows.Add((roll.Seconds, item.Definition.Id, item.Definition.Category));
                return FarmPlacement.Spawned;
            };
        }

        [Test]
        public void CloseAndSupportCatalogKeepsEarlierDrawsAndRestoresIndependentCaps()
        {
            var policy = new FarmPolicy();
            var prior = new FarmSession(policy, 7, 123, equipmentVersion: FarmEquipmentVersion.PrecisionDisplay);
            var latest = new FarmSession(policy, 7, 123, equipmentVersion: FarmEquipmentVersion.CloseAndSupportDisplay);
            var priorRolls = new List<(int Seconds, ItemDefinition Definition)>();
            var currentRolls = new List<(int Seconds, ItemDefinition Definition)>();
            latest.Advance(1799, (_, _, _) => null, Record(currentRolls));
            var resumed = latest.RestorePreview(latest.Capture(new CheckpointRandom(1)));
            Assert.That(resumed, Is.Not.Null);
            resumed.Advance(12000, (_, _, _) => null, Record(currentRolls));

            prior.Advance(1799, (_, _, _) => null, Record(priorRolls));
            var oldResume = latest.RestorePreview(prior.Capture(new CheckpointRandom(1)));
            Assert.That(oldResume, Is.Not.Null);
            oldResume.Advance(12000, (_, _, _) => null, Record(priorRolls));
            Assert.That(currentRolls.Where(row => row.Definition.Category is PrimaryClass.Rifle or PrimaryClass.Precision),
                Is.EqualTo(priorRolls));

            var added = currentRolls.Where(row => row.Definition.Category is PrimaryClass.CloseRange or PrimaryClass.Support).ToArray();
            Assert.That(added.Select(row => row.Definition.Id).Distinct(), Is.EquivalentTo(
                new[] { "primary.morrow", "primary.bastion", "primary.reaver", "primary.rampart", "primary.tempest", "primary.cyclone" }));
            Assert.That(added.All(row => row.Seconds >= 900), Is.True);
            Assert.That(added.All(row => row.Seconds >= 1800 || row.Definition.Level == 2), Is.True);
            Assert.That(added.Where(row => row.Definition.Level == 3).GroupBy(row => row.Definition.Id).Select(group => group.Count()),
                Is.EquivalentTo(new[] { 2, 2, 2 }));

            var finished = resumed.Capture(new CheckpointRandom(1));
            Assert.That(latest.RestorePreview(finished), Is.Not.Null);
            finished.equipmentVersion = (int)FarmEquipmentVersion.PrecisionDisplay;
            Assert.That(latest.RestorePreview(finished), Is.Null);

            static Func<FarmSession.Roll, FarmSession.Candidate, FarmPlacement> Record(
                List<(int Seconds, ItemDefinition Definition)> rows) => (roll, item) =>
            {
                rows.Add((roll.Seconds, item.Definition));
                return FarmPlacement.Spawned;
            };
        }

        [Test]
        public void ApprovedSpecialSuppliesTrackEachSlotAndKeepLegacySavePolicy()
        {
            var policy = new FarmPolicy();
            var old = new FarmSession(policy, 7, 123, approvedBasicSupply: true);
            old.Advance(0, (_, _, _) => null, Place);
            var fresh = new FarmSession(policy, 7, 123, approvedBasicSupply: true, specialSupplyVersion: FarmSpecialSupplyVersion.Fuel);
            var resumedOld = fresh.RestorePreview(old.Capture(new CheckpointRandom(123)));
            Assert.That(resumedOld.Advance(210, (_, _, _) => null, Place), Is.True);
            Assert.That(resumedOld.SpecialPlaced + resumedOld.SpecialUnplaced, Is.Zero);

            fresh.Advance(0, (_, _, _) => null, Place);
            Assert.That(fresh.SpecialPlaced, Is.GreaterThan(0));
            Assert.That(fresh.SpecialUnplaced, Is.GreaterThan(0));
            Assert.That(fresh.SpecialPlaced + fresh.SpecialUnplaced + fresh.SpecialSkippedFuel + fresh.SpecialSkippedUnavailable,
                Is.EqualTo(20));
            var state = fresh.Capture(new CheckpointRandom(123));
            var restored = old.RestorePreview(state);
            Assert.That(restored.Advance(209.99, (_, _, _) => null, Place), Is.False);
            Assert.That(restored.Advance(210, (_, _, _) => null, Place), Is.True);
            Assert.That(restored.SpecialPlaced + restored.SpecialUnplaced + restored.SpecialSkippedFuel + restored.SpecialSkippedUnavailable,
                Is.EqualTo(40));
            state.specialSkippedFuel++;
            Assert.That(old.RestorePreview(state), Is.Null);

            static FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate item)
            {
                Assert.That(roll.Group, Is.EqualTo("special-supplies"));
                Assert.That(item.Definition.Id, Is.EqualTo(roll.Category));
                Assert.That(roll.Quantity, Is.EqualTo(roll.Category == "flare" ? 2 : 1));
                return roll.Category == "flare" ? FarmPlacement.Spawned : FarmPlacement.NoPosition;
            }
        }

        [Test]
        public void InventoryOnlySpecialsUseExistingTicketsAndKeepPreviousCandidatesOnRestore()
        {
            var policy = new FarmPolicy();
            var latest = new FarmSession(policy, 7, 123, specialSupplyVersion: FarmSpecialSupplyVersion.InventoryOnlyItems);
            var previous = new FarmSession(policy, 7, 123, specialSupplyVersion: FarmSpecialSupplyVersion.Fuel);
            var reopened = latest.RestorePreview(previous.Capture(new CheckpointRandom(123)));
            Assert.That(reopened, Is.Not.Null);
            var active = new List<string>();
            var legacy = new List<string>();
            latest.Advance(0, (_, _, _) => null, Record(active));
            reopened.Advance(0, (_, _, _) => null, Record(legacy));
            Assert.That(active, Has.Count.EqualTo(20));
            Assert.That(active, Does.Contain(EquipmentContent.GrenadeId).And.Contain(EquipmentContent.MineId));
            Assert.That(active.Where(id => id is not (EquipmentContent.GrenadeId or EquipmentContent.MineId)),
                Is.EqualTo(legacy));
            Assert.That(latest.SpecialSkippedUnavailable, Is.Zero);
            Assert.That(reopened.SpecialSkippedUnavailable, Is.EqualTo(active.Count - legacy.Count));
            Assert.That(latest.RestorePreview(latest.Capture(new CheckpointRandom(123))), Is.Not.Null);
            Assert.That(FarmPolicy.LegacySpecialSupplies.Select(entry => (entry.id, entry.weight, entry.quantity)),
                Is.EquivalentTo(new[] { ("grenade", 30, 2), ("mine", 20, 2), ("flare", 25, 2),
                    ("flare-tool", 15, 1), ("fuel", 10, 1) }));

            static Func<FarmSession.Roll, FarmSession.Candidate, FarmPlacement> Record(List<string> ids) => (roll, candidate) =>
            {
                var definition = candidate.Definition;
                ids.Add(definition.Id);
                if (definition.Id is EquipmentContent.GrenadeId or EquipmentContent.MineId)
                {
                    Assert.That(roll.Quantity, Is.EqualTo(2));
                    Assert.That(definition.StackLimit, Is.EqualTo(3));
                    Assert.That(definition.Kind, Is.EqualTo(ItemKind.InventoryOnly));
                    Assert.That(definition.Effect, Is.EqualTo(ItemEffect.None));
                    Assert.That(definition.NeedsPoint || definition.Reusable, Is.False);
                    Assert.That(definition.DamageClassification.Type, Is.EqualTo(GameDamageType.Explosive));
                    Assert.That(definition.DamageClassification.Policy, Is.EqualTo(GameDamagePolicy.Unspecified));
                }
                return FarmPlacement.Spawned;
            };
        }

        [Test]
        public void SmokeSpecialSupplyUsesSharedTicketsAndRestoresBothPoolVersions()
        {
            var expected = new[] { ("grenade", 20, 2), ("mine", 15, 2), ("flare", 25, 2),
                ("flare-tool", 15, 1), ("fuel", 10, 1), (EquipmentContent.SmokeGrenadeId, 15, 2) };
            Assert.That(FarmPolicy.ApprovedSpecialSupplies.Select(entry => (entry.id, entry.weight, entry.quantity)),
                Is.EquivalentTo(expected));
            var policy = new FarmPolicy();
            var current = new FarmSession(policy, 7, 123, specialSupplyVersion: FarmSpecialSupplyVersion.SmokeSupply);
            var legacy = new FarmSession(policy, 7, 123, specialSupplyVersion: FarmSpecialSupplyVersion.InventoryOnlyItems);
            var oldSave = legacy.Capture(new CheckpointRandom(123));
            var restored = current.RestorePreview(oldSave);
            Assert.That(restored, Is.Not.Null);
            var quantities = new List<int>();
            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate candidate)
            {
                if (roll.Category == EquipmentContent.SmokeGrenadeId) quantities.Add(roll.Quantity);
                return FarmPlacement.Spawned;
            }
            restored.Advance(420, (_, _, _) => null, Place);
            Assert.That(quantities, Is.Empty);
            current.Advance(420, (_, _, _) => null, Place);
            Assert.That(quantities, Is.Not.Empty.And.All.EqualTo(2));
            Assert.That(current.RestorePreview(current.Capture(new CheckpointRandom(123))), Is.Not.Null);

            var bundles = LogisticsSupplyBundle.Roll(GrowthSkill.E, new System.Random(123), out var manifest);
            Assert.That(bundles.Any(bundle => bundle.id == EquipmentContent.SmokeGrenadeId && bundle.quantity == 2), Is.True);
            Assert.That(LogisticsSupplyBundle.Valid(GrowthSkill.E, bundles, manifest), Is.True);
        }

        [Test]
        public void FuelUsesItsExistingSpecialTicketsWithoutChangingLegacyReplay()
        {
            const int seed = 123;
            var entry = FarmPolicy.ApprovedSpecialSupplies.Single(candidate => candidate.id == "fuel");
            Assert.That((entry.weight, entry.quantity), Is.EqualTo((10, 1)));
            Assert.That(FarmPolicy.ApprovedSpecialSupplies.Sum(candidate => candidate.weight), Is.EqualTo(100));

            var policy = new FarmPolicy();
            var current = new FarmSession(policy, 7, seed, specialSupplyVersion: FarmSpecialSupplyVersion.Fuel);
            current.BeginLootLedger(true, 0, 0);
            var original = current.Capture(new CheckpointRandom(seed));
            Assert.That(original.specialSupplyVersion, Is.EqualTo(2));
            original.specialSupplyVersion = 1;
            var legacy = current.RestorePreview(original);
            Assert.That(legacy, Is.Not.Null);

            var currentIds = new List<string>();
            var legacyIds = new List<string>();
            Assert.That(current.Advance(0, (_, _, _) => null, Record(currentIds)), Is.True);
            Assert.That(legacy.Advance(0, (_, _, _) => null, Record(legacyIds)), Is.True);
            int fuel = currentIds.Count(id => id == "fuel");
            Assert.That(fuel, Is.GreaterThan(0));
            Assert.That(currentIds.Where(id => id != "fuel"), Is.EqualTo(legacyIds));
            Assert.That(legacy.SpecialSkippedFuel, Is.EqualTo(fuel));
            Assert.That(current.SpecialSkippedFuel, Is.Zero);
            Assert.That(current.SpecialSkippedUnavailable, Is.EqualTo(legacy.SpecialSkippedUnavailable));
            Assert.That(current.SpecialPlaced + current.SpecialSkippedUnavailable, Is.EqualTo(20));

            var reopened = legacy.RestorePreview(current.Capture(new CheckpointRandom(seed)));
            Assert.That(reopened, Is.Not.Null);
            var resumed = new List<string>();
            var continuous = new List<string>();
            Assert.That(reopened.Advance(209.99, (_, _, _) => null, Record(resumed)), Is.False);
            Assert.That(reopened.Advance(210, (_, _, _) => null, Record(resumed)), Is.True);
            Assert.That(current.Advance(210, (_, _, _) => null, Record(continuous)), Is.True);
            Assert.That(resumed, Is.EqualTo(continuous));
            Assert.That(reopened.SpecialPlaced + reopened.SpecialSkippedUnavailable, Is.EqualTo(40));
            var specialLedger = reopened.LootLedgerSnapshot().scheduled[(int)LootGroup.Special];
            Assert.That(specialLedger.Attempts, Is.EqualTo(40));
            Assert.That(specialLedger.piles, Is.EqualTo(reopened.SpecialPlaced));

            static Func<FarmSession.Roll, FarmSession.Candidate, FarmPlacement> Record(List<string> ids) =>
                (roll, candidate) =>
                {
                    Assert.That(roll.Group, Is.EqualTo("special-supplies"));
                    if (roll.Category == "fuel")
                    {
                        Assert.That(roll.Quantity, Is.EqualTo(1));
                        Assert.That(candidate.Definition, Is.SameAs(InventoryCatalog.FindPickup("fuel")));
                    }
                    ids.Add(roll.Category);
                    return FarmPlacement.Spawned;
                };
        }

        [Test]
        public void ApprovedOtherEquipmentReplacesLegacyDrawsAndRestoresItsOwnPolicy()
        {
            var policy = new FarmPolicy();
            var gear = policy.extraGroups.Single(group => group.id == "gear");
            gear.earlyChance = gear.lateChance = 100;
            gear.entries = new[] { new FarmPolicy.Entry("passive-gear", 100) };
            int legacyAttempts = 0;
            var legacy = new FarmSession(policy, 7, 123);
            legacy.Advance(0, Resolve, Place);
            Assert.That(legacyAttempts, Is.EqualTo(10));
            var fresh = new FarmSession(policy, 7, 123, otherGearVersion: FarmOtherGearVersion.Approved);
            var old = fresh.RestorePreview(legacy.Capture(new CheckpointRandom(1)));
            Assert.That(old.Advance(210, Resolve, Place), Is.True);
            Assert.That(legacyAttempts, Is.EqualTo(20));
            fresh.Advance(0, Resolve, Place);
            Assert.That(legacyAttempts, Is.EqualTo(20));
            Assert.That(fresh.OtherEquipmentPlaced, Is.EqualTo(5));
            var resumed = legacy.RestorePreview(fresh.Capture(new CheckpointRandom(1)));
            Assert.That(resumed.Advance(0, Resolve, Place), Is.False);
            resumed.Advance(210, Resolve, Place);
            Assert.That(resumed.OtherEquipmentPlaced, Is.EqualTo(10));
            Assert.That(legacyAttempts, Is.EqualTo(20));
            Assert.That(EquipmentContent.ApprovedOtherGear.Select(item => item.Id), Is.EquivalentTo(new[]
                { "gear.backpack", "gear.energy", "gear.medical", "gear.communications" }));
            Assert.That(EquipmentContent.PickApprovedOtherGear(3, new Random(9), _ => true).Level, Is.EqualTo(2));

            FarmSession.Candidate? Resolve(FarmSession.Roll roll, int level, Random choices)
            {
                if (roll.Category == "passive-gear") legacyAttempts++;
                return null;
            }

            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate item)
            {
                Assert.That(roll.Group, Is.EqualTo("other-equipment"));
                Assert.That(roll.Quantity, Is.EqualTo(1));
                Assert.That(item.Definition.Id, Is.EqualTo("gear.backpack"));
                return FarmPlacement.Spawned;
            }
        }
        [Test]
        public void ApprovedOtherGearKeepsRegisteredIdsAndReplayAcrossThirtyMinutes()
        {
            var policy = new FarmPolicy();
            var farm = new FarmSession(policy, 7, 123, otherGearVersion: FarmOtherGearVersion.Approved);
            var first = new List<(int Seconds, int Tier, string Id)>();
            Assert.That(farm.Advance(1680, (_, _, _) => null, Record(first)), Is.True);
            Assert.That(first.Count, Is.EqualTo(45));
            Assert.That(first.Where(row => row.Seconds < 900).Select(row => row.Id).Distinct(),
                Is.EquivalentTo(new[] { "gear.backpack" }));

            var saved = farm.Capture(new CheckpointRandom(1));
            var resumed = new FarmSession(policy, 7, 99,
                otherGearVersion: FarmOtherGearVersion.Enhancement).RestorePreview(saved);
            Assert.That(resumed, Is.Not.Null);
            var later = new List<(int Seconds, int Tier, string Id)>();
            Assert.That(resumed.Advance(1680, (_, _, _) => null, Record(later)), Is.False);
            Assert.That(resumed.Advance(2520, (_, _, _) => null, Record(later)), Is.True);
            var uninterrupted = new List<(int Seconds, int Tier, string Id)>();
            Assert.That(farm.Advance(2520, (_, _, _) => null, Record(uninterrupted)), Is.True);
            Assert.That(later, Is.EqualTo(uninterrupted));
            Assert.That(later.Count, Is.EqualTo(20));
            Assert.That(later.Any(row => row.Tier == 3 && InventoryCatalog.FindPickup(row.Id).Level == 2), Is.True);
            Assert.That(first.Concat(later).Select(row => row.Id).Distinct(),
                Is.EquivalentTo(new[] { "gear.backpack", "gear.energy", "gear.medical", "gear.communications" }));
            Assert.That(resumed.OtherEquipmentPlaced, Is.EqualTo(65));
            Assert.That(resumed.Capture(new CheckpointRandom(1)).otherEquipmentTierThree, Is.Empty);

            static Func<FarmSession.Roll, FarmSession.Candidate, FarmPlacement> Record(List<(int, int, string)> list) =>
                (roll, item) =>
                {
                    Assert.That(roll.Group, Is.EqualTo("other-equipment"));
                    Assert.That(roll.Quantity, Is.EqualTo(1));
                    Assert.That(InventoryCatalog.FindPickup(item.Definition.Id), Is.SameAs(item.Definition));
                    list.Add((roll.Seconds, roll.Level, item.Definition.Id));
                    return FarmPlacement.Spawned;
                };
        }

        [Test]
        public void EnhancementModulesRespectTierAndSuccessfulPlacementCapAfterRestore()
        {
            const string module = EquipmentContent.EnhancementModuleId;
            var policy = new FarmPolicy();
            var farm = new FarmSession(policy, 7, 123, otherGearVersion: FarmOtherGearVersion.Enhancement);
            bool failOne = true;
            int modules = 0, cappedFallbacks = 0;
            farm.Advance(1799, (_, _, _) => null, Place);
            Assert.That(modules, Is.Zero);
            farm.Advance(2520, (_, _, _) => null, Place);
            Assert.That(failOne, Is.False);
            Assert.That(modules, Is.EqualTo(2));
            var saved = farm.Capture(new CheckpointRandom(1));
            Assert.That(saved.otherEquipmentTierThree.Single().id, Is.EqualTo(module));
            Assert.That(saved.otherEquipmentTierThree.Single().count, Is.EqualTo(2));

            var restored = farm.RestorePreview(saved);
            Assert.That(restored, Is.Not.Null);
            cappedFallbacks = 0;
            restored.Advance(3360, (_, _, _) => null, Place);
            Assert.That(modules, Is.EqualTo(2));
            Assert.That(cappedFallbacks, Is.GreaterThan(0));
            saved.otherEquipmentTierThree[0].count = 3;
            Assert.That(farm.RestorePreview(saved), Is.Null);
            saved.otherEquipmentTierThree[0].count = 2;
            saved.otherEquipmentVersion = (int)FarmOtherGearVersion.Approved;
            Assert.That(farm.RestorePreview(saved), Is.Null);

            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate item)
            {
                if (roll.Group != "other-equipment") return FarmPlacement.Unsupported;
                if (item.Definition.Id == module)
                {
                    Assert.That(roll.Seconds, Is.GreaterThanOrEqualTo(1800));
                    Assert.That(roll.Level, Is.EqualTo(3));
                    if (failOne)
                    {
                        failOne = false;
                        return FarmPlacement.NoPosition;
                    }
                    modules++;
                }
                else if (roll.Level == 3)
                {
                    Assert.That(item.Level, Is.EqualTo(2));
                    cappedFallbacks++;
                }
                return FarmPlacement.Spawned;
            }
        }

        [TestCase(899, 99, 1, .99, "gear.backpack")]
        [TestCase(900, 69, 2, .99, "gear.backpack")]
        [TestCase(900, 70, 2, .10, "gear.medical")]
        [TestCase(900, 70, 2, .40, "gear.energy")]
        [TestCase(900, 70, 2, .80, "gear.communications")]
        [TestCase(1800, 20, 3, .40, "gear.energy")]
        [TestCase(1800, 70, 3, .50, "gear.vitals")]
        [TestCase(1800, 70, 2, .10, "gear.medical")]
        public void ProductionSupportGearUsesApprovedTierTicketsAndExistingCaps(int seconds, int ticket,
            int maximumLevel, double uniformSample, string expectedId)
        {
            int tier = ScheduledLootSession.TierAt(seconds, ticket);
            Assert.That(EquipmentContent.ProductionCarriedGear(tier, maximumLevel, uniformSample),
                Is.SameAs(EquipmentContent.Find(expectedId)));
        }

        [Test]
        public void ApprovedInstallationDrawsReserveInactiveTicketsAndRerollCappedGenerator()
        {
            var approved = Enumerable.Range(0, 100)
                .Select(ticket => FarmSession.PickInstallation(FarmPolicy.ApprovedInstallationLoot, ticket)).ToArray();
            Assert.That(approved.GroupBy(entry => entry.Id).Select(group => (group.Key, group.Count())),
                Is.EquivalentTo(new[]
                {
                    ("barricade", 25), ("placed-light", 20), ("generator", 10), ("campfire", 10),
                    ("rest-site", 10), ("field-infirmary", 10), ("supply-storage", 10), ("mounted", 5)
                }));
            Assert.That(approved.Where(entry => entry.Id == "barricade").All(entry => entry.Quantity == 2), Is.True);
            var rerolls = Enumerable.Range(0, FarmPolicy.InstallationRerollWeight)
                .Select(ticket => FarmSession.PickInstallation(FarmPolicy.InstallationRerolls, ticket)).ToArray();
            Assert.That(rerolls.Any(entry => entry.IsGenerator || entry.Id == "mounted"), Is.False);
            Assert.That(rerolls.Length, Is.EqualTo(85));

            var policy = new FarmPolicy();
            var fresh = new FarmSession(policy, 7, 123, fixedGenerators: 2, installationVersion: FarmInstallationVersion.ReservedStation);
            var placed = new List<string>();
            fresh.Advance(0, Resolve, Place);
            Assert.That(fresh.GeneratorCount, Is.EqualTo(2));
            Assert.That(fresh.InstallationSkippedReserved, Is.EqualTo(1));
            Assert.That(placed.Count, Is.EqualTo(4));
            Assert.That(placed, Does.Not.Contain("generator"));
            Assert.That(placed, Does.Not.Contain("mounted"));
            var restored = fresh.RestorePreview(fresh.Capture(new CheckpointRandom(3)));
            Assert.That(restored.Advance(0, Resolve, Place), Is.False);
            Assert.That(restored.InstallationPlaced, Is.EqualTo(4));

            var active = new FarmSession(policy, 7, 123, fixedGenerators: 2,
                installationVersion: FarmInstallationVersion.OccupiedStation);
            var reservedPlacements = placed.ToArray();
            placed.Clear();
            active.Advance(0, Resolve, Place);
            Assert.That(active.InstallationSkippedReserved, Is.Zero);
            Assert.That(active.InstallationPlaced, Is.EqualTo(5));
            Assert.That(placed.Count(id => id == EquipmentContent.OccupiedStationId), Is.EqualTo(1));
            Assert.That(placed.Where(id => id != EquipmentContent.OccupiedStationId), Is.EqualTo(reservedPlacements));
            var activeState = active.Capture(new CheckpointRandom(3));
            Assert.That(active.RestorePreview(activeState), Is.Not.Null);
            activeState.installationSkippedReserved = 1;
            Assert.That(active.RestorePreview(activeState), Is.Null);

            var old = new FarmSession(policy, 7, 123);
            old.Advance(0, Resolve, Place);
            int legacySupportRounds = 0;
            var legacy = fresh.RestorePreview(old.Capture(new CheckpointRandom(3)));
            Assert.That(legacy.Advance(210, Resolve, Place, _ => { legacySupportRounds++; return 0; }), Is.True);
            Assert.That(legacySupportRounds, Is.EqualTo(1));
            Assert.That(legacy.InstallationPlaced, Is.Zero);

            FarmSession.Candidate? Resolve(FarmSession.Roll roll, int _, Random ignored) =>
                roll.Group == "installation" ? new FarmSession.Candidate(EquipmentContent.Find(roll.Category), 1) : null;

            FarmPlacement Place(FarmSession.Roll roll, FarmSession.Candidate _)
            {
                placed.Add(roll.Category);
                return FarmPlacement.Spawned;
            }
        }

        [Test]
        public void ApprovedBasicSupplySharesOneTableAndKeepsLegacyRunsResumable()
        {
            Assert.That(FarmPolicy.ApprovedBasicSupplies.Select(entry => (entry.id, entry.weight, entry.quantity)),
                Is.EquivalentTo(new[]
                {
                    ("ammo.common", 25, 2), ("ammo.box", 20, 1), ("treatment", 20, 2),
                    ("infection-cure", 15, 2), ("energy", 5, 2), ("health-up", 5, 1),
                    ("mobility-up", 5, 1), ("stamina", 5, 2)
                }));
            var policy = new FarmPolicy();
            var oldRun = new FarmSession(policy, 7, 123);
            oldRun.Advance(0, (_, _, _) => null, (_, _) => FarmPlacement.Unsupported);
            var newRun = new FarmSession(policy, 7, 123, approvedBasicSupply: true);
            var legacy = newRun.RestorePreview(oldRun.Capture(new CheckpointRandom(1)));
            Assert.That(legacy, Is.Not.Null);
            legacy.Advance(210, (_, _, _) => null, (_, _) => FarmPlacement.Unsupported);
            Assert.That(legacy.GuaranteedRolls, Is.EqualTo(175));

            newRun.Advance(0, (_, _, _) => null, (_, _) => FarmPlacement.Unsupported);
            var saved = newRun.Capture(new CheckpointRandom(1));
            Assert.That(saved.guaranteed, Is.EqualTo(70));
            var restored = oldRun.RestorePreview(saved);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Advance(0, (_, _, _) => null, (_, _) => FarmPlacement.Unsupported), Is.False);
            restored.Advance(210, (_, _, _) => null, (_, _) => FarmPlacement.Unsupported);
            Assert.That(restored.GuaranteedRolls, Is.EqualTo(140));
            saved.basicSupplyVersion = 2;
            Assert.That(oldRun.RestorePreview(saved), Is.Null);
        }

        [Test]
        public void ProductionSupportTicketsKeepTheApprovedWeightWithoutRedistribution()
        {
            var items = Enumerable.Range(0, 100).Select(Encounter.ProductionSupportForTicket).ToArray();
            Assert.That(items.Count(item => item == null), Is.EqualTo(60));
            var counts = items.Where(item => item != null).GroupBy(item => item.Id)
                .Select(group => (group.Key, group.Count()));
            Assert.That(counts, Is.EquivalentTo(new[]
            {
                ("campfire", 10), ("rest-site", 10), ("field-infirmary", 10), ("supply-storage", 10)
            }));
            Assert.That(Encounter.ProductionSupportForTicket(-1), Is.Null);
            Assert.That(Encounter.ProductionSupportForTicket(100), Is.Null);
        }
        [Test]
        public void FixedLootEquipmentPoolsKeepUnsupportedSlotsAndApplyTierCapsWithinTheirOwnPool()
        {
            var catalog = new[]
            {
                new LootCandidate("fixture-padding", LootGroup.Equipment, tier: 1, isArmor: true),
                new LootCandidate("fixture-ornamental-vest", LootGroup.Equipment, tier: 3, isArmor: true),
                new LootCandidate("fixture-decorative-part", LootGroup.Parts, tier: 1)
            };
            var session = new ScheduledLootSession(catalog, 7, 5, seed: 5, splitEquipment: true);
            session.Advance(3300, (slot, entry) =>
            {
                if (slot.Group == LootGroup.Equipment) Assert.That(slot.ArmorPool, Is.True);
                return FarmPlacement.Spawned;
            });
            Assert.That(session.SuccessfulTierThree("fixture-ornamental-vest"), Is.EqualTo(2));
            Assert.That(session.Tally(LootGroup.Equipment).fallback, Is.GreaterThan(0));
            Assert.That(session.Tally(LootGroup.Equipment).noCandidate, Is.GreaterThan(session.Tally(LootGroup.Equipment).succeeded));
            Assert.That(session.Tally(LootGroup.Parts).fallback, Is.GreaterThan(0));
            Assert.That(session.Tally(LootGroup.Parts).noCandidate, Is.Zero);
            var saved = session.Capture();
            Assert.That(saved.splitEquipment, Is.True);
            Assert.That(ScheduledLootSession.Restore(saved, catalog).SuccessfulItems("fixture-padding"),
                Is.EqualTo(session.SuccessfulItems("fixture-padding")));
        }

        [Test]
        public void FixedLootScheduleCountsRegionalSlotsAndAllBundleBoundaries()
        {
            var session = new ScheduledLootSession(Array.Empty<LootCandidate>(), 7, 5, 3031);
            var expected = new[] { (0, 1), (209, 1), (210, 2), (840, 5), (1050, 6), (1680, 9),
                (1889, 9), (1890, 10), (2940, 15), (3000, 15), (3150, 16), (3300, 16) };
            foreach (var (seconds, cycles) in expected)
            {
                session.Advance(seconds, (_, _) => throw new InvalidOperationException("No catalog entries."));
                Assert.That(session.Cycles, Is.EqualTo(cycles), $"At {seconds}s");
                Assert.That(session.NextSeconds, Is.EqualTo(cycles * 210L));
                long planned = Enum.GetValues(typeof(LootGroup)).Cast<LootGroup>().Sum(group => session.Tally(group).Scheduled);
                Assert.That(planned, Is.EqualTo(Math.Min(cycles, 9) * 115 + Math.Max(0, cycles - 9) * 125));
            }
            Assert.That(session.Tally(LootGroup.Equipment).noCandidate, Is.EqualTo(9 * 10 + 7 * 15));

            var regional = new ScheduledLootSession(new[] { new LootCandidate("ornament", LootGroup.Basic) }, 7, 5, 3031);
            var regions = new List<int>();
            regional.Advance(0, (slot, _) => { regions.Add(slot.Region); return FarmPlacement.Spawned; });
            for (int region = 0; region < 7; region++)
                Assert.That(regions.Count(value => value == region), Is.EqualTo(5));
            Assert.That(regions.Count(value => value == -1), Is.EqualTo(35));
        }

        [TestCase(899, 100, 0, 0)]
        [TestCase(900, 70, 30, 0)]
        [TestCase(1799, 70, 30, 0)]
        [TestCase(1800, 20, 50, 30)]
        public void FixedLootTiersHaveExactApprovedRollRanges(int seconds, int one, int two, int three)
        {
            var roll = Enumerable.Range(0, 100).Select(value => ScheduledLootSession.TierAt(seconds, value)).ToArray();
            Assert.That(roll.Count(tier => tier == 1), Is.EqualTo(one));
            Assert.That(roll.Count(tier => tier == 2), Is.EqualTo(two));
            Assert.That(roll.Count(tier => tier == 3), Is.EqualTo(three));
        }

        [Test]
        public void FixedLootTrackSuccessfulIdsAndLowerTierFallbackIndependentlyOfPlacement()
        {
            var catalog = new[]
            {
                new LootCandidate("ornament-a", LootGroup.Equipment, 3), new LootCandidate("ornament-b", LootGroup.Equipment, 3),
                new LootCandidate("ornament-basic", LootGroup.Equipment, 1),
                new LootCandidate("support-a", LootGroup.OtherEquipment, 3),
                new LootCandidate("fixture-installation", LootGroup.Installation, isGenerator: true)
            };
            var session = new ScheduledLootSession(catalog, 7, 5, 3481);
            var blockedIds = new HashSet<string>();
            session.Advance(3300, (slot, item) =>
            {
                if (item.Tier == 3 && blockedIds.Add(item.Id))
                {
                    Assert.That(session.SuccessfulTierThree(item.Id), Is.Zero);
                    return FarmPlacement.NoPosition;
                }
                if (item.IsGenerator && session.Tally(LootGroup.Installation).PlacementAttempts == 0)
                    return FarmPlacement.NoPosition;
                Assert.That(item.Group, Is.EqualTo(slot.Group));
                Assert.That(item.Tier, Is.LessThanOrEqualTo(slot.Tier));
                return FarmPlacement.Spawned;
            });
            Assert.That(session.SuccessfulTierThree("ornament-a"), Is.EqualTo(2));
            Assert.That(session.SuccessfulTierThree("ornament-b"), Is.EqualTo(2));
            Assert.That(session.SuccessfulTierThree("support-a"), Is.EqualTo(2));
            Assert.That(session.GeneratorCount, Is.EqualTo(2));
            Assert.That(session.Tally(LootGroup.Installation).noPosition, Is.EqualTo(1));
            Assert.That(session.Tally(LootGroup.Installation).capped, Is.EqualTo(77));
            Assert.That(session.Tally(LootGroup.Equipment).noPosition, Is.EqualTo(2));
            Assert.That(session.Tally(LootGroup.Equipment).fallback, Is.GreaterThan(0));
            Assert.That(session.Tally(LootGroup.OtherEquipment).noCandidate, Is.GreaterThan(0));
            Assert.That(session.Tally(LootGroup.OtherEquipment).capped, Is.GreaterThan(0));
            Assert.That(session.Tally(LootGroup.Parts).PlacementAttempts, Is.Zero);
        }

        [Test]
        public void FixedLootRoundTripReplaysChoicesAndRejectsUnknownHistory()
        {
            var catalog = new[]
            {
                new LootCandidate("a", LootGroup.Equipment, 3), new LootCandidate("b", LootGroup.Equipment, 3),
                new LootCandidate("basic-a", LootGroup.Basic), new LootCandidate("basic-b", LootGroup.Basic)
            };
            var session = new ScheduledLootSession(catalog, 7, 5, 9501);
            session.Advance(1890, (_, _) => FarmPlacement.Spawned);
            var checkpoint = session.Capture();
            var json = UnityEngine.JsonUtility.ToJson(checkpoint);
            var saved = UnityEngine.JsonUtility.FromJson<ScheduledLootCheckpoint>(json);
            var restored = ScheduledLootSession.Restore(saved, catalog.Reverse());
            Assert.That(restored, Is.Not.Null);
            var first = Trace(session);
            Assert.That(Trace(restored), Is.EqualTo(first));
            Assert.That(first.Count(text => text.EndsWith("basic-a", StringComparison.Ordinal)), Is.GreaterThan(100));
            Assert.That(first.Count(text => text.EndsWith("basic-b", StringComparison.Ordinal)), Is.GreaterThan(100));
            Assert.That(restored.Capture().tierThree.Select(row => (row.id, row.count)),
                Is.EqualTo(session.Capture().tierThree.Select(row => (row.id, row.count))));
            Assert.That(ScheduledLootSession.Restore(null, catalog), Is.Null);
            saved.version = 0;
            Assert.That(ScheduledLootSession.Restore(saved, catalog), Is.Null);
            saved = UnityEngine.JsonUtility.FromJson<ScheduledLootCheckpoint>(json);
            saved.groups[0].succeeded++;
            Assert.That(ScheduledLootSession.Restore(saved, catalog), Is.Null);
            saved = UnityEngine.JsonUtility.FromJson<ScheduledLootCheckpoint>(json);
            saved.tierThree = new[] { new ScheduledLootCheckpoint.ItemSuccess { id = "a", count = 3 } };
            Assert.That(ScheduledLootSession.Restore(saved, catalog), Is.Null);

            static List<string> Trace(ScheduledLootSession value)
            {
                var choices = new List<string>();
                value.Advance(3300, (slot, item) =>
                {
                    choices.Add($"{slot.Seconds}/{slot.Group}/{slot.Region}/{slot.Tier}/{item.Id}");
                    return FarmPlacement.Spawned;
                });
                return choices;
            }
        }

        [Test]
        public void FixedLootValidatesCatalogAndCannotReplayAPartialThrowingBundle()
        {
            var invalid = new[] { new LootCandidate("same", LootGroup.Basic), new LootCandidate("same", LootGroup.Special) };
            Assert.Throws<ArgumentException>(() => new ScheduledLootSession(invalid, 7, 5, 1));
            Assert.Throws<ArgumentException>(() => new ScheduledLootSession(
                new[] { new LootCandidate("bad-tier", LootGroup.Basic, 1) }, 7, 5, 1));
            var session = new ScheduledLootSession(new[] { new LootCandidate("decor", LootGroup.Basic) }, 7, 5, 1);
            Assert.Throws<InvalidOperationException>(() => session.Advance(0, (_, _) => throw new InvalidOperationException()));
            Assert.Throws<InvalidOperationException>(() => session.Advance(0, (_, _) => FarmPlacement.Spawned));
            Assert.Throws<InvalidOperationException>(() => session.Capture());
        }

        [Test]
        public void SeededRollsRepeatAndEveryRegionGetsFiveUnweightedConsumableDraws()
        {
            var first = Snapshot(3103);
            CollectionAssert.AreEqual(first, Snapshot(3103));
            CollectionAssert.AreNotEqual(first, Snapshot(3104));
            foreach (int second in new[] { 0, 210 })
            {
                var batch = first.Where(roll => roll.Seconds == second && roll.Group == "consumables").ToArray();
                Assert.That(batch.Length, Is.EqualTo(second == 0 ? 100 : 75));
                for (int region = 0; region < 7; region++)
                    Assert.That(batch.Count(roll => roll.Region == region), Is.EqualTo(5));
                Assert.That(batch.Count(roll => roll.Region < 0), Is.EqualTo(batch.Length - 35));
            }
        }

        [Test]
        public void ScheduledTimeSetsIndependentGroupsAndTierGates()
        {
            var policy = new FarmPolicy { intervalSeconds = 30 };
            policy.extraGroups[0].earlyChance = 0;
            policy.extraGroups[1].earlyChance = 100;
            policy.extraGroups[1].lateChance = 100;
            var rolls = new List<FarmSession.Roll>();
            var session = new FarmSession(policy, 7, 0);
            session.Advance(1800, Capture, (_, _) => FarmPlacement.Spawned);
            Assert.That(rolls.Count(r => r.Seconds == 0 && r.Group == "gear"), Is.EqualTo(10));
            Assert.That(rolls.Count(r => r.Seconds == 0 && r.Group == "parts"), Is.Zero);
            Assert.That(rolls.Count(r => r.Seconds == 1800 && r.Group == "parts"), Is.EqualTo(10));
            Assert.That(rolls.First(r => r.Seconds == 870).Level, Is.EqualTo(1));
            Assert.That(rolls.First(r => r.Seconds == 900).Level, Is.EqualTo(2));
            Assert.That(rolls.First(r => r.Seconds == 1770).Level, Is.EqualTo(2));
            Assert.That(rolls.First(r => r.Seconds == 1800).Level, Is.EqualTo(3));

            FarmSession.Candidate? Capture(FarmSession.Roll roll, int level, Random random)
            {
                rolls.Add(roll);
                return new FarmSession.Candidate(null, 1);
            }
        }

        [Test]
        public void TierAndGeneratorCapsCountSuccessfulMaterializationAcrossCycles()
        {
            var policy = new FarmPolicy { intervalSeconds = 10, levelTwoAt = 10, levelThreeAt = 20 };
            foreach (var group in policy.extraGroups) group.earlyChance = group.lateChance = 100;
            policy.extraGroups[2].entries = new[] { new FarmPolicy.Entry("generator", 100) };
            var session = new FarmSession(policy, 7, 73);
            int rejectedGenerators = 0;
            session.Advance(0, Resolve, (roll, selected) =>
            {
                if (roll.Category != "generator") return FarmPlacement.Spawned;
                rejectedGenerators++;
                return FarmPlacement.NoPosition;
            });
            Assert.That(rejectedGenerators, Is.EqualTo(10));
            Assert.That(session.GeneratorCount, Is.Zero);
            session.Advance(60, Resolve, (_, _) => FarmPlacement.Spawned);
            Assert.That(session.GeneratorCount, Is.EqualTo(2));
            Assert.That(session.LevelThreeCount, Is.EqualTo(2));
            Assert.That(session.Unplaced, Is.EqualTo(10));

            FarmSession.Candidate? Resolve(FarmSession.Roll roll, int tier, Random random) =>
                new FarmSession.Candidate(null, roll.Group is "gear" or "parts" ? tier : 1);
        }

        [Test]
        public void FixedGeneratorsShareTheMatchCapWithRandomPlacements()
        {
            var policy = new FarmPolicy();
            var group = policy.extraGroups[2];
            group.earlyChance = group.lateChance = 100;
            group.entries = new[] { new FarmPolicy.Entry("generator", 100) };
            var session = new FarmSession(policy, 7, 81, fixedGenerators: 1);
            int placed = 0;
            session.Advance(630, (_, _, _) => new FarmSession.Candidate(null, 1), (roll, _) =>
            {
                if (roll.Category == "generator") placed++;
                return FarmPlacement.Spawned;
            });
            Assert.That(placed, Is.EqualTo(1));
            Assert.That(session.GeneratorCount, Is.EqualTo(2));
        }

        [Test]
        public void DefaultPolicyKeepsApprovedVacanciesAndWeights()
        {
            var policy = new FarmPolicy();
            Assert.That(policy.ValidFor(7), Is.True);
            CollectionAssert.AreEqual(new[] { 22, 15, 15, 10, 4, 2, 6, 4, 2, 8, 3, 3, 3, 3 },
                policy.consumables.Select(entry => entry.weight).ToArray());
            CollectionAssert.AreEqual(new[] { 2, 1, 2, 2, 2, 1, 2, 2, 1, 2, 1, 1, 1, 2 },
                policy.consumables.Select(entry => entry.quantity).ToArray());
            var session = new FarmSession(policy, 7, 42);
            Assert.That(session.Advance(0, (_, _, _) => null, (_, _) => FarmPlacement.Spawned), Is.True);
            Assert.That(session.Spawned, Is.Zero);
            Assert.That(session.MissingDefinitions, Is.GreaterThanOrEqualTo(100));
            Assert.That(session.Advance(209.99, (_, _, _) => null, (_, _) => FarmPlacement.Spawned), Is.False);
            Assert.That(session.Advance(210, (_, _, _) => null, (_, _) => FarmPlacement.Spawned), Is.True);
            Assert.That(session.GuaranteedRolls, Is.EqualTo(175));
        }

        [Test]
        public void FixedSuppliesCanCarryQuantitiesButGearRemainsIndividuallyPlaced()
        {
            var supplies = new SupplySettings();
            var row = new SupplySettings.EquipmentPlacement { equipmentId = "aid", quantity = 2, floor = 3 };
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.True);
            row.equipmentId = "armor.light";
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.False);
            row.quantity = 1;
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.True);
            row.equipmentId = "not-yet-defined";
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.False);
        }

        private static FarmSession.Roll[] Snapshot(int seed)
        {
            var rolls = new List<FarmSession.Roll>();
            new FarmSession(new FarmPolicy(), 7, seed).Advance(210, (roll, _, _) =>
            {
                rolls.Add(roll);
                return null;
            }, (_, _) => FarmPlacement.Spawned);
            return rolls.ToArray();
        }
    }
}
