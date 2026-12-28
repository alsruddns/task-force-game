using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool AccountSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore14B") >= 0;

        internal static TraitProfile AccountFixture()
        {
            var profile = new TraitProfile(300);
            var match = new SurvivalMatchRecord
            {
                runId = Guid.NewGuid().ToString("N"), endedUtcTicks = DateTime.UtcNow.Ticks, elapsedMilliseconds = 3000000,
                difficulty = WeatherDifficulty.Normal, finalWave = 10, outcome = EvacuationOutcome.All,
                members = new[]
                {
                    new MatchMemberRecord { id = 1, name = "Reader", role = "rifleman", label = "Rifleman", level = 1,
                        state = EvacuationMemberState.Extracted }
                }
            };
            match.detailedStatistics = JsonUtility.ToJson(new MatchStatisticsSnapshot
            {
                team = new MemberMatchStats { aliveSeconds = 3000 },
                members = new[] { new MemberMatchStats { id = 1, aliveSeconds = 3000 } },
                environmentMonsters = new MatchImpact[MatchStatistics.GradeBuckets]
            });
            profile.Settle(match);
            profile.TryPurchase(CommonTrait.ResourceRecovery);
            return TraitProfile.Decode(profile.Encode());
        }

        internal static bool AccountPageFits() =>
            DisplayMenuFits(new Vector2(960, 720)) && DisplayMenuFits(new Vector2(1920, 1080)) &&
            DisplayMenuFits(new Vector2(2560, 1440));

        internal static string AccountText(string name) => GameObject.Find(name)?.GetComponent<Text>()?.text ?? "";

        private IEnumerator VerifyAccountPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var formation = GetComponent<FormationPanel>();
            var profile = AccountFixture();
            formation.UseTraitProfile(profile);
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            string encoded = profile.Encode();
            bool opened = Press("Formation Account Profile");
            bool overview = opened && AccountPageFits() && AccountText("Account Profile Text").Contains(
                UiText.Get("AccountXp", SurvivalSettlementText.Experience(profile.ExactExperience))) &&
                AccountText("Development Version") == UiText.Get("AccountDevelopmentVersion", Application.version);
            bool traits = Press("Profile Tab 2") && AccountPageFits() &&
                AccountText("Account Profile Text").Contains(UiText.Get(CommonTraits.Find(CommonTrait.ResourceRecovery).LabelKey));
            bool updates = Press("Open Update History") && Press("Update Category 2") && AccountPageFits() &&
                AccountText("Update History Text").Contains("60/90/120/150") && Press("Account Back") &&
                Press("Open Update History") && AccountText("Update History Text").Contains(UiText.Get("UpdatesMap01"));
            bool history = Press("Account Back") && Press("Profile Match History") &&
                Press("Open History Statistics") && AccountText("Statistics Text").Contains(UiText.Get("StatisticsRecovery")) &&
                Press("Statistics Close") && Press("Close Match History");
            bool deployed = DeployRosterForProbe(command, profile, 1);
            yield return null;
            yield return null;
            bool paused = deployed && Press("Pause Match") && Press("Pause Update History") &&
                !command.AcceptsWorldInput && Time.timeScale == 0 && AccountPageFits();
            bool resumed = paused && Press("Account Back") && Press("Resume Match") && Time.timeScale > 0;
            bool pass = overview && traits && updates && history && resumed && profile.Encode() == encoded &&
                PlayerPrefs.GetString(TraitProfile.SaveKey) == regular;
            Debug.Log($"TFCORE14B: profile={overview}; traits={traits}; updates={updates}; history={history}; pause={paused}; resume={resumed}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
