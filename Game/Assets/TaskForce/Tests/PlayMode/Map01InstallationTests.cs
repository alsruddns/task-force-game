using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01InstallationTests
    {
        private static readonly Vector3 Pad = new(-1096, 0, -1165);
        private UnitCommand command;
        private Encounter encounter;
        private SquadUnit engineer, partner;
        private Combatant actor, ally;
        private RtsInputController input;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Installation test";
            Press("Add Engineer (4 max)");
            Press("Add Scout (4 max)");
            // These tests isolate installation rules from the engineer leader aura.
            Press("Leader 2");
            Press("Start combat");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            encounter = command.ActiveEncounter;
            input = Object.FindFirstObjectByType<RtsInputController>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            engineer = selection.Units[0];
            partner = selection.Units[1];
            actor = engineer.GetComponent<Combatant>();
            ally = partner.GetComponent<Combatant>();
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * .8f), Is.True);
            Assert.That(partner.Navigation.Agent.Warp(Pad + Vector3.forward * 4), Is.True);
            selection.SelectSingle(engineer, false);
            yield return new WaitForSeconds(.15f);
        }

        [Test]
        public void RecoveryKitAimShowsEffectRadiusWithoutPlacementRangeLimit()
        {
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            Assert.That(engineer.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("rest-site"))), Is.True);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));

            var preview = input.ReadSupportInstallationRangePreview(Pad).Value;
            Assert.That(preview.Origin, Is.EqualTo(engineer.transform.position));
            Assert.That(preview.Distance, Is.Zero);
            Assert.That(preview.Radius, Is.EqualTo(10));
            Assert.That(preview.EffectCenter, Is.EqualTo(Pad));
            Assert.That(input.ReadSupportInstallationRangePreview(Pad + Vector3.forward * 10000).Value.EffectCenter, Is.Null);

            selection.SelectSingle(partner, false);
            selection.SelectSingle(engineer, false);
            Assert.That(input.ReadSupportInstallationRangePreview(Pad), Is.Null);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            input.ConfirmInventoryPoint(Pad);
            Assert.That(input.ReadSupportInstallationRangePreview(Pad), Is.Null);
        }

        [UnityTest]
        public IEnumerator FacilityHudLabelsContactAsWorkDistanceInsteadOfCastRange()
        {
            Assert.That(command.InvestSkill(engineer, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            var button = GameObject.Find("Skill Q");
            var trigger = button.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            foreach (var entry in trigger.triggers)
                if (entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter) entry.callback.Invoke(pointer);
            yield return null;
            Assert.That(ClassSkills.EngineerBarricade.TryRank(engineer.Progression, out var rank), Is.True);
            string expected = UiText.Get("SkillBarricadeTooltip", UiText.Get("SkillBarricade"), rank.InstallationHealth,
                rank.Preparation, actor.FacilityWorkReach);
            Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(expected));

            Press("Skill Q");
            Assert.That(input.ReadRangePreview(), Is.Null);
        }

        [Test]
        public void FacilitySkillWalksThenPreparesBeforeSpending()
        {
            engineer.Progression.AwardExperience(450);
            Assert.That(command.InvestSkill(engineer, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(engineer.Navigation.TrySpawnPosition(Pad + Vector3.back * 8, .6f, out var start), Is.True);
            Assert.That(engineer.Navigation.Agent.Warp(start), Is.True);
            Physics.SyncTransforms();
            Assert.That(encounter.CanPlaceSkillBarricade(actor, Pad), Is.True);
            double energy = actor.Energy;
            var skill = ClassSkills.EngineerBarricade;
            Assert.That(skill.TryRank(engineer.Progression, out var rank), Is.True);
            var target = new SkillTarget(Pad);
            Assert.That(command.UseSkill(engineer, skill, target, false), Is.EqualTo(SkillResult.Moving));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(encounter.Installations, Is.Empty);

            Assert.That(engineer.Navigation.Agent.Warp(engineer.Navigation.Destination), Is.True);
            Physics.SyncTransforms();
            double arrived = Time.timeAsDouble;
            engineer.SkillOrders.Advance(arrived);
            Assert.That(engineer.SkillOrders.Result, Is.EqualTo(SkillResult.Preparing));
            engineer.SkillOrders.Advance(arrived + rank.Preparation - .05);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            engineer.SkillOrders.Advance(arrived + rank.Preparation + .05);
            Assert.That(engineer.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(energy - rank.Energy).Within(.001));
            Assert.That(encounter.Installations, Has.Count.EqualTo(1));
        }

        [Test]
        public void LeavingPlacementReachInterruptsPendingRestSiteWithoutConsumingKit()
        {
            var item = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
            Assert.That(engineer.Inventory.TryStore(item), Is.True);
            Assert.That(command.PlaceInventoryFlare(engineer, 0, item, Pad), Is.EqualTo(SupplyActionResult.Installing));

            double startedAt = Time.timeAsDouble;
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * 6), Is.True);
            encounter.AdvanceInstallations(startedAt + .5, .01f);
            Assert.That(encounter.SupportInstallationProgress(actor, startedAt + .5), Is.Null);

            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * .8f), Is.True);
            encounter.AdvanceInstallations(startedAt + 3, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(engineer.Inventory.At(0), Is.SameAs(item));
        }

        [Test]
        public void GeneratorPlacementRevalidatesTheOwnerAndCanBeRetried()
        {
            var item = new ItemInstance(InventoryCatalog.FindPickup("generator"));
            Assert.That(engineer.Inventory.TryStore(item), Is.True);
            Assert.That(command.PlaceInventoryFlare(engineer, 0, item, Pad), Is.EqualTo(SupplyActionResult.Installing));
            double now = Time.timeAsDouble;
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * 6), Is.True);

            encounter.AdvanceInstallations(now + .25, .01f);
            Assert.That(encounter.SupportInstallationProgress(actor, now + .25), Is.Null);
            Assert.That(engineer.Inventory.At(0), Is.SameAs(item));
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * .8f), Is.True);
            encounter.AdvanceInstallations(now + 5, .01f);
            Assert.That(encounter.Installations, Is.Empty);

            Assert.That(command.PlaceInventoryFlare(engineer, 0, item, Pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(now + 5, .01f);
            Assert.That(encounter.Installations, Has.Count.EqualTo(1));
            Assert.That(encounter.Installations[0].Owner, Is.SameAs(engineer));
            Assert.That(engineer.Inventory.At(0), Is.Null);
        }

        [Test]
        public void SharedItemIlluminationSlowsOnlyTheToolAreaAndRestoresTheEffect()
        {
            var ordinary = new ItemInstance(InventoryCatalog.FindPickup("flare"));
            var tool = new ItemInstance(InventoryCatalog.FindPickup("flare-tool"));
            Assert.That(engineer.Inventory.TryStore(ordinary), Is.True);
            Assert.That(engineer.Inventory.TryStore(tool), Is.True);
            double now = Time.timeAsDouble;

            Assert.That(command.PlaceInventoryFlare(engineer, 0, ordinary, Pad), Is.EqualTo(SupplyActionResult.ItemApplied));
            Assert.That(encounter.CreatureAreaSlowAt(Pad, now), Is.Zero);
            Assert.That(command.PlaceInventoryFlare(engineer, 1, tool, Pad), Is.EqualTo(SupplyActionResult.ItemApplied));
            Assert.That(command.PlaceInventoryFlare(engineer, 1, tool, Pad), Is.EqualTo(SupplyActionResult.ItemApplied));
            Assert.That(tool.Charges, Is.EqualTo(1));
            Assert.That(encounter.CreatureAreaSlowAt(Pad + Vector3.right * 200, now), Is.EqualTo(.30f));
            Assert.That(encounter.CreatureAreaSlowAt(Pad + Vector3.right * 200.25f, now), Is.Zero);
            Assert.That(encounter.CreatureAreaSlowAt(Pad, now + 60.1), Is.Zero);
            Assert.That(encounter.FlareVision.Covers(Pad, now + 60.1), Is.True);

            var saved = encounter.FlareVision.CaptureReveal(now + 10);
            Assert.That(saved, Has.Length.EqualTo(3));
            var restored = FlareVision.RestorePreview(saved, 100);
            Assert.That(restored.MovementSlowAt(Pad, 100), Is.EqualTo(.30f));
            Assert.That(restored.MovementSlowAt(Pad, 151), Is.Zero);
            Assert.That(restored.Covers(Pad, 151), Is.True);
            Assert.That(InventoryCatalog.FindPickup(EquipmentContent.SmokeGrenadeId).AreaMovementSlow, Is.EqualTo(.30f));
        }

        [Test]
        public void SmokeConsumableCreatesOnlyAValidatedTimedMovementArea()
        {
            var smoke = InventoryCatalog.FindPickup(EquipmentContent.SmokeGrenadeId);
            Assert.That(smoke.StackLimit, Is.EqualTo(3));
            Assert.That(smoke.SupplyBundle, Is.EqualTo(2));
            var first = new ItemInstance(smoke);
            var second = new ItemInstance(smoke);
            Assert.That(engineer.Inventory.TryStore(first), Is.True);
            Assert.That(engineer.Inventory.TryStore(second), Is.True);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            Assert.That(input.ReadSupportInstallationRangePreview(Pad)?.Radius, Is.EqualTo(15));
            Assert.That(input.ReadSupportInstallationRangePreview(Pad)?.Distance, Is.EqualTo(300));
            Assert.That(command.PlaceInventoryFlare(engineer, 0, first, Pad + Vector3.right * 301),
                Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(engineer.Inventory.Quantity(0), Is.EqualTo(2));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(engineer.Inventory.Quantity(0), Is.EqualTo(2));

            double now = Time.timeAsDouble;
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            input.ConfirmInventoryPoint(Pad);
            Assert.That(engineer.Inventory.At(0), Is.SameAs(second));
            Assert.That(encounter.CreatureAreaSlowAt(Pad, now), Is.EqualTo(.30f));
            Assert.That(encounter.CreatureAreaSlowAt(Pad + Vector3.right * 15.25f, now), Is.Zero);
            Assert.That(encounter.CreatureAreaSlowAt(Pad, now + 60.1), Is.Zero);
            Assert.That(encounter.FlareVision.Areas, Is.Empty);
        }

        [Test]
        public void BarricadeAcceptsTheLayeredMapRampAndIndoorFloor()
        {
            var floors = encounter.PlacementFloors;
            foreach (string surfaceName in new[] { "F1 to F2", "F2 Deck" })
            {
                var surface = GameObject.Find(surfaceName).GetComponent<Collider>();
                var ray = new Ray(surface.bounds.center + Vector3.up * 10, Vector3.down);
                Assert.That(surface.Raycast(ray, out var hit, 20), Is.True, surfaceName);
                Assert.That(floors.CheckBarricadePlacement(hit.point, 0, Time.timeAsDouble),
                    Is.EqualTo(MapPlacementResult.Placed), surfaceName);
            }
        }

        [Test]
        public void ItemPlacementCancellationRecoveryAndDestructionPreserveResources()
        {
            var item = new ItemInstance(InventoryCatalog.FindPickup("barricade"));
            Assert.That(engineer.Inventory.TryStore(item), Is.True);
            WarpForBarricade(Pad, 90);
            double now = Time.timeAsDouble;
            Assert.That(command.PlaceInventoryFlare(engineer, 0, item, Pad, 90), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(now + 1.99, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            encounter.AdvanceInstallations(now + 2, .01f);
            Assert.That(engineer.Inventory.At(0), Is.SameAs(item));

            var built = Install(item, Pad, 90);
            Assert.That(engineer.Inventory.At(0), Is.Null);
            Assert.That(built.transform.eulerAngles.y, Is.EqualTo(90).Within(.01f));
            Assert.That(encounter.CanPlaceInstallation(actor, Pad), Is.False);
            Assert.That(encounter.CanPlaceInstallation(actor, Pad + Vector3.right * 10000), Is.False);
            float original = (float)built.Health;
            built.Damage(original * .51);
            Assert.That(encounter.BeginRecovery(actor, built, now), Is.False);
            built.Heal(original * .02);
            Assert.That(encounter.BeginRecovery(actor, built, now), Is.True);
            actor.SetOrder(Order.Hold);
            encounter.AdvanceInstallations(now + 2, .01f);
            Assert.That(built.Active, Is.True);
            Assert.That(encounter.BeginRecovery(actor, built, now), Is.True);
            double preserved = built.Health;
            encounter.AdvanceInstallations(now + 2, .01f);
            Assert.That(engineer.Inventory.At(0), Is.SameAs(item));
            Assert.That(item.InstallationHealth, Is.EqualTo(preserved));
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(encounter.CanPlaceInstallation(actor, Pad), Is.True);
            var rebuilt = Install(item, Pad, 0);
            Assert.That(rebuilt.Health, Is.EqualTo(preserved).Within(.011));
            rebuilt.Damage(500);
            Assert.That(rebuilt.Active, Is.False);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(encounter.CanPlaceInstallation(actor, Pad), Is.True);
        }

        [Test]
        public void EngineerBuildRepairAndRecoveryUseTimingChargeAndSlotLimit()
        {
            engineer.Progression.AwardExperience(100000);
            Assert.That(engineer.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            for (int i = 0; i < 3; i++)
                Assert.That(engineer.Progression.InvestSkill(GrowthSkill.Training, i), Is.EqualTo(InvestmentResult.Applied));

            WarpForBarricade(Pad, 0);
            Press("Skill Q");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(Pad)), Is.EqualTo(SkillResult.Preparing));
            double now = Time.timeAsDouble;
            double mp = actor.Energy;
            engineer.SkillOrders.Advance(now + 1.49);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(command.CancelSelectedSkills(), Is.True);
            engineer.SkillOrders.Advance(now + 2);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(actor.Energy, Is.EqualTo(mp));

            WarpForBarricade(Pad, 45);
            Press("Skill Q");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(Pad, yaw: 45)), Is.EqualTo(SkillResult.Preparing));
            engineer.SkillOrders.Advance(now + 1.5);
            var built = encounter.Installations[0];
            Assert.That(built.MaximumHealth, Is.EqualTo(600));
            Assert.That(actor.Energy, Is.EqualTo(mp - 40));
            var recharge = engineer.SkillOrders.Read(ClassSkills.EngineerBarricade, now + 1.5);
            Assert.That(recharge.Maximum, Is.EqualTo(1));
            Assert.That(recharge.Charges, Is.Zero);
            Assert.That(recharge.Seconds, Is.EqualTo(15).Within(.001));
            Assert.That(engineer.SkillOrders.Read(ClassSkills.EngineerBarricade, now + 16.49).Charges, Is.Zero);
            Assert.That(engineer.SkillOrders.Read(ClassSkills.EngineerBarricade, now + 16.5).Charges, Is.EqualTo(1));
            Assert.That(!encounter.PlaceSkillBarricade(actor, Pad + Vector3.forward * 3, 0, 500), Is.True);
            WarpForBarricade(Pad + Vector3.forward * 3, 0);
            Assert.That(encounter.PlaceSkillBarricade(actor, Pad + Vector3.forward * 3, 0, 500), Is.True);
            WarpForBarricade(Pad + Vector3.back * 3, 0);
            Assert.That(encounter.PlaceSkillBarricade(actor, Pad + Vector3.back * 3, 0, 500), Is.True);
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.forward * 6 + Vector3.right * .8f), Is.True);
            Assert.That(encounter.CanPlaceSkillBarricade(actor, Pad + Vector3.forward * 6), Is.False);
            WarpForBarricade(Pad, 0);

            built.Damage(100);
            Assert.That(command.UseSkill(engineer, ClassSkills.InstallationRepair,
                new SkillTarget(default, structure: built), false), Is.EqualTo(SkillResult.Applied));
            encounter.AdvanceInstallations(now + 3, 1);
            Assert.That(built.Health, Is.EqualTo(551));
            Assert.That(actor.Energy, Is.EqualTo(mp - 41));
            actor.SetOrder(Order.Hold);
            encounter.AdvanceInstallations(now + 4, 1);
            Assert.That(built.Health, Is.EqualTo(552));
            Assert.That(encounter.BeginRecovery(actor, built, now + 4), Is.True);
            encounter.AdvanceInstallations(now + 6, .01f);
            Assert.That(actor.Energy, Is.EqualTo(mp - 41));
            Assert.That(encounter.CanPlaceSkillBarricade(actor, Pad), Is.True);
        }

        [Test]
        public void StandardFacilitiesHaveColoredBoxPlaceholdersAndKeepTheirColliders()
        {
            var item = new ItemInstance(InventoryCatalog.FindPickup("generator"));
            Assert.That(engineer.Inventory.TryStore(item), Is.True);
            var facility = Install(item, Pad, 0);
            var body = facility.GetComponentInChildren<MeshRenderer>();
            Assert.That(body, Is.Not.Null);
            Assert.That(body.enabled, Is.True);
            Assert.That(body.GetComponent<BoxCollider>(), Is.Not.Null);
            var visual = new MaterialPropertyBlock();
            body.GetPropertyBlock(visual);
            Color tint = visual.GetColor("_BaseColor");
            Assert.That(tint.r, Is.EqualTo(.92f).Within(.001f));
            Assert.That(tint.g, Is.EqualTo(.63f).Within(.001f));
            Assert.That(tint.b, Is.EqualTo(.26f).Within(.001f));
            Assert.That(facility.Owner, Is.SameAs(engineer));
            Assert.That(facility.Health, Is.EqualTo(facility.MaximumHealth));
        }

        [Test]
        public void GeneratorSharesTenPerSecondAndLightOpensForwardSightUntilEmpty()
        {
            var generator = new ItemInstance(InventoryCatalog.FindPickup("generator"));
            Assert.That(engineer.Inventory.TryStore(generator), Is.True);
            var built = Install(generator, Pad, 0);
            actor.TrySpendEnergy(40);
            ally.TrySpendEnergy(40);
            Assert.That(encounter.BeginCharging(actor, built), Is.True);
            Assert.That(encounter.BeginCharging(ally, built), Is.True);
            double a = actor.Energy, b = ally.Energy, fuel = built.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble, 1);
            Assert.That(actor.Energy, Is.EqualTo(a + 5));
            Assert.That(ally.Energy, Is.EqualTo(b + 5));
            Assert.That(built.Energy, Is.EqualTo(fuel - 8.5));
            actor.SetOrder(Order.Hold);
            encounter.AdvanceInstallations(Time.timeAsDouble, 1);
            Assert.That(ally.Energy, Is.EqualTo(b + 15));

            var item = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            Assert.That(engineer.Inventory.TryStore(item), Is.True);
            var light = Install(item, Pad + Vector3.forward * 3, 90);
            var forward = light.transform.position + light.transform.forward * 390;
            var back = light.transform.position - light.transform.forward * 390;
            Assert.That(encounter.CanSquadSee(forward), Is.False);
            light.ToggleLight();
            Assert.That(encounter.CanSquadSee(forward), Is.True);
            Assert.That(encounter.CanSquadSee(back), Is.False);
            light.Advance(300);
            Assert.That(light.LightOn, Is.False);
            Assert.That(light.Energy, Is.Zero);
            Assert.That(encounter.CanSquadSee(forward), Is.False);
            light.Advance(2);
            Assert.That(light.Energy, Is.EqualTo(3));
            actor.ReceiveFixedAreaDamage(20000);
            Assert.That(light.Active && built.Active, Is.True);
        }

        [Test]
        public void DeathBeforeBarricadeCompletionLeavesChargeAndEnergyUnspent()
        {
            Assert.That(engineer.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            double now = Time.timeAsDouble;
            var skill = ClassSkills.EngineerBarricade;
            double energy = actor.Energy;
            Assert.That(command.UseSkill(engineer, skill, new SkillTarget(Pad), false), Is.EqualTo(SkillResult.Preparing));
            actor.Damage(int.MaxValue);
            engineer.SkillOrders.Advance(now + 1.5);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(engineer.SkillOrders.Read(skill, now + 1.5).Charges, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DefensivePositionUsesHighestEffectAndRecomputesAfterResuming()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Defensive position test";
            foreach (string label in new[] { "Add Engineer (4 max)", "Add Engineer (4 max)", "Add Scout (4 max)", "Leader 3", "Start combat" })
                Press(label);
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            encounter = command.ActiveEncounter;
            engineer = command.SquadMembers[0];
            partner = command.SquadMembers[1];
            actor = engineer.GetComponent<Combatant>();
            ally = partner.GetComponent<Combatant>();

            Assert.That(engineer.Navigation.TrySpawnPosition(Pad + Vector3.back * .5f, 1, out var standing), Is.True);
            Assert.That(engineer.Navigation.Agent.Warp(standing), Is.True);
            Assert.That(partner.Navigation.TrySpawnPosition(Pad + Vector3.forward * 3, 1, out var second), Is.True);
            Assert.That(partner.Navigation.Agent.Warp(second), Is.True);
            Assert.That(encounter.PlaceSkillBarricade(actor, Pad, 0, 500), Is.True);
            var built = encounter.Installations[0];
            Assert.That(built.DamageReduction, Is.Zero);

            Train(engineer);
            Train(partner);
            Assert.That(encounter.InstallationDamageReductionAt(actor.transform.position + Vector3.up * 60), Is.EqualTo(.15));
            Assert.That(encounter.InstallationDamageReductionAt(actor.transform.position + Vector3.up * 60.01f), Is.Zero);
            built.Damage(100);
            Assert.That(built.Health, Is.EqualTo(415));
            var id = built.EntityId;
            Assert.That(encounter.CaptureCheckpoint(out var checkpoint), Is.EqualTo(CheckpointStatus.Ok));
            checkpoint = JsonUtility.FromJson<MapMatchCheckpoint>(JsonUtility.ToJson(checkpoint));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeDiagnostic(checkpoint, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
            encounter = command.ActiveEncounter;
            built = encounter.Installations[0];
            Assert.That(built.EntityId, Is.EqualTo(id));
            Assert.That(built.Health, Is.EqualTo(415));
            Assert.That(built.DamageReduction, Is.EqualTo(.15));
            engineer = encounter.SquadCombatants[0].InstallationOwner;
            partner = encounter.SquadCombatants[1].InstallationOwner;
            engineer.GetComponent<Combatant>().Damage(int.MaxValue);
            Assert.That(built.DamageReduction, Is.EqualTo(.15));
            partner.HasExtracted = true;
            Assert.That(built.DamageReduction, Is.Zero);
            built.Damage(100);
            Assert.That(built.Health, Is.EqualTo(315));

            static void Train(SquadUnit member)
            {
                member.Progression.AwardExperience(100000);
                for (int i = 0; i < 4; i++)
                    Assert.That(member.Progression.InvestSkill(GrowthSkill.Training, i), Is.EqualTo(InvestmentResult.Applied));
            }
        }

        private InstalledStructure Install(ItemInstance item, Vector3 point, float yaw)
        {
            int count = encounter.Installations.Count;
            if (item.Definition.Installation == InstallationKind.Barricade) WarpForBarricade(point, yaw);
            else Assert.That(engineer.Navigation.Agent.Warp(point + Vector3.right * .8f), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(command.PlaceInventoryFlare(engineer, 0, item, point, yaw), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(now + item.Definition.Duration, .01f);
            Assert.That(encounter.Installations.Count, Is.EqualTo(count + 1));
            return encounter.Installations[count];
        }

        private void WarpForBarricade(Vector3 point, float yaw)
        {
            var offset = Quaternion.Euler(0, yaw, 0) * (Vector3.back * .95f);
            Assert.That(engineer.Navigation.Agent.Warp(point + offset), Is.True);
            Physics.SyncTransforms();
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
