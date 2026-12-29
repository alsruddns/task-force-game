#if TF_INTERNAL_QA
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQa51G()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var formation = command.GetComponent<FormationPanel>();
            if (!Require(!TraitProfile.RegularProfileAllowed && command.PlayerSaves == null &&
                !command.QaRolePreview && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null, "isolated headless profile")) yield break;

            var fixture = new TraitProfile();
            fixture.Settle(Record(8, 3300000));
            fixture.Settle(Record(1, 3000000));
            var profile = TraitProfile.Decode(fixture.Encode());
            var xp = profile.ExactExperience;
            formation.UseTraitProfile(profile);
            if (!Require(Press("Formation Encyclopedia") && Press("Encyclopedia Tab 3") &&
                Press("Toggle Encyclopedia Unlock Goal") && Press("Encyclopedia Back") &&
                Press("Formation Account Profile") && HasText("Unlock Goal 0", UiText.Get("TraitLastStand")) &&
                profile.UnlockGoals.Count == 1 && !profile.IsUnlocked(CommonTrait.LastStand) &&
                profile.ExactExperience == xp, "unlock goal on account card")) yield break;

            if (!Require(Press("Profile Match History") && GameObject.Find("Open History Memorial") == null &&
                Press("Compare History Record") && Press("Older Result") && Press("Compare History Record") &&
                HasText("Match Comparison Conditions", UiText.Get("CompareComparable")) &&
                HasText("Match Comparison A", "1/1") && HasText("Match Comparison B", "1/8") &&
                Press("Close Match Comparison"), "record comparison in account history")) yield break;
            if (!Require(Press("Open History Memorial") && HasText("Statistics Text", "fixture-2") &&
                HasText("Statistics Text", UiText.Get("EvacuationStateMissing")) && Press("Statistics Close") &&
                Press("Close Match History") && profile.MatchHistoryCount == 2 && profile.ExactExperience == xp,
                "optional memorial and read-only account")) yield break;

            if (!Require(DeployRosterForProbe(command, profile, 2) &&
                SkipQaSmokeRoaming(command.ActiveEncounter.Roaming), "ordinary two-member deployment")) yield break;
            var source = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            command.GetComponent<UnitSelection>().SelectSingle(source, false);
            yield return null;
            var pad = CampfirePad;
            var stamina = new ItemInstance(InventoryCatalog.FindPickup("stamina"));
            if (!Require(InstallationResumeFixture.WarpForPlacement(source, pad, Vector3.back) &&
                MapRoute.TryGround(MapRoute.Flat(pad) + Vector2.right * 3, out var near) &&
                recipient.Navigation.Agent.Warp(near) && source.Inventory.TryStore(stamina) &&
                command.TransferInventory(source, recipient, 0, 1) == SupplyActionResult.ItemsTransferred &&
                source.Inventory.Count(stamina.Definition.Id) == 0 && recipient.Inventory.At(0) == stamina,
                "nearby recovery item transfer")) yield break;

            var encounter = command.ActiveEncounter;
            var tree = FindObjectsByType<TreeVariantSite>(FindObjectsSortMode.None).SingleOrDefault();
            // The no-NPC fixture stops roaming. A running checkpoint must have active schedules.
            var schedule = encounter.Roaming.Snapshot;
            schedule.stopped = false;
            if (!Require(encounter.Roaming.TryRestore(schedule), "checkpoint schedule fixture")) yield break;
            var checkpointStatus = encounter.CaptureCheckpoint(out var checkpoint);
            encounter.Roaming.Stop();
            if (!Require(checkpointStatus == CheckpointStatus.Ok, "ordinary checkpoint " + checkpointStatus)) yield break;
            if (!Require(checkpoint.matchSeed == 123 && checkpoint.entities.treeVariants is { Length: 1 } trees &&
                tree != null && trees[0].id == tree.siteId && trees[0].position == tree.transform.position &&
                trees[0].variant == TreeVariant.Normal && tree.normalVisual.enabled && !tree.infectedVisual.enabled,
                "registered tree snapshot and seed")) yield break;

            var light = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            var input = command.GetComponent<RtsInputController>();
            if (!Require(source.Inventory.TryStore(light) && command.UseInventorySlot(0) == SupplyActionResult.AimItem,
                "field light placement input")) yield break;
            input.ConfirmInventoryPoint(pad);
            encounter.AdvanceInstallations(Time.timeAsDouble + light.Definition.Duration + .1, .01f);
            var installed = encounter.Installations.SingleOrDefault();
            if (!Require(installed?.Item == light, "field light installed")) yield break;
            input.SelectInstallation(installed);
            yield return null;
            if (!Require(Press("Operate installation") && installed.LightOn &&
                HasText("Installation status", UiText.Get("InstallationLightRunning")), "field light on status")) yield break;
            installed.Advance((float)installed.MaximumEnergy);
            FindFirstObjectByType<PrototypeHud>().SendMessage("RefreshInstallationPanel");
            if (!Require(!installed.LightOn && installed.Energy == 0 &&
                HasText("Installation status", UiText.Get("InstallationLightRecharging")) &&
                GameObject.Find("Operate installation")?.GetComponent<Button>()?.interactable == false,
                "depleted field light status")) yield break;

            Debug.Log("TFQA51G_UI pass=True transfer=True tree=True light=True memorial=True compare=True goals=True isolated=True");
            Application.Quit(0);

            static bool HasText(string name, string fragment) =>
                GameObject.Find(name)?.GetComponent<Text>()?.text.Contains(fragment) == true;

            static bool Require(bool condition, string step)
            {
                if (!condition)
                {
                    Debug.LogError("TFQA51G_UI failed: " + step);
                    Application.Quit(2);
                }
                return condition;
            }

            static SurvivalMatchRecord Record(int members, long elapsed) => new()
            {
                runId = Guid.NewGuid().ToString("N"), endedUtcTicks = DateTime.UtcNow.Ticks,
                difficulty = WeatherDifficulty.Normal, gameVersion = Application.version,
                balanceVersion = SurvivalMatchRecord.CurrentBalanceVersion, elapsedMilliseconds = elapsed,
                outcome = members == 1 ? EvacuationOutcome.All : EvacuationOutcome.Partial,
                members = Enumerable.Range(1, members).Select(index => new MatchMemberRecord
                {
                    id = index, unitId = "fixture-" + index, name = "Alex", role = "rifleman", level = 1,
                    state = index == 1 ? EvacuationMemberState.Extracted : EvacuationMemberState.Missing
                }).ToArray()
            };
        }
    }
}
#endif
