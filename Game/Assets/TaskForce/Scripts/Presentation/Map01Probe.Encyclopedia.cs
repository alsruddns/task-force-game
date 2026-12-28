using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool EncyclopediaSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore13A") >= 0;

        internal static bool AcquireEncyclopediaTreatment(UnitCommand command)
        {
            var encounter = command.ActiveEncounter;
            var unit = command.SquadMembers[0];
            var crate = new SupplyCrate(unit.transform.position, command.EncyclopediaEquipment.Supplies.treatment, 3.5f);
            ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, crate);
            return encounter.TakeTargetedSupply(unit, crate, crate.Revision) == SupplyActionResult.Collected;
        }

        private IEnumerator VerifyEncyclopediaPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            bool browsed = Press("Formation Encyclopedia") && TitleAt(0) == "?" &&
                DisplayMenuFits(new Vector2(960, 720)) && DisplayMenuFits(new Vector2(2560, 1440)) &&
                Press("Encyclopedia Tab 2") &&
                DetailContains(UiText.Get("EncyclopediaDefaultRole")) &&
                Press("Encyclopedia Tab 3") &&
                DetailContains(UiText.Get("EncyclopediaXpUnlock", CommonTraits.Find(CommonTrait.LastStand).UnlockExperience)) &&
                Press("Encyclopedia Tab 4") && DetailContains(UiText.Get("EncyclopediaSkinPending")) &&
                Press("Encyclopedia Back");
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfGuideSolo") >= 0 ? 1 : 8;
            bool deployed = browsed && DeployRosterForProbe(command, profile, count);
            yield return null;
            yield return null;
            bool acquired = deployed && AcquireEncyclopediaTreatment(command) &&
                profile.Encyclopedia.KnowsItem(command.TreatmentId);
            bool paused = acquired && Press("Pause Match") && Press("Open Encyclopedia") &&
                Time.timeScale == 0 && !command.AcceptsWorldInput &&
                TitleAt(0) == UiText.Get("ItemTreatment") && DetailContains(UiText.Get("EncyclopediaCarried"));
            bool returned = paused && Press("Encyclopedia Back") && Press("Resume Match") && Time.timeScale == 1;
            bool passed = returned && command.SquadMembers.Count == count && profile.Experience == 0;
            Debug.Log($"TFCORE13A: members={count}; formationGuide={browsed}; acquired={acquired}; pauseGuide={paused}; back={returned}; pass={passed}.");
            Application.Quit(passed ? 0 : 2);
        }

        internal static string TitleAt(int index) =>
            GameObject.Find("Encyclopedia Entry " + index)?.GetComponentInChildren<Text>()?.text;

        internal static bool DetailContains(string text) =>
            GameObject.Find("Encyclopedia Details")?.GetComponent<Text>().text.Contains(text, StringComparison.Ordinal) == true;
    }
}
