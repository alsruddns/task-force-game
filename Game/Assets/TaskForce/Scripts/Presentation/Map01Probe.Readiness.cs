using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool ReadinessSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore12A") >= 0;

        private IEnumerator VerifyReadinessPlayer()
        {
            yield return null;
            if (!Application.isBatchMode ||
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Debug.LogError("TFCORE12A requires -batchmode -nographics.");
                Application.Quit(2);
                yield break;
            }

            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            string beforeProfile = PlayerPrefs.GetString(TraitProfile.SaveKey);
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Readiness-" + Guid.NewGuid().ToString("N"));
            command.UseIsolatedSaves(folder);
            bool deployed = DeployRosterForProbe(command, profile, 8);
            float originalScale = Time.timeScale;
            Time.timeScale = 0;
            yield return null;

            bool pass = false;
            try
            {
                RequireReadiness(deployed && command.SquadMembers.Count == 8 &&
                    command.ActiveEncounter?.IsProductionSurvival == true, "production formation");
                RunReadinessTimeline(command, profile);
                RequireReadiness(PlayerPrefs.GetString(TraitProfile.SaveKey) == beforeProfile, "profile isolation");
                pass = true;
            }
            catch (InvalidOperationException error)
            {
                Debug.LogError("TFCORE12A: " + error.Message);
            }
            finally
            {
                Time.timeScale = originalScale;
                foreach (MatchSaveType type in Enum.GetValues(typeof(MatchSaveType)))
                    if (command.PlayerSaves.List(type, out var slots) == CheckpointStatus.Ok)
                        foreach (var slot in slots)
                            command.PlayerSaves.Delete(type, slot.Id);
            }
            Debug.Log($"TFCORE12A: pass={pass}; kind=headless-clock-and-counting-sinks.");
            Application.Quit(pass ? 0 : 2);
        }

        private static void RunReadinessTimeline(UnitCommand command, TraitProfile profile)
        {
            var encounter = command.ActiveEncounter;
            var waves = encounter.SurvivalWaves;
            var roaming = encounter.Roaming;
            var weather = encounter.Weather;
            var evacuation = encounter.Evacuation;
            var autosaves = new MatchAutosaves(0, 0, command.PlayerSaves.RecoveryMinutes);
            int savedWave = 0, savedRecovery = 0;
            string manualSlot = null;
            int[] cumulative = { 304, 816, 1426, 2189, 3085, 4124, 5296, 6621, 8199, 10699 };
            WeatherCycle.WeatherEvent forecast = default;
            Debug.Log($"TFCORE12A t=0: squad=8; weather={weather.Active.Kind}; roamPlanned={roaming.Planned}; rescue={evacuation.Phase}.");
            RequireReadiness(weather.Radio.Kind == WeatherCycle.RadioMessageKind.Current &&
                roaming.Planned == 300 && waves.Wave == 0 && evacuation.Phase == EvacuationPhase.Hidden, "launch state");
            string rescueId = evacuation.Snapshot.siteId;

            for (int seconds = 60; seconds <= 3300; seconds += 60)
            {
                evacuation.Advance(seconds - evacuation.Elapsed);
                weather.Advance(seconds - weather.Snapshot.elapsed);
                encounter.WorldTime.Advance(60);

                if (seconds <= 3000)
                {
                    AdvanceReadinessRoaming(roaming, seconds);
                    RequireReadiness(roaming.Planned == 300 + seconds / 120 * 100 &&
                        roaming.Snapshot.processed == roaming.Planned, $"roaming at {seconds}");
                }

                // At minute 5 capture real, restorable state before accepting virtual wave requests.
                if (seconds <= 300)
                {
                    waves.Advance(seconds - waves.Snapshot.elapsed, _ => false);
                    if (seconds is 180 or 300)
                        autosaves.Tick(seconds, waves.Wave, command.PlayerSaves.RecoveryMinutes, type =>
                        {
                            if (command.PlayerSaves.Save(encounter, type, "Readiness " + type) != CheckpointStatus.Ok)
                                return false;
                            if (type == MatchSaveType.Wave) savedWave++;
                            if (type == MatchSaveType.Recovery) savedRecovery++;
                            return true;
                        });
                    if (seconds == 300)
                    {
                        manualSlot = SaveReadinessCheckpoint(command, profile, encounter);
                        RequireReadiness(savedWave == 1 && savedRecovery == 1, "autosave triggers at 180s and 300s");
                        Debug.Log("TFCORE12A t=300: manual slot captured; recovery=1; wave autosave=1.");
                    }
                }

                AdvanceReadinessWaves(waves, seconds);
                if (seconds is <= 3000 && seconds % 300 == 0)
                {
                    int expected = seconds / 300;
                    RequireReadiness(waves.Wave == expected && waves.Planned.Total == cumulative[expected - 1],
                        $"wave plan at {seconds}");
                    Debug.Log($"TFCORE12A t={seconds}: wave={waves.Wave}; planned={waves.Planned.Total}; " +
                        $"countedSoFar={waves.Generated.Total}; roamPlanned={roaming.Planned}.");
                }

                if (seconds % 600 == 540)
                {
                    RequireReadiness(weather.Radio.Kind == WeatherCycle.RadioMessageKind.Forecast, $"forecast at {seconds}");
                    forecast = weather.Radio.Weather;
                    Debug.Log($"TFCORE12A t={seconds}: forecast={forecast.Kind}; region={forecast.RegionId ?? "global"}.");
                }
                if (seconds % 600 == 0)
                {
                    var active = weather.Active;
                    RequireReadiness(active.Kind == forecast.Kind && active.Level == forecast.Level &&
                        active.RegionId == forecast.RegionId && active.PathSeed == forecast.PathSeed,
                        $"foreknown weather at {seconds}");
                }

                if (seconds is 2640 or 2700 or 2940 or 3000 or 3240)
                {
                    var phase = seconds < 2700 ? EvacuationPhase.Hidden :
                        seconds < 3000 ? EvacuationPhase.Incoming : EvacuationPhase.Boarding;
                    RequireReadiness(!string.IsNullOrEmpty(rescueId) && evacuation.Phase == phase &&
                        evacuation.VisibleSiteId == (seconds < 2700 ? null : rescueId) &&
                        evacuation.CanBoard == (seconds >= 3000), $"rescue clock at {seconds}");
                    Debug.Log($"TFCORE12A t={seconds}: rescue={phase}; site={evacuation.VisibleSiteId ?? "hidden"}.");
                }
            }

            RequireReadiness(!evacuation.CanBoard && evacuation.DeadlineReached &&
                waves.Complete && waves.Generated.Equals(new WaveGradeCounts(8900, 1655, 99, 45)) &&
                roaming.Planned == 2800 && roaming.Skipped == 2800 && roaming.Created == 0, "final totals");
            encounter.ResolveMapEvacuation();
            var result = encounter.CompletedSurvival;
            RequireReadiness(result?.Valid == true && result.elapsedMilliseconds == 3300000 &&
                result.outcome == EvacuationOutcome.Failed && result.Extracted == 0 && result.finalWave == 10 &&
                result.waveCreated == waves.Generated.Total && result.roamingCreated == 0 &&
                encounter.Settlement != null && profile.ExactExperience == 110m, "deadline settlement");
            RequireReadiness(waves.Stopped && roaming.Stopped && weather.Snapshot.ended &&
                ReferenceEquals(profile.Settle(result), encounter.Settlement) && profile.MatchHistoryCount == 1 &&
                command.PlayerSaves.Read(MatchSaveType.Manual, manualSlot, false, profile, out _) == CheckpointStatus.Ended &&
                command.PlayerSaves.Save(encounter, MatchSaveType.Manual, "Closed run") == CheckpointStatus.Ended,
                "closed slot and single settlement");
            Debug.Log("TFCORE12A t=3300: wave=10; waveCounted=10699; roamSkippedByFixture=2800; " +
                "actualSpawnedDuringSweep=0; outcome=Failed; xp=110; closedSlot=Ended; settlements=1.");
        }

        private static string SaveReadinessCheckpoint(UnitCommand command, TraitProfile profile, Encounter encounter)
        {
            RequireReadiness(Press("Pause Match") && Press("Create Match Save") && Press("Confirm Match Save"), "manual save UI");
            RequireReadiness(command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok &&
                slots.Count == 1, "manual slot");
            string id = slots[0].Id;
            RequireReadiness(command.PlayerSaves.Read(MatchSaveType.Manual, id, false, profile, out var saved) == CheckpointStatus.Ok &&
                saved.CanResume && saved.runId == encounter.RunId && saved.elapsed == 300 &&
                encounter.PreviewCheckpoint(saved, out var preview) == CheckpointStatus.Ok &&
                preview.Waves.Wave == 1 && preview.Roaming.Planned == 500 && preview.Evacuation.Phase == EvacuationPhase.Hidden,
                "checkpoint preview at first wave");
            RequireReadiness(Press("Resume Match"), "resume button");
            return id;
        }

        private static void AdvanceReadinessWaves(SurvivalWaveRun waves, int seconds)
        {
            int prior;
            double step = Math.Max(.0000001, seconds - waves.Snapshot.elapsed);
            do
            {
                prior = waves.Generated.Total;
                waves.Advance(step, _ => true);
                step = .0000001;
            }
            while (waves.Generated.Total > prior);
        }

        private static void AdvanceReadinessRoaming(RoamingRun roaming, int seconds)
        {
            roaming.Advance(Math.Max(.0000001, seconds - roaming.Elapsed), _ => RoamingBlock.Visible);
            for (int step = 0; step < 100 && roaming.Snapshot.processed < roaming.Planned; step++)
                roaming.Advance(.0000001, _ => RoamingBlock.Visible);
        }

        private static void RequireReadiness(bool passed, string stage)
        {
            if (!passed) throw new InvalidOperationException("Readiness check failed at " + stage + ".");
        }
    }
}
