using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MedicBalanceTests
    {
        private string saveFolder;

        [TearDown]
        public void RemoveSyntheticSaves()
        {
            if (saveFolder == null) return;
            if (Directory.Exists(saveFolder)) Directory.Delete(saveFolder, recursive: true);
            saveFolder = null;
        }

        [UnityTest]
        public IEnumerator RecoveryUsesStrongestRateRefreshesAndRespectsReinfection()
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var units = command.SquadMembers;
            var caster = units[0].GetComponent<Combatant>();
            var patient = units[1].GetComponent<Combatant>();
            Assert.That(ClassSkills.InfectionTreatment.TryGetRank(4, out var strong), Is.True);
            Assert.That(ClassSkills.InfectionTreatment.TryGetRank(1, out var weak), Is.True);
            double now = Time.timeAsDouble;
            patient.ReceiveDirectHealthDamage(65);
            Assert.That(patient.TryApplyInjury(Injury.AdvancedInfection, now), Is.True);
            double hp = patient.CurrentHealth;
            Assert.That(caster.ApplyMedicRecovery(patient, 4, strong, now), Is.True);
            Assert.That(patient.IsInfected, Is.False);
            Assert.That(patient.CurrentHealth, Is.EqualTo(hp));
            Assert.That(caster.ApplyMedicRecovery(patient, 1, weak, now + 40), Is.True);
            var matching = patient.MedicRecoveryAt(now + 40);
            Assert.That(matching.Rate, Is.EqualTo(5));
            Assert.That(matching.Remaining, Is.EqualTo(50).Within(.00001));
            Assert.That(caster.ApplyMedicRecovery(patient, 4, strong, now + 5), Is.True);
            Assert.That(patient.MedicRecoveryAt(now + 90).Rate, Is.EqualTo(5));
            Assert.That(patient.MedicRecoveryAt(now + 90).Remaining, Is.EqualTo(5).Within(.00001));
            Assert.That(patient.MedicRecoveryAt(now + 95.01).Rate, Is.EqualTo(2));
            Assert.That(patient.MedicRecoveryAt(now + 100.01).Rate, Is.Zero);

            double expectedRate = patient.RecoveryRate(GrowthAttribute.Health);
            patient.Recover(1, through: now + 41);
            Assert.That(patient.CurrentHealth, Is.EqualTo(hp + expectedRate).Within(.001));
            Assert.That(patient.TryApplyInjury(Injury.AdvancedInfection, now), Is.True);
            hp = patient.CurrentHealth;
            patient.Recover(1);
            Assert.That(patient.CurrentHealth, Is.EqualTo(hp));
            Assert.That(patient.MedicRecoveryAt(now).Rate, Is.EqualTo(5));
            Assert.That(caster.ApplyMedicRecovery(patient, 1, weak, now + 6), Is.True);
            Assert.That(patient.IsInfected, Is.False);
            Assert.That(patient.MedicRecoveryAt(now + 6).Rate, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator Map01MedicStimulantCanBeReplacedAtItsExactExpiry()
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = command.SquadMembers[0];
            var actor = unit.GetComponent<Combatant>();
            unit.Progression.AwardExperience(450);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;

            var skill = command.ActiveDefinition(GrowthSkill.E);
            Assert.That(skill.Id, Is.EqualTo(ClassSkills.MedicStimulantId));
            Assert.That(skill.TryGetRank(1, out var weak), Is.True);
            Assert.That(skill.TryGetRank(4, out var strong), Is.True);
            Assert.That(strong.MovementBonus, Is.GreaterThan(weak.MovementBonus));
            float walkSpeed = actor.WalkSpeed;
            double mp = actor.Energy;
            double now = Time.timeAsDouble;
            Assert.That(actor.ApplyStimulant(strong, now), Is.True);
            Click("Skill E");
            Click("Skill E");
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(actor.StimulantMovementAt(now).Bonus, Is.EqualTo(strong.MovementBonus));

            // Place the stronger boost exactly at expiry before any frame cleanup can run.
            Assert.That(actor.ApplyStimulant(strong, now - strong.Duration), Is.True);
            Assert.That(actor.StimulantMovementAt(now).Remaining, Is.Zero);
            Click("Skill E");
            Click("Skill E");
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(mp - weak.Energy));
            var applied = actor.StimulantMovementAt(now);
            Assert.That(applied.Bonus, Is.EqualTo(weak.MovementBonus));
            Assert.That(applied.Remaining, Is.EqualTo(weak.Duration).Within(.0001));
            Assert.That(actor.WalkSpeed, Is.EqualTo(walkSpeed + weak.MovementBonus * actor.MovementStatConversion).Within(.001));
        }

        [UnityTest]
        public IEnumerator Map01MedicRecoveryCreditsOnlyTheActivePartOfEachSource()
        {
            yield return Deploy(secondMedic: true);
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var units = command.SquadMembers;
            var first = units[0].GetComponent<Combatant>();
            var second = units[1].GetComponent<Combatant>();
            var patient = units[2].GetComponent<Combatant>();
            Assert.That(ClassSkills.InfectionTreatment.TryGetRank(4, out var strong), Is.True);
            Assert.That(ClassSkills.InfectionTreatment.TryGetRank(1, out var weak), Is.True);
            patient.ReceiveDirectHealthDamage(65);

            double natural = patient.RecoveryRate(GrowthAttribute.Health);
            double start = Time.timeAsDouble;
            var strongTuning = first.MedicRecoveryTuning(strong);
            var weakTuning = second.MedicRecoveryTuning(weak);
            Assert.That(first.ApplyMedicRecovery(patient, 4, strong, start + .25 - strongTuning.duration), Is.True);
            double weakStart = start - 1;
            Assert.That(second.ApplyMedicRecovery(patient, 1, weak, weakStart), Is.True);
            var results = new System.Collections.Generic.List<HealthEffectResult>();
            command.ActiveEncounter.HealthEffectResolved += result =>
            {
                if (result.EffectId == ClassSkills.InfectionTreatmentId && result.TargetEntityId == units[2].UnitId)
                    results.Add(result);
            };

            double before = patient.CurrentHealth;
            patient.AdvanceRecoveryFrame(start + 1, 1);
            Assert.That(results.Select(result => result.SourceEntityId),
                Is.EqualTo(new[] { units[0].UnitId, units[1].UnitId }));
            Assert.That(results[0].HealthDelta, Is.EqualTo(strongTuning.rate * .25).Within(.0001));
            Assert.That(results[1].HealthDelta, Is.EqualTo(weakTuning.rate * .75).Within(.0001));
            Assert.That(patient.CurrentHealth - before, Is.EqualTo(natural + results.Sum(result => result.HealthDelta)).Within(.0001));

            results.Clear();
            double weakEnd = weakStart + weakTuning.duration;
            patient.AdvanceRecoveryFrame(weakEnd + .75, 1);
            Assert.That(results.Single().SourceEntityId, Is.EqualTo(units[1].UnitId));
            Assert.That(results[0].HealthDelta, Is.EqualTo(weakTuning.rate * .25).Within(.0001));
            patient.AdvanceRecoveryFrame(weakEnd + 1.75, 1);
            Assert.That(results, Has.Count.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ContinueKeepsMedicRecoveryTuningAcrossBalanceChanges()
        {
            float previousScale = Time.timeScale;
            var skill = ClassSkills.InfectionTreatment;
            var ranks = (SkillRankData[])typeof(SkillDefinition)
                .GetField("ranks", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(skill);
            var original = ranks[0];
            try
            {
                yield return Deploy();
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                var medic = member.GetComponent<Combatant>();
                member.Progression.AwardExperience(3000);
                Assert.That(member.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                Assert.That(command.UseSkill(member, skill, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(skill.TryGetRank(4, out var strong), Is.True);
                double now = Time.timeAsDouble;
                Assert.That(medic.ApplyMedicRecovery(medic, 4, strong, now - 55), Is.True);
                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
                var effects = saved.squad.members[0].effects;
                int first = Array.FindIndex(effects, effect => effect.id == "medic-recovery-2");
                Assert.That(first, Is.GreaterThanOrEqualTo(0));
                var originalEffect = effects[first];
                Assert.That(originalEffect.recoveryDuration, Is.EqualTo(original.Duration));

                ranks[0] = new SkillRankData(original.Energy, original.Cooldown, range: original.Range,
                    duration: 12, healthRecovery: 7);
                effects[first].recoveryDuration = 0;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Ok));
                effects[first].magnitude = 7;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                effects[first] = originalEffect;
                effects[first].recoveryDuration = 12;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                effects[first] = originalEffect;

                saved.kind = MapMatchCheckpoint.PlayerKind;
                saved.slotName = "Medic recovery tuning";
                var store = new MatchCheckpointStore(Path.Combine(saveFolder, "Manual"));
                Assert.That(store.Write(Guid.NewGuid().ToString("N"), saved), Is.EqualTo(CheckpointStatus.Ok));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(saveFolder);
                command.GetComponent<FormationPanel>().UseTraitProfile(new TraitProfile());
                yield return null;
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                Time.timeScale = 0;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.RunId, Is.EqualTo(saved.runId));
                medic = command.SquadMembers[0].GetComponent<Combatant>();
                now = Time.timeAsDouble;
                Assert.That(medic.MedicRecoveryAt(now).Rate, Is.EqualTo(5));
                Assert.That(medic.MedicRecoveryAt(now + 36).Rate, Is.EqualTo(2));
                Assert.That(medic.MedicRecoveryAt(now + 36).Remaining, Is.EqualTo(originalEffect.remaining - 36).Within(.01));
                Assert.That(medic.ApplyMedicRecovery(medic, 1, ranks[0], now), Is.False);
                var other = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(medic.ApplyMedicRecovery(other, 1, ranks[0], now), Is.True);
                var fresh = other.MedicRecoveryAt(now);
                Assert.That(fresh.Rate, Is.EqualTo(7));
                Assert.That(fresh.Remaining, Is.EqualTo(12).Within(.000001));
                Assert.That(encounter.CaptureCheckpoint(out var recaptured), Is.EqualTo(CheckpointStatus.Ok));
                var created = recaptured.squad.members[1].effects.Single(effect => effect.id == originalEffect.id);
                Assert.That((created.magnitude, created.recoveryDuration), Is.EqualTo((7f, 12d)));

                Assert.That(medic.ApplyMedicRecovery(medic, 1, ranks[0], now + 55), Is.True);
                var refreshed = medic.MedicRecoveryAt(now + 55);
                Assert.That(refreshed.Rate, Is.EqualTo(7));
                Assert.That(refreshed.Remaining, Is.EqualTo(12).Within(.000001));
                Assert.That(medic.MedicRecoveryAt(now + 67.01).Rate, Is.Zero);
            }
            finally
            {
                ranks[0] = original;
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator SavesActiveRecoveryAndUnpaidRevivalCastThenCompletesOnce() =>
            VerifyRevivalSave(legacyBalance: false);

        [UnityTest]
        public IEnumerator LegacyBalanceRestoresUnpaidRevivalCastThenCompletesOnce() =>
            VerifyRevivalSave(legacyBalance: true);

        private IEnumerator VerifyRevivalSave(bool legacyBalance)
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var medic = command.SquadMembers[0];
            var fallen = command.SquadMembers[2];
            var healer = medic.GetComponent<Combatant>();
            var corpse = fallen.GetComponent<Combatant>();
            medic.Progression.AwardExperience(100000);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            double energy = healer.Energy;
            for (int step = 0; step < 3; step++)
                Assert.That(medic.Progression.InvestSkill(GrowthSkill.Training, step), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(healer.MaximumEnergy, Is.EqualTo(350));
            Assert.That(healer.Energy, Is.EqualTo(energy));

            var origin = new Vector3(-1050, 0, -1200);
            Assert.That(medic.Navigation.TrySpawnPosition(origin, 3, out var casterPoint), Is.True);
            Assert.That(fallen.Navigation.TrySpawnPosition(origin + Vector3.forward * 1.2f, 3, out var corpsePoint), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(casterPoint), Is.True);
            Assert.That(fallen.Navigation.Agent.Warp(corpsePoint), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            healer.ReceiveDirectHealthDamage(15);
            Assert.That(healer.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.True);
            Assert.That(command.UseSkill(medic, ClassSkills.InfectionTreatment, default, false),
                Is.EqualTo(SkillResult.Applied));
            corpse.ReceiveDirectHealthDamage(corpse.CurrentHealth);
            Assert.That(corpse.CanRevive, Is.True, corpse.transform.position.ToString("F4"));
            var request = new SkillTarget(default, corpse);
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, request, false), Is.EqualTo(SkillResult.Moving));
            for (double until = Time.realtimeSinceStartupAsDouble + 5;
                 medic.SkillOrders.Result == SkillResult.Moving && Time.realtimeSinceStartupAsDouble < until;)
                yield return null;
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Preparing));
            energy = healer.Energy;
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Assert.That(medic.SkillOrders.Pending, Is.Zero);
            Assert.That(healer.Energy, Is.EqualTo(energy));
            Assert.That(medic.SkillOrders.Read(ClassSkills.Resurrection, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, request, false), Is.EqualTo(SkillResult.Preparing));
            yield return new WaitForSecondsRealtime(.2f);

            var active = command.ActiveEncounter;
            Assert.That(active.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.squad.members[0].deferred.Single().stage, Is.EqualTo(2));
            Assert.That(saved.squad.members[0].deferred[0].remaining, Is.InRange(0.01, 4));
            Assert.That(saved.squad.members[0].deferred[0].skill, Is.EqualTo("medic-resurrection"));
            var preparation = saved.squad.members[0].deferred[0];
            double savedPreparation = preparation.remaining;
            preparation.remaining = 4.01;
            Assert.That(active.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            preparation.remaining = savedPreparation;
            preparation.preparedRank = 2;
            Assert.That(active.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            preparation.preparedRank = 1;
            preparation.stage = 3;
            Assert.That(active.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            preparation.stage = 2;
            Assert.That(saved.squad.members[0].skills.Single(row => row.id == "medic-infection-aid").remaining, Is.Positive);
            Assert.That(saved.squad.members[0].effects.Single().id, Is.EqualTo("medic-recovery-2"));
            string unitId = fallen.UnitId;
            var itemId = fallen.Inventory.At(UnitInventory.ArmorSlot).InstanceId;
            var savedMedic = saved.squad.members[0];
            if (legacyBalance)
            {
                savedMedic.balanceRevision = 1;
                savedMedic.maximumEnergy -= 100;

                // A plausible MP value is still invalid when it disagrees with the saved balance revision.
                savedMedic.maximumEnergy++;
                Assert.That(active.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                savedMedic.maximumEnergy--;
            }

            Assert.That(active.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Ok));
            saved.kind = MapMatchCheckpoint.PlayerKind;
            saved.slotName = "Medic test";
            string slot = Guid.NewGuid().ToString("N");

            // Use the production reader so Unity's empty optional-object placeholders are decoded as in a live save.
            var store = new MatchCheckpointStore(Path.Combine(saveFolder, "Manual"));
            Assert.That(store.Write(slot, saved), Is.EqualTo(CheckpointStatus.Ok));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(saveFolder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slot, false, profile, out saved),
                Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.entities.scheduledLoot, Is.Null);
            Assert.That(saved.squad.members[0].balanceRevision,
                Is.EqualTo(legacyBalance ? 1 : SquadMemberCheckpoint.CurrentBalanceRevision));
            Assert.That(saved.squad.members[0].maximumEnergy, Is.EqualTo(legacyBalance ? 250 : 350));

            yield return null;
            Click("Match Save Browser");
            if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
            Click("Continue Slot 0");
            Assert.That(command.ActiveEncounter, Is.Not.Null);
            medic = command.SquadMembers[0];
            fallen = command.SquadMembers[2];
            corpse = fallen.GetComponent<Combatant>();
            healer = medic.GetComponent<Combatant>();
            double now = Time.timeAsDouble;
            double remaining = saved.squad.members[0].deferred[0].remaining;
            Assert.That(healer.MedicRecoveryAt(now).Remaining, Is.EqualTo(saved.squad.members[0].effects[0].remaining).Within(.001));
            Assert.That(healer.MedicRecoveryAt(now).Rate, Is.EqualTo(2.4).Within(.0001));
            Assert.That(healer.MaximumEnergy, Is.EqualTo(350));
            Assert.That(healer.Energy, Is.EqualTo(saved.squad.members[0].energy));
            Assert.That(corpse.IsSquadCorpse, Is.True);
            medic.SkillOrders.Advance(now + remaining - .01);
            Assert.That(corpse.IsSquadCorpse, Is.True);

            medic.SkillOrders.Advance(now + remaining + .01);
            Assert.That(corpse.Alive, Is.True);
            Assert.That(corpse.CurrentHealth, Is.EqualTo(corpse.Maximum * .25));
            Assert.That(corpse.Energy, Is.Zero);
            Assert.That(corpse.Shield, Is.Zero);
            Assert.That(fallen.UnitId, Is.EqualTo(unitId));
            Assert.That(fallen.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(itemId));
            Assert.That(healer.Energy, Is.EqualTo(saved.squad.members[0].energy - 80));
            medic.SkillOrders.Advance(now + remaining + 1);
            Assert.That(healer.Energy, Is.EqualTo(saved.squad.members[0].energy - 80));
            var detail = MatchStatistics.Read(command.ActiveEncounter.Statistics.Capture(command.ActiveEncounter.StatisticsTime));
            Assert.That(detail.members[0].revivedOthers, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator MedicTrainingBoostsRecoveryRateAndContinuesItsFractionalSnapshot()
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var medic = command.SquadMembers[0];
            var healer = medic.GetComponent<Combatant>();
            var skill = ClassSkills.InfectionTreatment;
            medic.Progression.AwardExperience(450);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(skill.TryRank(medic.Progression, out var rank), Is.True);
            double baseRate = healer.MedicRecoveryTuning(rank).rate;

            for (int i = 0; i < 2; i++)
                Assert.That(medic.Progression.InvestSkill(GrowthSkill.Training, i), Is.EqualTo(InvestmentResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            healer.ReceiveDirectHealthDamage(50);
            double energy = healer.Energy;
            double ordinaryRate = healer.RecoveryRate(GrowthAttribute.Health);
            var input = command.GetComponent<RtsInputController>();
            input.PressSkill(GrowthSkill.W, append: false);
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            double trainedRate = baseRate * 1.2;
            Assert.That(healer.Energy, Is.EqualTo(energy - rank.Energy));
            Assert.That(healer.MedicRecoveryAt(Time.timeAsDouble).Rate, Is.EqualTo(trainedRate).Within(.0001));
            double before = healer.CurrentHealth;
            healer.Recover(1, through: Time.timeAsDouble + 1);
            Assert.That(healer.CurrentHealth - before, Is.EqualTo(ordinaryRate + trainedRate).Within(.0001));

            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            var effect = saved.squad.members[0].effects.Single(row => row.id == "medic-recovery-2");
            Assert.That(effect.magnitude, Is.EqualTo(trainedRate).Within(.0001));
            saved.kind = MapMatchCheckpoint.PlayerKind;
            saved.slotName = "Medic trained recovery";
            var store = new MatchCheckpointStore(Path.Combine(saveFolder, "Manual"));
            Assert.That(store.Write(Guid.NewGuid().ToString("N"), saved), Is.EqualTo(CheckpointStatus.Ok));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(saveFolder);
            command.GetComponent<FormationPanel>().UseTraitProfile(new TraitProfile());
            yield return null;
            Click("Match Save Browser");
            if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
            Click("Continue Slot 0");
            healer = command.SquadMembers[0].GetComponent<Combatant>();
            double now = Time.timeAsDouble;
            var restored = healer.MedicRecoveryAt(now);
            Assert.That(restored.Rate, Is.EqualTo(trainedRate).Within(.0001));
            Assert.That(restored.Remaining, Is.EqualTo(effect.remaining).Within(.01));
            Assert.That(healer.MedicRecoveryAt(now + restored.Remaining + .01).Rate, Is.Zero);
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private IEnumerator Deploy(bool secondMedic = false)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            saveFolder = Path.Combine(Path.GetTempPath(), "TaskForce-MedicBalance-" + Guid.NewGuid().ToString("N"));
            command.UseIsolatedSaves(saveFolder);
            command.GetComponent<FormationPanel>().UseTraitProfile(new TraitProfile());
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Medic balance";
            foreach (string button in new[] { "Add Medic (2 max)", secondMedic ? "Add Medic (2 max)" : "Add Rifleman (3 max)",
                "Add Rifleman (3 max)", "Leader 1", "Start combat" })
                Click(button);
            var roaming = command.ActiveEncounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(roaming.Created, Is.Zero);
            yield return null;
        }
    }
}
