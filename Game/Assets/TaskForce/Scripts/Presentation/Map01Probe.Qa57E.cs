#if TF_INTERNAL_QA
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQa57E()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            if (!Check(!TraitProfile.RegularProfileAllowed && command.PlayerSaves == null && !command.QaRolePreview &&
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null, "isolated player")) yield break;
            command.GetComponent<FormationPanel>().UseTraitProfile(new TraitProfile());
            if (!Check(DeployAutoMedicalProbe(2) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming),
                "isolated support roster")) yield break;

            var encounter = command.ActiveEncounter;
            var source = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var actor = source.GetComponent<Combatant>();
            var ally = recipient.GetComponent<Combatant>();
            GetComponent<UnitSelection>().SelectSingle(source, false);
            yield return null;
            yield return null;

            var fixedAid = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.Fixed &&
                crate.Equipment?.Id == "treatment" && Vector3.Distance(crate.Position, new Vector3(-1050, 0, -1200)) < .6f);
            if (!Check(source.Navigation.TrySpawnPosition(fixedAid.Position + Vector3.right * 2, .3f, out var nearAid) &&
                source.Navigation.Agent.Warp(nearAid), "fixed aid contact fixture")) yield break;
            var wall = WallBetween(nearAid, fixedAid.Position);
            bool fixedAidBlocked = encounter.TakeTargetedSupply(source, fixedAid, fixedAid.Revision) == SupplyActionResult.NoCrateInRange &&
                fixedAid.ItemCount == 1;
            DestroyImmediate(wall);
            if (!Check(fixedAidBlocked, "fixed aid behind obstacle")) yield break;

            var pad = CampfirePad;
            var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
            var energy = new ItemInstance(InventoryCatalog.FindPickup("energy"));
            if (!Check(InstallationResumeFixture.WarpForPlacement(source, pad, Vector3.back) &&
                source.Inventory.TryStore(lockerItem) && source.Inventory.TryStore(energy) &&
                command.PlaceInventoryFlare(source, 0, lockerItem, pad) == SupplyActionResult.Installing,
                "storage placement")) yield break;
            encounter.AdvanceInstallations(Time.timeAsDouble + lockerItem.Definition.Duration + .1, .01f);
            var locker = encounter.Installations.Single();
            var input = GetComponent<RtsInputController>();
            input.SelectInstallation(locker);
            yield return null;
            if (!Check(Press("Operate installation"), "storage available")) yield break;
            wall = WallBetween(source.transform.position, locker.transform.position);
            bool storageBlocked = !encounter.TransferInstallationStorage(actor, locker, deposit: true, slot: 1) &&
                !encounter.BeginRecovery(actor, locker, Time.timeAsDouble) && source.Inventory.At(1) == energy;
            yield return null;
            storageBlocked &= GameObject.Find("Supply storage panel") == null;
            DestroyImmediate(wall);
            if (!Check(storageBlocked, "storage access blocked")) yield break;

            if (!Check(source.Navigation.TrySpawnPosition(source.transform.position + Vector3.right * 3,
                .3f, out var nearMember) && recipient.Navigation.Agent.Warp(nearMember), "transfer fixture")) yield break;
            wall = WallBetween(source.transform.position, nearMember);
            bool transferBlocked = command.TransferInventory(source, recipient, 1, 1) == SupplyActionResult.TransferPathBlocked &&
                source.Inventory.At(1) == energy;
            DestroyImmediate(wall);
            Physics.SyncTransforms();
            if (!Check(transferBlocked && command.TransferInventory(source, recipient, 1, 1) == SupplyActionResult.ItemsTransferred &&
                recipient.Inventory.At(0) == energy, "transfer recheck and instance identity")) yield break;

            if (!Check(source.Navigation.TrySpawnPosition(source.transform.position + Vector3.right * .7f, .25f, out var inContact) &&
                recipient.Navigation.Agent.Warp(inContact), "fictional recovery contact")) yield break;
            if (!Check(ally.TryApplyInjury(Injury.Infection, Time.timeAsDouble) &&
                source.Progression.InvestSkill(GrowthSkill.W, 0) == InvestmentResult.Applied,
                "fictional recovery fixture")) yield break;
            double before = actor.Energy;
            wall = WallBetween(source.transform.position, inContact);
            bool recoveryBlocked = command.UseSkill(source, ClassSkills.InfectionTreatment,
                new SkillTarget(default, ally), false) != SkillResult.Applied && ally.IsInfected && actor.Energy == before;
            command.CancelSelectedSkills();
            DestroyImmediate(wall);
            Physics.SyncTransforms();
            if (!Check(recoveryBlocked && command.UseSkill(source, ClassSkills.InfectionTreatment,
                new SkillTarget(default, ally), false) == SkillResult.Applied && !ally.IsInfected &&
                actor.Energy < before, "direct fictional recovery")) yield break;

            Debug.Log("TFQA57E_UI pass=True fixed=blocked storage=blocked transfer=preserved recovery=contact isolated=True");
            Application.Quit(0);

            static GameObject WallBetween(Vector3 from, Vector3 to)
            {
                var wall = new GameObject("QA57E contact fixture") { layer = LayerMask.NameToLayer("Obstacle") };
                wall.transform.SetPositionAndRotation((from + to) * .5f + Vector3.up, Quaternion.LookRotation(to - from));
                wall.AddComponent<BoxCollider>().size = new Vector3(1.5f, 2, .1f);
                Physics.SyncTransforms();
                return wall;
            }

            static bool Check(bool passed, string step)
            {
                if (!passed)
                {
                    Debug.LogError("TFQA57E_UI failure: " + step);
                    Application.Quit(2);
                }
                return passed;
            }
        }
    }
}
#endif
