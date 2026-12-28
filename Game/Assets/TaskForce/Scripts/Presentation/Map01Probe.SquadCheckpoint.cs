using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool SquadCheckpointSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore08B1") >= 0;

        internal static bool PrepareSquadCheckpointFixture(UnitCommand command, Map01Layout map)
        {
            var encounter = command.ActiveEncounter;
            if (!PrepareCheckpointFixture(encounter, map) || encounter.SquadCombatants.Count < 4) return Failed("deployment");
            var a = encounter.SquadCombatants[0];
            var b = encounter.SquadCombatants[1];
            var corpse = encounter.SquadCombatants[2];
            var evacuee = encounter.SquadCombatants[3];
            var first = a.InstallationOwner;
            var second = b.InstallationOwner;
            Vector3 origin = new(-1050, 0, -1200);
            if (!first.Navigation.Agent.Warp(origin) || !second.Navigation.Agent.Warp(origin + Vector3.left * 5) ||
                !corpse.InstallationOwner.Navigation.Agent.Warp(origin + Vector3.forward)) return Failed("positioning");
            first.Progression.AwardExperience(42.5m);
            if (a.InvestAttribute(GrowthAttribute.Health, 0) != InvestmentResult.Applied ||
                a.InvestSkill(GrowthSkill.Training, 0) != InvestmentResult.Applied ||
                b.InvestSkill(GrowthSkill.Training, 0) != InvestmentResult.Applied) return Failed("growth");
            var skill = SkillCatalog.SelfAid;
            a.ReceiveDirectHealthDamage(42);
            a.ReceiveFixedAreaDamage(12);
            double now = Time.timeAsDouble;
            first.SkillOrders.Submit(skill, new SkillTarget(first.transform.position), false, now, null);
            first.SkillOrders.Advance(now + 2);
            second.SkillOrders.Read(skill, now);
            if (first.SkillOrders.Read(skill, now + 2).Charges != 0 ||
                second.SkillOrders.Read(skill, now).Charges == 0) return Failed("shared skill charge");
            if (!b.TrySpendEnergy(9)) return Failed("energy");
            b.ReceiveFixedAreaDamage(b.Shield);
            b.ReceiveAttack(new AttackProfile(80, 80), 1, 0, 0, 0, 0, carriesInfection: true, injuryDraw: 0);
            if (!b.Alive || !b.IsInfected) return Failed("injury");
            a.ApplyContent(InventoryCatalog.FindPickup("guard-up"), now);
            first.AutoGrowth.Plan.SetChoice(false, 0, (int)GrowthAttribute.Health + 1);
            first.AutoGrowth.RecordManual(false, (int)GrowthAttribute.Health);

            var part = new ItemInstance(InventoryCatalog.FindPickup("magazine.extended"));
            var weapon = first.Inventory.At(UnitInventory.PrimarySlot);
            weapon.ExchangePart(PartClass.Magazine, part);
            weapon.FillMagazine();
            weapon.SpendRound();
            var cargo = new ItemInstance(ItemDefinition.MagazineBox);
            if (!corpse.InstallationOwner.Inventory.TryStore(cargo)) return Failed("corpse inventory setup");
            corpse.ReceiveDirectHealthDamage(1000000, allowLastStand: false);
            // Verify the corpse inventory transaction independently of the recovery approach.
            if (!corpse.IsSquadCorpse || !corpse.InstallationOwner.Inventory.TransferTo(first.Inventory, 0, 1) ||
                first.Inventory.At(0)?.InstanceId != cargo.InstanceId) return Failed("corpse inventory transfer");

            encounter.Evacuation.Advance(8);
            if (encounter.Evacuation.VisibleSite is not Vector3 rescue ||
                !evacuee.InstallationOwner.Navigation.Agent.Warp(rescue) ||
                encounter.BoardRescue(evacuee.InstallationOwner) != SkillResult.Applied) return Failed("evacuation");
            command.GetComponent<UnitSelection>().SelectSingle(first, false);
            var status = encounter.CaptureCheckpoint(out _);
            return status == CheckpointStatus.Ok || Failed("checkpoint capture " + status);

            static bool Failed(string stage)
            {
                Debug.Log("TFCORE08B1 fixture failed at " + stage);
                return false;
            }
        }

        internal static bool SquadCheckpointMatches(Encounter encounter, MapMatchCheckpoint saved)
        {
            if (encounter.PreviewCheckpoint(saved, out var preview) != CheckpointStatus.Ok || preview.Squad.Count < 4 ||
                preview.RunId != saved.runId || saved.CanResume) return false;
            var a = preview.Squad[0];
            var b = preview.Squad[1];
            var corpse = preview.Squad[2];
            var evacuee = preview.Squad[3];
            var weapon = a.Inventory.At(UnitInventory.PrimarySlot);
            string skill = SkillCatalog.SelfAid.Id;
            return a.State.life == SquadLife.Active && b.State.life == SquadLife.Active && b.State.floor == saved.squad.members[1].floor &&
                corpse.State.life == SquadLife.Dead && corpse.State.health == 0 && evacuee.State.life == SquadLife.Extracted &&
                a.State.health < a.State.maximumHealth && a.Shield.Current < a.Shield.Maximum && b.State.energy < b.State.maximumEnergy &&
                b.Injuries.Has(Injury.Infection) &&
                a.Progress.TotalEarnedExperience == 42.5m && a.Progress.AttributeRank(GrowthAttribute.Health) == 1 &&
                a.State.spentAp[0] && a.State.effects.Any(effect => effect.id == "item:Guard") &&
                a.Skills.TryGetValue(skill, out var spent) && spent.Count == 0 &&
                b.Skills.TryGetValue(skill, out var unused) && unused.Count > 0 && !ReferenceEquals(spent, unused) &&
                a.Inventory.At(0)?.BoxCount == UnitInventory.StartingBoxQuantity && corpse.Inventory.At(0) == null &&
                weapon.Attached(PartClass.Magazine) != null && weapon.LoadedRounds == weapon.MagazineCapacity - 1 &&
                weapon.InstanceId.ToString("N") == a.State.inventory.slots[UnitInventory.PrimarySlot].items[0].id &&
                saved.squad.selection.SequenceEqual(new[] { a.State.unitId });
        }
    }
}
