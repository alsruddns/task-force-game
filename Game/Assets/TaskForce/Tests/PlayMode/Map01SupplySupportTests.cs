using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SupplySupportTests
    {
        [UnityTest]
        public IEnumerator StaticSupportRestoresManaOnlyUntilItsMidFrameExpiry()
        {
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(
                    new[] { DevelopmentRoleCatalog.SupplyScanRoleId, ClassSkills.Rifleman }, 0, new TraitProfile()), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var owner = command.SquadMembers[0];
                var recipient = command.SquadMembers[1];
                var actor = recipient.GetComponent<Combatant>();
                var pad = Map01Probe.CampfirePad;
                Assert.That(owner.Navigation.TrySpawnPosition(pad + Vector3.back * 3, .6f, out var launch), Is.True);
                Assert.That(owner.Navigation.Agent.Warp(launch), Is.True);
                Assert.That(recipient.Navigation.TrySpawnPosition(launch + Vector3.left * 3, .6f, out var adjacent), Is.True);
                Assert.That(recipient.Navigation.Agent.Warp(adjacent), Is.True);
                owner.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();

                owner.Progression.AwardExperience(450);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(owner.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                double baseRate = actor.RecoveryRate(GrowthAttribute.Energy);
                Assert.That(encounter.PlaceStaticSupport(owner, 300), Is.True);
                double now = Time.timeAsDouble;
                double bonus = actor.RecoveryRate(GrowthAttribute.Energy, now) - baseRate;
                Assert.That(bonus, Is.GreaterThan(0));
                double expiry = now + encounter.StaticSupportRemaining(owner, now);
                Assert.That(actor.TrySpendEnergy(20), Is.True);
                double before = actor.Energy;

                Time.timeScale = 0;
                encounter.AdvanceStaticSupport(expiry + .75);
                Assert.That(encounter.StaticSupportRemaining(owner, expiry + .75), Is.Zero);
                actor.AdvanceRecoveryFrame(expiry + .75, 1);

                Assert.That(actor.Energy - before, Is.EqualTo(baseRate + bonus * .25).Within(.001));
                before = actor.Energy;
                actor.AdvanceRecoveryFrame(expiry + 1.75, 1);
                Assert.That(actor.Energy - before, Is.EqualTo(baseRate).Within(.001));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator Map01BioSupportTooltipsSeparateActiveRecoveryFromTheNextRank()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-BioSupportHud-" + Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Bio support values";
                Click("Map01 Test Add " + MatchCoreRules.BioEnhancedOperativeId);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var unit = command.SquadMembers.Single();
                var actor = unit.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(3000);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(unit, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                yield return null;

                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Hover("Growth Q");
                yield return null;
                var comparison = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>();
                foreach (double recovery in new[] { .5, .75, 1, 1.5 })
                    Assert.That(comparison.text, Does.Contain(UiText.Get("SkillBioAdaptationTooltip",
                        UiText.Get(ClassSkills.BioAdaptation.LabelKey), recovery)));
                Assert.That(actor.BioAdaptationRecovery, Is.EqualTo(.5));
                Hover("Growth W");
                yield return null;
                string RecoveryDescription(int total) => UiText.Get("SkillBioRegenerationTooltip",
                    UiText.Get(ClassSkills.BioRegeneration.LabelKey), total, 3, 70, 120);
                foreach (int total in new[] { 240, 360, 480, 600 })
                    Assert.That(comparison.text, Does.Contain(RecoveryDescription(total)));
                Hover("Growth E");
                yield return null;
                foreach (int reduction in new[] { 50, 60, 70 })
                    Assert.That(comparison.text, Does.Contain(UiText.Get("SkillBioProtectionEffects", reduction, 1.5, 50)));
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                actor.ReceiveDirectHealthDamage(150);
                yield return null;
                Click("Skill W");
                Assert.That(actor.ActiveBioRegenerationAt(Time.timeAsDouble).Rate, Is.EqualTo(80));
                Assert.That(command.InvestSkill(unit, GrowthSkill.W, 1), Is.EqualTo(InvestmentResult.Applied));
                Hover("Skill W");
                yield return null;
                AssertActiveTooltip();

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
                Time.timeScale = 1;
                unit = command.SquadMembers.Single();
                actor = unit.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                yield return new WaitForSecondsRealtime(.15f);
                Hover("Skill W");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.ActiveBioRegenerationAt(Time.timeAsDouble).Rate, Is.EqualTo(80));
                AssertActiveTooltip();

                void AssertActiveTooltip()
                {
                    string tooltip = GameObject.Find("Training Tooltip").GetComponent<Text>().text;
                    string activePrefix = UiText.Get("SkillBioRegenerationActive", 80, 0).Split('·')[0].TrimEnd();
                    Assert.That(tooltip, Does.Contain(activePrefix));
                    Assert.That(tooltip, Does.Contain(UiText.Get("SkillBioRegenerationNextUse", RecoveryDescription(360))));
                }
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

            static void Hover(string name) => GameObject.Find(name).GetComponent<UnityEngine.EventSystems.EventTrigger>()
                .triggers.Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter)
                .callback.Invoke(null);
        }

        [UnityTest]
        public IEnumerator Map01ManaAuraBadgePausesOnlyForTheMemberDoingFacilityRepair()
        {
            string key = "taskforce.repair-aura-test." + Guid.NewGuid().ToString("N");
            string folder = Path.Combine(Path.GetTempPath(), key);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add advanced-weapons-specialist");
                Click("Map01 Test Add engineer");
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var engineer = command.SquadMembers[1];
                var observer = command.SquadMembers[2];
                var actor = engineer.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(engineer, false);
                engineer.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(engineer, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(engineer, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                var point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(engineer, point, Vector3.back), Is.True);
                var definition = InventoryCatalog.FindPickup("rest-site");
                var item = new ItemInstance(definition);
                Assert.That(engineer.Inventory.TryStore(item), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => engineer.Inventory.At(index) == item);
                double now = Time.timeAsDouble;
                Assert.That(encounter.BeginItemInstallation(actor, slot, item, point, 0, now), Is.True);
                encounter.AdvanceInstallations(now + definition.Duration + .01, .01f);
                var rest = encounter.Installations.Single();
                rest.Damage(150);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.ActiveLeaderAura.EnergyRecovery, Is.EqualTo(.5f));
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Not.Null);

                command.ToggleAuxiliarySkills();
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point, structure: rest)), Is.EqualTo(SkillResult.Applied));
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.ActiveLeaderAura.EnergyRecovery, Is.EqualTo(.5f));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.Zero);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Null);

                selection.SelectSingle(observer, false);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Not.Null);
                selection.SelectSingle(engineer, false);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.NaturalEnergyRecoveryBlocked, Is.True);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Null);

                Assert.That(command.CancelSelectedTreatment(), Is.True);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.Positive);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Not.Null);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator Map01EngineerRepairPausesNaturalManaRecoveryThroughContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RepairRecovery-" + Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Repair recovery";
                Click("Map01 Test Add " + ClassSkills.Engineer);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers.Single();
                var actor = unit.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));

                Vector3 point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
                var definition = InventoryCatalog.FindPickup("field-infirmary");
                var item = new ItemInstance(definition)
                {
                    InstallationHealth = definition.Magnitude * .5,
                    InstallationMaximum = definition.Magnitude
                };
                Assert.That(unit.Inventory.TryStore(item), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => unit.Inventory.At(index) == item);
                double now = Time.timeAsDouble;
                Assert.That(encounter.BeginItemInstallation(actor, slot, item, point, 0, now), Is.True);
                encounter.AdvanceInstallations(now + definition.Duration + .01, .01f);
                var clinic = encounter.Installations.Single();
                var clinicId = clinic.EntityId;

                yield return null;
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Hover("Growth Training");
                yield return null;
                string expectedRates = UiText.Get("SkillInstallationRepairRates", 50, 1, actor.FacilityWorkReach);
                Assert.That(GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text, Does.Contain(expectedRates));
                Assert.That(hud.CloseSkillInvestment(), Is.True);
                command.ToggleAuxiliarySkills();
                yield return null;
                Hover("Skill W");
                yield return null;
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(expectedRates));
                Assert.That(actor.TrySpendEnergy(20), Is.True);
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.GreaterThan(0));

                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point, structure: clinic)), Is.EqualTo(SkillResult.Applied));
                VerifyActiveRepair(encounter, actor, clinic);

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                actor = command.SquadMembers.Single().GetComponent<Combatant>();
                clinic = encounter.Installations.Single(site => site.EntityId == clinicId);
                VerifyActiveRepair(encounter, actor, clinic);
                clinic.Heal(clinic.MaximumHealth - clinic.Health);
                encounter.AdvanceInstallations(Time.timeAsDouble, .25f);
                Assert.That(encounter.InstallationActionLabel(actor), Is.Null);
                double beforeRecovery = actor.Energy;
                actor.AdvanceRecoveryFrame(Time.timeAsDouble, .25f);
                Assert.That(actor.Energy, Is.GreaterThan(beforeRecovery));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void VerifyActiveRepair(Encounter encounter, Combatant actor, InstalledStructure clinic)
            {
                Assert.That(encounter.InstallationActionLabel(actor), Is.EqualTo("InstallationRepairing"));
                double beforeHealth = clinic.Health, beforeEnergy = actor.Energy;
                double now = Time.timeAsDouble;
                actor.AdvanceRecoveryFrame(now, .25f);
                Assert.That(actor.Energy, Is.EqualTo(beforeEnergy));
                encounter.AdvanceInstallations(now, .25f);
                Assert.That(actor.Energy, Is.EqualTo(beforeEnergy - .25).Within(.001));
                Assert.That(clinic.Health, Is.EqualTo(beforeHealth + 12.75).Within(.001));
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

            static void Hover(string name) => GameObject.Find(name).GetComponent<UnityEngine.EventSystems.EventTrigger>()
                .triggers.Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter)
                .callback.Invoke(null);
        }

        [UnityTest]
        public IEnumerator Map01ScoutAndRadioShowRankDataAndRestoreThePlacedNetworkValues()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SupportRankData-" + Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support rank data";
                Click("Map01 Test Add scout");
                Click("Map01 Test Add " + ClassSkills.Radio);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var scout = command.SquadMembers[0];
                var radio = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var input = command.GetComponent<RtsInputController>();
                selection.SelectSingle(scout, false);
                yield return null;
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Hover("Growth E");
                yield return null;
                string comparison = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text;
                foreach (int radius in new[] { 250, 300, 350, 400 })
                    Assert.That(comparison, Does.Contain(UiText.Get("SkillTooltipRadius", radius)));
                Assert.That(comparison, Does.Contain(UiText.Get("SkillRadarRate", 1)));
                Hover("Growth W");
                yield return null;
                comparison = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text;
                Assert.That(comparison, Does.Contain(UiText.Get("SkillTooltipFacilityLimit", 2)));
                Assert.That(comparison, Does.Contain(UiText.Get("SkillTooltipRadius", 600)));
                Click("Invest E");
                yield return null;
                Click("Skill E");
                Assert.That(scout.GetComponent<Combatant>().ItemRadarActive, Is.True);
                Assert.That(scout.GetComponent<Combatant>().ItemRadarRadius, Is.EqualTo(250));

                selection.SelectSingle(radio, false);
                yield return null;
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Hover("Growth W");
                yield return null;
                comparison = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text;
                Assert.That(comparison, Does.Contain(UiText.Get("SkillTooltipCooldownReduction", 10)));
                Assert.That(comparison, Does.Contain(UiText.Get("SkillTooltipRadius", 150)));
                Click("Invest W");
                yield return null;

                Vector3 point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(radio, point, Vector3.back), Is.True);
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Preparing));
                radio.SkillOrders.Advance(Time.timeAsDouble + 1.51);
                Assert.That(radio.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"), isolatedRoster: true,
                    playerSlotType: MatchSaveType.Manual);
                Assert.That(store.List(out var saves), Is.EqualTo(CheckpointStatus.Ok));
                var slot = saves.Single();
                Assert.That(store.Read(slot.Id, out var saved), Is.EqualTo(CheckpointStatus.Ok));
                var savedNetwork = saved.entities.radioNetworks.Single();
                Assert.That(savedNetwork.tuning.radius, Is.EqualTo(60));
                Assert.That(savedNetwork.tuning.reduction, Is.EqualTo(.1f));
                Assert.That(savedNetwork.tuning.duration, Is.EqualTo(30));
                string networkId = savedNetwork.id, ownerId = savedNetwork.owner;

                savedNetwork.tuning = default;
                Assert.That(savedNetwork.Valid, Is.True);
                Assert.That(savedNetwork.EffectiveTuning.radius, Is.EqualTo(60));

                // Exercise a saved facility whose applied tuning differs from the current rank definition.
                savedNetwork.tuning = new RadioNetworkTuning { radius = 80, reduction = .125f, duration = 45 };
                savedNetwork.remaining = 35;
                savedNetwork.health = 215;
                savedNetwork.maximumHealth = 275;
                Assert.That(store.Write(slot.Id, saved), Is.EqualTo(CheckpointStatus.Ok));

                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                var effect = encounter.RadioNetworkAt(point, Time.timeAsDouble);
                Assert.That(effect.Reduction, Is.EqualTo(.125f));
                Assert.That(effect.Remaining, Is.EqualTo(35).Within(.2));
                Assert.That(MapRoute.TryGround(MapRoute.Flat(point) + Vector2.left * 65, out var between), Is.True);
                Assert.That(encounter.RadioNetworkAt(between, Time.timeAsDouble).Reduction, Is.EqualTo(.125f));
                Assert.That(encounter.CaptureCheckpoint(out var continued, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var restored = continued.entities.radioNetworks.Single();
                Assert.That((restored.id, restored.owner), Is.EqualTo((networkId, ownerId)));
                Assert.That((restored.health, restored.maximumHealth), Is.EqualTo((215d, 275)));
                Assert.That(restored.tuning.duration, Is.EqualTo(45));
                Assert.That(command.SquadMembers[0].GetComponent<Combatant>().ItemRadarActive, Is.True);
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

            static void Hover(string name)
            {
                var trigger = GameObject.Find(name).GetComponent<UnityEngine.EventSystems.EventTrigger>();
                trigger.triggers.Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter)
                    .callback.Invoke(null);
            }
        }

        [UnityTest]
        public IEnumerator Map01MedicSelfAidShowsTheAppliedHealingInGrowthAndCommandHud()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MedicSelfAid-" + Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Medic self aid";
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var unit = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                yield return null;

                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Hover("Growth Training");
                yield return null;
                Assert.That(GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillTooltipHeal", 30)));
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                command.ToggleAuxiliarySkills();
                yield return null;
                Hover("Skill Q");
                yield return null;
                var actor = unit.GetComponent<Combatant>();
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SelfAidTooltip", UiText.Get(SkillCatalog.SelfAid.LabelKey), 30, 20, 30)));
                actor.ReceiveDirectHealthDamage(75);
                Assert.That(actor.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
                double health = actor.CurrentHealth, energy = actor.Energy;
                Click("Skill Q");
                Assert.That(command.GetComponent<RtsInputController>().SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.CurrentHealth, Is.EqualTo(health + 30).Within(.001));
                Assert.That(actor.Energy, Is.EqualTo(energy - 20).Within(.001));
                Assert.That(actor.HasInjury(Injury.Minor), Is.False);

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
                unit = command.SquadMembers.Single();
                actor = unit.GetComponent<Combatant>();
                Assert.That(actor.CurrentHealth, Is.EqualTo(health + 30).Within(.001));
                Assert.That(actor.Energy, Is.EqualTo(energy - 20).Within(.001));
                Assert.That(actor.HasInjury(Injury.Minor), Is.False);
                Assert.That(unit.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.02));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

            static void Hover(string name) => GameObject.Find(name).GetComponent<UnityEngine.EventSystems.EventTrigger>()
                .triggers.Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter)
                .callback.Invoke(null);
        }

        [UnityTest]
        public IEnumerator RadioSupplyKeepsItsReservedManifestAfterSettingsChange()
        {
            string folder = Path.Combine(Path.GetTempPath(), "tf-radio-manifest-" + Guid.NewGuid().ToString("N"));
            float previousScale = Time.timeScale;
            var changed = new System.Collections.Generic.Dictionary<FarmPolicy, int>();
            UnitCommand command = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                UnityEngine.Object.Destroy(command.GetComponent<FormationPanel>());
                yield return null;
                var panel = command.OpenDevelopmentRoster(expandedRoster: true);
                Assert.That(panel.Roster.Add(ClassSkills.Radio), Is.EqualTo(FormationIssue.None));
                var radio = panel.Roster.Selected;
                radio.Progression.AwardExperience(3000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(radio.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                var point = command.DevelopmentTrainingUnits.Single().transform.position;
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.Training), Is.True);
                Assert.That(command.ConfirmDevelopmentSupply(point), Is.True);
                panel.Roster.Advance(1);
                byte[] bytes = DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint());
                var qaCheckpoint = DevelopmentTrainingStore.Decode(bytes);
                var qaPending = qaCheckpoint.Members.Single().Radio.Pending;
                Assert.That(qaPending.SupplyBundles.Select(row => (row.id, row.quantity)),
                    Is.EqualTo(new[] { ("treatment", 2), ("infection-cure", 2) }));

                ChangeQuantity(command.MinimapLayout.farming);
                var invalid = DevelopmentTrainingStore.Decode(bytes);
                invalid.Members.Single().Radio.Pending.SupplyBundles[0].quantity = 0;
                Assert.That(command.CanResumeDevelopmentCheckpoint(invalid), Is.False);
                var legacy = DevelopmentTrainingStore.Decode(bytes);
                legacy.Members.Single().Radio.Pending.SupplyBundles = null;
                Assert.That(panel.RestoreTrainingCheckpoint(legacy), Is.True);
                Assert.That(command.CaptureDevelopmentCheckpoint().Members.Single().Radio.Pending.SupplyBundles[0].quantity,
                    Is.EqualTo(2));
                Assert.That(panel.RestoreTrainingCheckpoint(qaCheckpoint), Is.True);
                double qaEnergy = command.DevelopmentSkillMember.Energy;
                panel.Roster.Advance(qaPending.Remaining - .01);
                command.AdvanceDevelopmentRadio();
                Assert.That(command.DevelopmentSupplies, Is.Empty);
                Assert.That(command.DevelopmentSkillMember.Energy, Is.EqualTo(qaEnergy));
                panel.Roster.Advance(.02);
                command.AdvanceDevelopmentRadio();
                command.AdvanceDevelopmentRadio();
                Assert.That(command.DevelopmentSupplies.Select(crate => (crate.MarkerItem.Definition.Id, crate.ItemCount)),
                    Is.EqualTo(qaPending.SupplyBundles.Select(row => (row.id, row.quantity))));
                Assert.That(command.DevelopmentSupplies.All(crate => Vector3.Distance(crate.Position, qaPending.Point) < .1), Is.True);
                Assert.That(command.DevelopmentSkillMember.Energy, Is.EqualTo(qaEnergy - 50).Within(.01));
                Assert.That(command.DevelopmentSkillMember.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(120).Within(.02));
                command.CloseDevelopmentRoster();
                foreach (var entry in changed) entry.Key.radioTreatmentQuantity = entry.Value;

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeploySupplySupportFixture(command, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                yield return null;
                unit.Progression.AwardExperience(3000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);
                Assert.That(Map01Probe.AimSupplyFixture(command, Map01Probe.CampfirePad), Is.EqualTo(SkillResult.Preparing));
                var actor = unit.GetComponent<Combatant>();
                double normalEnergy = actor.Energy;
                Time.timeScale = 0;
                Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Manual, "Pending radio manifest"),
                    Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(encounter.CaptureCheckpoint(out var normalCheckpoint), Is.EqualTo(CheckpointStatus.Ok));
                var normalPending = normalCheckpoint.squad.members.Single().DeferredOrders.Single();
                Assert.That(normalPending.supplyBundles.Select(row => row.quantity), Is.EqualTo(new[] { 8, 2, 2 }));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ChangeQuantity(command.MinimapLayout.farming);
                command.UseIsolatedSaves(folder);
                var formation = command.GetComponent<FormationPanel>();
                formation.UseTraitProfile(profile);
                yield return null;
                GameObject.Find("Match Save Browser").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Continue Slot 0").GetComponent<Button>().onClick.Invoke();

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                unit = command.SquadMembers.Single();
                actor = unit.GetComponent<Combatant>();
                double now = Time.timeAsDouble;
                Assert.That(unit.SkillOrders.TrySupplyPreview(now, out var landing, out double remaining), Is.True);
                Assert.That(landing, Is.EqualTo(normalPending.point));
                Assert.That(remaining, Is.EqualTo(normalPending.remaining).Within(.02));
                unit.SkillOrders.Advance(now + remaining - .01);
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(normalEnergy).Within(.01));
                unit.SkillOrders.Advance(now + remaining + .01);
                unit.SkillOrders.Advance(now + remaining + .02);
                var crates = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(crates.Select(crate => (crate.MarkerItem.Definition.Id, crate.ItemCount)),
                    Is.EqualTo(normalPending.supplyBundles.Select(row => (row.id, row.quantity))));
                Assert.That(crates.All(crate => Vector3.Distance(crate.Position, landing) < .1), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(normalEnergy - 50).Within(.01));
                Assert.That(unit.SkillOrders.Read(ClassSkills.RadioSupply, now + remaining + .02).Seconds, Is.EqualTo(120).Within(.02));
                Assert.That(encounter.TryPlanRadioSupply(new SkillTarget(Map01Probe.CampfirePad), out var fresh), Is.True);
                Assert.That(fresh.SupplyBundles.Single(row => row.id == "treatment").quantity, Is.EqualTo(3));
            }
            finally
            {
                foreach (var entry in changed) entry.Key.radioTreatmentQuantity = entry.Value;
                command?.EndDevelopmentTraining();
                Time.timeScale = previousScale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            void ChangeQuantity(FarmPolicy policy)
            {
                changed.TryAdd(policy, policy.radioTreatmentQuantity);
                policy.radioTreatmentQuantity = 3;
            }
        }

        [UnityTest]
        public IEnumerator RadioDeliveryCanCancelAndSurvivesPlayerSaveWithoutDuplicateSupplies()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SupplySupport-" + Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            float originalScale = Time.timeScale;
            UnitCommand command = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeploySupplySupportFixture(command, profile), Is.True);
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Created, Is.Zero);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                yield return null;
                var member = command.SquadMembers[0];
                var actor = member.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(AimSupply(Map01Probe.CampfirePad), Is.EqualTo(SkillResult.Locked));
                member.Progression.AwardExperience(1000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(member.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Gust, 4), Is.True);
                double energy = actor.Energy;
                Assert.That(AimSupply(new Vector3(9999, 0, 9999)), Is.EqualTo(SkillResult.InvalidTarget));
                for (int level = 1; level <= 4; level++)
                {
                    var gust = new WeatherCycle.WeatherEvent(WeatherKind.Gust, level, "", 100, 10, 1234);
                    int expectedOffset = 15 * level;
                    Assert.That(Encounter.SupplyGustOffset(2026, gust, Map01Probe.CampfirePad, 0).magnitude, Is.EqualTo(expectedOffset));
                    Assert.That(PrototypeHud.FormatActiveWeatherStatus(gust, korean: true), Does.Contain($"{expectedOffset}m"));
                }
                Assert.That(Map01Probe.TryFindSupplyFixtureYaw(encounter, Map01Probe.CampfirePad, out float yaw), Is.True);
                Assert.That(AimSupply(Map01Probe.CampfirePad, yaw), Is.EqualTo(SkillResult.Preparing));
                Assert.That(member.SkillOrders.Cancel(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(AimSupply(Map01Probe.CampfirePad, yaw), Is.EqualTo(SkillResult.Preparing));
                Assert.That(member.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var landing, out var remaining), Is.True);
                Assert.That(Vector3.Distance(Map01Probe.CampfirePad, landing), Is.EqualTo(60).Within(.8));
                Assert.That(remaining, Is.EqualTo(5).Within(.01));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);

                Click("Pause Match");
                var paused = Time.timeAsDouble;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(Time.timeAsDouble, Is.EqualTo(paused));
                yield return SaveAndContinue("Pending radio delivery");
                encounter = command.ActiveEncounter;
                member = command.SquadMembers[0];
                actor = member.GetComponent<Combatant>();
                Assert.That(member.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var restored, out remaining), Is.True);
                Assert.That(restored, Is.EqualTo(landing));
                Assert.That(encounter.Weather.Active.Kind, Is.EqualTo(WeatherKind.Clear));
                double now = Time.timeAsDouble;
                energy = actor.Energy;
                member.SkillOrders.Advance(now + remaining - .01);
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                member.SkillOrders.Advance(now + remaining + .01);
                member.SkillOrders.Advance(now + remaining + .02);
                var supplies = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(supplies.Length, Is.EqualTo(3));
                Assert.That(supplies.All(crate => Vector3.Distance(crate.Position, landing) < .1), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy - 50).Within(.01));
                var recharge = member.SkillOrders.Read(ClassSkills.RadioSupply, now + remaining + .02);
                Assert.That(recharge.Status, Is.EqualTo(SkillResult.Cooldown));
                Assert.That(recharge.Seconds, Is.EqualTo(119.99).Within(.02));

                var treatment = supplies.Single(crate => crate.MarkerItem.Definition.Kind == ItemKind.Treatment);
                var infectionCure = supplies.Single(crate => crate.MarkerItem.Definition.Kind == ItemKind.InfectionCure);
                var reservedCrate = supplies.Single(crate => crate != treatment && crate != infectionCure);
                Assert.That(treatment.ItemCount, Is.EqualTo(2));
                Assert.That(infectionCure.ItemCount, Is.EqualTo(2));
                Assert.That(reservedCrate.ItemCount, Is.EqualTo(8));
                Assert.That(reservedCrate.MarkerItem.Definition.Id, Is.EqualTo(ItemDefinition.Magazine.Id));

                var navigation = member.Navigation;
                Assert.That(navigation.TrySpawnPosition(landing + Vector3.right * 2, .3f, out var nearby), Is.True);
                Assert.That(navigation.Agent.Warp(nearby), Is.True);
                Assert.That(treatment.InRange(navigation.transform.position), Is.True);
                Assert.That(navigation.CanReachDirectly(landing), Is.True);
                var obstacle = new GameObject("Radio recovery contact fixture") { layer = LayerMask.NameToLayer("Obstacle") };
                try
                {
                    obstacle.transform.position = (nearby + landing) * .5f + Vector3.up;
                    obstacle.AddComponent<BoxCollider>().size = new Vector3(.3f, 2, 1.5f);
                    Physics.SyncTransforms();
                    Assert.That(navigation.CanReachDirectly(landing), Is.False);
                    Assert.That(encounter.TakeTargetedSupply(member, treatment, treatment.Revision),
                        Is.EqualTo(SupplyActionResult.NoCrateInRange));
                    Assert.That(encounter.TakeTargetedSupply(member, infectionCure, infectionCure.Revision),
                        Is.EqualTo(SupplyActionResult.NoCrateInRange));
                    Assert.That(treatment.ItemCount, Is.EqualTo(2));
                    Assert.That(treatment.Revision, Is.Zero);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(obstacle);
                    Physics.SyncTransforms();
                }

                string treatmentId = treatment.MarkerItem.Definition.Id;
                Assert.That(encounter.TakeTargetedSupply(member, treatment, treatment.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(encounter.TakeTargetedSupply(member, treatment, 0), Is.EqualTo(SupplyActionResult.EmptyCrate));
                var expected = new[] { infectionCure, reservedCrate }.ToDictionary(crate => crate.EntityId,
                    crate => crate.CaptureSupply(Time.timeAsDouble, 1).items.Select(item => item.id).ToArray());
                // The earlier boundary check advanced only the skill queue. Let the match clock catch up before saving.
                yield return new WaitForSeconds((float)remaining + .05f);
                Click("Pause Match");
                yield return SaveAndContinue("Partially collected delivery");
                encounter = command.ActiveEncounter;
                member = command.SquadMembers[0];
                Assert.That(member.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out _, out _), Is.False);
                var restoredCrates = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(restoredCrates.Select(crate => crate.EntityId), Is.EquivalentTo(expected.Keys));
                foreach (var crate in restoredCrates)
                    Assert.That(crate.CaptureSupply(Time.timeAsDouble, 1).items.Select(item => item.id),
                        Is.EqualTo(expected[crate.EntityId]));
                Assert.That(member.Inventory.Count(treatmentId), Is.EqualTo(2));
                var stillCooling = member.SkillOrders.Read(ClassSkills.RadioSupply, Time.timeAsDouble);
                Assert.That(stillCooling.Status, Is.EqualTo(SkillResult.Cooldown));

                SkillResult AimSupply(Vector3 point, float aimYaw = 0)
                {
                    var input = command.GetComponent<RtsInputController>();
                    if (!command.AuxiliarySkills) input.ToggleSkillPanel();
                    Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.SameAs(ClassSkills.RadioSupply));
                    input.PressSkill(GrowthSkill.E, append: false);
                    return input.AimingSkill ? input.SubmitAimedSkill(new SkillTarget(point, yaw: aimYaw)) : input.SkillInputResult;
                }

                IEnumerator SaveAndContinue(string slotName)
                {
                    Click("Save and End Match Session");
                    GameObject.Find("Match Slot Name").GetComponent<InputField>().text = slotName;
                    Click("Confirm Match Save");
                    yield return null;
                    yield return null;
                    command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                    command.UseIsolatedSaves(folder);
                    command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                    yield return null;
                    Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                    var slot = slots.Single(value => value.Name == slotName);
                    Click("Match Save Browser");
                    if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                    Click("Continue Slot " + Array.IndexOf(slots.ToArray(), slot));
                    yield return null;
                    Assert.That(command.ActiveEncounter, Is.Not.Null);
                    Assert.That(command.ActiveEncounter.Roaming.Created, Is.Zero);
                }
            }
            finally
            {
                Time.timeScale = originalScale;
                if (command?.PlayerSaves?.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok)
                    foreach (var slot in slots) command.PlayerSaves.Delete(MatchSaveType.Manual, slot.Id);
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
