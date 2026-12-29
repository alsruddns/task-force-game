#if TF_INTERNAL_QA
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQa45H()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            if (!Check45H(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null &&
                !TraitProfile.RegularProfileAllowed && command.PlayerSaves == null, "isolated player")) yield break;
            string account = profile.Encode();
            if (!Check45H(Press("Open Sandbox Mode") && Press("Enter Sandbox Session"), "sandbox entry")) yield break;
            yield return null;

            var input = command.GetComponent<RtsInputController>();
            var camera = input.CameraController;
            int rows = 0;
            if (!Check45H(Press("Open Sandbox Creature Catalog"), "creature catalog")) yield break;
            for (int grade = 1; grade <= 4; grade++)
            {
                if (grade > 1 && !Check45H(Press("Sandbox Creature LV" + grade), "catalog tier")) yield break;
                rows += Map01MonsterDesignCatalog.Definitions.Count(row => row.Grade == grade &&
                    GameObject.Find("Select Sandbox Creature " + row.Id) != null);
            }
            if (!Check45H(rows == 32 && Press("Select Sandbox Creature abyss-worm") &&
                Press("Place Sandbox Creature Preview"), "all rows and place")) yield break;
            yield return null;
            if (!Check45H(MapRoute.TryGround(MapRoute.Flat(CampfirePad) + Vector2.right * 4, out var stand) &&
                command.SandboxMember.Navigation.Agent.Warp(stand), "clear preview position")) yield break;
            camera.FocusMapPoint(CampfirePad);
            input.ConfirmSandboxMonsterPreview(camera.ViewCamera.WorldToScreenPoint(CampfirePad));
            yield return null;
            var preview = command.SandboxMonsterPreview;
            if (!Check45H(preview != null && command.SandboxMonsterPreviewId == "abyss-worm" &&
                preview.GetComponentInChildren<Renderer>() != null && preview.GetComponentInChildren<Collider>() == null &&
                preview.GetComponentInChildren<Combatant>() == null && preview.GetComponentInChildren<NavMeshAgent>() == null &&
                command.ActiveEncounter == null && Press("Open Sandbox Creature Catalog") &&
                Press("Clear Sandbox Creature Preview") && command.SandboxMonsterPreview == null &&
                Press("Close Sandbox Creature Catalog"), "noncombat preview and removal")) yield break;
            yield return null;
            if (!Check45H(Press("Reset Sandbox Session") && Press("Exit Sandbox Session") && Press("Close Sandbox Mode") &&
                command.SandboxMember == null && command.SandboxMonsterPreview == null && account == profile.Encode(),
                "sandbox cleanup and account isolation")) yield break;
            yield return null;

            if (!Check45H(DeployRosterForProbe(command, profile, 1) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming),
                "ordinary Map01 entry")) yield break;
            yield return null;
            var actor = command.SquadMembers[0];
            command.GetComponent<UnitSelection>().SelectSingle(actor, false);
            camera.FocusMapPoint(actor.transform.position + Vector3.forward * 40);
            var pose = camera.CaptureMatchPose();
            if (!Check45H(Press("Pause Match") && Press("Open Camera Bookmarks"), "bookmark menu")) yield break;
            GameObject.Find("Camera Bookmark Name").GetComponent<UnityEngine.UI.InputField>().text = "QA45H";
            if (!Check45H(Press("Add Camera Bookmark") && command.ActiveEncounter.CameraBookmarks.Entries.Count == 1,
                "store camera bookmark")) yield break;
            camera.ResetCamera();
            if (!Check45H(Press("Load Camera Bookmark") && camera.CaptureMatchPose().Equals(pose) &&
                command.GetComponent<UnitSelection>().Selected.Single() == actor, "recall camera only")) yield break;
            yield return null;

            var clinic = FindObjectsByType<EnvironmentPart>(FindObjectsSortMode.None)
                .SingleOrDefault(part => part.partId == "363eb983e1874f45b892318b49dd057a");
            var warehouse = FindObjectsByType<EnvironmentPart>(FindObjectsSortMode.None)
                .SingleOrDefault(part => part.partId == "39e6d12d63fc40fa8a8ad515ce3ac0b2");
            var route = new NavMeshPath();
            if (!Check45H(clinic != null && warehouse != null && Toggle(warehouse, "Warehouse door control") &&
                warehouse.PassageClosed && !clinic.PassageClosed, "independent authored doors")) yield break;
            var entrance = warehouse.transform.position;
            var inside = entrance + Vector3.forward * 8;
            if (!Check45H(MapRoute.TryGround(MapRoute.Flat(inside), out inside), "warehouse interior floor")) yield break;
            float until = Time.realtimeSinceStartup + 5;
            while (actor.Navigation.TryPlan(inside, route) && Time.realtimeSinceStartup < until) yield return null;
            if (!Check45H(!actor.Navigation.TryPlan(inside, route), "warehouse closed route")) yield break;

            int paths = 0, bridges = 0;
            foreach (var region in layout.regions)
            foreach (var shelter in layout.rescueCandidates)
            {
                if (!Check45H(MapRoute.TryGround(region.center, out var from) && MapRoute.TryGround(shelter, out var to) &&
                    actor.Navigation.Agent.Warp(from) && actor.Navigation.TryPlan(to, route), "region route")) yield break;
                paths++;
            }
            foreach (var bridge in layout.internalBridges.Concat(layout.outerBridges))
            {
                if (!Check45H(MapRoute.TryGround(bridge.from, out var from) && MapRoute.TryGround(bridge.to, out var to) &&
                    actor.Navigation.Agent.Warp(from) && actor.Navigation.TryPlan(to, route) &&
                    !NavMesh.Raycast(from, to, out _, NavMesh.AllAreas), "bridge route")) yield break;
                bridges++;
            }

            if (!Check45H(Toggle(warehouse, "Warehouse door control") && !warehouse.PassageClosed,
                "warehouse reopen")) yield break;
            until = Time.realtimeSinceStartup + 5;
            while (!actor.Navigation.TryPlan(inside, route) && Time.realtimeSinceStartup < until) yield return null;
            if (!Check45H(actor.Navigation.TryPlan(inside, route), "warehouse open route")) yield break;

            PointAt(inside);
            if (!Check45H(command.LastResult.Status == MoveCommandStatus.Success, "ordinary move inside")) yield break;
            until = Time.realtimeSinceStartup + 6;
            while (Vector3.Distance(actor.transform.position, inside) > .7f && Time.realtimeSinceStartup < until)
                yield return null;
            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming.Snapshot;
            roaming.stopped = false;
            if (!Check45H(encounter.Roaming.TryRestore(roaming), "checkpoint fixture state")) yield break;
            var checkpointStatus = encounter.CaptureCheckpoint(out var checkpoint);
            encounter.Roaming.Stop();
            if (!Check45H(Vector3.Distance(actor.transform.position, inside) <= .7f &&
                checkpointStatus == CheckpointStatus.Ok && checkpoint.cameraBookmarks.Length == 1 &&
                checkpoint.entities.environmentParts.Length == 2 && paths == 35 && bridges == 5,
                "arrival and checkpoint state")) yield break;
            Debug.Log($"TFQA45H_SMOKE pass=True cameraBookmarks=1 independentDoors=2 paths={paths} bridges={bridges} previewRows={rows}");
            Application.Quit(0);

            bool Toggle(EnvironmentPart door, string control)
            {
                if (!MapRoute.TryGround(MapRoute.Flat(door.transform.position + Vector3.back * 4), out var outside) ||
                    !actor.Navigation.Agent.Warp(outside)) return false;
                PointAt(door.transform.Find(control).position);
                return true;
            }

            void PointAt(Vector3 point)
            {
                camera.ViewCamera.transform.SetPositionAndRotation(point + Vector3.up * 135, Quaternion.Euler(90, 0, 0));
                Canvas.ForceUpdateCanvases();
                input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(point));
            }
        }

        private static bool Check45H(bool condition, string stage)
        {
            if (condition) return true;
            Debug.LogError("TFQA45H failed: " + stage);
            Application.Quit(2);
            return false;
        }
    }
}
#endif
