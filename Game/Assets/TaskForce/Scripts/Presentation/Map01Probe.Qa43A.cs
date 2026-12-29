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
        private IEnumerator VerifyQa43ASandbox()
        {
            yield return null;
            if (!Check(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null && !TraitProfile.RegularProfileAllowed,
                "isolated null graphics")) yield break;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            GetComponent<FormationPanel>().UseTraitProfile(profile);
            string priorProfile = profile.Encode();

            if (!Check(Press("Open Sandbox Mode"), "sandbox entry")) yield break;
            var slider = GameObject.Find("Sandbox Preview Time").GetComponent<Slider>();
            if (!Check(Press("Sandbox Reveal") && slider.value == 2700 &&
                Press("Sandbox Arrival") && slider.value == 3000 &&
                Press("Sandbox Deadline") && slider.value == 3300, "preview boundaries")) yield break;
            if (!Check(Press("Enter Sandbox Session") && command.SandboxMember != null &&
                command.ActiveEncounter == null, "isolated world")) yield break;
            yield return null;

            var member = command.SandboxMember;
            var camera = FindFirstObjectByType<RtsCameraController>();
            var input = command.GetComponent<RtsInputController>();
            bool walkable = MapRoute.TryGround(MapRoute.Flat(member.transform.position) + Vector2.right * 8, out var destination);
            camera.FocusMapPoint(destination);
            input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(destination));
            float deadline = Time.realtimeSinceStartup + 6;
            while (Vector3.Distance(member.transform.position, destination) > 1 && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!Check(walkable && command.LastResult.Status == MoveCommandStatus.Success &&
                Vector3.Distance(member.transform.position, destination) <= 1, "world movement")) yield break;

            if (!Check(Press("Set Sandbox Recovery Sample") && Press("Place Sandbox treatment") &&
                Press("Pick Up Sandbox Supply") && Press("Use Sandbox Slot 1") && member.Inventory.IsUsing &&
                Press("Cancel Sandbox Recovery") && member.Inventory.Count("treatment") == 1 &&
                command.SandboxRecovery.Health == 1 && Press("Use Sandbox Slot 1"), "recovery start and cancel")) yield break;
            var treatment = command.SandboxSupplyOptions[0];
            yield return new WaitForSeconds(treatment.UseTime + .05f);
            if (!Check(command.SandboxRecovery.Health == 1 + treatment.TreatmentHealing &&
                member.Inventory.Count("treatment") == 0, "recovery completion")) yield break;

            member.Navigation.Stop();
            if (!Check(InstallationResumeFixture.WarpForPlacement(member, CampfirePad, Vector3.back), "storage pad")) yield break;
            camera.FocusMapPoint(CampfirePad);
            yield return null;
            var pointer = camera.ViewCamera.WorldToScreenPoint(CampfirePad);
            if (!Check(Press("Grant Sandbox Storage") && Press("Aim Sandbox Storage"), "storage grant and aim")) yield break;
            input.ConfirmSandboxStorage(pointer);
            if (!Check(command.SandboxStorageWorking && Press("Cancel Sandbox Storage") &&
                command.SandboxHasStorageItem && Press("Aim Sandbox Storage"), "placement cancellation")) yield break;
            input.ConfirmSandboxStorage(pointer);
            yield return new WaitForSeconds(EquipmentContent.Find("supply-storage").Duration + .05f);
            var chest = command.SandboxStorage;
            if (!Check(chest != null && chest.Health == chest.Item.Definition.Magnitude && !command.SandboxHasStorageItem &&
                Press("Place Sandbox energy") && Press("Pick Up Sandbox Supply") && Press("Deposit Sandbox Storage") &&
                chest.Storage.Count("energy") == 1 && Press("Retrieve Sandbox Storage") && !command.SandboxStorageWorking &&
                Press("Withdraw Sandbox Storage") && chest.Storage.StorageEmpty && Press("Retrieve Sandbox Storage"),
                "storage placement, transfer and blocked recovery")) yield break;
            yield return new WaitForSeconds((float)Encounter.InstallationRecoverySeconds + .05f);
            if (!Check(command.SandboxStorage == null && command.SandboxHasStorageItem &&
                Press("Exit Sandbox Session") && Press("Close Sandbox Mode") && command.SandboxMember == null &&
                command.ActiveEncounter == null && priorProfile == profile.Encode(), "recovery and sandbox exit")) yield break;

            if (!Check(DeployRosterForProbe(command, profile, 1) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming),
                "isolated survival entry")) yield break;
            yield return null;
            var encounter = command.ActiveEncounter;
            var research = encounter.SideObjectives.Sites.Single(site => site.Id == SurvivalObjectiveRules.Research);
            encounter.Evacuation.Advance(research.AvailableAt - encounter.Evacuation.Elapsed);
            if (!Check(ApproachObjective(command, research), "research fixture position")) yield break;
            var unit = command.SquadMembers[0];
            var origin = MapRoute.Flat(research.Point);
            bool foundApproach = false;
            foreach (var direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                if (!MapRoute.TryGround(origin + direction * (encounter.ObjectiveContactRange + 8), out var nearby) ||
                    !unit.Navigation.TryPlan(nearby, new UnityEngine.AI.NavMeshPath()) || !unit.Navigation.Agent.Warp(nearby)) continue;
                if (!encounter.ObjectiveVisible(research) || encounter.CanInteractWithObjective(unit, research)) continue;
                foundApproach = true;
                break;
            }
            camera.FocusMapPoint(research.Point);
            yield return null;
            input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(research.Point + Vector3.up));
            if (!Check(foundApproach && input.SkillInputResult == SkillResult.Moving, "research right-click approach")) yield break;
            deadline = Time.realtimeSinceStartup + 6;
            while (!research.Completed && Time.realtimeSinceStartup < deadline) yield return null;
            if (!Check(research.Completed && !command.InteractWithObjective(research), "research completes once")) yield break;

            var run = encounter.Evacuation;
            run.Advance(2700 - run.Elapsed);
            if (!Check(run.VisibleSite is Vector3 && !run.CanBoard, "rescue reveal")) yield break;
            run.Advance(3000 - run.Elapsed);
            if (!Check(FinishReturnRecordFixture(command), "rescue boarding")) yield break;
            yield return null;
            yield return null;
            if (!Check(run.Result?.Outcome == EvacuationOutcome.All && Press("Open Result Statistics") &&
                ReturnRecordBody.Contains(UiText.Get("StatisticsExtractedCount", 1, 1)), "result summary")) yield break;

            Debug.Log("TFQA43A: Sandbox, objective approach, boarding and summary passed.");
            Application.Quit(0);
        }

        private static bool Check(bool condition, string stage)
        {
            if (condition) return true;
            Debug.LogError("TFQA43A failed: " + stage);
            Application.Quit(2);
            return false;
        }
    }
}
#endif
