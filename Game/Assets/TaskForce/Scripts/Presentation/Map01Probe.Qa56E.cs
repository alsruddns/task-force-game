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
        private IEnumerator VerifyQa56E()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            if (!Check(!TraitProfile.RegularProfileAllowed && command.PlayerSaves == null && !command.QaRolePreview &&
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null, "isolated player")) yield break;
            command.GetComponent<FormationPanel>().UseTraitProfile(new TraitProfile());
            if (!Check(DeployAutoMedicalProbe(1) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming),
                "isolated support roster")) yield break;

            var encounter = command.ActiveEncounter;
            var member = command.SquadMembers.Single();
            GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return null;
            yield return null;
            var hud = FindFirstObjectByType<PrototypeHud>();
            var progress = member.Progression;
            if (!Check(hud.ToggleSkillInvestment() &&
                Label("Growth Points") == UiText.Get("GrowthPoints", member.name, progress.Level, progress.AttributePoints, progress.SkillPoints) &&
                Label("Invest R") == UiText.Get("GrowthSkillLevelGate", GrowthInvestment.RequiredLevel(GrowthSkill.R, 0)) &&
                Press("Invest Q") && progress.SkillRank(GrowthSkill.Q) == 1 &&
                Label("Invest Q") == UiText.Get("GrowthNoSkillPoints"), "support investment HUD")) yield break;
            hud.ToggleSkillInvestment();

            var energy = InventoryCatalog.FindPickup("energy");
            var items = Enumerable.Range(0, energy.StackLimit).Select(_ => new ItemInstance(energy)).ToArray();
            if (!Check(member.Inventory.TryReceiveLoose(items) && member.Inventory.MoveGeneral(0, 2, 1) &&
                Press("Inventory Sort") && member.Inventory.ItemsAt(0).SequenceEqual(items.Skip(1).Concat(items.Take(1))) &&
                member.Inventory.Quantity(2) == 0, "recovery stack sort")) yield break;

            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            Vector3 direction = (layout.timingEnd - layout.timingStart).normalized;
            double now = Time.timeAsDouble;
            if (!Check(TryCalibrationGround(member.Navigation, layout.timingStart, out var takeoff) &&
                TryCalibrationGround(member.Navigation, layout.timingStart + direction * 5, out var landing) &&
                member.Navigation.Agent.Warp(takeoff) &&
                !encounter.PlacementFloors.TryGeneralJump(member, takeoff + direction * 20, now) &&
                encounter.PlacementFloors.TryGeneralJump(member, landing, now) &&
                Vector3.Distance(member.transform.position, landing) < .2f && !member.Navigation.GeneralJumpReady(now),
                "same-floor jump bounds and cooldown")) yield break;

            var site = encounter.SideObjectives.Sites.Single(value => value.Id == SurvivalObjectiveRules.Rescue);
            var run = encounter.Evacuation;
            run.Advance(site.AvailableAt - run.Elapsed);
            if (!Check(run.VisibleSite == null && ApproachObjective(command, site), "contact fixture and hidden ship")) yield break;
            yield return null;
            if (!Check(Press("Side objective 1") && site.Completed &&
                Label("Side objective 1").Contains(UiText.Get("ObjectiveAlphaContact")),
                "community objective contact")) yield break;
            run.Advance(2700 - run.Elapsed);
            yield return null;
            if (!Check(Label("Side objective 1").Contains(UiText.Get("ObjectiveAlphaShipIncoming")),
                "published ship state")) yield break;
            run.Advance(3000 - run.Elapsed);
            yield return null;
            if (!Check(Label("Side objective 1").Contains(UiText.Get("ObjectiveAlphaBoarding")) &&
                encounter.SideObjectives.Capture().SequenceEqual(new[] { site.Id }),
                "boarding available and single completion")) yield break;

            Debug.Log("TFQA56E_UI pass=True growth=medic recovery=3 jump=same-floor objective=contact/incoming/boarding isolated=True");
            Application.Quit(0);

            static string Label(string name) => GameObject.Find(name)?.GetComponentInChildren<Text>()?.text ?? "";

            static bool Check(bool passed, string step)
            {
                if (!passed)
                {
                    Debug.LogError("TFQA56E_UI failure: " + step);
                    Application.Quit(2);
                }
                return passed;
            }
        }
    }
}
#endif
