using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool ResumeSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore08B3") >= 0;

        internal static bool PrepareResumeFixture(UnitCommand command, Map01Layout layout, bool boarded)
        {
            var encounter = command.ActiveEncounter;
            if (!PrepareWorldCheckpointFixture(command, layout)) return false;
            encounter.StartMapEvacuation(layout);
            var wave = encounter.SurvivalWaves;
            double checkpointAt = boarded ? 3000 : 2940;
            // Count prior wave requests without creating thousands of scene actors.
            var issued = new int[5];
            while (wave.Snapshot.nextRow < 9)
            {
                int previous = wave.Generated.Total;
                wave.Advance(Math.Max(.001, 2900 - wave.Snapshot.elapsed), request =>
                {
                    if (request.Wave == 10) return false;
                    issued[request.Grade]++;
                    return true;
                });
                if (previous == wave.Generated.Total) return false;
            }
            for (int grade = 1; grade <= 4; grade++)
                for (int index = 0; index < issued[grade]; index++) wave.RecordDefeat(grade);

            encounter.Evacuation.Advance(checkpointAt);
            if (boarded)
            {
                encounter.AdvanceSurvivalWaves(3000 - wave.Snapshot.elapsed);
                if (!PlaceAtRescue(encounter, 0) ||
                    encounter.BoardRescue(encounter.SquadCombatants[0].InstallationOwner) != SkillResult.Applied) return false;
            }
            int actorIndex = boarded ? 1 : 0;
            var unit = encounter.SquadCombatants[actorIndex].InstallationOwner;
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(unit, false);
            if (!unit.Navigation.TrySpawnPosition(unit.transform.position + Vector3.right * 40, .2f, out var waypoint)) return false;
            command.QueueSelectedMove(waypoint);
            return unit.SkillOrders.Pending == 1;
        }

        internal static string FinishResumeFixture(Encounter encounter, EvacuationOutcome expected)
        {
            var waves = encounter.SurvivalWaves;
            if (encounter.Evacuation.Elapsed < 3000)
            {
                encounter.AdvanceSurvivalWaves(3000 - waves.Snapshot.elapsed);
                encounter.Evacuation.Advance(3000 - encounter.Evacuation.Elapsed);
            }
            if (waves.Snapshot.nextRow != 9 || waves.Snapshot.issued != 1 ||
                encounter.Actors.Count(actor => actor.Alive && actor.SpawnWave == 10) != 1) return null;
            var site = encounter.Evacuation.VisibleSiteId;
            for (int index = 0; index < encounter.SquadCombatants.Count; index++)
            {
                var actor = encounter.SquadCombatants[index];
                if (actor.InstallationOwner.HasExtracted || expected == EvacuationOutcome.Failed ||
                    (expected == EvacuationOutcome.Partial && index > 0)) continue;
                if (!PlaceAtRescue(encounter, index) ||
                    encounter.BoardRescue(actor.InstallationOwner) != SkillResult.Applied) return null;
            }
            if (!encounter.MatchEnded)
            {
                encounter.Evacuation.Advance(3300 - encounter.Evacuation.Elapsed);
                encounter.ResolveMapEvacuation();
            }

            var result = encounter.CompletedSurvival;
            if (result == null || encounter.Evacuation.Result.Outcome != expected ||
                !ReferenceEquals(encounter.Settlement?.match, result)) return null;
            var equivalent = JsonUtility.FromJson<SurvivalSettlement>(JsonUtility.ToJson(encounter.Settlement));
            equivalent.match.endedUtcTicks = 0; // The wall-clock finish date naturally differs on replay.
            return site + "|" + JsonUtility.ToJson(equivalent);
        }

        private static bool PlaceAtRescue(Encounter encounter, int index) =>
            encounter.Evacuation.VisibleSite is Vector3 point &&
            encounter.SquadCombatants[index].InstallationOwner.Navigation.Agent.Warp(point);

        private IEnumerator VerifyResumePlayer()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tfCheckpointSlot");
            int outcomeArg = Array.IndexOf(args, "-tfResumeOutcome");
            if (index < 0 || index + 1 >= args.Length || !Guid.TryParseExact(args[index + 1], "N", out var key) ||
                outcomeArg < 0 || outcomeArg + 1 >= args.Length || !Enum.TryParse(args[outcomeArg + 1], out EvacuationOutcome expected) ||
                !Enum.IsDefined(typeof(EvacuationOutcome), expected) || TraitProfile.RegularProfileAllowed)
            {
                Debug.LogError("TFCORE08B3 requires an isolated checkpoint ID and All, Partial or Failed outcome.");
                Application.Quit(2);
                yield break;
            }

            string id = key.ToString("N");
            string temp = Path.Combine(Path.GetTempPath(), "TaskForce-resume-" + id);
            string baseline = Path.Combine(temp, "baseline.json");
            var store = new MatchCheckpointStore(temp);
            bool replay = Array.IndexOf(args, "-tfCheckpointReplay") >= 0;
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var profile = new TraitProfile();
            var command = GetComponent<UnitCommand>();
            bool restored = false;
            string result = null;
            if (replay)
            {
                var read = store.Read(id, out var loaded);
                var resume = read == CheckpointStatus.Ok ? command.ResumeDiagnostic(loaded, profile) : read;
                restored = resume == CheckpointStatus.Ok;
                Debug.Log($"TFCORE08B3 read={read} resume={resume}");
                if (restored)
                {
                    var encounter = command.ActiveEncounter;
                    bool identical = encounter.CaptureCheckpoint(out var applied) == CheckpointStatus.Ok &&
                        AppliedSnapshotMatches(loaded, applied);
                    Debug.Log($"TFCORE08B3 entitiesAndOrders={identical}");
                    if (identical) result = FinishResumeFixture(encounter, expected);
                }
            }
            else if (!Directory.Exists(temp))
            {
                command.ProbeProfile = profile;
                if (Press("Use default squad"))
                {
                    yield return null;
                    var encounter = command.ActiveEncounter;
                    if (PrepareResumeFixture(command, layout, expected == EvacuationOutcome.Partial) &&
                        encounter.CaptureCheckpoint(out var saved) == CheckpointStatus.Ok && store.Write(id, saved) == CheckpointStatus.Ok)
                    {
                        result = FinishResumeFixture(encounter, expected);
                        if (result != null) File.WriteAllText(baseline, result);
                    }
                }
            }

            var settlement = command.ActiveEncounter?.Settlement;
            bool once = settlement != null && ReferenceEquals(profile.Settle(settlement.match), settlement) &&
                profile.MatchHistoryCount == 1;
            bool equal = result != null && (!replay || (File.Exists(baseline) && result == File.ReadAllText(baseline)));
            bool isolated = regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
            bool passed = equal && once && isolated && (!replay || restored);
            Debug.Log($"TFCORE08B3 outcome={expected} replay={replay} equal={equal} rewardOnce={once} isolated={isolated} pass={passed}");
            Application.Quit(passed ? 0 : 2);
        }

        internal static bool AppliedSnapshotMatches(MapMatchCheckpoint source, MapMatchCheckpoint restored) =>
            source.runId == restored.runId && source.elapsed == restored.elapsed &&
            source.evacuation.siteId == restored.evacuation.siteId &&
            source.extracted == restored.extracted && source.statistics == restored.statistics &&
            source.waves.generated.Total == restored.waves.generated.Total &&
            source.squad.selection.SequenceEqual(restored.squad.selection) &&
            source.squad.members.SelectMany(row => row.deferred).Select(row => row.kind).SequenceEqual(
                restored.squad.members.SelectMany(row => row.deferred).Select(row => row.kind)) &&
            source.entities.monsters.Select(row => row.id).SequenceEqual(restored.entities.monsters.Select(row => row.id)) &&
            source.entities.supplies.Select(row => row.id).SequenceEqual(restored.entities.supplies.Select(row => row.id)) &&
            source.entities.installations.Select(row => row.id).SequenceEqual(restored.entities.installations.Select(row => row.id));
    }
}
