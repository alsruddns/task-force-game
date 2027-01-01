using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class MatchCheckpointStoreTests
    {
        private const string Slot = "62c11adf78494754bf5abac41f4f3b39";
        private string location;
        private MatchCheckpointStore store;
        private string PathToSlot => Path.Combine(location, Slot + ".checkpoint");

        [Test]
        public void ReaperLeapCooldownIsOptionalInLegacyRowsAndRejectsUnapprovedValues()
        {
            const string legacy = "{\"definition\":\"reaper\",\"usesCatalog\":true,\"floor\":1," +
                "\"grade\":3,\"generation\":1,\"health\":3500,\"maximum\":3500}";
            var row = JsonUtility.FromJson<MonsterCheckpoint>(legacy);
            Assert.That(row.creatureLeapRemaining, Is.Zero);
            Assert.That(row.Valid, Is.True);
            var legacyWithCooldown = legacy.Replace("}", ",\"reaperLeapRemaining\":19.5}");
            row = JsonUtility.FromJson<MonsterCheckpoint>(legacyWithCooldown);
            Assert.That(row.RemainingCreatureLeap, Is.EqualTo(19.5));
            Assert.That(row.Valid, Is.True);
            row.creatureLeapRemaining = 20;
            Assert.That(row.Valid, Is.False, "The legacy and current cooldown cannot both be active.");
            row.reaperLeapRemaining = 0;
            row.creatureLeapRemaining = 45;
            Assert.That(row.Valid, Is.True);
            row.creatureLeapRemaining = 46;
            Assert.That(row.Valid, Is.False);
            row.creatureLeapRemaining = 1;
            row.definition = "titan";
            Assert.That(row.Valid, Is.False);
        }

        [Test]
        public void ColossusLeapCooldownUsesItsOwnLimitAndRestoresThroughJson()
        {
            const string data = "{\"definition\":\"colossus\",\"usesCatalog\":true,\"floor\":1," +
                "\"grade\":4,\"generation\":1,\"health\":60000,\"maximum\":60000,\"creatureLeapRemaining\":30}";
            var row = JsonUtility.FromJson<MonsterCheckpoint>(data);
            Assert.That(row.Valid, Is.True);
            Assert.That(row.creatureLeapRemaining, Is.EqualTo(30));
            row = JsonUtility.FromJson<MonsterCheckpoint>(JsonUtility.ToJson(row));
            Assert.That(row.creatureLeapRemaining, Is.EqualTo(30));
            row.creatureLeapRemaining = 30.01;
            Assert.That(row.Valid, Is.False);
            row.creatureLeapRemaining = 0;
            row.reaperLeapRemaining = 30;
            Assert.That(row.Valid, Is.False);
        }

        [Test]
        public void HunterMobilityCheckpointAcceptsLegacyAndRejectsInvalidTimers()
        {
            const string legacy = "{\"definition\":\"hunter\",\"usesCatalog\":true,\"floor\":1," +
                "\"grade\":3,\"generation\":1,\"health\":3500,\"maximum\":3500}";
            var row = JsonUtility.FromJson<MonsterCheckpoint>(legacy);
            Assert.That(row.Valid, Is.True);
            Assert.That(row.hunterMobilityRemaining, Is.Zero);
            row.hunterMobilityRemaining = 10;
            row.hunterMobilityCooldown = 60;
            row = JsonUtility.FromJson<MonsterCheckpoint>(JsonUtility.ToJson(row));
            Assert.That(row.Valid, Is.True);
            row.hunterMobilityCooldown = 61;
            Assert.That(row.Valid, Is.False);
            row.hunterMobilityCooldown = 0;
            Assert.That(row.Valid, Is.False);
            row.hunterMobilityCooldown = 60;
            row.hunterMobilityRemaining = 11;
            Assert.That(row.Valid, Is.False);
            row.hunterMobilityRemaining = 10;
            row.definition = "reaper";
            Assert.That(row.Valid, Is.False);
        }

        [Test]
        public void TitanMovementStateValidatesLegacyAndApprovedTimers()
        {
            var monster = JsonUtility.FromJson<MonsterCheckpoint>(
                "{\"definition\":\"titan\",\"usesCatalog\":true,\"floor\":1,\"grade\":4,\"generation\":1,\"health\":30000,\"maximum\":30000}");
            Assert.That(monster.Valid, Is.True);
            Assert.That(monster.titanSlowCooldown, Is.Zero);
            monster.titanSlowCooldown = 80;
            monster = JsonUtility.FromJson<MonsterCheckpoint>(JsonUtility.ToJson(monster));
            Assert.That(monster.Valid, Is.True);
            monster.titanSlowCooldown = 80.01;
            Assert.That(monster.Valid, Is.False);
            monster.titanSlowCooldown = 50;
            monster.definition = "hunter";
            Assert.That(monster.Valid, Is.False);

            var effect = new TimedSquadEffect { id = Combatant.TitanSlowEffectId, remaining = 10, magnitude = .3f };
            Assert.That(JsonUtility.FromJson<TimedSquadEffect>(JsonUtility.ToJson(effect)).Valid, Is.True);
            effect.remaining = 10.01;
            Assert.That(effect.Valid, Is.False);
            effect.remaining = 10;
            effect.magnitude = .2f;
            Assert.That(effect.Valid, Is.False);
        }

        [SetUp]
        public void Setup()
        {
            location = Path.Combine(Path.GetTempPath(), "TaskForce-Edit-" + Guid.NewGuid().ToString("N"));
            store = new MatchCheckpointStore(location);
        }

        [TearDown]
        public void CleanFixture()
        {
            if (!Directory.Exists(location)) return;
            foreach (string file in Directory.GetFiles(location)) File.Delete(file);
            Directory.Delete(location);
        }

        [Test]
        public void InstallationHealthRoundTripsFractionalValueExactly()
        {
            const double health = 500.17282840196276;
            var state = new InstallationCheckpoint { health = health, maximum = health, baseMaximum = health };
            string json = JsonUtility.ToJson(state);
            var restored = JsonUtility.FromJson<InstallationCheckpoint>(json);
            long expected = BitConverter.DoubleToInt64Bits(health);
            Assert.That(BitConverter.DoubleToInt64Bits(restored.health), Is.EqualTo(expected), json);
            Assert.That(BitConverter.DoubleToInt64Bits(restored.maximum), Is.EqualTo(expected), json);
            Assert.That(BitConverter.DoubleToInt64Bits(restored.baseMaximum), Is.EqualTo(expected), json);
        }

        [Test]
        public void InstallationHealthReadsLegacyNumericValueAndRejectsConflictingEncoding()
        {
            var legacy = JsonUtility.FromJson<InstallationCheckpoint>("{\"health\":149.5}");
            Assert.That(legacy.health, Is.EqualTo(149.5));

            long differentHealth = BitConverter.DoubleToInt64Bits(300d);
            var inconsistent = JsonUtility.FromJson<InstallationCheckpoint>(
                "{\"health\":149.5,\"healthBits\":" + differentHealth + "}");
            Assert.That(double.IsNaN(inconsistent.health), Is.True);
        }

        [Test]
        public void WorldClockLegacyFileIsAcceptedWithoutRewritingAndNewSaveKeepsMigratedTime()
        {
            var value = Example();
            value.world = new WorldTimeState(495);
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Ok));
            string original = File.ReadAllText(PathToSlot);
            Assert.That(store.Read(Slot, out var read), Is.EqualTo(CheckpointStatus.Ok));
            var clock = new WorldClock(new System.Random(1));
            Assert.That(clock.TryRestore(read.world), Is.True);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(180));
            Assert.That(File.ReadAllText(PathToSlot), Is.EqualTo(original));
            read.world = clock.Snapshot;
            Assert.That(store.Write(Slot, read), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Read(Slot, out var converted), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(converted.world.version, Is.EqualTo(WorldTimeState.CurrentVersion));
            Assert.That(clock.TryRestore(converted.world), Is.True);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(180));
            Assert.That(File.ReadAllText(PathToSlot + ".bak"), Is.EqualTo(original));
        }

        [Test]
        public void SilenceRequestStateSurvivesCheckpointWithoutReplayingTheCrossing()
        {
            var value = Example();
            var state = SilenceEventState.Start(400);
            Assert.That(state.Observe(401, finalWave: false, hasActiveSilence: false), Is.True);
            value.silenceEvent = state;
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Read(Slot, out var restored), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(restored.silenceEvent.LastRequest, Is.EqualTo(("silence", 1L)));
            Assert.That(restored.silenceEvent.Observe(401, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(restored.silenceEvent.Observe(400, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(restored.silenceEvent.Observe(403, finalWave: false, hasActiveSilence: false), Is.True);
            Assert.That(restored.silenceEvent.LastRequest, Is.EqualTo(("silence", 2L)));
            restored.silenceEvent.version = 0;
            Assert.That(restored.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
        }

        [Test]
        public void AtomicReplacementListsCurrentMetadataAndRetainsPriorVersion()
        {
            var value = Example();
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Read(Slot, out var read), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(read.runId, Is.EqualTo(value.runId));
            Assert.That(read.CanResume, Is.False);
            value.savedUtcTicks += 1;
            value.surviving = 2;
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.List(out var entries), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(entries.Count, Is.EqualTo(1));
            Assert.That(entries[0].Map, Is.EqualTo(SurvivalMatchRecord.MapId));
            Assert.That(entries[0].CanResume, Is.False);
            Assert.That(entries[0].Surviving, Is.EqualTo(2));
            Assert.That(store.Read(Slot, out var previous, previous: true), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(previous.surviving, Is.EqualTo(1));
        }

        [Test]
        public void FailedReplacementPreservesCurrentAndPriorBytes()
        {
            Assert.That(store.Write(Slot, Example()), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Write(Slot, Example()), Is.EqualTo(CheckpointStatus.Ok));
            string before = File.ReadAllText(PathToSlot);
            string backup = File.ReadAllText(PathToSlot + ".bak");
            using (new FileStream(PathToSlot, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.That(store.Write(Slot, Example()), Is.EqualTo(CheckpointStatus.IoFailure));
            Assert.That(File.ReadAllText(PathToSlot), Is.EqualTo(before));
            Assert.That(File.ReadAllText(PathToSlot + ".bak"), Is.EqualTo(backup));
            Assert.That(Directory.GetFiles(location, "*.tmp"), Is.Empty);
        }

        [Test]
        public void CorruptIncompatibleInvalidAndEndedAreDistinct()
        {
            Assert.That(store.Read("../elsewhere", out _), Is.EqualTo(CheckpointStatus.InvalidSlot));
            Assert.That(store.Read(Slot, out _), Is.EqualTo(CheckpointStatus.Missing));
            var value = Example();
            value.evacuation.ended = true;
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Ended));
            value.evacuation.ended = false;
            value.version = 0;
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Incompatible));
            value.version = MapMatchCheckpoint.CurrentVersion;
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Ok));
            string original = File.ReadAllText(PathToSlot);
            File.WriteAllText(PathToSlot, original.Replace("diagnostic-partial", "damaged"));
            Assert.That(store.Read(Slot, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(store.Write(Slot, value), Is.EqualTo(CheckpointStatus.Corrupt));
            File.WriteAllText(PathToSlot, original.Replace("{\"version\":1", "{\"version\":2"));
            Assert.That(store.Read(Slot, out _), Is.EqualTo(CheckpointStatus.Incompatible));
        }

        [Test]
        public void RepairRejectsChangedBackupIdentityAndIncompatiblePrimary()
        {
            var saved = Example();
            Assert.That(store.Write(Slot, saved), Is.EqualTo(CheckpointStatus.Ok));
            long backupTicks = saved.savedUtcTicks++;
            Assert.That(store.Write(Slot, saved), Is.EqualTo(CheckpointStatus.Ok));
            byte[] goodBackup = File.ReadAllBytes(PathToSlot + ".bak");
            string original = File.ReadAllText(PathToSlot);
            string incompatible = original.Replace("{\"version\":1", "{\"version\":2");
            Assert.That(incompatible, Is.Not.EqualTo(original));
            File.WriteAllText(PathToSlot, incompatible);
            Assert.That(store.Write(Slot, saved, backupTicks), Is.EqualTo(CheckpointStatus.Incompatible));
            Assert.That(File.ReadAllText(PathToSlot), Is.EqualTo(incompatible));

            File.WriteAllText(PathToSlot, "bad primary");
            Assert.That(store.Write(Slot, saved, backupTicks + 1), Is.EqualTo(CheckpointStatus.Corrupt));
            var anotherRun = Example();
            Assert.That(store.Write(Slot, anotherRun, backupTicks), Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(File.ReadAllText(PathToSlot), Is.EqualTo("bad primary"));
            Assert.That(File.ReadAllBytes(PathToSlot + ".bak"), Is.EqualTo(goodBackup));
        }

        [Test]
        public void OnlySelectedSlotAndItsBackupAreDeleted()
        {
            const string other = "62c11adf78494754bf5abac41f4f3b38";
            Assert.That(store.Write(Slot, Example()), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Write(Slot, Example()), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Write(other, Example()), Is.EqualTo(CheckpointStatus.Ok));
            File.Delete(PathToSlot);
            Assert.That(store.List(out var entries), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(entries.Count, Is.EqualTo(2));
            Assert.That(store.Read(Slot, out _, previous: true), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Delete(Slot), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Read(Slot, out _, previous: true), Is.EqualTo(CheckpointStatus.Missing));
            Assert.That(store.Read(other, out _), Is.EqualTo(CheckpointStatus.Ok));
        }

        [Test]
        public void AutosavesSeparatelyRetryUnsafeBoundariesWithoutDuplicatingSuccessfulWrites()
        {
            var auto = new MatchAutosaves(0, 0, 3);
            int wave = 0, recovery = 0;
            bool safe = false;
            bool Save(MatchSaveType kind)
            {
                if (kind == MatchSaveType.Wave) wave++;
                if (kind == MatchSaveType.Recovery) recovery++;
                return safe;
            }

            auto.Tick(179.99, 0, 3, Save);
            Assert.That(recovery, Is.Zero);
            auto.Tick(180, 0, 3, Save);
            Assert.That(recovery, Is.EqualTo(1));
            safe = true;
            auto.Tick(180.5, 0, 3, Save);
            Assert.That(recovery, Is.EqualTo(1));
            auto.Tick(181, 0, 3, Save);
            auto.Tick(300, 1, 3, Save);
            auto.Tick(300.2, 1, 3, Save);
            Assert.That(recovery, Is.EqualTo(2));
            Assert.That(wave, Is.EqualTo(1));
            auto.Tick(301, 1, 1, Save);
            auto.Tick(360, 1, 1, Save);
            Assert.That(recovery, Is.EqualTo(3));
        }

        [Test]
        public void InstallationOrderVersionRejectsMissingRowsAndInvalidLegacyPayload()
        {
            var value = Example();
            Assert.That(value.Validate(), Is.EqualTo(CheckpointStatus.Ok));
            var row = new InstallationOrderCheckpoint
            {
                unit = "unit",
                reference = Guid.NewGuid().ToString("N"),
                slot = 0,
                remaining = .75,
                point = new Vector3(1, 2, 3),
                yaw = 90
            };
            Assert.That(row.Valid, Is.True);
            row.slot = UnitInventory.ReserveSlot;
            Assert.That(row.Valid, Is.False);
            row.slot = -1;
            row.recover = true;
            row.remaining = FacilityRetrievalPolicy.Default.preparationSeconds + .01;
            Assert.That(row.Valid, Is.False);
            row.remaining = FacilityRetrievalPolicy.Default.preparationSeconds;
            Assert.That(row.Valid, Is.True);
            row.repair = true;
            Assert.That(row.Valid, Is.False); // Recovery and repair are mutually exclusive.
            row.recover = false;
            Assert.That(row.Valid, Is.False); // Continuous repair has no saved countdown.
            row.remaining = 0;
            Assert.That(row.Valid, Is.True);
            row.slot = 0;
            Assert.That(row.Valid, Is.False);
            row.slot = -1;
            row.reference = "";
            Assert.That(row.Valid, Is.False);
            value.diagnosticResumeVersion = 2;
            Assert.That(value.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
            value.diagnosticResumeVersion = 1;
            value.installationOrders = new[] { row };
            Assert.That(value.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
        }

        private static MapMatchCheckpoint Example()
        {
            var clock = new WorldTimeState(40);
            var weather = new WeatherCycle(new WeatherSettings(), 2, Array.Empty<Map01Layout.Region>()).Snapshot;
            return new MapMatchCheckpoint
            {
                version = MapMatchCheckpoint.CurrentVersion, kind = MapMatchCheckpoint.DevelopmentKind, rules = MapMatchCheckpoint.CurrentRules,
                gameVersion = Application.version, mapId = SurvivalMatchRecord.MapId, modeId = SurvivalMatchRecord.ModeId,
                runId = Guid.NewGuid().ToString("N"), difficulty = WeatherDifficulty.Normal, savedUtcTicks = DateTime.UtcNow.Ticks,
                modifierIds = Array.Empty<string>(), surviving = 1, world = clock, weather = weather,
                waves = new SurvivalWaveState { version = SurvivalWaveState.CurrentVersion, scheduleId = "map01-test" },
                roaming = new RoamingState { version = RoamingState.CurrentVersion, blocked = new int[7] },
                evacuation = new MapEvacuationState { version = MapEvacuationState.CurrentVersion, settings = new MapEvacuationSettings() },
                statistics = JsonUtility.ToJson(new MatchStatisticsSnapshot
                {
                    team = new MemberMatchStats(), members = new[] { new MemberMatchStats { id = 1 }, new MemberMatchStats { id = 2 } },
                    environmentMonsters = new MatchImpact[MatchStatistics.GradeBuckets]
                })
            };
        }
    }
}
