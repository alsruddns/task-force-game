using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool SupplySupportSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore13C") >= 0;

        internal static bool DeploySupplySupportFixture(UnitCommand command, TraitProfile profile)
        {
            command.ProbeProfile = profile;
            var panel = command.GetComponent<FormationPanel>();
            panel.UseTraitProfile(profile);
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name == null) return false;
            name.text = "Supply validation";
            return Press("Add Radio Operator (4 max)") && Press("Leader 1") && Press("Start combat");
        }

        internal static bool SetSupplyWeather(Encounter encounter, WeatherKind kind, int level)
        {
            var state = encounter.Weather.Snapshot;
            state.options.fixedKind = kind;
            state.options.fixedLevel = level;
            state.elapsed = 0;
            return encounter.RestoreWeather(state);
        }

        internal static bool TryFindSupplyFixtureYaw(Encounter encounter, Vector3 point, out float yaw)
        {
            for (yaw = 0; yaw < 360; yaw += 90)
                if (encounter.TryAimSupply(new SkillTarget(point, yaw: yaw), out _)) return true;
            return false;
        }

        internal static SkillResult AimSupplyFixture(UnitCommand command, Vector3 point, float yaw = 0)
        {
            if (!command.AuxiliarySkills && !Press("Toggle Skills")) return SkillResult.Unsupported;
            if (!Press("Skill E")) return SkillResult.Unsupported;
            var input = command.GetComponent<RtsInputController>();
            return input.AimingSkill ? input.SubmitAimedSkill(new SkillTarget(point, yaw: yaw)) : input.SkillInputResult;
        }

        private IEnumerator VerifySupplySupportPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            bool deployed = DeploySupplySupportFixture(command, new TraitProfile());
            yield return null;
            if (!deployed || command.ActiveEncounter == null)
            {
                Debug.LogError("TFCORE13C: radio formation failed.");
                Application.Quit(2);
                yield break;
            }

            var encounter = command.ActiveEncounter;
            var member = command.SquadMembers[0];
            var actor = member.GetComponent<Combatant>();
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(member, false);
            yield return null;
            bool selected = selection.Selected.Count == 1 && selection.Selected[0] == member;
            member.Progression.AwardExperience(1000);
            bool trained = Train(member, 4);
            bool weather = SetSupplyWeather(encounter, WeatherKind.Gust, 4);
            bool preparation = TryFindSupplyFixtureYaw(encounter, CampfirePad, out float yaw) &&
                AimSupplyFixture(command, CampfirePad, yaw) == SkillResult.Preparing;
            double now = Time.timeAsDouble;
            bool preview = member.SkillOrders.TrySupplyPreview(now, out var landing, out double remaining) &&
                Math.Abs(remaining - 5) < .01 && Math.Abs(Vector3.Distance(CampfirePad, landing) - 60) < .8;
            double energy = actor.Energy;
            member.SkillOrders.Advance(now + 4.99);
            bool waiting = encounter.SupplyCrates.All(crate => crate.Source != SupplySource.RadioSupport) && actor.Energy == energy;
            member.SkillOrders.Advance(now + 5.01);
            member.SkillOrders.Advance(now + 8);
            var rows = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
            bool delivered = rows.Length == 3 && rows.All(crate => Vector3.Distance(crate.Position, landing) < .1) &&
                Math.Abs(energy - actor.Energy - 50) < .01;
            bool pass = selected && trained && weather && preparation && preview && waiting && delivered;
            Debug.Log($"TFCORE13C: selected={selected}; training={trained}; gust={weather}; preparation={preparation}; preview={preview}; waiting={waiting}; delivered={delivered}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
