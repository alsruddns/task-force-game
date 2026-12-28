using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool CheckpointSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore08A") >= 0;

        internal static bool PrepareCheckpointFixture(Encounter encounter, Map01Layout layout)
        {
            encounter.StartMapEvacuation(layout, new MapEvacuationSettings
            {
                revealSeconds = 500, arrivalSeconds = 600, closeSeconds = 900
            });
            var weather = encounter.Weather.Snapshot;
            weather.elapsed = 0;
            weather.hasPlans = false;
            weather.options.fixedKind = WeatherKind.Tornado;
            weather.options.fixedLevel = 2;
            if (!encounter.RestoreWeather(weather)) return false;

            const double target = 592;
            encounter.Evacuation.Advance(target);
            encounter.WorldTime.Advance(target);
            encounter.Weather.Advance(target);
            encounter.AdvanceSurvivalWaves(target - encounter.SurvivalWaves.Snapshot.elapsed);
            encounter.AdvanceRoaming(target - encounter.Roaming.Elapsed);
            encounter.SquadCombatants[0].ReceiveDirectHealthDamage(7);
            return true;
        }

        internal static bool CheckpointPreviewMatches(Encounter encounter, MapMatchCheckpoint saved)
        {
            var sourceWeather = encounter.Weather.Snapshot;
            var sourceWorld = encounter.WorldTime.Snapshot;
            var sourceWaves = encounter.SurvivalWaves.Snapshot;
            var sourceRoam = encounter.Roaming.Snapshot;
            var sourceEvac = encounter.Evacuation.Snapshot;
            int sourceActors = encounter.Actors.Count;
            if (encounter.PreviewCheckpoint(saved, out var a) != CheckpointStatus.Ok ||
                encounter.PreviewCheckpoint(saved, out var b) != CheckpointStatus.Ok ||
                a.RunId != saved.runId || saved.CanResume || a.Statistics.members[0].received.hp != 7 ||
                a.Evacuation.Phase != EvacuationPhase.Incoming || a.Evacuation.VisibleSiteId != saved.evacuation.siteId ||
                a.Weather.Radio.Kind != WeatherCycle.RadioMessageKind.Forecast || a.Weather.Warning.Level != 2 ||
                a.World.Snapshot.cycleSeconds != saved.world.cycleSeconds || a.Waves.Generated.Total <= 0 ||
                a.Waves.Generated.Total != saved.waves.generated.Total || a.Roaming.Created != saved.roaming.spawned)
                return false;

            (string point, string monster)? waveA = null, waveB = null;
            int? roamA = null, roamB = null;
            a.Waves.Advance(1, request => { waveA = (request.Point.Id, request.Monster.Id); return false; });
            b.Waves.Advance(1, request => { waveB = (request.Point.Id, request.Monster.Id); return false; });
            a.Roaming.Advance(1, request => { roamA ??= request.SiteSeed; return RoamingBlock.Visible; });
            b.Roaming.Advance(1, request => { roamB ??= request.SiteSeed; return RoamingBlock.Visible; });
            a.AdvanceWeather(8);
            b.AdvanceWeather(8);
            a.Evacuation.Advance(8);
            return waveA.HasValue && waveA == waveB && roamA.HasValue && roamA == roamB &&
                a.Regional.ActiveCount == 2 && a.Regional.Positions[0] == b.Regional.Positions[0] &&
                a.Weather.Active.RegionId == saved.weather.nextPlan.regionId &&
                a.Weather.Active.PathSeed == saved.weather.nextPlan.pathSeed &&
                a.Evacuation.Phase == EvacuationPhase.Boarding && a.Evacuation.CanBoard &&
                encounter.Actors.Count == sourceActors && encounter.Weather.Snapshot.elapsed == sourceWeather.elapsed &&
                encounter.WorldTime.Snapshot.cycleSeconds == sourceWorld.cycleSeconds &&
                encounter.SurvivalWaves.Snapshot.issued == sourceWaves.issued &&
                encounter.Roaming.Snapshot.processed == sourceRoam.processed && encounter.Evacuation.Elapsed == sourceEvac.elapsed;
        }

        private IEnumerator VerifyCheckpointPlayer()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            int slotArg = Array.IndexOf(args, "-tfCheckpointSlot");
            if (slotArg < 0 || slotArg + 1 >= args.Length || !Guid.TryParseExact(args[slotArg + 1], "N", out var key) ||
                TraitProfile.RegularProfileAllowed)
            {
                Debug.LogError("TFCORE08A requires an isolated checkpoint fixture ID.");
                Application.Quit(2);
                yield break;
            }
            string id = key.ToString("N");
            bool squadMode = SquadCheckpointSmokeRequested;
            bool worldMode = WorldCheckpointSmokeRequested;
            string prefix = worldMode ? "TaskForce-world-" : squadMode ? "TaskForce-squad-" : "TaskForce-checkpoint-";
            string temp = Path.Combine(Path.GetTempPath(), prefix + id);
            bool reopen = Array.IndexOf(args, "-tfCheckpointReplay") >= 0;
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var profile = new TraitProfile();
            var command = GetComponent<UnitCommand>();
            command.ProbeProfile = profile;
            bool deployed = Press("Use default squad");
            yield return null;

            var encounter = command.ActiveEncounter;
            var store = new MatchCheckpointStore(temp);
            bool saved = reopen;
            if (!reopen && deployed && !Directory.Exists(temp) &&
                (worldMode ? PrepareWorldCheckpointFixture(command, layout) :
                    squadMode ? PrepareSquadCheckpointFixture(command, layout) : PrepareCheckpointFixture(encounter, layout)))
                saved = encounter.CaptureCheckpoint(out var checkpoint) == CheckpointStatus.Ok &&
                    store.Write(id, checkpoint) == CheckpointStatus.Ok;
            var read = store.Read(id, out var loaded);
            int expectedSurvivors = (encounter?.SquadCombatants.Count ?? 0) - (squadMode ? 2 : 0);
            bool metadata = store.List(out var entries) == CheckpointStatus.Ok && entries.Count == 1 &&
                entries[0].Map == SurvivalMatchRecord.MapId && entries[0].Surviving == expectedSurvivors && !entries[0].CanResume;
            bool preview = deployed && read == CheckpointStatus.Ok &&
                (worldMode ? WorldCheckpointMatches(encounter, loaded) :
                    squadMode ? SquadCheckpointMatches(encounter, loaded) : CheckpointPreviewMatches(encounter, loaded));
            bool rewardOnce = reopen;
            if (!reopen && preview)
            {
                encounter.Evacuation.Advance(900);
                encounter.ResolveMapEvacuation();
                var settlement = encounter.Settlement;
                rewardOnce = settlement?.match.runId == loaded.runId && ReferenceEquals(profile.Settle(settlement.match), settlement) &&
                    profile.MatchHistoryCount == 1 && encounter.CaptureCheckpoint(out _) == CheckpointStatus.Ended;
            }
            bool isolated = regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
            bool passed = saved && metadata && preview && rewardOnce && isolated;
            Debug.Log($"TFCORE{(worldMode ? "08B2" : squadMode ? "08B1" : "08A")} replay={reopen} saved={saved} metadata={metadata} preview={preview} rewardOnce={rewardOnce} isolated={isolated} pass={passed}");
            Application.Quit(passed ? 0 : 2);
        }
    }
}
