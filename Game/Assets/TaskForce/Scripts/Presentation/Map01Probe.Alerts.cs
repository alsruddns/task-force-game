using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool AlertsSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore11C") >= 0;

        internal static void PrepareAlertFixture(Encounter encounter)
        {
            const double target = 272;
            encounter.Evacuation.Advance(target - encounter.Evacuation.Elapsed);
            encounter.Weather.Advance(target - encounter.Weather.Snapshot.elapsed);
            encounter.AdvanceSurvivalWaves(target - encounter.SurvivalWaves.Snapshot.elapsed);
        }

        private IEnumerator VerifyAlertsPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfAlertSolo") >= 0 ? 1 : 8;
            bool deployed = DeployRosterForProbe(command, new TraitProfile(), count);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            if (!deployed || encounter?.SurvivalWaves == null || command.SquadMembers.Count != count)
            {
                Debug.LogError("TFCORE11C: roster or runtime unavailable.");
                Application.Quit(2);
                yield break;
            }
            bool initial = GameObject.Find("Weather Radio Message") != null && GameObject.Find("Wave Radio Message") == null &&
                GameObject.Find("Rescue ship marker") == null;
            PrepareAlertFixture(encounter);
            encounter.Evacuation.Advance(2700 - encounter.Evacuation.Elapsed);
            yield return null;
            bool shown = encounter.SurvivalWaves.Notice?.Wave == 1 && GameObject.Find("Wave Radio Message") != null &&
                GameObject.Find("Rescue ship marker") != null;
            bool menu = Press("Pause Match") && Press("Open Display Options") && Press("Display WaveRadio") &&
                Press("Display MapObjectives") && Press("Back from Display Options") && Press("Resume Match");
            yield return null;
            bool filtered = GameObject.Find("Wave Radio Message") == null && GameObject.Find("Rescue ship marker") == null &&
                GameObject.Find("Survival Wave Timer") != null && GameObject.Find("Evacuation Timing") != null;

            command.Display.Toggle(HudDisplay.WaveRadio);
            command.Display.Toggle(HudDisplay.MapObjectives);
            var weather = encounter.Weather.Snapshot;
            weather.elapsed = 592;
            weather.hasPlans = false;
            weather.options.fixedKind = WeatherKind.Tornado;
            weather.options.fixedLevel = 2;
            bool priority = encounter.RestoreWeather(weather);
            yield return null;
            priority &= GameObject.Find("Wave Radio Message") == null && GameObject.Find("Regional Weather Alert") != null &&
                GameObject.Find("Rescue ship marker") != null;
            command.Display.Toggle(HudDisplay.MapWeather);
            yield return null;
            priority &= GameObject.Find("Regional Weather Extent") == null && GameObject.Find("Regional Weather Alert") != null;
            encounter.AdvanceSurvivalWaves(300 - encounter.SurvivalWaves.Snapshot.elapsed);
            yield return null;
            bool started = encounter.SurvivalWaves.Notice == null && encounter.SurvivalWaves.Planned.Total == 304 &&
                GameObject.Find("Survival Wave Timer")?.GetComponent<Text>().text == UiText.Get("SurvivalWavesSpawning", 2, 5, 0, 1);
            bool pass = initial && shown && menu && filtered && priority && started;
            Debug.Log($"TFCORE11C: count={count}; initial={initial}; notice={shown}; filters={menu && filtered}; " +
                $"regionalPriority={priority}; started={started}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
