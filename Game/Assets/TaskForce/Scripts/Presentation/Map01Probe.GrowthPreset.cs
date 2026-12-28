using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool GrowthPresetSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore10C") >= 0;

        internal static bool ConfigureGrowthPresetProbe(UnitCommand command, TraitProfile profile, string key)
        {
            var panel = command.GetComponent<FormationPanel>();
            panel.GrowthPresetKey = key;
            if (!PrepareRosterProbe(command, profile, 8) || !Press("Formation Plan 1")) return false;
            bool first = PlanCaption("Growth Plan Auto") == UiText.Get("PlanOff") &&
                ChooseGrowthCell("Growth Plan AP 1", "AP " + UiText.Get("PlanHealth")) &&
                ChooseGrowthCell("Growth Plan AP 2", "AP " + UiText.Get("PlanEnergy")) &&
                ChooseGrowthCell("Growth Plan SP 1", "SP R") && ChooseGrowthCell("Growth Plan SP 2", "SP Q");
            for (int level = 3; level <= 6 && first; level++)
                first = ChooseGrowthCell($"Growth Plan AP {level}", "AP —") && ChooseGrowthCell($"Growth Plan SP {level}", "SP —");
            first = first && Press("Growth Plan Auto") && FitsRosterViewport("Growth Plan Card");
            if (!first || !Press("Growth Plan Close") || !Press("Formation Plan 2")) return false;
            bool second = PlanCaption("Growth Plan Auto") == UiText.Get("PlanOff") &&
                ChooseGrowthCell("Growth Plan AP 1", "AP " + UiText.Get("PlanMobility"));
            return second && Press("Growth Plan Close") && Press("Save Squad Preset");
        }

        private static string PlanCaption(string name) =>
            GameObject.Find(name)?.GetComponentInChildren<Text>()?.text;

        private static bool ChooseGrowthCell(string name, string caption)
        {
            for (int count = 0; count <= GrowthInvestment.AttributeCount; count++)
            {
                if (PlanCaption(name) == caption) return true;
                if (!Press(name)) return false;
            }
            return false;
        }

        private IEnumerator VerifyGrowthPresetPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            var regular = PlayerPrefs.GetString(SquadGrowthPreset.RosterKey);
            string key = "taskforce.qa-10c." + Guid.NewGuid().ToString("N");
            string directory = Path.Combine(Path.GetTempPath(), "TaskForce-Growth-" + Guid.NewGuid().ToString("N"));
            command.UseIsolatedSaves(directory);
            bool preset = ConfigureGrowthPresetProbe(command, profile, key) &&
                Press("Formation Plan 1") && Press("Growth Plan Auto") && Press("Growth Plan Close") && Press("Load Squad Preset");
            bool deployed = preset && Press("Start combat");
            yield return null;
            yield return null;
            var unit = deployed ? command.SquadMembers[0] : null;
            var other = deployed ? command.SquadMembers[1] : null;
            var progress = unit?.Progression;
            bool independent = progress?.AttributeRank(GrowthAttribute.Health) == 1 &&
                unit.AutoGrowth.SkillHold == (1, InvestmentResult.LevelLocked) &&
                !other.AutoGrowth.Plan.Enabled && other.AutoGrowth.Plan.Choice(false, 0) == (int)GrowthAttribute.Mobility + 1 &&
                other.Progression.AttributePoints == 1;
            if (independent && GameObject.Find("Select member 1") == null) Press("Toggle squad roster");
            bool opened = independent && Press("Select member 1") && Press("Unit Details Button") &&
                Press("Growth Panel Button") && FitsRosterViewport("Unit Growth") &&
                Press("Open Growth Plan") && FitsRosterViewport("Growth Plan Card");
            bool toggled = false, invested = false, manual = false;
            if (opened && Press("Growth Plan Auto"))
            {
                progress.AwardExperience(100);
                toggled = !unit.AutoGrowth.Plan.Enabled && progress.AttributePoints == 1 &&
                    Press("Growth Plan Auto") && progress.AttributeRank(GrowthAttribute.Energy) == 1;
                progress.AwardExperience(900);
                invested = progress.Level == 6 && progress.SkillRank(GrowthSkill.R) == 1 &&
                    progress.SkillRank(GrowthSkill.Q) == 1 && progress.SkillPoints == 4 &&
                    !Press("Growth Plan SP 1");
                manual = Press("Growth Plan Close") && Press("Growth AP Tab") && Press("Invest Health") &&
                    progress.AttributeRank(GrowthAttribute.Health) == 2;
            }
            bool saved = manual && Press("Pause Match") && Press("Create Match Save") && Press("Confirm Match Save") &&
                command.PlayerSaves.List(MatchSaveType.Manual, out var saves) == CheckpointStatus.Ok && saves.Count == 1 &&
                command.PlayerSaves.Read(MatchSaveType.Manual, saves[0].Id, false, profile, out var state) == CheckpointStatus.Ok &&
                state.squad.members.Length == 8 && state.squad.members[0].plan.Enabled &&
                state.squad.members[0].spentSp[0] && state.squad.members[0].spentSp[1] && !state.squad.members[1].plan.Enabled;

            bool pass = preset && independent && opened && toggled && invested && manual && saved &&
                regular == PlayerPrefs.GetString(SquadGrowthPreset.RosterKey);
            Debug.Log($"TFCORE10C: viewport={Screen.width}x{Screen.height}; preset={preset}; independent={independent}; UI={opened}; " +
                $"toggle={toggled}; investment={invested}; manual={manual}; saved={saved}; pass={pass}.");
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            if (Directory.Exists(directory))
            {
                foreach (var folder in Directory.GetDirectories(directory))
                {
                    foreach (var file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
                Directory.Delete(directory);
            }
            Application.Quit(pass ? 0 : 2);
        }
    }
}
