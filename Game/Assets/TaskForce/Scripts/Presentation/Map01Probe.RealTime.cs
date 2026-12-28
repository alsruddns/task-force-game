using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator RunLiveMap01(UnitCommand command, Map01PerformanceMonitor monitor, string folder,
            string regularProfile, string regularDisplay)
        {
            var profile = new TraitProfile();
            if (!DeployRosterForProbe(command, profile, 8) || command.SquadMembers.Count != 8 ||
                command.ActiveEncounter?.IsProductionSurvival != true)
            {
                Debug.LogError("TFCORE16A: production formation failed.");
                Application.Quit(2);
                yield break;
            }

            var encounter = command.ActiveEncounter;
            var selection = command.GetComponent<UnitSelection>();
            var input = command.GetComponent<RtsInputController>();
            var camera = FindFirstObjectByType<RtsCameraController>();
            double start = Time.realtimeSinceStartupAsDouble;
            double nextAid = 20, nextMove = 10, nextBoard = 0;
            bool movedInitial = false, approached = false;
            int aidCursor = 0;
            while (!monitor.Ended && !encounter.MatchEnded)
            {
                yield return new WaitForSecondsRealtime(1);
                if (monitor.Ended || encounter.MatchEnded) break;
                if (Time.timeScale != 1 || Time.realtimeSinceStartupAsDouble - start > 65 * 60)
                {
                    monitor.Stop(Time.timeScale != 1 ? "invalid_time_scale" : "real_time_budget");
                    break;
                }
                if (!command.AcceptsWorldInput) continue;

                double time = encounter.Evacuation.Elapsed;
                var evacuation = encounter.Evacuation;
                if (evacuation.CanBoard && evacuation.VisibleSite is Vector3 ship)
                {
                    if (time >= nextBoard)
                    {
                        nextBoard = time + 15;
                        Press("Select squad");
                        IssueLiveWorldInput(camera, input, ship);
                        monitor.InputEvent("board:" + evacuation.VisibleSiteId);
                    }
                }
                else if (evacuation.Phase == EvacuationPhase.Incoming && evacuation.VisibleSite is Vector3 visible)
                {
                    if (!approached)
                    {
                        approached = true;
                        Vector3 staging = visible + Vector3.right * (evacuation.BoardingRadius + 32);
                        Press("Select squad");
                        IssueLiveWorldInput(camera, input, staging);
                        monitor.InputEvent("approach:" + evacuation.VisibleSiteId + ":" + command.LastResult.Status);
                    }
                }
                else if (time >= nextMove)
                {
                    movedInitial = !movedInitial;
                    nextMove = time + 120;
                    Press("Select squad");
                    IssueLiveWorldInput(camera, input, movedInitial ? layout.timingStart : layout.formationStart);
                    monitor.InputEvent("courtyard_move:" + command.LastResult.Status);
                }

                if (time >= nextAid && evacuation.Phase == EvacuationPhase.Hidden)
                {
                    nextAid = time + 20;
                    var candidates = command.SquadMembers.Where(member => member.isActiveAndEnabled && !member.HasExtracted &&
                        member.TryGetComponent<Combatant>(out var actor) && actor.Alive && !actor.ActionBlocked).ToArray();
                    if (candidates.Length == 0) continue;
                    var selected = candidates[aidCursor++ % candidates.Length];
                    selection.SelectSingle(selected, false);
                    // The ordinary quick-action buttons enforce the same inventory and healing rules as a click.
                    bool collected = Press("Take Treatment Button");
                    bool used = Press("Use Treatment Button");
                    monitor.InputEvent($"supplies:{selected.UnitId}; pickup={collected}; treatment={used}");
                }
            }

            // Let the monitor record the actual settlement and final snapshot before process shutdown.
            yield return null;
            bool isolated = regularProfile == PlayerPrefs.GetString(TraitProfile.SaveKey) &&
                regularDisplay == PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            var outcome = encounter.Evacuation.Result;
            string summaryPath = Path.Combine(folder, "summary.json");
            var trace = File.Exists(summaryPath) ?
                JsonUtility.FromJson<PerformanceTrace.Summary>(File.ReadAllText(summaryPath)) : null;
            var result = new LiveValidationResult
            {
                ending = trace?.ending ?? "record_unavailable",
                outcome = outcome?.Outcome.ToString(),
                realSeconds = trace?.realSeconds ?? Time.realtimeSinceStartupAsDouble - start,
                gameSeconds = encounter.Evacuation.Elapsed,
                extracted = outcome?.Extracted ?? 0,
                dead = outcome?.Dead ?? 0,
                missing = outcome?.Missing ?? 0,
                settlementCount = profile.MatchHistoryCount,
                isolated = isolated,
                reachedArrival = encounter.Evacuation.Elapsed >= 3000
            };
            File.WriteAllText(Path.Combine(folder, "result.json"), JsonUtility.ToJson(result, true));
            Debug.Log($"TFCORE16A live: ending={result.ending}; outcome={result.outcome}; real={result.realSeconds:F3}; " +
                $"game={result.gameSeconds:F3}; extracted={result.extracted}; dead={result.dead}; " +
                $"missing={result.missing}; isolated={isolated}.");
            Application.Quit(!monitor.Failed && isolated && trace != null && (outcome != null || result.ending == "stop_requested") ? 0 : 2);
        }

        private static void IssueLiveWorldInput(RtsCameraController camera, RtsInputController input, Vector3 point)
        {
            camera.FocusMapPoint(point);
            Vector3 position = camera.ViewCamera.WorldToScreenPoint(point);
            if (position.z > 0) input.IssueWorldMove(position);
        }

        [System.Serializable]
        private sealed class LiveValidationResult
        {
            public string ending, outcome;
            public double realSeconds, gameSeconds;
            public int extracted, dead, missing, settlementCount;
            public bool isolated, reachedArrival;
        }
    }
}
