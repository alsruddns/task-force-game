using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private const int WaveSeedSalt = 0x103ba5, RoamingSeedSalt = 0x59b2d1;
        private const int RescueSeedSalt = 0x2c71aa2;
        private string balanceVersion;
        internal (double Elapsed, int Wave) AutosaveBaseline { get; private set; }

        internal CheckpointStatus CaptureCheckpoint(out MapMatchCheckpoint checkpoint, bool isolatedRoster = false)
        {
            checkpoint = null;
            if (IsolatedRoleRoster != isolatedRoster) return CheckpointStatus.Unavailable;
            if (MatchEnded || Evacuation?.DeadlineReached == true) return CheckpointStatus.Ended;
            if (!validEnvironmentParts) return CheckpointStatus.Unsafe;
            if (runId == null || WorldTime == null || Weather == null || SurvivalWaves == null || Roaming == null ||
                Statistics == null || Evacuation == null || supportMap == null || Farming == null || positionRandom == null)
                return CheckpointStatus.Unavailable;

            double now = Time.timeAsDouble;
            AdvanceTimedCreatureAreas(now);
            AdvancePyroBurns(now);
            AdvanceStaticSupport(now);
            AdvanceCreatureLinks(now);
            int surviving = 0, extracted = 0;
            for (int index = 0; index < squad.Count; index++)
            {
                var actor = squadCombatants[index];
                if (actor.InstallationOwner.HasExtracted) extracted++;
                else if (actor.Alive) surviving++;
            }
            bool resumable = !HasUnrestorableInstallationOrder;
            var pendingInstallations = resumable && installationOrders.Count != 0
                ? CaptureInstallationOrders(Time.timeAsDouble) : null;
            var captured = new MapMatchCheckpoint
            {
                version = MapMatchCheckpoint.CurrentVersion, rules = MapMatchCheckpoint.CurrentRules,
                kind = isolatedRoster ? MapMatchCheckpoint.IsolatedRosterKind : MapMatchCheckpoint.DevelopmentKind,
                gameVersion = Application.version, runId = runId, mapId = SurvivalMatchRecord.MapId, modeId = SurvivalMatchRecord.ModeId,
                difficulty = Difficulty, savedUtcTicks = DateTime.UtcNow.Ticks, surviving = surviving, extracted = extracted,
                balanceVersion = balanceVersion,
                matchSeed = matchSeed, elapsed = Evacuation.Elapsed, world = WorldTime.Snapshot, weather = Weather.Snapshot,
                wind = Wind.GetValueOrDefault(),
                experienceSharing = experienceSharing.Capture(), growth = matchGrowth.Copy(), staminaPolicy = MatchStamina,
                walkingMetersPerSecondPerStat = WalkingMetersPerSecondPerStat, naturalRecovery = MatchNaturalRecovery,
                injuryDistribution = MatchInjuryDistribution,
                waves = SurvivalWaves.Snapshot, roaming = Roaming.Snapshot, silenceEvent = silenceEvent,
                evacuation = Evacuation.Snapshot,
                evacuationMode = productionTimeline ? EvacuationRunMode.Survival : EvacuationRunMode.Diagnostic,
                statistics = Statistics.Capture(Evacuation.Elapsed), completedObjectives = SideObjectives?.Capture(), includesSquad = true, squad = CaptureSquad(),
                includesWorld = true, entities = CaptureWorld(),
                diagnosticResumeVersion = !resumable ? 0 : pendingInstallations?.Length > 0 ? 2 : 1,
                installationOrders = pendingInstallations,
                facilityRetrieval = FacilityRetrieval,
                cameraPose = GetComponent<RtsInputController>()?.CameraController?.CaptureMatchPose() ?? default,
                cameraBookmarks = CameraBookmarks.Capture(),
                mapNotes = MapNotes.Capture(),
                manualAid = GetComponent<UnitCommand>()?.CaptureManualAid(),
                farmElapsed = Math.Max(0, Time.timeAsDouble - farmStarted)
            };
            captured.modifierIds = MapMatchCheckpoint.Modifiers(captured.world, captured.weather);
            var status = captured.Validate(isolatedRoster);
            if (status == CheckpointStatus.Ok) checkpoint = captured;
            return status;
        }

        internal CheckpointStatus PreviewCheckpoint(MapMatchCheckpoint saved, out MatchCheckpointPreview preview)
        {
            preview = null;
            var status = saved?.Validate(IsolatedRoleRoster) ?? CheckpointStatus.Unavailable;
            if (status != CheckpointStatus.Ok) return status;
            if (WorldTime == null || Weather == null || SurvivalWaves == null || Roaming == null || supportMap == null)
                return CheckpointStatus.Unavailable;
            if (saved.waves.seed != (saved.matchSeed ^ WaveSeedSalt) || saved.roaming.seed != (saved.matchSeed ^ RoamingSeedSalt) ||
                !environmentTime.TryPreview(saved.world, saved.weather, out var world, out var weather)) return CheckpointStatus.Corrupt;

            var regional = new RegionalWeather(supportMap.regionalWeather, supportMap.Bounds, supportMap.regions);
            var waves = SurvivalWaves.PreviewCopy();
            var roaming = Roaming.PreviewCopy();
            var expected = SelectMapRescue(supportMap, saved.matchSeed);
            if (saved.evacuation.hasSite != expected.Point.HasValue ||
                !string.Equals(saved.evacuation.siteId ?? "", expected.Id ?? "", StringComparison.Ordinal) ||
                (expected.Point.HasValue && (saved.evacuation.site - expected.Point.Value).sqrMagnitude > .000001f) ||
                !float.IsFinite(saved.evacuation.site.x) || !float.IsFinite(saved.evacuation.site.y) || !float.IsFinite(saved.evacuation.site.z) ||
                !waves.TryRestore(saved.waves) || !roaming.TryRestore(saved.roaming) ||
                !TryRestoreSquad(saved.includesSquad ? saved.squad : null, IsolatedRoleRoster, out var restoredSquad) ||
                !TryRestoreWorld(saved, restoredSquad, out var restoredWorld))
                return CheckpointStatus.Corrupt;

            var objectives = SurvivalObjectives.FromMap(supportMap, saved.matchSeed);
            if (!objectives.TryRestore(saved.completedObjectives, saved.elapsed)) return CheckpointStatus.Corrupt;
            var evacuation = new MapEvacuation(saved.evacuation.settings, expected.Point, expected.Id);
            evacuation.Advance(saved.elapsed);
            var active = weather.Active;
            regional.Sample(active, active.Age);
            preview = new MatchCheckpointPreview(saved.runId, world, weather, regional, waves, roaming, evacuation,
                MatchStatistics.Read(saved.statistics)) { Squad = restoredSquad, Entities = restoredWorld, Objectives = objectives };
            return CheckpointStatus.Ok;
        }
    }
}
