using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentCommonTraitsTests
    {
        [UnityTest]
        public IEnumerator Map01PassiveTraitsKeepTheirAppliedValuesAndHudThroughContinue()
        {
            var traits = new[] { CommonTrait.Physical, CommonTrait.EnergyCirculation, CommonTrait.SteelHeart,
                CommonTrait.LongMarch, CommonTrait.WeatherAdaptation, CommonTrait.SupplyManagement };
            var entries = traits.Select(ApprovedCommonTraits.Find).ToArray();
            var originals = entries.Select(entry => entry.values).ToArray();
            float[][] tuned = { new[] { 61f, .125f }, new[] { .75f, 115f }, new[] { 27f, 34f, .75f },
                new[] { 35f, .65f }, new[] { 75f }, new[] { 2f } };
            float originalScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                for (int index = 0; index < entries.Length; index++) entries[index].values = tuned[index];
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var loadouts = new[] { (traits[0], traits[1]), (traits[2], traits[3]), (traits[4], traits[5]) };
                Assert.That(command.DeployIsolatedRoleRoster(new[] { "rifleman", "medic", "scout" }, 0, profile, loadouts),
                    Is.True);
                yield return null;
                var deployed = command.SquadMembers.Select(unit => unit.GetComponent<Combatant>()).ToArray();
                var caps = deployed.Select(actor => (actor.Maximum, actor.MaximumEnergy, actor.MaximumShield,
                    actor.InstallationOwner.Navigation.StaminaCapacity)).ToArray();
                Assert.That(deployed[2].InstallationOwner.Inventory.SupplyManagementStackBonus, Is.EqualTo(2));

                for (int index = 0; index < entries.Length; index++) entries[index].values = originals[index];
                yield return CheckHud(command);
                Assert.That(deployed[0].Maximum, Is.EqualTo(caps[0].Maximum));
                Assert.That(deployed[0].MaximumEnergy, Is.EqualTo(caps[0].MaximumEnergy));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                string json = JsonUtility.ToJson(checkpoint);
                var legacy = MapMatchCheckpoint.DecodePayload(json).squad.members[0];
                legacy.traits.passiveValues = null;
                Assert.That(TraitRun.FromCheckpoint(legacy.traits, legacy.role, 0, development: true).HealthCapacityBonus,
                    Is.EqualTo(50));

                var malformed = MapMatchCheckpoint.DecodePayload(json).squad.members[0];
                malformed.traits.passiveValues[0].id = CommonTraits.Id(CommonTrait.SupplyManagement);
                Assert.That(TraitRun.FromCheckpoint(malformed.traits, malformed.role, 0, development: true), Is.Null);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(MapMatchCheckpoint.DecodePayload(json), profile),
                    Is.EqualTo(CheckpointStatus.Ok));
                Time.timeScale = 1;
                var restored = command.SquadMembers.Select(unit => unit.GetComponent<Combatant>()).ToArray();
                Assert.That(restored.Select(actor => (actor.Maximum, actor.MaximumEnergy, actor.MaximumShield,
                    actor.InstallationOwner.Navigation.StaminaCapacity)), Is.EqualTo(caps));
                Assert.That(restored[2].InstallationOwner.Inventory.SupplyManagementStackBonus, Is.EqualTo(2));
                for (int index = 0; index < traits.Length; index++)
                {
                    var run = restored[index / 2].RunTraits;
                    Assert.That(run.At(index % 2), Is.EqualTo(traits[index]));
                    for (int value = 0; value < tuned[index].Length; value++)
                        Assert.That(run.EquippedBalanceValue(traits[index], value), Is.EqualTo(tuned[index][value]));
                }
                yield return CheckHud(command);
            }
            finally
            {
                for (int index = 0; index < entries.Length; index++) entries[index].values = originals[index];
                Time.timeScale = originalScale;
            }

            IEnumerator CheckHud(UnitCommand command)
            {
                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers[0], false);
                yield return new WaitForSecondsRealtime(.2f);
                var tab = GameObject.Find("Command Traits tab");
                Assert.That(tab, Is.Not.Null, $"Trait tab unavailable. Time scale {Time.timeScale}, world input {command.AcceptsWorldInput}.");
                tab.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(.15f);
                string text = GameObject.Find("Current command traits").GetComponent<UnityEngine.UI.Text>().text;
                Assert.That(text, Does.Contain(entries[0].Details(UiText.IsKorean, tuned[0])));
                Assert.That(text, Does.Contain(entries[1].Details(UiText.IsKorean, tuned[1])));
            }
        }

        [UnityTest]
        public IEnumerator IsolatedGameStatusUsesMutationAdaptationVaccineAndNeuralStabilization()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            string bioRole = MatchCoreRules.BioEnhancedOperativeId;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var roles = new[] { bioRole, ClassSkills.Rifleman, ClassSkills.Rifleman };
                var traits = new[] { (CommonTrait.None, CommonTrait.None), (CommonTrait.Vaccine, CommonTrait.None),
                    (CommonTrait.None, CommonTrait.None) };
                Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile, traits), Is.True);
                yield return null;
                var selection = command.GetComponent<UnitSelection>();
                var member = command.SquadMembers[0];
                var adapted = member.GetComponent<Combatant>();
                var vaccinated = command.SquadMembers[1].GetComponent<Combatant>();
                var ordinary = command.SquadMembers[2].GetComponent<Combatant>();
                Assert.That(adapted.ImmuneToGameInfection, Is.False);
                Assert.That(vaccinated.ImmuneToGameInfection, Is.True);
                Assert.That(ordinary.ImmuneToGameInfection, Is.False);

                selection.SelectSingle(member, false);
                Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(ClassSkills.BioAdaptation));
                Assert.That(ClassSkills.BioAdaptation.Passive, Is.True);
                double baseline = adapted.RecoveryRate(GrowthAttribute.Health);
                member.Progression.AwardExperience(100000);
                double[] expected = { .5, .75, 1, 1.5 };
                for (int i = 0; i < expected.Length; i++)
                {
                    Assert.That(command.InvestSkill(member, GrowthSkill.Q, i), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(adapted.RecoveryRate(GrowthAttribute.Health) - baseline, Is.EqualTo(expected[i]).Within(.00001));
                }
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(adapted.ImmuneToGameInfection, Is.True);
                double now = Time.timeAsDouble;
                foreach (var tag in new[] { Injury.Infection, Injury.AdvancedInfection })
                {
                    Assert.That(adapted.TryApplyInjury(tag, now), Is.False);
                    Assert.That(vaccinated.TryApplyInjury(tag, now), Is.False);
                }
                Assert.That(ordinary.TryApplyInjury(Injury.Infection, now), Is.True);
                Assert.That(adapted.TryApplyInjury(Injury.Minor, now), Is.True);

                Assert.That(command.ApplyDevelopmentActionLock(), Is.True);
                Assert.That(adapted.GameActionLockRemaining(now), Is.EqualTo(1).Within(.01));
                Assert.That(adapted.CanUseSkill, Is.False);
                Assert.That(adapted.HasInjury(Injury.Critical), Is.False);
                selection.SelectSingle(command.SquadMembers[1], false);
                Assert.That(command.ApplyDevelopmentActionLock(), Is.True);
                Assert.That(vaccinated.GameActionLockRemaining(now), Is.EqualTo(2).Within(.01));
                Time.timeScale = 0;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var row = saved.squad.members[0];
                double remaining = row.gameActionLockRemaining;
                row.gameActionLockRemaining = 3;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                row.gameActionLockRemaining = remaining;
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                Time.timeScale = 0;
                yield return null;

                adapted = command.SquadMembers[0].GetComponent<Combatant>();
                vaccinated = command.SquadMembers[1].GetComponent<Combatant>();
                ordinary = command.SquadMembers[2].GetComponent<Combatant>();
                now = Time.timeAsDouble;
                Assert.That(adapted.BioAdaptationRecovery, Is.EqualTo(1.5));
                Assert.That(adapted.ImmuneToGameInfection && vaccinated.ImmuneToGameInfection && !ordinary.ImmuneToGameInfection, Is.True);
                Assert.That(adapted.GameActionLockRemaining(now), Is.EqualTo(remaining).Within(.01));
                Assert.That(adapted.GameActionLockRemaining(now + remaining + .01), Is.Zero);
                Assert.That(adapted.ActionBlocked && vaccinated.ActionBlocked && !ordinary.ActionBlocked, Is.True);
                Assert.That(adapted.HasInjury(Injury.Minor), Is.True);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator SurvivalTraitHudAndReservedSupportQuoteFollowTheRestoredMatch()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var roles = new[] { ClassSkills.Rifleman, DevelopmentRoleCatalog.SupplyScanRoleId };
                var traits = new[] { (CommonTrait.LastStand, CommonTrait.Escape), (CommonTrait.EnergyCycle, CommonTrait.None) };
                Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile, traits), Is.True);
                yield return null;

                var survivor = command.SquadMembers[0];
                var actor = survivor.GetComponent<Combatant>();
                survivor.Navigation.RestoreStamina(-40);
                actor.ReceiveDirectHealthDamage(actor.CurrentHealth - actor.Maximum * .2);
                Assert.That(survivor.Navigation.SprintPercent, Is.EqualTo(100));
                Assert.That(actor.RunTraits.Seconds(CommonTrait.Escape, Time.timeAsDouble), Is.EqualTo(120).Within(.02));
                Assert.That(actor.TryApplyInjury(Injury.Critical, Time.timeAsDouble), Is.True);
                survivor.Navigation.RestoreStamina(-40);
                actor.ReceiveDirectHealthDamage(actor.CurrentHealth);
                Assert.That(actor.CurrentHealth, Is.EqualTo(1));
                Assert.That(actor.RunTraits.LastStandRemaining(Time.timeAsDouble), Is.EqualTo(30).Within(.02));
                Assert.That(survivor.Navigation.SprintPercent, Is.LessThan(100));

                var scout = command.SquadMembers[1];
                var scoutActor = scout.GetComponent<Combatant>();
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(scout, pad, Vector3.back), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(scout, false);
                Assert.That(command.InvestSkill(scout, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                var input = command.GetComponent<RtsInputController>();
                var scan = ClassSkills.SupplyScan;
                double initialMp = scoutActor.Energy;
                Assert.That(scoutActor.TrySpendEnergy(initialMp - 19), Is.True);
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Energy));
                Assert.That(scoutActor.Energy, Is.EqualTo(19));
                Assert.That(scoutActor.RunTraits.Ready(CommonTrait.EnergyCycle, Time.timeAsDouble), Is.True);
                scoutActor.ReceiveInstallationEnergy(initialMp - 19);

                Assert.That(command.QueueSelectedMove(pad + Vector3.back * 10).MovedCount, Is.EqualTo(1));
                input.PressSkill(GrowthSkill.E, true);
                Assert.That(scout.SkillOrders.Pending, Is.GreaterThanOrEqualTo(2));
                Assert.That(scout.SkillOrders.Read(scan, Time.timeAsDouble).Energy, Is.EqualTo(20));
                Assert.That(scoutActor.Energy, Is.EqualTo(initialMp));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(snapshot));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                var selection = command.GetComponent<UnitSelection>();
                input = command.GetComponent<RtsInputController>();
                survivor = command.SquadMembers[0];
                actor = survivor.GetComponent<Combatant>();
                scout = command.SquadMembers[1];
                scoutActor = scout.GetComponent<Combatant>();
                Assert.That(actor.RunTraits.LastStandRemaining(Time.timeAsDouble), Is.EqualTo(30).Within(.02));
                Assert.That(actor.RunTraits.Seconds(CommonTrait.Escape, Time.timeAsDouble), Is.EqualTo(120).Within(.02));
                Assert.That(scout.SkillOrders.Pending, Is.GreaterThanOrEqualTo(2));
                Assert.That(scout.SkillOrders.Read(scan, Time.timeAsDouble).Energy, Is.EqualTo(20));
                Time.timeScale = 1;
                selection.SelectSingle(scout, false);
                yield return null;
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(scout.SkillOrders.Pending, Is.Zero);
                Assert.That(scoutActor.Energy, Is.EqualTo(initialMp));
                Assert.That(scoutActor.RunTraits.Ready(CommonTrait.EnergyCycle, Time.timeAsDouble), Is.True);

                yield return new WaitForSecondsRealtime(.15f);
                var e = GameObject.Find("Skill E");
                Assert.That(e, Is.Not.Null);
                e.GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<UnityEngine.UI.Text>().text,
                    Does.Contain(UiText.Get("SkillSupplyScanTooltip", 100, 30, 20, 60)));
                e.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(scoutActor.Energy, Is.EqualTo(initialMp - 20));
                double now = Time.timeAsDouble;
                Assert.That(scoutActor.RunTraits.Seconds(CommonTrait.EnergyCycle, now), Is.EqualTo(60).Within(.02));
                Assert.That(scout.SkillOrders.Read(scan, now).Energy, Is.EqualTo(40));

                selection.SelectSingle(survivor, false);
                yield return new WaitForSecondsRealtime(.15f);
                GameObject.Find("Command Traits tab").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(.15f);
                string lastStand = ApprovedCommonTraits.Find(CommonTrait.LastStand).Title(UiText.IsKorean);
                string escape = ApprovedCommonTraits.Find(CommonTrait.Escape).Title(UiText.IsKorean);
                var captions = GameObject.Find("Current command traits").GetComponent<UnityEngine.UI.Text>();
                Assert.That(captions.text, Does.Contain(UiText.Get("TraitLastStandActive", lastStand, 30)));
                Assert.That(captions.text, Does.Contain(UiText.Get("TraitEscapeCritical", UiText.Get("TraitCooldown", escape, 120))));
                actor.AdvanceRecoveryFrame(Time.timeAsDouble + 31, .01f);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(captions.text, Does.Contain(UiText.Get("TraitUsed", lastStand)));
                Assert.That(captions.text, Does.Not.Contain(UiText.Get("TraitLastStandActive", lastStand, 30)));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedManaPracticeUsesApprovedRanksAndContinuesNeutralState()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                string role = DevelopmentRoleCatalog.ElectronicWarfareRoleId;
                Assert.That(command.DeployIsolatedRoleRoster(new[] { role, role, role, role }, 0, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var pad = Map01Probe.CampfirePad;
                for (int index = 0; index < command.SquadMembers.Count; index++)
                {
                    var member = command.SquadMembers[index];
                    Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad + Vector3.right * (index * 2),
                        Vector3.back), Is.True);
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(3000);
                    for (int rank = 0; rank <= index; rank++)
                    {
                        Assert.That(command.InvestSkill(member, GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
                        Assert.That(command.InvestSkill(member, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                    }
                }
                var first = command.SquadMembers[0];
                selection.SelectSingle(first, false);
                var e = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(e, Is.SameAs(ClassSkills.ManaPractice));
                var firstActor = first.GetComponent<Combatant>();
                double startingMp = firstActor.Energy;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(firstActor.Energy, Is.EqualTo(startingMp));
                Assert.That(first.SkillOrders.Read(e, Time.timeAsDouble).Seconds, Is.Zero);

                Assert.That(encounter.TryAddNeutralManaPractice(pad, Map01MonsterDesignCatalog.TitanId), Is.True);
                Assert.That(encounter.TryAddNeutralManaPractice(pad + Vector3.right * 2, Map01MonsterDesignCatalog.CreeperId), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + Vector2.right * 135, out var distant), Is.True);
                Assert.That(encounter.TryAddNeutralManaPractice(distant, Map01MonsterDesignCatalog.HunterId), Is.True);
                var nearby = encounter.ManaPracticeMarkers[0];
                var noMana = encounter.ManaPracticeMarkers[1];
                var outside = encounter.ManaPracticeMarkers[2];
                encounter.AdvanceManaPractice(250);
                Assert.That(command.QueueSelectedMove(pad + Vector3.back * 10).MovedCount, Is.EqualTo(1));
                input.PressSkill(GrowthSkill.E, true);
                Assert.That(first.SkillOrders.Pending, Is.GreaterThanOrEqualTo(2));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(first.SkillOrders.Pending, Is.Zero);
                Assert.That(firstActor.Energy, Is.EqualTo(startingMp));
                Assert.That(first.SkillOrders.Read(e, Time.timeAsDouble).Seconds, Is.Zero);
                Assert.That(nearby.Current, Is.EqualTo(250));

                int[] expectedMp = { 57, 54, 51, 48 };
                int[] expectedRemaining = { 150, 100, 50, 0 };
                for (int index = 0; index < command.SquadMembers.Count; index++)
                {
                    var member = command.SquadMembers[index];
                    selection.SelectSingle(member, false);
                    encounter.AdvanceManaPractice(250);
                    var actor = member.GetComponent<Combatant>();
                    double mp = actor.Energy;
                    Assert.That(member.SkillOrders.Read(e, Time.timeAsDouble).Energy, Is.EqualTo(expectedMp[index]));
                    input.PressSkill(GrowthSkill.E, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                    Assert.That(actor.Energy, Is.EqualTo(mp - expectedMp[index]));
                    Assert.That(member.SkillOrders.Read(e, Time.timeAsDouble).Seconds, Is.EqualTo(120).Within(.02));
                    Assert.That(nearby.Current, Is.EqualTo(expectedRemaining[index]));
                    Assert.That(noMana.Current, Is.Zero);
                    Assert.That(outside.Current, Is.EqualTo(outside.Maximum));
                }

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                Assert.That(decoded.entities.manaPractice.Single(marker => marker.id == nearby.Id.ToString("N")).current, Is.Zero);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                yield return null;
                encounter = command.ActiveEncounter;
                var restored = encounter.ManaPracticeMarkers.Single(marker => marker.Id == nearby.Id);
                var last = command.SquadMembers[3];
                Assert.That(restored.Current, Is.Zero);
                Assert.That(last.SkillOrders.Read(e, Time.timeAsDouble).Seconds, Is.EqualTo(120).Within(.02));
                encounter.AdvanceManaPractice(3);
                Assert.That(restored.Current, Is.EqualTo(3));
                Time.timeScale = 1;
                command.GetComponent<UnitSelection>().SelectSingle(last, false);
                yield return new WaitForSecondsRealtime(.15f);
                string display = PrototypeHud.ManaPracticeStatus(encounter, last);
                Assert.That(display, Is.Not.Null);
                Assert.That(GameObject.Find("Skill Status").GetComponent<UnityEngine.UI.Text>().text, Does.Contain(display));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedStaticSupportEnergyAuraUsesHighestSourceAndUpdatesHud()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                string supportRole = DevelopmentRoleCatalog.SupplyScanRoleId;
                var roles = new[] { MatchCoreRules.EnergySpecialistId, supportRole, supportRole, ClassSkills.Rifleman,
                    MatchCoreRules.BioEnhancedOperativeId };
                Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var units = command.SquadMembers;
                var pad = Map01Probe.CampfirePad;
                for (int i = 0; i < units.Count; i++)
                    Warp(units[i], pad + Vector3.right * (i * 3));
                var receiver = units[3];
                var actor = receiver.GetComponent<Combatant>();
                double withLeader = actor.RecoveryRate(GrowthAttribute.Energy);
                Assert.That(actor.ReceivedEnergyAuraAt(Time.timeAsDouble), Is.EqualTo(.5));

                for (int index = 1; index <= 2; index++)
                {
                    var source = units[index];
                    selection.SelectSingle(source, false);
                    source.Progression.AwardExperience(3000);
                    for (int rank = 0; rank < 3; rank++)
                        Assert.That(command.InvestSkill(source, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(command.InvestSkill(source, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                    input.PressSkill(GrowthSkill.W, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                    if (index == 1)
                        Assert.That(encounter.StaticSupportEnergyRecoveryAt(source, Time.timeAsDouble), Is.Zero);
                }
                Assert.That(encounter.StaticSupportEnergyRecoveryAt(receiver, Time.timeAsDouble), Is.EqualTo(.5));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(withLeader));
                Assert.That(actor.TrySpendEnergy(20), Is.True);
                double beforeRecovery = actor.Energy;
                actor.Recover(2);
                Assert.That(actor.Energy, Is.EqualTo(beforeRecovery + 2 * withLeader).Within(.001));

                Assert.That(encounter.TryChangeIsolatedRosterLeader(units[4]), Is.True);
                selection.SelectSingle(receiver, false);
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Not.Null);
                Assert.That(GameObject.Find("ReceivedAuraHealth"), Is.Not.Null);

                for (int index = 1; index <= 2; index++)
                    Warp(units[index], pad + Vector3.right * (45 + index * 3));
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Null);
                Assert.That(GameObject.Find("ReceivedAuraHealth"), Is.Not.Null);

                Warp(units[1], pad + Vector3.right * 3);
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Not.Null);
                units[1].gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Null);
                units[1].gameObject.SetActive(true);
                Warp(units[1], pad + Vector3.right * 3);

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved)), profile),
                    Is.EqualTo(CheckpointStatus.Ok));
                yield return null;
                encounter = command.ActiveEncounter;
                receiver = command.SquadMembers[3];
                actor = receiver.GetComponent<Combatant>();
                Time.timeScale = 1;
                command.GetComponent<UnitSelection>().SelectSingle(receiver, false);
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Not.Null);
                double now = Time.timeAsDouble;
                double end = now + encounter.StaticSupportRemaining(command.SquadMembers[1], now);
                encounter.AdvanceStaticSupport(end + .01);
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(GameObject.Find("ReceivedAuraEnergy"), Is.Null);
                Assert.That(GameObject.Find("ReceivedAuraHealth"), Is.Not.Null);
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(withLeader - .5));
            }
            finally
            {
                Time.timeScale = previousScale;
            }

            static void Warp(SquadUnit unit, Vector3 point)
            {
                Assert.That(unit.Navigation.TrySpawnPosition(point, 2, out var landing), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(landing), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator IsolatedStaticSupportAndOwnerHudContinueAcrossSelectionAndExpiry()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                string markerRole = DevelopmentRoleCatalog.SupplyScanRoleId, tankRole = DevelopmentRoleCatalog.TankSupportRoleId;
                Assert.That(command.DeployIsolatedRoleRoster(new[] { markerRole, markerRole, tankRole, tankRole }, 0, profile), Is.True);
                yield return null;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var encounter = command.ActiveEncounter;
                var pad = Map01Probe.CampfirePad;
                for (int i = 0; i < command.SquadMembers.Count; i++)
                {
                    var unit = command.SquadMembers[i];
                    selection.SelectSingle(unit, false);
                    unit.Progression.AwardExperience(3000);
                    if (i == 1)
                        for (int rank = 0; rank < 4; rank++)
                        {
                            Assert.That(command.InvestSkill(unit, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                            Assert.That(command.InvestSkill(unit, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                        }
                    if (i >= 2)
                    {
                        Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad + Vector3.right * ((i - 2) * 8),
                            Vector3.back), Is.True);
                        Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                    }
                    Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                    double mp = unit.GetComponent<Combatant>().Energy;
                    input.PressSkill(GrowthSkill.W, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                    if (i >= 2) continue;
                    double now = Time.timeAsDouble;
                    Assert.That(encounter.StaticSupportRemaining(unit, now), Is.EqualTo(i == 0 ? 120 : 180).Within(.02));
                    input.PressSkill(GrowthSkill.W, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Blocked));
                    Assert.That(unit.GetComponent<Combatant>().Energy, Is.EqualTo(mp - 60));
                    Assert.That(unit.SkillOrders.Read(ClassSkills.StaticSupport, now).Seconds, Is.Zero);
                }
                var bounds = command.MinimapLayout.Bounds;
                var map = Object.FindFirstObjectByType<StaticSupportMapGraphic>();
                map.Show(bounds, encounter, Time.timeAsDouble);
                Assert.That(map.MarkerCount, Is.EqualTo(2));

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var markerRows = saved.entities.staticSupport.OrderBy(row => row.remaining).ToArray();
                var tanks = saved.entities.installations;
                Assert.That(tanks, Has.Length.EqualTo(2));
                var firstTankRow = tanks.Single(row => row.owner == command.SquadMembers[2].UnitId);
                var secondTankRow = tanks.Single(row => row.owner == command.SquadMembers[3].UnitId);
                firstTankRow.health = 1000;
                firstTankRow.energy = 150;
                firstTankRow.tankRepairRank = 1;
                firstTankRow.tankRepairRemaining = 3;
                secondTankRow.energy = 200;

                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                yield return null;
                encounter = command.ActiveEncounter;
                selection = command.GetComponent<UnitSelection>();
                double resumedAt = Time.timeAsDouble;
                Time.timeScale = 1;
                for (int i = 2; i < 4; i++)
                {
                    var member = command.SquadMembers[i];
                    selection.SelectSingle(member, false);
                    yield return null;
                    var site = encounter.TankSupportFor(member);
                    double now = Time.timeAsDouble;
                    string expected = PrototypeHud.TankSupportStatus(site, now);
                    Assert.That(PrototypeHud.OwnedSupportStatus(encounter, member, now), Is.EqualTo(expected));
                    Assert.That(GameObject.Find("Skill Status").GetComponent<UnityEngine.UI.Text>().text, Does.Contain(expected));
                    Assert.That(site.Energy, Is.EqualTo(i == 2 ? 150 : 200).Within(1));
                    Assert.That(site.TrainingTankRepairRemaining(now), Is.EqualTo(i == 2 ? 3 : 0).Within(1));
                }

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var restored, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(restored.entities.staticSupport.Select(row => (row.id, row.owner, row.position)),
                    Is.EquivalentTo(markerRows.Select(row => (row.id, row.owner, row.position))));
                map = Object.FindFirstObjectByType<StaticSupportMapGraphic>();
                map.Show(bounds, encounter, resumedAt);
                Assert.That(map.MarkerCount, Is.EqualTo(2));
                var firstMarker = command.SquadMembers[0];
                var trainedMarker = command.SquadMembers[1];
                double firstEnd = resumedAt + markerRows[0].remaining;
                double secondEnd = resumedAt + markerRows[1].remaining;
                encounter.AdvanceStaticSupport(firstEnd);
                Assert.That(firstMarker.SkillOrders.Read(ClassSkills.StaticSupport, firstEnd).Seconds, Is.EqualTo(150).Within(.02));
                Assert.That(trainedMarker.SkillOrders.Read(ClassSkills.StaticSupport, firstEnd).Status, Is.EqualTo(SkillResult.Blocked));
                map.Show(bounds, encounter, firstEnd);
                Assert.That(map.MarkerCount, Is.EqualTo(1));
                encounter.AdvanceStaticSupport(secondEnd);
                Assert.That(trainedMarker.SkillOrders.Read(ClassSkills.StaticSupport, secondEnd).Seconds, Is.EqualTo(120).Within(.02));
                map.Show(bounds, encounter, secondEnd);
                Assert.That(map.MarkerCount, Is.Zero);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedFacilitiesKeepCreationResourcesAfterBalanceChanges()
        {
            var rules = ClassSkills.TankSupportRules;
            var original = (rules.health, rules.mana, rules.manaRecovery);
            var kit = InventoryCatalog.FindPickup("campfire");
            var magnitude = typeof(ItemDefinition).GetField("<Magnitude>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            float oldKitHealth = kit.Magnitude;
            float priorScale = Time.timeScale;
            var profile = new TraitProfile();
            var pad = Map01Probe.CampfirePad;
            string role = DevelopmentRoleCatalog.TankSupportRoleId;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { role, role }, 0, profile), Is.True);
                yield return null;
                var fire = Map01Probe.PlaceCampfireFixture(command, pad);
                Assert.That(fire, Is.Not.Null);
                var owner = command.SquadMembers[0];
                SpawnSupport(command, owner, pad + Vector3.right * 8);
                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                var support = encounter.TankSupportFor(owner);
                Assert.That(support, Is.Not.Null);
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var fireRow = saved.entities.installations.Single(site => site.id == fire.EntityId.ToString("N"));
                var supportRow = saved.entities.installations.Single(site => site.id == support.EntityId.ToString("N"));
                fireRow.health -= 20;
                supportRow.health -= 100;
                supportRow.energy -= 25;

                rules.health -= 500;
                rules.mana -= 50;
                rules.manaRecovery += 1;
                magnitude.SetValue(kit, oldKitHealth - 25);
                Assert.That(support.MaximumEnergy, Is.EqualTo(original.mana));

                var historical = supportRow.resources;
                supportRow.resources = default;
                Assert.That(supportRow.Valid, Is.False);
                supportRow.resources = historical;
                supportRow.resources.baseHealthBits++;
                Assert.That(supportRow.Valid, Is.False);
                supportRow.resources = historical;
                supportRow.energy = original.mana + 1;
                Assert.That(supportRow.Valid, Is.False);
                supportRow.energy = original.mana - 25;
                double remaining = fireRow.remaining;
                fireRow.remaining = fireRow.resources.lifetime + 1;
                Assert.That(fireRow.Valid, Is.False);
                fireRow.remaining = remaining;

                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                Time.timeScale = 0;
                yield return null;
                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[0];
                fire = encounter.Installations.Single(site => site.Kind == InstallationKind.Campfire);
                support = encounter.TankSupportFor(owner);
                Assert.That((fire.EntityId.ToString("N"), fire.Owner.UnitId, fire.Item.InstanceId.ToString("N")),
                    Is.EqualTo((fireRow.id, fireRow.owner, fireRow.item.id)));
                Assert.That((fire.Health, fire.MaximumHealth), Is.EqualTo((fireRow.health, fireRow.maximum)));
                Assert.That(fire.ExpiresAt - Time.timeAsDouble, Is.EqualTo(remaining).Within(.01));
                Assert.That((support.EntityId.ToString("N"), support.Owner.UnitId), Is.EqualTo((supportRow.id, supportRow.owner)));
                Assert.That((support.Health, support.MaximumHealth, support.Energy, support.MaximumEnergy),
                    Is.EqualTo((supportRow.health, (double)original.health, supportRow.energy, (double)original.mana)));
                float seconds = 2;
                encounter.AdvanceInstallations(Time.timeAsDouble + seconds, seconds);
                Assert.That(support.Energy, Is.EqualTo(supportRow.energy + seconds * original.manaRecovery));

                Vector3 supportPad = support.transform.position;
                support.Remove();
                Time.timeScale = 1;
                var second = command.SquadMembers[1];
                SpawnSupport(command, second, supportPad);
                var fresh = encounter.TankSupportFor(second);
                Assert.That(fresh.EntityId, Is.Not.EqualTo(support.EntityId));
                Assert.That((fresh.MaximumHealth, fresh.MaximumEnergy, fresh.Energy),
                    Is.EqualTo(((double)rules.health, (double)rules.mana, (double)rules.mana)));
                fire.Remove();
                var freshFire = Map01Probe.PlaceCampfireFixture(command, pad);
                Assert.That(freshFire, Is.Not.Null);
                Assert.That(freshFire.EntityId, Is.Not.EqualTo(fire.EntityId));
                Assert.That(freshFire.MaximumHealth, Is.EqualTo(oldKitHealth - 25));
            }
            finally
            {
                (rules.health, rules.mana, rules.manaRecovery) = original;
                magnitude.SetValue(kit, oldKitHealth);
                Time.timeScale = priorScale;
            }
        }

        private static void SpawnSupport(UnitCommand command, SquadUnit owner, Vector3 pad)
        {
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, pad, Vector3.back), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(owner, false);
            owner.Progression.AwardExperience(3000);
            Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            var input = command.GetComponent<RtsInputController>();
            input.PressSkill(GrowthSkill.W, false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
        }

        [UnityTest]
        public IEnumerator IsolatedTankSupportKeepsOwnerResourcesAndRecoveryAcrossContinue()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                string role = DevelopmentRoleCatalog.TankSupportRoleId;
                Assert.That(command.DeployIsolatedRoleRoster(new[] { role, role }, 0, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var first = command.SquadMembers[0];
                var second = command.SquadMembers[1];
                var owners = new[] { first, second };
                for (int i = 0; i < owners.Length; i++)
                {
                    var member = owners[i];
                    var pad = Map01Probe.CampfirePad + Vector3.right * (i * 8);
                    Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(3000);
                    Assert.That(command.InvestSkill(member, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                    var actor = member.GetComponent<Combatant>();
                    double mp = actor.Energy;
                    input.PressSkill(GrowthSkill.W, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                    var site = encounter.TankSupportFor(member);
                    Assert.That(site, Is.Not.Null);
                    Assert.That(site.Owner, Is.SameAs(member));
                    Assert.That(site.Health, Is.EqualTo(2500));
                    Assert.That(site.Energy, Is.EqualTo(300));
                    Assert.That(actor.Energy, Is.EqualTo(mp - 80));
                    input.PressSkill(GrowthSkill.W, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Blocked));
                    Assert.That(actor.Energy, Is.EqualTo(mp - 80));
                    Assert.That(member.SkillOrders.Read(ClassSkills.TankSupportSummon, Time.timeAsDouble).Seconds, Is.Zero);
                }
                selection.SelectSingle(first, false);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(first, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 2; rank++)
                {
                    Assert.That(command.InvestSkill(first, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(command.InvestSkill(first, GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
                }
                Assert.That(encounter.TankSupportFor(first).DamageReduction, Is.EqualTo(.1).Within(.001));
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var firstRecord = saved.entities.installations.Single(row => row.owner == first.UnitId);
                firstRecord.health = 1000;
                firstRecord.energy = 200;
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                yield return null;
                encounter = command.ActiveEncounter;
                first = command.SquadMembers[0];
                var support = encounter.TankSupportFor(first);
                Assert.That(support.EntityId.ToString("N"), Is.EqualTo(firstRecord.id));
                Assert.That(support.Health, Is.EqualTo(1000));
                Assert.That(support.Energy, Is.EqualTo(200));
                command.GetComponent<UnitSelection>().SelectSingle(first, false);
                var healer = first.GetComponent<Combatant>();
                var beforeMp = healer.Energy;
                Time.timeScale = 1;
                command.GetComponent<RtsInputController>().PressSkill(GrowthSkill.E, false);
                Assert.That(command.GetComponent<RtsInputController>().SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(healer.Energy, Is.EqualTo(beforeMp - 60));
                Assert.That(first.SkillOrders.Read(ClassSkills.TankSupportRepair, Time.timeAsDouble).Seconds, Is.EqualTo(75).Within(.02));
                Time.timeScale = 4;
                yield return new WaitForSeconds(1.25f);
                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var healing, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var healingRecord = healing.entities.installations.Single(row => row.owner == first.UnitId);
                Assert.That(healingRecord.tankRepairRemaining, Is.InRange(3.3, 3.8));
                Assert.That(healingRecord.tankRepairRank, Is.EqualTo(2));

                var midRepair = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(healing));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(midRepair, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                first = command.SquadMembers[0];
                second = command.SquadMembers[1];
                support = encounter.TankSupportFor(first);
                var other = encounter.TankSupportFor(second);
                Assert.That(support.Health, Is.EqualTo(healingRecord.health));
                Assert.That(support.Energy, Is.EqualTo(healingRecord.energy));
                Assert.That(support.DamageReduction, Is.EqualTo(.1).Within(.001));
                double now = Time.timeAsDouble;
                Assert.That(support.TrainingTankRepairRemaining(now), Is.EqualTo(healingRecord.tankRepairRemaining).Within(.01));
                float step = (float)healingRecord.tankRepairRemaining + .01f;
                encounter.AdvanceInstallations(now + step, step);
                Assert.That(support.TrainingTankRepairRemaining(now + step), Is.Zero);
                Assert.That(support.Health, Is.EqualTo(healingRecord.health + 90 * healingRecord.tankRepairRemaining + 2 * step).Within(.1));
                Assert.That(support.Energy, Is.EqualTo(healingRecord.energy + step).Within(.01));
                Assert.That(other.Health, Is.EqualTo(2500));
                Assert.That(other.Energy, Is.EqualTo(300));

                support.Remove();
                Assert.That(first.SkillOrders.Read(ClassSkills.TankSupportSummon, now).Seconds, Is.EqualTo(150).Within(.02));
                Assert.That(second.SkillOrders.Read(ClassSkills.TankSupportSummon, now).Seconds, Is.Zero);
                other.Remove();
                Assert.That(second.SkillOrders.Read(ClassSkills.TankSupportSummon, now).Seconds, Is.EqualTo(180).Within(.02));
                Assert.That(encounter.CaptureCheckpoint(out var removed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(removed.entities.installations, Is.Empty);
                Assert.That(removed.squad.members[0].skills.Single(row => row.id == ClassSkills.TankSupportSummonId).remaining,
                    Is.EqualTo(150).Within(.02));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedSupportCostsAndFacilityMapIdentitiesFollowTheLiveMatch()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman, DevelopmentRoleCatalog.ElectronicWarfareRoleId },
                    0, profile), Is.True);
                yield return null;
                var selection = command.GetComponent<UnitSelection>();
                var encounter = command.ActiveEncounter;
                var owner = command.SquadMembers[0];
                var specialist = command.SquadMembers[1];
                selection.SelectSingle(owner, false);
                var pad = Map01Probe.CampfirePad;
                var kits = new[] { "rest-site", "field-infirmary", "supply-storage", "placed-light", "generator", "campfire" };
                foreach (var id in kits)
                {
                    var item = new ItemInstance(InventoryCatalog.FindPickup(id));
                    Assert.That(owner.Inventory.TryStore(item), Is.True);
                    var point = AvailablePad(owner);
                    Assert.That(command.PlaceInventoryFlare(owner, 0, item, point), Is.EqualTo(SupplyActionResult.Installing));
                    encounter.AdvanceInstallations(Time.timeAsDouble + item.Definition.Duration + .01, .01f);
                }

                var graphic = Object.FindFirstObjectByType<SupportFacilityMapGraphic>();
                var bounds = command.MinimapLayout.Bounds;
                graphic.Show(bounds, encounter, Time.timeAsDouble);
                Assert.That(graphic.Markers.Select(marker => marker.Kind), Is.EquivalentTo(new[]
                {
                    InstallationKind.RestSite, InstallationKind.FieldInfirmary, InstallationKind.SupplyStorage,
                    InstallationKind.Light, InstallationKind.Generator, InstallationKind.Campfire
                }));
                var ids = graphic.Markers.Select(marker => marker.Id).ToArray();
                var rest = encounter.Installations.Single(value => value.Kind == InstallationKind.RestSite);
                var roof = new GameObject("Facility floor fixture") { layer = LayerMask.NameToLayer("Ground") };
                roof.transform.position = rest.transform.position + Vector3.up * 4.9f;
                roof.AddComponent<BoxCollider>().size = new Vector3(6, .2f, 6);
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", roof.AddComponent<MapFloorSurface>());
                Physics.SyncTransforms();
                encounter.PlacementFloors.CycleFloor();
                encounter.PlacementFloors.CycleFloor();
                Assert.That(encounter.PlacementFloors.DisplayedFloor, Is.EqualTo(2));
                graphic.Show(bounds, encounter, Time.timeAsDouble);
                Assert.That(graphic.Markers.Select(marker => marker.Id), Is.EquivalentTo(ids.Where(value => value != rest.EntityId)));

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                yield return null;
                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[0];
                specialist = command.SquadMembers[1];
                selection = command.GetComponent<UnitSelection>();
                graphic = Object.FindFirstObjectByType<SupportFacilityMapGraphic>();
                graphic.Show(bounds, encounter, Time.timeAsDouble);
                Assert.That(graphic.Markers.Select(marker => marker.Id), Is.EquivalentTo(ids));

                Time.timeScale = 1;
                selection.SelectSingle(owner, false);
                var storage = encounter.Installations.Single(value => value.Kind == InstallationKind.SupplyStorage);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, storage.transform.position, Vector3.back), Is.True);
                double now = Time.timeAsDouble;
                Assert.That(encounter.BeginRecovery(owner.GetComponent<Combatant>(), storage, now), Is.True);
                encounter.AdvanceInstallations(now + FacilityRetrievalPolicy.Default.preparationSeconds + .01, .01f);
                graphic.Show(bounds, encounter, now);
                Assert.That(graphic.Markers.Any(marker => marker.Id == storage.EntityId), Is.False);
                var fire = encounter.Installations.Single(value => value.Kind == InstallationKind.Campfire);
                graphic.Show(bounds, encounter, fire.ExpiresAt);
                Assert.That(graphic.Markers.Any(marker => marker.Id == fire.EntityId), Is.False);

                selection.SelectSingle(specialist, false);
                specialist.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(specialist, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                var w = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(ClassSkills.SurveyEnergyTraining));
                Assert.That(specialist.SkillOrders.Read(w, now).Energy, Is.EqualTo(30));
                int[] expected = { 29, 27, 26, 24 };
                for (int rank = 0; rank < expected.Length; rank++)
                {
                    Assert.That(command.InvestSkill(specialist, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(specialist.SkillOrders.Read(w, now).Energy, Is.EqualTo(expected[rank]));
                }
                var actor = specialist.GetComponent<Combatant>();
                Assert.That(actor.TrySpendEnergy(actor.Energy - 25), Is.True);
                var installationPoint = AvailablePad(specialist);
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(installationPoint)), Is.EqualTo(SkillResult.Preparing));
                specialist.SkillOrders.Advance(now + 2.01);
                Assert.That(specialist.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(1).Within(.01));

                Vector3 AvailablePad(SquadUnit unit)
                {
                    for (int x = -4; x <= 4; x++)
                    for (int z = -4; z <= 4; z++)
                    {
                        var point = pad + new Vector3(x * 5, 0, z * 5);
                        if (encounter.PlacementFloors.CheckPlacement(point, Time.timeAsDouble) == MapPlacementResult.Placed &&
                            Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back)) return point;
                    }
                    throw new InvalidOperationException("No ordinary placement pad is available in the test neighborhood.");
                }
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedBinocularsAndSurveyFacilityShareMapPresentationAndContinue()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var roles = new[] { DevelopmentRoleCatalog.MarksmanRoleId, DevelopmentRoleCatalog.ElectronicWarfareRoleId };
                Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile), Is.True);
                yield return null;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var encounter = command.ActiveEncounter;
                var marksman = command.SquadMembers[0];
                var engineer = command.SquadMembers[1];
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(engineer, pad, Vector3.back), Is.True);

                selection.SelectSingle(marksman, false);
                marksman.Progression.AwardExperience(450);
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(marksman, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                var bounds = command.MinimapLayout.Bounds;
                var shade = encounter.ReadExplorationShade();
                int width = shade.width;
                int cell = Enumerable.Range(0, width * width).First(i =>
                {
                    var point = Encounter.GroundExplorationSamplePoint(bounds, width, i % width, i / width);
                    float distance = Vector3.Distance(marksman.transform.position, point);
                    return distance > 320 && distance < 500 && !encounter.LayeredExplorationShadeBounds.Contains(MapRoute.Flat(point)) &&
                        !encounter.CanExploreMapPoint(point) && shade.GetPixel(i % width, i / width).a > 0;
                });
                var lookout = Encounter.GroundExplorationSamplePoint(bounds, width, cell % width, cell / width);
                command.ToggleAuxiliarySkills();
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(lookout)), Is.EqualTo(SkillResult.Applied));
                Assert.That(encounter.CanExploreMapPoint(lookout), Is.True);
                Assert.That(encounter.ReadExplorationShade().GetPixel(cell % width, cell / width).a, Is.Zero);

                command.ToggleAuxiliarySkills();
                selection.SelectSingle(engineer, false);
                engineer.Progression.AwardExperience(450);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(engineer, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(engineer, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                var w = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(w, Is.SameAs(ClassSkills.SurveyFacility));
                var actor = engineer.GetComponent<Combatant>();
                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad + Vector3.right * 10)), Is.EqualTo(SkillResult.NoBenefit));
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Preparing));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(encounter.Installations, Is.Empty);
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Preparing));

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var pending, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(pending));
                Assert.That(decoded.squad.members[1].DeferredOrders.Single().remaining, Is.EqualTo(2).Within(.02));
                Assert.That(decoded.entities.flares.Single().remaining, Is.EqualTo(5).Within(.02));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                engineer = command.SquadMembers[1];
                actor = engineer.GetComponent<Combatant>();
                Assert.That(encounter.CanExploreMapPoint(lookout), Is.True);
                Assert.That(encounter.ReadExplorationShade().GetPixel(cell % width, cell / width).a, Is.Zero);
                Assert.That(actor.Energy, Is.EqualTo(mp).Within(.01));

                Time.timeScale = 4;
                yield return new WaitForSeconds(2.05f);
                var facility = encounter.Installations.Single(value => value.Kind == InstallationKind.SurveyFacility);
                Assert.That(facility.MaximumHealth, Is.EqualTo(200));
                Assert.That(facility.Health, Is.EqualTo(200));
                Assert.That(actor.Energy, Is.EqualTo(mp - 30).Within(1));
                Assert.That(engineer.SkillOrders.Read(w, Time.timeAsDouble).Seconds, Is.EqualTo(180).Within(.5));
                Assert.That(actor.CanPlaceSurveyFacility(pad + Vector3.right), Is.False);
                var graphic = Object.FindFirstObjectByType<SurveyFacilityMapGraphic>();
                Assert.That(graphic, Is.Not.Null);
                graphic.Show(bounds, encounter, Time.timeAsDouble);
                Assert.That(graphic.MarkerCount, Is.EqualTo(1));

                yield return new WaitForSeconds(3.1f);
                Assert.That(encounter.CanExploreMapPoint(lookout), Is.False);
                encounter.InvalidateExplorationShade();
                Assert.That(encounter.ReadExplorationShade().GetPixel(cell % width, cell / width).a, Is.GreaterThan(0));
                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var built, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var facilityRecord = built.entities.installations.Single(row => row.kind == InstallationKind.SurveyFacility);
                Assert.That(facilityRecord.remaining, Is.EqualTo(177).Within(.7));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                var builtDecoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(built));
                Assert.That(builtDecoded.entities.installations.Single().Valid, Is.True, "Facility payload must pass JSON validation.");
                Assert.That(builtDecoded.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(command.ResumeIsolatedRoleRoster(builtDecoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                facility = encounter.Installations.Single();
                Assert.That(facility.EntityId.ToString("N"), Is.EqualTo(facilityRecord.id));
                Assert.That(facility.Health, Is.EqualTo(200));
                yield return null;
                graphic = Object.FindFirstObjectByType<SurveyFacilityMapGraphic>();
                Assert.That(graphic, Is.Not.Null);
                graphic.Show(bounds, encounter, Time.timeAsDouble);
                Assert.That(graphic.MarkerCount, Is.EqualTo(1));
                double expiry = facility.ExpiresAt;
                encounter.AdvanceInstallations(expiry, .01f);
                graphic.Show(bounds, encounter, expiry);
                Assert.That(graphic.MarkerCount, Is.Zero);
                Assert.That(encounter.Installations, Is.Empty);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedEliteTrainingRequiresItsPrerequisiteAndSelfAidContinues()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var roles = new[] { DevelopmentRoleCatalog.MarksmanRoleId, "mortar-specialist", "grenadier" };
                Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile), Is.True);
                yield return null;

                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                Assert.That(DevelopmentRoleCatalog.Roles.Count(role =>
                    SkillCatalog.Resolve(role.Id, GrowthSkill.Q, auxiliary: true) == SkillCatalog.SelfAid), Is.EqualTo(9));
                var marksman = command.SquadMembers[0];
                var actor = marksman.GetComponent<Combatant>();
                float stamina = marksman.Navigation.StaminaCapacity;
                float walk = actor.WalkSpeed;
                command.ToggleAuxiliarySkills();
                selection.SelectSingle(marksman, false);
                marksman.Progression.AwardExperience(3000);
                Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.SameAs(ClassSkills.TrainingBinoculars));
                Assert.That(command.InvestSkill(marksman, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.ActiveDefinition(GrowthSkill.E).TryRank(marksman.Progression, out _), Is.False);
                Assert.That(command.InvestSkill(marksman, GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.StaleRank));
                Assert.That(command.InvestSkill(marksman, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.ActiveDefinition(GrowthSkill.E).TryRank(marksman.Progression, out var binoculars), Is.True);
                Assert.That(binoculars.Duration, Is.EqualTo(5));
                Assert.That(marksman.Navigation.StaminaCapacity, Is.EqualTo(stamina));
                Assert.That(command.InvestSkill(marksman, GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(marksman.Navigation.StaminaCapacity, Is.EqualTo(stamina + 20));
                Assert.That(marksman.Navigation.WalkSpeed, Is.EqualTo(walk + .1f * Map01Layout.MetersPerSecondPerStat).Within(.001));
                marksman.Navigation.RestoreStamina(10);
                float savedStamina = marksman.Navigation.CheckpointStamina;

                for (int i = 1; i < roles.Length; i++)
                {
                    var member = command.SquadMembers[i];
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(450);
                    Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(SkillCatalog.SelfAid));
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                    long sp = member.Progression.SkillPoints;
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.PrerequisiteUnavailable));
                    Assert.That(member.Progression.SkillPoints, Is.EqualTo(sp));
                    Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
                }

                var mortar = command.SquadMembers[1];
                selection.SelectSingle(mortar, false);
                actor = mortar.GetComponent<Combatant>();
                actor.SetExternalVitalModifiers(-60, 0);
                actor.SetExternalVitalModifiers(0, 0);
                double hp = actor.CurrentHealth, mp = actor.Energy;
                input.PressSkill(GrowthSkill.Q, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp + 25));
                Assert.That(actor.Energy, Is.EqualTo(mp - 20));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                marksman = command.SquadMembers[0];
                mortar = command.SquadMembers[1];
                Assert.That(marksman.Navigation.StaminaCapacity, Is.EqualTo(stamina + 20));
                Assert.That(marksman.Navigation.CheckpointStamina, Is.EqualTo(savedStamina).Within(.001));
                Assert.That(marksman.Navigation.WalkSpeed, Is.EqualTo(walk + .1f * Map01Layout.MetersPerSecondPerStat).Within(.001));
                Assert.That(mortar.Progression.CheckSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.PrerequisiteUnavailable));
                Assert.That(mortar.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.02));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedTrainingAppliesScanDurationAndSharedResourceBonusesAfterContinue()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var roles = new[] { DevelopmentRoleCatalog.SupplyScanRoleId, DevelopmentRoleCatalog.ElectronicWarfareRoleId,
                    MatchCoreRules.EnergySpecialistId };
                Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile), Is.True);
                yield return null;
                var selection = command.GetComponent<UnitSelection>();
                var surveyor = command.SquadMembers[0];
                var electronic = command.SquadMembers[1];
                var specialist = command.SquadMembers[2];
                var electronicActor = electronic.GetComponent<Combatant>();
                var specialistActor = specialist.GetComponent<Combatant>();
                double electronicBase = electronicActor.RecoveryRate(GrowthAttribute.Energy);
                double specialistBase = specialistActor.RecoveryRate(GrowthAttribute.Energy);
                double shieldBase = specialistActor.MaximumShield;
                foreach (var member in command.SquadMembers)
                {
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(3000);
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                }
                Assert.That(electronicActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(electronicBase));
                Assert.That(specialistActor.MaximumShield, Is.EqualTo(shieldBase));

                selection.SelectSingle(electronic, false);
                Assert.That(command.InvestSkill(electronic, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(electronicActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(electronicBase + .5));
                Assert.That(electronicActor.TrySpendEnergy(20), Is.True);
                double beforeRecovery = electronicActor.Energy;
                electronicActor.Recover(2);
                Assert.That(electronicActor.Energy, Is.EqualTo(beforeRecovery + 2 * (electronicBase + .5)).Within(.001));

                selection.SelectSingle(specialist, false);
                Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(ClassSkills.EnergyRecoveryTraining));
                for (int rank = 0; rank < 4; rank++)
                {
                    Assert.That(command.InvestSkill(specialist, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(specialistActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(specialistBase + (rank + 1) * .5));
                }
                Assert.That(command.InvestSkill(specialist, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(specialistActor.MaximumShield, Is.EqualTo(shieldBase + 50));

                selection.SelectSingle(surveyor, false);
                Assert.That(command.InvestSkill(surveyor, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(surveyor, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                var window = decoded.entities.supplyScans.Single();
                Assert.That(window.remaining, Is.EqualTo(45).Within(.02));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                var encounter = command.ActiveEncounter;
                surveyor = command.SquadMembers[0];
                electronicActor = command.SquadMembers[1].GetComponent<Combatant>();
                specialistActor = command.SquadMembers[2].GetComponent<Combatant>();

                double now = Time.timeAsDouble;
                Assert.That(encounter.SupplyScanRemaining(surveyor, now + 30), Is.EqualTo(15).Within(.02));
                Assert.That(encounter.SupplyScanRemaining(surveyor, now + 45.01), Is.Zero);
                Assert.That(electronicActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(electronicBase + .5));
                Assert.That(specialistActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(specialistBase + 2));
                Assert.That(specialistActor.MaximumShield, Is.EqualTo(shieldBase + 50));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator SupplyScanAndWorldMarkersShareTheDisplayedSupplySurface()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(new[] { DevelopmentRoleCatalog.SupplyScanRoleId }, 0, new TraitProfile()), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            var unit = command.SquadMembers[0];
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Assert.That(unit.Navigation.Agent.Warp(Map01Probe.CampfirePad), Is.True);
            Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            var item = new ItemInstance(InventoryCatalog.FindPickup("energy"));
            Assert.That(unit.Inventory.TryStore(item), Is.True);
            Assert.That(command.DropInventory(unit, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            var lower = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.Dropped);
            var roof = new GameObject("Upper supply surface") { layer = LayerMask.NameToLayer("Ground") };
            roof.transform.position = lower.Position + Vector3.up * 4.9f;
            roof.AddComponent<BoxCollider>().size = new Vector3(8, .2f, 8);
            JsonUtility.FromJsonOverwrite("{\"floor\":2}", roof.AddComponent<MapFloorSurface>());
            Physics.SyncTransforms();

            var upper = SupplyCrate.CreateBundle(lower.Position + Vector3.up * 5, item.Definition, 1,
                lower.PickupDistance, SupplySource.Dropped);
            ((System.Collections.Generic.IList<SupplyCrate>)encounter.SupplyCrates).Add(upper);
            var input = command.GetComponent<RtsInputController>();
            input.PressSkill(GrowthSkill.E, false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));

            var markers = new System.Collections.Generic.List<Vector3>();
            var floors = encounter.PlacementFloors;
            encounter.ReadSupplyScanMarkers(markers, Time.timeAsDouble);
            Assert.That(markers, Does.Contain(lower.Position));
            Assert.That(markers, Has.No.Member(upper.Position));
            Assert.That(encounter.SupplyVisibility(upper), Is.EqualTo(SupplyMarkerVisibility.Hidden));

            floors.CycleFloor();
            floors.CycleFloor();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(2));
            encounter.ReadSupplyScanMarkers(markers, Time.timeAsDouble);
            Assert.That(markers, Has.No.Member(lower.Position));
            Assert.That(markers, Does.Contain(upper.Position));
            Assert.That(encounter.SupplyVisibility(lower), Is.EqualTo(SupplyMarkerVisibility.Hidden));

            floors.CycleFloor();
            floors.CycleFloor();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
            Assert.That(encounter.TakeTargetedSupply(unit, lower, lower.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(unit.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            encounter.ReadSupplyScanMarkers(markers, Time.timeAsDouble);
            Assert.That(markers, Has.No.Member(lower.Position));
            Assert.That(encounter.SupplyCrates, Does.Contain(upper));
        }

        [UnityTest]
        public IEnumerator IsolatedSupplyScanShowsOnlyTemporaryMinimapItemsAfterContinue()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { DevelopmentRoleCatalog.SupplyScanRoleId }, 0, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);

                var input = command.GetComponent<RtsInputController>();
                var scan = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(scan, Is.SameAs(ClassSkills.SupplyScan));
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
                unit.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 1), Is.EqualTo(InvestmentResult.Applied));

                var item = new ItemInstance(InventoryCatalog.FindPickup("energy"));
                Assert.That(unit.Inventory.TryStore(item), Is.True);
                Assert.That(command.DropInventory(unit, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                var crate = encounter.SupplyCrates.Single(row => row.Source == SupplySource.Dropped);
                var center = unit.transform.position;
                var actor = unit.GetComponent<Combatant>();
                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(mp - 40));
                Assert.That(unit.SkillOrders.Read(scan, Time.timeAsDouble).Seconds, Is.EqualTo(60).Within(.02));
                Assert.That(encounter.SupplyScanRemaining(unit, Time.timeAsDouble), Is.EqualTo(30).Within(.02));

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                var window = decoded.entities.supplyScans.Single();
                Assert.That(window.point, Is.EqualTo(center));
                Assert.That(window.radius, Is.EqualTo(150));
                Assert.That(window.remaining, Is.EqualTo(30).Within(.02));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                yield return null;
                encounter = command.ActiveEncounter;
                unit = command.SquadMembers[0];
                var restored = encounter.SupplyCrates.Single(row => row.EntityId == crate.EntityId);
                double now = Time.timeAsDouble;
                Assert.That(unit.GetComponent<Combatant>().Energy, Is.EqualTo(mp - 40).Within(.01));
                Assert.That(unit.SkillOrders.Read(scan, now).Seconds, Is.EqualTo(60).Within(.02));
                var markers = new System.Collections.Generic.List<Vector3>();
                encounter.ReadSupplyScanMarkers(markers, now);
                Assert.That(markers, Does.Contain(restored.Position));
                Assert.That(markers.All(point => Vector2.Distance(MapRoute.Flat(point), MapRoute.Flat(center)) <= 150), Is.True);
                var map = Object.FindFirstObjectByType<SupplyScanMapGraphic>();
                Assert.That(map, Is.Not.Null);
                Assert.That(map.MarkerCount, Is.EqualTo(markers.Count));
                Assert.That(map.raycastTarget, Is.False);

                Time.timeScale = 1;
                Assert.That(encounter.TakeTargetedSupply(unit, restored, restored.Revision), Is.EqualTo(SupplyActionResult.Collected));
                map.Show(command.MinimapLayout.Bounds, encounter, now);
                Assert.That(map.MarkerCount, Is.EqualTo(markers.Count - 1));
                map.Show(command.MinimapLayout.Bounds, encounter, now + window.remaining);
                Assert.That(map.MarkerCount, Is.Zero);
                Assert.That(unit.SkillOrders.Read(scan, now + window.remaining).Seconds, Is.EqualTo(30).Within(.03));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedLogisticsDeliversReservedConsumablesAfterContinue()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { DevelopmentRoleCatalog.LogisticsRoleId }, 0, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var actor = unit.GetComponent<Combatant>();
                var point = Map01Probe.CampfirePad;
                Assert.That(unit.Navigation.TrySpawnPosition(point, 2, out var origin), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
                unit.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(unit, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(unit, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(unit, GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));

                var basic = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(basic, Is.SameAs(ClassSkills.LogisticsBasicSupply));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Gust, 4), Is.True);
                Assert.That(Map01Probe.TryFindSupplyFixtureYaw(encounter, point, out float yaw), Is.True);
                double energy = actor.Energy;
                Assert.That(command.UseSkill(unit, basic, new SkillTarget(point + Vector3.right * 500, yaw: yaw), false),
                    Is.EqualTo(SkillResult.InvalidTarget));
                var request = new SkillTarget(point, yaw: yaw);
                Assert.That(command.UseSkill(unit, basic, request, false), Is.EqualTo(SkillResult.Preparing));
                Assert.That(unit.SkillOrders.Cancel(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(command.UseSkill(unit, basic, request, false), Is.EqualTo(SkillResult.Preparing));
                Assert.That(unit.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var landing, out var remaining), Is.True);
                Assert.That(Vector3.Distance(point, landing), Is.EqualTo(60).Within(.8));
                Assert.That(remaining, Is.EqualTo(5).Within(.02));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                var bundles = decoded.squad.members[0].DeferredOrders.Single().supplyBundles;
                Assert.That(bundles, Has.Length.EqualTo(3));
                int reserveLimit = unit.Inventory.ReserveLimit;
                Assert.That(reserveLimit, Is.EqualTo(UnitInventory.StandardReserveLimit + 10));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                yield return null;
                encounter = command.ActiveEncounter;
                unit = command.SquadMembers[0];
                actor = unit.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(unit.Inventory.ReserveLimit, Is.EqualTo(reserveLimit));
                double now = Time.timeAsDouble;
                Assert.That(encounter.Weather.Active.Kind, Is.EqualTo(WeatherKind.Clear));
                Assert.That(unit.SkillOrders.TrySupplyPreview(now, out var restored, out remaining), Is.True);
                Assert.That(restored, Is.EqualTo(landing));
                unit.SkillOrders.Advance(now + remaining - .01);
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(energy).Within(.01));
                unit.SkillOrders.Advance(now + remaining + .01);
                unit.SkillOrders.Advance(now + remaining + .02);
                var delivered = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(delivered, Has.Length.EqualTo(3));
                Assert.That(delivered.Select(crate => (crate.MarkerItem.Definition.Id, crate.ItemCount)),
                    Is.EqualTo(bundles.Select(bundle => (bundle.id, bundle.quantity))));
                Assert.That(delivered.All(crate => Vector3.Distance(crate.Position, landing) < .1), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy - 60).Within(.01));
                Assert.That(unit.SkillOrders.Read(basic, now + remaining + .02).Seconds, Is.EqualTo(153).Within(.02));

                var special = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(special, Is.SameAs(ClassSkills.LogisticsSpecialSupply));
                double specialEnergy = actor.Energy;
                Time.timeScale = 1;
                Assert.That(command.UseSkill(unit, special, request, false), Is.EqualTo(SkillResult.Preparing));
                Assert.That(unit.SkillOrders.TrySupplyPreview(now, out _, out remaining), Is.True);
                unit.SkillOrders.Advance(now + remaining + .01);
                var specialCrates = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport)
                    .Skip(delivered.Length).ToArray();
                Assert.That(specialCrates, Has.Length.EqualTo(2));
                Assert.That(specialCrates.All(crate => FarmPolicy.ApprovedSpecialSupplies.Any(
                    entry => entry.id == crate.MarkerItem.Definition.Id && entry.quantity == crate.ItemCount)), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(specialEnergy - 70).Within(.01));
                Assert.That(unit.SkillOrders.Read(special, now + remaining + .02).Seconds, Is.EqualTo(136).Within(.02));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator MutationShieldTogglesAndRestoresWithOrdinaryEnvironmentHealthLoss()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { MatchCoreRules.BioEnhancedOperativeId }, 0, profile), Is.True);
                yield return null;
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var actor = unit.GetComponent<Combatant>();
                var skill = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(skill, Is.SameAs(ClassSkills.BioProtection));
                Assert.That(command.UseSkill(unit, skill, default, false), Is.EqualTo(SkillResult.Locked));
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));

                double initialMp = actor.Energy;
                float walk = actor.WalkSpeed;
                Assert.That(command.UseSkill(unit, skill, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.BioProtectionActive, Is.True);
                Assert.That(actor.Energy, Is.EqualTo(initialMp));
                Assert.That(unit.Navigation.WalkSpeed, Is.EqualTo(walk * .5f).Within(.001f));

                double hp = actor.CurrentHealth, shield = actor.Shield;
                Assert.That(shield, Is.GreaterThan(0));
                var received = actor.ReceiveFixedAreaDamage(shield + 60);
                Assert.That(received.ShieldLoss, Is.EqualTo(shield));
                Assert.That(received.HealthLoss, Is.EqualTo(30d));
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp - 30));
                actor.ReceiveDirectHealthDamage(10);
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp - 40));
                actor.Recover(2);
                Assert.That(actor.Energy, Is.EqualTo(initialMp - 2).Within(.001d));

                Assert.That(command.UseSkill(unit, skill, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.BioProtectionActive, Is.False);
                Assert.That(unit.Navigation.WalkSpeed, Is.EqualTo(walk).Within(.001f));
                Assert.That(command.UseSkill(unit, skill, default, false), Is.EqualTo(SkillResult.Applied));
                double savedMp = actor.Energy;
                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                Assert.That(decoded.squad.members[0].bioProtection, Is.True);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                unit = command.SquadMembers[0];
                actor = unit.GetComponent<Combatant>();
                Assert.That(actor.BioProtectionActive, Is.True);
                Assert.That(actor.Energy, Is.EqualTo(savedMp).Within(.001d));
                Assert.That(unit.Navigation.WalkSpeed, Is.EqualTo(walk * .5f).Within(.001f));
                hp = actor.CurrentHealth;
                double overflow = hp + 20;
                received = actor.ReceiveFixedAreaDamage(actor.Shield + overflow);
                Assert.That(received.HealthLoss, Is.EqualTo(overflow * .5d).Within(.001d));
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp - overflow * .5d).Within(.001d));

                Assert.That(actor.TrySpendEnergy(actor.Energy - .5), Is.True);
                actor.Recover(1);
                Assert.That(actor.BioProtectionActive, Is.False);
                Assert.That(actor.Energy, Is.EqualTo(.25d).Within(.001d));
                Assert.That(unit.Navigation.WalkSpeed, Is.EqualTo(walk).Within(.001f));
                Assert.That(actor.TrySpendEnergy(actor.Energy), Is.True);
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Energy));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedVitalSkillsUseMapInputsAndRestoreSupportEffects()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var roles = new[] { MatchCoreRules.PyroSpecialistId, MatchCoreRules.BioEnhancedOperativeId };
                Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile), Is.True);
                yield return null;
                var pyro = command.SquadMembers[0];
                var bio = command.SquadMembers[1];
                var pyroActor = pyro.GetComponent<Combatant>();
                var bioActor = bio.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(pyro, false);
                var shield = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(shield, Is.SameAs(ClassSkills.PlasmaProtection));
                Assert.That(command.UseSkill(pyro, shield, default, false), Is.EqualTo(SkillResult.Locked));
                pyro.Progression.AwardExperience(100);
                Assert.That(command.InvestSkill(pyro, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(pyro, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));

                double pyroMp = pyroActor.Energy;
                float walk = pyroActor.WalkSpeed;
                Assert.That(command.UseSkill(pyro, shield, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(pyroActor.Energy, Is.EqualTo(pyroMp - 90));
                Assert.That(pyroActor.TemporaryShield, Is.EqualTo(500));
                Assert.That(command.UseSkill(pyro, command.ActiveDefinition(GrowthSkill.E), default, false),
                    Is.EqualTo(SkillResult.Applied));
                Assert.That(pyroActor.WalkSpeed, Is.EqualTo(walk + .5f).Within(.001f));
                Assert.That(pyroActor.Energy, Is.EqualTo(pyroMp - 170));

                selection.SelectSingle(bio, false);
                bio.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(bio, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(bio, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                var recovery = command.ActiveDefinition(GrowthSkill.W);
                double bioMp = bioActor.Energy;
                Assert.That(command.UseSkill(bio, recovery, default, false), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(bioActor.Energy, Is.EqualTo(bioMp));
                bioActor.SetExternalVitalModifiers(-300, 0);
                bioActor.SetExternalVitalModifiers(0, 0);
                double hp = bioActor.CurrentHealth;
                Assert.That(command.UseSkill(bio, recovery, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(bioActor.Energy, Is.EqualTo(bioMp - 70));
                Assert.That(bioActor.CurrentHealth, Is.EqualTo(hp));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                Assert.That(saved.squad.members[1].bioRecoveryRate, Is.EqualTo(80));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                pyro = command.SquadMembers[0];
                bio = command.SquadMembers[1];
                pyroActor = pyro.GetComponent<Combatant>();
                bioActor = bio.GetComponent<Combatant>();
                Assert.That(pyroActor.TemporaryShield, Is.EqualTo(500));
                Assert.That(pyroActor.WalkSpeed, Is.EqualTo(walk + .5f).Within(.001f));
                double now = Time.timeAsDouble;
                Assert.That(pyro.SkillOrders.Read(shield, now).Status, Is.EqualTo(SkillResult.Cooldown));
                Assert.That(bio.SkillOrders.Read(recovery, now).Status, Is.EqualTo(SkillResult.Cooldown));
                bioActor.Recover(1, now + 1);
                Assert.That(bioActor.CurrentHealth, Is.EqualTo(hp + 80.5d).Within(.001d));
                pyroActor.AdvanceRecoveryFrame(now + 8.01, 0);
                pyroActor.AdvanceClassSkills(now + 8.01, 0);
                Assert.That(pyroActor.TemporaryShield, Is.Zero);
                Assert.That(pyroActor.WalkSpeed, Is.EqualTo(walk).Within(.001f));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator PartialInitialSupplyBundleSurvivesContinueAndFreshDeploymentsUseNewIds()
        {
            var profile = new TraitProfile();
            var reward = ApprovedCommonTraits.Find(CommonTrait.InitialSupplies);
            const int treatmentQuantity = 2;
            float approvedQuantity = reward.values[treatmentQuantity];
            float previousScale = Time.timeScale;
            try
            {
                // Exercise partial pickup by changing only the in-memory fixture's ordinary recovery quantity.
                reward.values[treatmentQuantity] = 2;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(DeployFixture(command), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var recipient = command.SquadMembers[0];
                var actor = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum).Within(.001));
                Assert.That(actor.Energy, Is.EqualTo(actor.MaximumEnergy).Within(.001));

                var drops = InitialDrops(encounter);
                Assert.That(drops, Has.Length.EqualTo(6));
                var firstCrateIds = drops.Select(crate => crate.EntityId).ToArray();
                var firstReserveIds = recipient.Inventory.ItemsAt(UnitInventory.ReserveSlot).Select(item => item.InstanceId).ToArray();
                Assert.That(firstReserveIds, Has.Length.EqualTo(8));
                var treatment = drops.Single(crate => crate.MarkerItem.Definition.Id == "treatment");
                var definition = treatment.MarkerItem.Definition;
                for (int i = 0; i < recipient.Inventory.Capacity * definition.StackLimit - 1; i++)
                    Assert.That(recipient.Inventory.TryStore(new ItemInstance(definition)), Is.True);
                var collected = treatment.MarkerItem.InstanceId;
                Assert.That(encounter.TakeTargetedSupply(recipient, treatment, treatment.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(treatment.ItemCount, Is.EqualTo(1));
                Guid remaining = treatment.MarkerItem.InstanceId;
                Guid crateId = treatment.EntityId;
                actor.ApplyWeatherExposure(21, 32);
                double health = actor.CurrentHealth, energy = actor.Energy;

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                recipient = command.SquadMembers[0];
                actor = command.SquadMembers[1].GetComponent<Combatant>();
                var restored = InitialDrops(command.ActiveEncounter);
                Assert.That(restored.Select(crate => crate.EntityId), Is.EquivalentTo(firstCrateIds));
                treatment = restored.Single(crate => crate.EntityId == crateId);
                Assert.That(treatment.ItemCount, Is.EqualTo(1));
                Assert.That(treatment.MarkerItem.InstanceId, Is.EqualTo(remaining));
                var owned = Enumerable.Range(0, recipient.Inventory.Capacity)
                    .SelectMany(slot => recipient.Inventory.ItemsAt(slot)).Single(item => item.InstanceId == collected);
                Assert.That(owned.Owner, Is.SameAs(recipient.Inventory));
                Assert.That(recipient.Inventory.ItemsAt(UnitInventory.ReserveSlot).Select(item => item.InstanceId), Is.EqualTo(firstReserveIds));
                Assert.That(actor.CurrentHealth, Is.EqualTo(health).Within(.001));
                Assert.That(actor.Energy, Is.EqualTo(energy).Within(.001));

                reward.values[treatmentQuantity] = approvedQuantity;
                Time.timeScale = 1;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(DeployFixture(command), Is.True);
                var fresh = InitialDrops(command.ActiveEncounter);
                Assert.That(fresh, Has.Length.EqualTo(6));
                Assert.That(fresh.All(crate => crate.ItemCount == 1), Is.True);
                Assert.That(fresh.Select(crate => crate.EntityId).Intersect(firstCrateIds), Is.Empty);
                var newReserve = command.SquadMembers[0].Inventory.ItemsAt(UnitInventory.ReserveSlot).Select(item => item.InstanceId).ToArray();
                Assert.That(newReserve, Has.Length.EqualTo(8));
                Assert.That(newReserve.Intersect(firstReserveIds), Is.Empty);
            }
            finally
            {
                reward.values[treatmentQuantity] = approvedQuantity;
                Time.timeScale = previousScale;
            }

            bool DeployFixture(UnitCommand command) => command.DeployIsolatedRoleRoster(
                new[] { ClassSkills.Rifleman, ClassSkills.Rifleman }, 0, profile,
                new[] { (CommonTrait.InitialSupplies, CommonTrait.None), (CommonTrait.Physical, CommonTrait.EnergyCirculation) });

            static SupplyCrate[] InitialDrops(Encounter encounter) =>
                encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.InitialSuppliesQa).ToArray();
        }

        [UnityTest]
        public IEnumerator IsolatedInitialSuppliesAndSupportCooldownContinueWithoutReissue()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman, ClassSkills.Rifleman }, 0, profile,
                    new[] { (CommonTrait.InitialSupplies, CommonTrait.CoolJudgment), (CommonTrait.None, CommonTrait.None) }), Is.True);
                yield return null;
                var recipient = command.SquadMembers[0];
                var actor = recipient.GetComponent<Combatant>();
                var encounter = command.ActiveEncounter;
                var crates = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.InitialSuppliesQa).ToArray();
                Assert.That(crates.Select(crate => crate.MarkerItem.Definition.Id), Is.EquivalentTo(
                    new[] { "ammo.box", "treatment", "infection-cure", "flare", "energy", "barricade" }));
                Assert.That(crates.All(crate => crate.Position == recipient.transform.position && crate.ItemCount == 1), Is.True);
                Assert.That(crates.Single(crate => crate.MarkerItem.Definition.Id == "ammo.box").MarkerItem.BoxCount, Is.EqualTo(15));
                Assert.That(recipient.Inventory.ItemsAt(0), Is.Empty);

                var energyCrate = crates.Single(crate => crate.MarkerItem.Definition.Id == "energy");
                var itemId = energyCrate.MarkerItem.InstanceId;
                Assert.That(encounter.TakeTargetedSupply(recipient, energyCrate, energyCrate.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(itemId));
                command.GetComponent<UnitSelection>().SelectSingle(recipient, false);
                Assert.That(recipient.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                var skill = SkillCatalog.SelfAid;
                double previousEnergy = actor.Energy;
                Assert.That(command.UseSkill(recipient, skill, default, false), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(actor.Energy, Is.EqualTo(previousEnergy));
                Assert.That(actor.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
                Assert.That(command.UseSkill(recipient, skill, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(previousEnergy - 20));
                double cooldown = recipient.SkillOrders.Read(skill, Time.timeAsDouble).Seconds;
                Assert.That(cooldown, Is.EqualTo(27).Within(.001));

                Time.timeScale = 0;
                yield return null;
                Assert.That(recipient.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(cooldown));
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                var expectedGroundIds = crates.Where(crate => crate != energyCrate).Select(crate => crate.EntityId).ToArray();
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                recipient = command.SquadMembers[0];
                Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(itemId));
                Assert.That(recipient.Inventory.At(0).Owner, Is.SameAs(recipient.Inventory));
                Assert.That(command.ActiveEncounter.SupplyCrates.Where(crate => crate.Source == SupplySource.InitialSuppliesQa)
                    .Select(crate => crate.EntityId), Is.EquivalentTo(expectedGroundIds));
                Assert.That(recipient.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(cooldown).Within(.001));
                Assert.That(recipient.GetComponent<Combatant>().Energy, Is.EqualTo(previousEnergy - 20));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator RefillingLockerInterruptsMapRecoveryAcrossContinue()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman, DevelopmentRoleCatalog.LogisticsRoleId }, 0, profile), Is.True);
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var owner = command.SquadMembers[0];
                var ally = command.SquadMembers[1];
                var actor = owner.GetComponent<Combatant>();
                var helper = ally.GetComponent<Combatant>();
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, pad, Vector3.back), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(ally, pad, Vector3.forward), Is.True);
                var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
                var energy = new ItemInstance(EquipmentContent.Find("energy"));
                Assert.That(owner.Inventory.TryStore(lockerItem), Is.True);
                Assert.That(ally.Inventory.TryStore(energy), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                Assert.That(command.PlaceInventoryFlare(owner, 0, lockerItem, pad), Is.EqualTo(SupplyActionResult.Installing));
                double now = Time.timeAsDouble;
                encounter.AdvanceInstallations(now + 3.1, .01f);
                var locker = encounter.Installations.Single();
                var lockerId = locker.EntityId;
                Assert.That(encounter.BeginRecovery(actor, locker, now), Is.True);

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var emptyLocker, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(emptyLocker.installationOrders.Single().reference, Is.EqualTo(lockerId.ToString("N")));
                Assert.That(encounter.TransferInstallationStorage(helper, locker, true, 0), Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var fullLocker, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(fullLocker.installationOrders, Is.Empty, "Saving before the next tick must omit the invalid recovery.");

                encounter.AdvanceInstallations(now + .1, .01f);
                Assert.That(encounter.SupportInstallationProgress(actor, now + .1), Is.Null);
                Assert.That(locker.Storage.At(0), Is.SameAs(energy));

                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(fullLocker));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[0];
                ally = command.SquadMembers[1];
                actor = owner.GetComponent<Combatant>();
                helper = ally.GetComponent<Combatant>();
                locker = encounter.Installations.Single();
                Assert.That(locker.EntityId, Is.EqualTo(lockerId));
                Assert.That(locker.Item.InstanceId, Is.EqualTo(lockerItem.InstanceId));
                Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(energy.InstanceId));
                Assert.That(locker.Storage.At(0).Owner, Is.SameAs(locker.Storage));
                Assert.That(encounter.SupportInstallationProgress(actor, Time.timeAsDouble), Is.Null);

                Assert.That(encounter.TransferInstallationStorage(helper, locker, false, 0), Is.True);
                Assert.That(ally.Inventory.At(0).InstanceId, Is.EqualTo(energy.InstanceId));
                now = Time.timeAsDouble;
                Assert.That(encounter.BeginRecovery(actor, locker, now), Is.True);
                encounter.AdvanceInstallations(now + FacilityRetrievalPolicy.Default.preparationSeconds + .01, .01f);
                Assert.That(encounter.Installations, Is.Empty);
                Assert.That(owner.Inventory.ItemsAt(0).Select(item => item.InstanceId), Is.EqualTo(new[] { lockerItem.InstanceId }));
                Assert.That(owner.Inventory.At(0).Owner, Is.SameAs(owner.Inventory));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedSupplyAndResourceTraitsRestoreTheirOwnersAndCaps()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var loadouts = new[]
                {
                    (CommonTrait.SupplyManagement, CommonTrait.Physical),
                    (CommonTrait.EnergyCirculation, CommonTrait.SteelHeart),
                    (CommonTrait.LongMarch, CommonTrait.Vaccine),
                    (CommonTrait.None, CommonTrait.None)
                };
                Assert.That(command.DeployIsolatedRoleRoster(Enumerable.Repeat(ClassSkills.Rifleman, 4).ToArray(),
                    0, profile, loadouts), Is.True);
                yield return null;
                Assert.That(command.AcceptsWorldInput, Is.True);
                var encounter = command.ActiveEncounter;
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
                var squad = command.SquadMembers;
                var bearer = squad[0];
                var ordinary = squad[3];
                Place(bearer, new Vector3(-1050, 0, -1200));
                Place(ordinary, new Vector3(-1053, 0, -1200));
                var selection = command.GetComponent<UnitSelection>();

                var energy = InventoryCatalog.FindPickup("energy");
                var flare = InventoryCatalog.FindPickup("flare");
                var barricade = InventoryCatalog.FindPickup("barricade");
                var box = InventoryCatalog.FindPickup("ammo.box");
                Assert.That(bearer.Inventory.GeneralStackLimit(energy), Is.EqualTo(energy.StackLimit + 1));
                Assert.That(bearer.Inventory.GeneralStackLimit(flare), Is.EqualTo(flare.StackLimit + 1));
                Assert.That(bearer.Inventory.GeneralStackLimit(barricade), Is.EqualTo(barricade.StackLimit));
                Assert.That(bearer.Inventory.GeneralStackLimit(box), Is.EqualTo(box.StackLimit));

                var doses = Enumerable.Range(0, energy.StackLimit + 1).Select(_ => new ItemInstance(energy)).ToArray();
                foreach (var dose in doses) Assert.That(bearer.Inventory.TryStore(dose), Is.True);
                selection.SelectSingle(bearer, false);
                Assert.That(command.TransferInventory(bearer, ordinary, 0, doses.Length), Is.EqualTo(SupplyActionResult.ItemsTransferred));
                Assert.That(ordinary.Inventory.Quantity(0), Is.EqualTo(energy.StackLimit));
                Assert.That(ordinary.Inventory.Quantity(1), Is.EqualTo(1));
                selection.SelectSingle(ordinary, false);
                Assert.That(command.TransferInventory(ordinary, bearer, 0, energy.StackLimit), Is.EqualTo(SupplyActionResult.ItemsTransferred));
                Assert.That(command.DropInventory(ordinary, 1, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                var crate = encounter.SupplyCrates.Single(row => row.Source == SupplySource.Dropped);
                Assert.That(encounter.TakeTargetedSupply(bearer, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
                var storage = UnitInventory.CreateStorage();
                Assert.That(bearer.Inventory.TransferStorageItem(storage, 0), Is.True);
                Assert.That(storage.At(0).Owner, Is.SameAs(storage));
                Assert.That(storage.TransferStorageItem(bearer.Inventory, 0), Is.True);
                var ids = doses.Select(item => item.InstanceId).ToArray();
                Assert.That(bearer.Inventory.ItemsAt(0).Select(item => item.InstanceId), Is.EquivalentTo(ids));

                Time.timeScale = 0;
                var control = ordinary.GetComponent<Combatant>();
                var physical = bearer.GetComponent<Combatant>();
                var resources = squad[1].GetComponent<Combatant>();
                var runner = squad[2].GetComponent<Combatant>();
                Assert.That(physical.Maximum - control.Maximum, Is.EqualTo(50));
                Assert.That(physical.WalkSpeed - control.WalkSpeed, Is.EqualTo(.75).Within(.001));
                Assert.That(resources.Maximum - control.Maximum, Is.EqualTo(30));
                Assert.That(resources.MaximumShield - control.MaximumShield, Is.EqualTo(30));
                Assert.That(resources.MaximumEnergy - control.MaximumEnergy, Is.EqualTo(100));
                Assert.That(resources.RecoveryRate(GrowthAttribute.Energy) - control.RecoveryRate(GrowthAttribute.Energy),
                    Is.EqualTo(.5).Within(.001));
                Assert.That(resources.RecoveryRate(GrowthAttribute.Health) - control.RecoveryRate(GrowthAttribute.Health),
                    Is.EqualTo(.5).Within(.001));
                Assert.That(resources.TrySpendEnergy(20), Is.True);
                double savedEnergy = resources.Energy;
                var runnerNav = squad[2].Navigation;
                var ordinaryNav = ordinary.Navigation;
                Assert.That(runnerNav.StaminaCapacity - ordinaryNav.StaminaCapacity, Is.EqualTo(30));
                runnerNav.RestoreMovementState(new SquadMemberCheckpoint { stamina = 20 }, 0);
                ordinaryNav.RestoreMovementState(new SquadMemberCheckpoint { stamina = 20 }, 0);
                runnerNav.RecoverStamina(2);
                ordinaryNav.RecoverStamina(2);
                Assert.That(runnerNav.CheckpointStamina - ordinaryNav.CheckpointStamina, Is.EqualTo(1).Within(.001));
                Assert.That(runner.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.False);
                Assert.That(runner.TryApplyInjury(Injury.AdvancedInfection, Time.timeAsDouble), Is.False);
                Assert.That(control.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.True);

                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                squad = command.SquadMembers;
                var restoredInventory = squad[0].Inventory;
                Assert.That(restoredInventory.GeneralStackLimit(energy), Is.EqualTo(energy.StackLimit + 1));
                Assert.That(restoredInventory.ItemsAt(0).Select(item => item.InstanceId), Is.EquivalentTo(ids));
                Assert.That(restoredInventory.ItemsAt(0).All(item => item.Owner == restoredInventory), Is.True);
                Assert.That(squad[1].GetComponent<Combatant>().Energy, Is.EqualTo(savedEnergy));
                Assert.That(squad[2].Navigation.StaminaCapacity, Is.EqualTo(saved.squad.members[2].staminaCapacity));
                Assert.That(squad[2].GetComponent<Combatant>().TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.False);
            }
            finally
            {
                Time.timeScale = previousScale;
            }

            static void Place(SquadUnit unit, Vector3 point)
            {
                Assert.That(unit.Navigation.TrySpawnPosition(point, 1, out var snapped), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(snapped), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator EnvironmentTraitsFollowTheMemberInMapExplorationAndResume()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman, ClassSkills.Rifleman }, 0,
                    profile, new[] { (CommonTrait.NightOwl, CommonTrait.WeatherAdaptation), (CommonTrait.None, CommonTrait.None) }), Is.True);
                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                var bearer = command.SquadMembers[0].GetComponent<Combatant>();
                var other = command.SquadMembers[1].GetComponent<Combatant>();
                var anchor = new Vector3(-1050, 0, -1200);
                var bearerNav = command.SquadMembers[0].Navigation;
                var otherNav = command.SquadMembers[1].Navigation;
                Assert.That(bearerNav.TrySpawnPosition(anchor, 1, out var bearerPoint), Is.True);
                Assert.That(otherNav.TrySpawnPosition(anchor + Vector3.left * 3, 1, out var otherPoint), Is.True);
                Assert.That(bearerNav.Agent.Warp(bearerPoint), Is.True);
                Assert.That(otherNav.Agent.Warp(otherPoint), Is.True);

                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
                float clearSpeed = bearer.WalkSpeed;
                Assert.That(bearer.SightRange(200), Is.EqualTo(other.SightRange(200)));
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, true, WeatherKind.Snow), Is.True);
                Assert.That(encounter.WorldTime.TryRestore(WorldTimeState.At(0, permanentNight: true)), Is.True);
                var windCycle = new WindCycle(encounter.DiagnosticSeed);
                int windyInterval = Enumerable.Range(1, 16).First(i =>
                    windCycle.At(i * WindCycle.IntervalSeconds).HeadwindWalkPenalty > 0);
                encounter.Evacuation.Advance(windyInterval * WindCycle.IntervalSeconds - encounter.Evacuation.Elapsed);
                var wind = encounter.Wind.Value;
                Assert.That(encounter.Weather.Movement, Is.LessThan(0));
                Assert.That(bearer.WalkSpeed, Is.EqualTo(clearSpeed).Within(.001));
                Assert.That(bearer.WalkSpeedIntoWind(bearer.WalkSpeed, wind.IncomingDirection),
                    Is.EqualTo(clearSpeed).Within(.001));
                Assert.That(other.WalkSpeedIntoWind(other.WalkSpeed, wind.IncomingDirection), Is.LessThan(other.WalkSpeed));
                Assert.That(bearer.SightRange(100, nightExploration: true) - other.SightRange(100, nightExploration: true),
                    Is.EqualTo(100).Within(.001));
                Assert.That(bearer.SightRange(100), Is.EqualTo(other.SightRange(100)));

                var bounds = encounter.ExplorationShadeBounds;
                var shade = encounter.ReadExplorationShade();
                int size = shade.width;
                float reachWithoutTrait = other.SightRange(100 + encounter.Weather.Sight, nightExploration: true);
                float reachWithTrait = bearer.SightRange(100 + encounter.Weather.Sight, nightExploration: true);
                int index = Enumerable.Range(0, size * size).First(i =>
                {
                    var candidate = Encounter.GroundExplorationSamplePoint(bounds, size, i % size, i / size);
                    return Vector3.Distance(candidate, other.transform.position) > reachWithoutTrait + 1 &&
                        Vector3.Distance(candidate, bearer.transform.position) < reachWithTrait &&
                        encounter.CanExploreMapPoint(candidate);
                });
                Assert.That(shade.GetPixel(index % size, index / size).a, Is.Zero);
                double windTime = encounter.Evacuation.Elapsed;
                yield return null;
                Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(windTime));
                Assert.That(encounter.CaptureCheckpoint(out var captured, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(captured));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeDiagnostic(saved, profile), Is.EqualTo(CheckpointStatus.Unavailable));
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                bearer = command.SquadMembers[0].GetComponent<Combatant>();
                other = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(encounter.Wind.Value.Matches(wind), Is.True);
                Assert.That(bearer.WalkSpeedIntoWind(bearer.WalkSpeed, wind.IncomingDirection),
                    Is.EqualTo(clearSpeed).Within(.001));
                Assert.That(other.RunTraits.NightExplorationSight, Is.Zero);
                var restoredShade = encounter.ReadExplorationShade();
                Assert.That(restoredShade.GetPixel(index % size, index / size).a, Is.Zero);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator Map01FieldMedicKeepsSavedHealingAndDefaultsForOlderTraitRows()
        {
            var fieldMedic = ApprovedCommonTraits.Find(CommonTrait.FieldMedic);
            var originalValues = fieldMedic.values;
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                fieldMedic.values = new[] { 25f, 65f, 20f, 30f };
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var loadouts = new[]
                {
                    (CommonTrait.FieldMedic, CommonTrait.SteelHeart),
                    (CommonTrait.FieldMedic, CommonTrait.SteelHeart)
                };
                Assert.That(command.DeployIsolatedRoleRoster(
                    new[] { "mortar-specialist", "mortar-specialist" }, 0, profile, loadouts), Is.True);
                yield return null;
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                command.ToggleAuxiliarySkills();
                unit.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                var legacy = decoded.squad.members[1].traits;
                legacy.passiveValues = legacy.passiveValues
                    .Where(row => row.id != CommonTraits.Id(CommonTrait.FieldMedic)).ToArray();

                fieldMedic.values = new[] { 25f, 80f, 20f, 30f };
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                Time.timeScale = 1;
                unit = command.SquadMembers[0];
                var actor = unit.GetComponent<Combatant>();
                var legacyActor = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(legacyActor.SelfAidHealingOverride, Is.EqualTo(50));
                Assert.That(legacyActor.RunTraits.HealthCapacityBonus, Is.EqualTo(30));
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                command.ToggleAuxiliarySkills();
                Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(SkillCatalog.SelfAid));

                actor.SetExternalVitalModifiers(-100, 0);
                actor.SetExternalVitalModifiers(0, 0);
                yield return new WaitForSecondsRealtime(.15f);
                var q = GameObject.Find("Skill Q");
                q.GetComponent<UnityEngine.EventSystems.EventTrigger>().triggers
                    .Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter).callback.Invoke(null);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<UnityEngine.UI.Text>().text,
                    Does.Contain(UiText.Get("FieldMedicSelfAidTooltip", UiText.Get(SkillCatalog.SelfAid.LabelKey), 65, 20, 30)));
                double beforeHealth = actor.CurrentHealth;
                q.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Assert.That(command.GetComponent<RtsInputController>().SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.CurrentHealth, Is.EqualTo(beforeHealth + 65));
            }
            finally
            {
                fieldMedic.values = originalValues;
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedFieldMedicAndAirborneLoadoutContinuesWithLiveSupportHud()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var loadouts = new[] { (CommonTrait.FieldMedic, CommonTrait.AirborneTraining) };
                Assert.That(command.DeployIsolatedRoleRoster(new[] { "mortar-specialist" }, 0, profile, loadouts), Is.True);
                yield return null;

                var unit = command.SquadMembers[0];
                var actor = unit.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                command.ToggleAuxiliarySkills();
                unit.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(SkillCatalog.SelfAid));
                Assert.That(actor.TryApplyInjury(Injury.LegFracture, Time.timeAsDouble), Is.True);

                yield return new WaitForSecondsRealtime(.15f);
                var q = GameObject.Find("Skill Q");
                Assert.That(q, Is.Not.Null);
                var tooltipEvents = q.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                tooltipEvents.triggers.Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter)
                    .callback.Invoke(null);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum));
                Assert.That(q.GetComponentInChildren<UnityEngine.UI.Text>().text, Does.Not.Contain(UiText.Get("SelfAidNotNeeded")));
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<UnityEngine.UI.Text>().text,
                    Does.Contain(UiText.Get("FieldMedicSelfAidTooltip", UiText.Get(SkillCatalog.SelfAid.LabelKey), 50, 20, 30)));
                GameObject.Find("Command Traits tab").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(.15f);
                string traits = GameObject.Find("Current command traits").GetComponent<UnityEngine.UI.Text>().text;
                Assert.That(traits, Does.Contain(ApprovedCommonTraits.Find(CommonTrait.FieldMedic).Title(UiText.IsKorean)));
                Assert.That(traits, Does.Contain(ApprovedCommonTraits.Find(CommonTrait.AirborneTraining).Title(UiText.IsKorean)));
                GameObject.Find("Command Use tab").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

                actor.SetExternalVitalModifiers(-70, 0);
                actor.SetExternalVitalModifiers(0, 0);
                Assert.That(actor.TryApplyInjury(Injury.Bleeding, Time.timeAsDouble), Is.True);
                Assert.That(actor.TryApplyInjury(Injury.AdvancedInfection, Time.timeAsDouble), Is.True);
                double beforeHealth = actor.CurrentHealth;
                double beforeEnergy = actor.Energy;
                q.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Assert.That(command.GetComponent<RtsInputController>().SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.CurrentHealth, Is.EqualTo(beforeHealth + 50));
                Assert.That(actor.Energy, Is.EqualTo(beforeEnergy - 20));
                Assert.That(actor.HasInjury(Injury.LegFracture), Is.False);
                Assert.That(actor.HasInjury(Injury.Bleeding), Is.False);
                Assert.That(actor.HasInjury(Injury.AdvancedInfection), Is.True);

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                unit = command.SquadMembers[0];
                actor = unit.GetComponent<Combatant>();
                Assert.That(actor.RunTraits.Equipped(CommonTrait.FieldMedic), Is.True);
                Assert.That(unit.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.02));
                Assert.That(actor.HasInjury(Injury.AdvancedInfection), Is.True);
                Assert.That(GeneralJumpLanding.TryPrepare(actor, new GeneralJumpFallRules.FloorConnection(3, 1), out var landing), Is.True);
                beforeHealth = actor.CurrentHealth;
                Assert.That(landing.TryComplete(() => 0), Is.True);
                Assert.That(actor.CurrentHealth, Is.EqualTo(beforeHealth));
                Assert.That(actor.HasInjury(Injury.LegFracture), Is.False);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator FieldMedicUpgradesExistingTrainingSelfAidAndKeepsOtherStatuses()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
                var qualified = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(qualified, 0, CommonTrait.FieldMedic), Is.True);
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                var withoutSkill = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(withoutSkill, 0, CommonTrait.FieldMedic), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);
                foreach (var member in new[] { qualified, withoutSkill })
                {
                    member.Progression.AwardExperience(3000);
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                }

                Assert.That(withoutSkill.UseSkill(GrowthSkill.Training, selfAid: true), Is.EqualTo(SkillResult.Unsupported));
                command.SelectDevelopmentMember(qualified.Member);
                qualified.ApplyDevelopmentFall(80, 100, () => 0);
                Assert.That(qualified.DevelopmentFallInjuryRemaining, Is.GreaterThan(0));
                Assert.That(qualified.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                Assert.That(qualified.TryApplyDevelopmentInjury(Injury.AdvancedInfection), Is.True);
                double hp = qualified.Health;
                double mp = qualified.Energy;

                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);
                Assert.That(qualified.Health, Is.EqualTo(hp + 50));
                Assert.That(qualified.Energy, Is.EqualTo(mp - 20));
                Assert.That(qualified.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(30));
                Assert.That(qualified.DevelopmentFallInjuryRemaining, Is.Zero);
                Assert.That(qualified.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
                Assert.That(qualified.DevelopmentInjuryRemaining(Injury.AdvancedInfection), Is.GreaterThan(0));

                var treatment = InjuryTreatment.FieldMedicSelfAid;
                Assert.That(InjuryRules.Treats(treatment, Injury.ArmFracture), Is.True);
                Assert.That(InjuryRules.Treats(treatment, Injury.Minor), Is.True);
                Assert.That(InjuryRules.Treats(treatment, Injury.AdvancedBleeding), Is.False);
                Assert.That(InjuryRules.Treats(treatment, Injury.Critical), Is.False);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator InitialSuppliesStartOnGroundAndResumeWithoutAnotherDrop()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var recipient = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(recipient, 0, CommonTrait.InitialSupplies), Is.True);
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);
                command.SelectDevelopmentMember(recipient.Member);
                var unit = command.DevelopmentTrainingUnits.Single(candidate => candidate.DeploymentMember == recipient.Member);
                var drops = command.DevelopmentSupplies.Where(crate => crate.Source == SupplySource.InitialSuppliesQa).ToArray();
                Assert.That(drops.Select(crate => crate.MarkerItem.Definition.Id),
                    Is.EquivalentTo(new[] { "ammo.box", "treatment", "infection-cure", "flare", "energy", "barricade" }));
                Assert.That(drops.All(crate => crate.Position == unit.transform.position && crate.ItemCount == 1 &&
                    crate.MarkerItem.Owner == null && recipient.Inventory.Count(crate.MarkerItem.Definition.Id) == 0), Is.True);

                var box = drops.Single(crate => crate.MarkerItem.Definition.Kind == ItemKind.MagazineBox).MarkerItem;
                var boxId = box.InstanceId;
                var contents = box.BoxContents.Select(item => item.InstanceId).ToArray();
                Assert.That(contents.Length, Is.EqualTo(15));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(box.Owner, Is.SameAs(recipient.Inventory));
                var groundIds = command.DevelopmentSupplies.Select(crate => crate.EntityId).ToArray();
                Assert.That(groundIds.Length, Is.EqualTo(5));

                var snapshot = command.CaptureDevelopmentCheckpoint();
                var payload = DevelopmentTrainingStore.Encode(snapshot);
                Assert.That(payload, Is.Not.Null);
                var restored = command.RestoreDevelopmentCheckpoint(DevelopmentTrainingStore.Decode(payload));
                Assert.That(restored, Is.Not.Null);
                Assert.That(command.DevelopmentSupplies.Select(crate => crate.EntityId), Is.EquivalentTo(groundIds));
                var inventory = restored.Selected.Inventory;
                var savedBox = Enumerable.Range(0, inventory.Capacity).Select(inventory.At)
                    .Single(item => item?.InstanceId == boxId);
                Assert.That(savedBox.Owner, Is.SameAs(inventory));
                Assert.That(savedBox.BoxContents.Select(item => item.InstanceId), Is.EqualTo(contents));
                Assert.That(command.CaptureDevelopmentCheckpoint().Supplies.Length, Is.EqualTo(5));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator SharedTraitRulesKeepValidPairsAndRejectInvalidCheckpointLoadouts()
        {
            var profile = new TraitProfile(400);
            Assert.That(profile.TryPurchase(CommonTrait.Escape), Is.True);
            Assert.That(profile.TryPurchase(CommonTrait.SurvivalInstinct), Is.True);
            Assert.That(profile.RecordRoleClear(new TraitClearResult(ClassSkills.Medic, TraitClearDifficulty.Hell, true)), Is.True);
            Assert.That(profile.RecordRoleClear(new TraitClearResult(ClassSkills.Scout, TraitClearDifficulty.Hell, true)), Is.True);

            var medic = new SquadFormation.Member(1, ClassSkills.Medic, "Medic", default);
            Assert.That(medic.TrySetTrait(0, CommonTrait.Escape, profile), Is.True);
            Assert.That(medic.TrySetTrait(1, CommonTrait.SurvivalInstinct, profile), Is.True);
            Assert.That(Restore(CommonTrait.Escape, CommonTrait.SurvivalInstinct), Is.Not.Null);
            Assert.That(medic.TrySetTrait(1, CommonTrait.HealingCharges, profile), Is.True);
            var valid = Restore(CommonTrait.Escape, CommonTrait.HealingCharges);
            Assert.That(valid, Is.Not.Null);
            var resumed = new SquadFormation.Member(1, ClassSkills.Medic, "Medic", default);
            Assert.That(resumed.TryRestoreTraits(valid), Is.True);
            Assert.That(resumed.TraitAt(1), Is.EqualTo(CommonTrait.HealingCharges));
            Assert.That(medic.CanSetTrait(0, CommonTrait.HealingCharges, profile), Is.False);
            Assert.That(medic.CanSetTrait(0, CommonTrait.EfficientRadar, profile), Is.False);
            Assert.That(Restore(CommonTrait.HealingCharges, CommonTrait.EfficientRadar), Is.Null);
            Assert.That(Restore(CommonTrait.Escape, CommonTrait.EfficientRadar), Is.Null);
            Assert.That(Restore(CommonTrait.Escape, CommonTrait.Escape), Is.Null);
            Assert.That(Restore(CommonTrait.HealingCharges, CommonTrait.None).At(1), Is.EqualTo(CommonTrait.None));
            Assert.That(Restore(CommonTrait.None, CommonTrait.None), Is.Not.Null);

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(member, 0, CommonTrait.Escape), Is.True);
                Assert.That(member.CanSetDevelopmentTrait(1, CommonTrait.Escape), Is.False);
                Assert.That(member.CanSetDevelopmentTrait(1, CommonTrait.HealingCharges), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(member, 1, CommonTrait.SurvivalInstinct), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);

                var saved = command.CaptureDevelopmentCheckpoint();
                var row = saved.Members.Single().DevelopmentTraits;
                row.equipped[1] = row.equipped[0];
                Assert.That(command.CanResumeDevelopmentCheckpoint(saved), Is.False);
                Assert.That(command.RestoreDevelopmentCheckpoint(saved), Is.Null);
                Assert.That(member.DevelopmentTraitAt(1), Is.EqualTo(CommonTrait.SurvivalInstinct));

                row.equipped[1] = CommonTraits.Id(CommonTrait.SurvivalInstinct);
                var restored = command.RestoreDevelopmentCheckpoint(saved);
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored.Selected.Member.TraitAt(0), Is.EqualTo(CommonTrait.Escape));
                Assert.That(restored.Selected.DevelopmentTraitAt(1), Is.EqualTo(CommonTrait.SurvivalInstinct));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }

            static TraitRun Restore(CommonTrait first, CommonTrait second) =>
                TraitRun.FromCheckpoint(new TraitRun(first, second).CaptureTraits(0), ClassSkills.Medic, 0);
        }

        [UnityTest]
        public IEnumerator ExplicitTraitsKeepSeparateSlotsAndResourceStateThroughFileResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-traits-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                var rifle = panel.Roster.Selected;
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var other = panel.Roster.Selected;
                Assert.That(other.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.None));
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.Escape), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 1, CommonTrait.Escape), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 2, CommonTrait.SurvivalInstinct), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.QuickHands), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.SurvivalInstinct), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.None), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.Escape), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 1, CommonTrait.SurvivalInstinct), Is.True);
                rifle.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(rifle.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));

                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(rifle.Member);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.None), Is.False);
                var unit = command.DevelopmentTrainingUnits.Single(row => row.DeploymentMember.Id == rifle.Member.Id);
                Assert.That(rifle.StaminaCapacity, Is.EqualTo(other.StaminaCapacity + 20));
                unit.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = 10 }, 0);
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.Stamina, Is.EqualTo(10));
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.Stamina, Is.EqualTo(rifle.StaminaCapacity));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.Escape), Is.EqualTo(120));

                Assert.That(command.ApplyDevelopmentInjury(Injury.Infection), Is.False);
                Assert.That(rifle.DevelopmentInjuryRemaining(Injury.Infection), Is.Zero);
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.EqualTo(90));
                Assert.That(other.TryApplyDevelopmentInjury(Injury.Infection), Is.True);
                Assert.That(other.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.Zero);

                panel.Roster.Advance(1);
                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                rifle = command.DevelopmentSkillMember;
                Assert.That(rifle.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.Escape));
                Assert.That(rifle.DevelopmentTraitAt(1), Is.EqualTo(CommonTrait.SurvivalInstinct));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.Escape), Is.EqualTo(119));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.EqualTo(89));
                Assert.That(command.ApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                Assert.That(rifle.DevelopmentInjuryRemaining(Injury.Bleeding), Is.GreaterThan(0));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
