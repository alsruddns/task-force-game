using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum CheckpointStatus { Ok, InvalidSlot, Missing, Incompatible, Corrupt, Ended, Unavailable, IoFailure, Unsafe }
    internal enum EvacuationRunMode { Legacy, Survival, Diagnostic }

    [Serializable]
    internal sealed class MapMatchCheckpoint
    {
        internal const int CurrentVersion = 1;
        internal const string CurrentRules = "map01-survival-1", DevelopmentKind = "diagnostic-partial";
        internal const string PlayerKind = "map01-player";
        internal const string IsolatedRosterKind = "map01-isolated-roster";
        public int version;
        public string kind, rules, gameVersion, runId, mapId, modeId, slotName, balanceVersion;
        public WeatherDifficulty difficulty;
        public int matchSeed, surviving, extracted;
        public long savedUtcTicks;
        public string[] modifierIds;
        public double elapsed;
        public WorldTimeState world;
        public WeatherState weather;
        public WindState wind;
        public MatchExperienceSharingPolicy experienceSharing;
        public MatchGrowthPolicy growth;
        public StaminaPolicy staminaPolicy;
        public NaturalRecoveryPolicy naturalRecovery;
        public InjuryDistribution injuryDistribution;
        public float walkingMetersPerSecondPerStat;
        internal float WalkingMetersPerSecondPerStat => walkingMetersPerSecondPerStat == 0
            ? Map01Layout.MetersPerSecondPerStat : walkingMetersPerSecondPerStat;
        public SurvivalWaveState waves;
        public RoamingState roaming;
        public SilenceEventState silenceEvent;
        public MapEvacuationState evacuation;
        public EvacuationRunMode evacuationMode;
        public string statistics;
        public string[] completedObjectives;
        public bool includesSquad;
        public SquadCheckpoint squad;
        public bool includesWorld;
        public WorldCheckpoint entities;
        public int diagnosticResumeVersion;
        public double farmElapsed;
        public InstallationOrderCheckpoint[] installationOrders;
        public FacilityRetrievalPolicy facilityRetrieval;
        public MatchCameraPose cameraPose;
        public MatchCameraBookmark[] cameraBookmarks;
        public MatchMapNote[] mapNotes;
        public ManualAidCheckpoint manualAid;
        internal bool CanResume => kind == PlayerKind && HasResumeState;
        internal bool CanResumeAs(bool isolatedRoster) => isolatedRoster
            ? kind == IsolatedRosterKind && HasResumeState && PlayerMatchSaves.ValidName(slotName) : CanResume;
        internal bool IsSurvivalEvacuation => evacuationMode switch
        {
            EvacuationRunMode.Survival => true,
            EvacuationRunMode.Diagnostic => false,
            // Legacy user slots were written only for real survival matches.
            _ => kind is PlayerKind or IsolatedRosterKind ||
                evacuation.settings is { revealSeconds: MapEvacuationSettings.DefaultRevealSeconds,
                    arrivalSeconds: MapEvacuationSettings.DefaultArrivalSeconds, closeSeconds: MapEvacuationSettings.DefaultCloseSeconds }
        };
        internal bool HasResumeState => diagnosticResumeVersion is 1 or 2 && includesSquad && includesWorld &&
            CheckpointNumber.Time(farmElapsed);

        internal static MapMatchCheckpoint DecodePayload(string payload)
        {
            var decoded = JsonUtility.FromJson<MapMatchCheckpoint>(payload);
            if (decoded?.entities?.scheduledLoot?.IsEmptySerializationPlaceholder == true)
                decoded.entities.scheduledLoot = null;
            if (decoded?.manualAid is { } aid && aid.IsEmptySerializationPlaceholder)
                decoded.manualAid = null;
            return decoded;
        }

        internal CheckpointStatus Validate(bool isolatedRoster = false)
        {
            bool knownKind = isolatedRoster ? kind == IsolatedRosterKind && HasResumeState
                : kind is DevelopmentKind or PlayerKind;
            if (version != CurrentVersion || rules != CurrentRules || !knownKind ||
                gameVersion != Application.version || mapId != SurvivalMatchRecord.MapId ||
                modeId != SurvivalMatchRecord.ModeId || !world.SupportedVersion ||
                weather.version != WeatherState.CurrentVersion || (wind.version != 0 && wind.version != WindState.CurrentVersion) ||
                waves.version != SurvivalWaveState.CurrentVersion ||
                roaming.version != RoamingState.CurrentVersion || evacuation.version != MapEvacuationState.CurrentVersion)
                return CheckpointStatus.Incompatible;
            if (kind == PlayerKind && (!HasResumeState || !PlayerMatchSaves.ValidName(slotName))) return CheckpointStatus.Incompatible;
            if ((includesSquad && squad?.version != SquadCheckpoint.CurrentVersion) ||
                (includesWorld && entities?.SupportedVersion != true)) return CheckpointStatus.Incompatible;
            if (evacuation.ended || waves.stopped || roaming.stopped || weather.ended ||
                (evacuation.settings?.Valid == true && elapsed >= evacuation.settings.closeSeconds))
                return CheckpointStatus.Ended;
            bool waitingForRescue = includesSquad && extracted > 0 && evacuation.hasSite &&
                evacuation.settings?.Valid == true && elapsed >= evacuation.settings.arrivalSeconds &&
                squad?.TemporaryMember?.life == SquadLife.Active;
            if (!Guid.TryParseExact(runId, "N", out _) || savedUtcTicks <= 0 || savedUtcTicks > DateTime.MaxValue.Ticks ||
                surviving < 0 || (surviving == 0 && !waitingForRescue) || extracted < 0 || (long)surviving + extracted > 8 ||
                !Enum.IsDefined(typeof(WeatherDifficulty), difficulty) || weather.options.difficulty != difficulty ||
                !double.IsFinite(elapsed) || elapsed < 0 || elapsed != evacuation.elapsed ||
                !wind.ValidFor(matchSeed, elapsed) || !experienceSharing.CanRestore || !growth.CanRestore || !staminaPolicy.CanRestore ||
                !SurvivalObjectiveRules.ValidCompleted(completedObjectives) ||
                (squad?.TemporaryMember is { } temporary && (!includesSquad ||
                    temporary.unitId != SurvivalObjectiveRules.RescueMemberId(runId) ||
                    completedObjectives?.Contains(SurvivalObjectiveRules.Rescue) != true)) || !WithinRun(weather.elapsed) || !WithinRun(waves.elapsed) || !WithinRun(roaming.elapsed) ||
                !naturalRecovery.TryRestore(out _) || !injuryDistribution.TryRestore(out _) || !Map01Layout.ValidWalkingConversion(WalkingMetersPerSecondPerStat) || !world.ValidOffset || !silenceEvent.Valid ||
                evacuation.settings?.Valid != true || !Enum.IsDefined(typeof(EvacuationRunMode), evacuationMode) ||
                ((extracted > 0 || squad?.TemporaryMember?.life == SquadLife.Extracted) &&
                    (!evacuation.hasSite || elapsed < evacuation.settings.arrivalSeconds)) ||
                modifierIds == null || !modifierIds.SequenceEqual(Modifiers(world, weather)) ||
                !weather.options.IsValid || !weather.hasPlans || weather.plannedSeed != weather.seed ||
                !weather.plannedOptions.Equals(weather.options) || weather.plannedIntervalSeconds < 300 || !weather.ValidWeightSnapshot || !weather.ValidEffectSnapshot ||
                weather.plannedInterval != (int)(weather.elapsed / weather.plannedIntervalSeconds) ||
                string.IsNullOrEmpty(waves.scheduleId) || (waves.hasSettings && waves.settings == null) ||
                (roaming.hasSettings && roaming.settings == null) || !waves.generated.Valid || !waves.defeated.Valid ||
                !waves.generated.Subtract(waves.defeated).Valid || roaming.blocked == null ||
                MatchStatistics.Read(statistics) is not MatchStatisticsSnapshot detail ||
                surviving + extracted > detail.members.Length || (includesSquad && (!squad.ValidForRoster(isolatedRoster) ||
                    squad.members.Length != detail.members.Length || squad.members.Count(member => member.life == SquadLife.Active) != surviving ||
                    squad.members.Count(member => member.life == SquadLife.Extracted) != extracted ||
                    !squad.members.Select(member => member.memberId).SequenceEqual(detail.members.Select(member => member.id)))) ||
                detail.members.Select(member => member.id).Distinct().Count() != detail.members.Length ||
                (includesWorld && !entities.Valid(this)) || !ValidInstallationOrders() || !MatchCameraBookmarks.Valid(cameraBookmarks) || !MatchMapNotes.Valid(mapNotes) ||
                (manualAid != null && (!manualAid.Valid || !includesSquad || !manualAid.MatchesSquad(squad))))
                return CheckpointStatus.Corrupt;
            return CheckpointStatus.Ok;
        }

        private bool ValidInstallationOrders()
        {
            if (!facilityRetrieval.TryRestore(out var retrieval)) return false;
            if (diagnosticResumeVersion != 2)
                return diagnosticResumeVersion is 0 or 1 && (installationOrders == null || installationOrders.Length == 0);
            return HasResumeState && installationOrders is { Length: > 0 and <= 8 } &&
                installationOrders.All(ValidOrder) &&
                installationOrders.Select(row => row.unit).Distinct(StringComparer.Ordinal).Count() == installationOrders.Length;

            bool ValidOrder(InstallationOrderCheckpoint row)
            {
                if (row == null || !squad.members.Any(member => member.unitId == row.unit)) return false;
                var kind = row.recover ? entities.installations?.FirstOrDefault(site => site?.id == row.reference)?.kind : null;
                return row.ValidFor(retrieval.For(kind));
            }
        }

        private bool WithinRun(double seconds) => double.IsFinite(seconds) && seconds >= 0 && seconds <= elapsed + .001;

        internal static string[] Modifiers(WorldTimeState time, WeatherState weather)
        {
            var ids = new List<string>();
            if (time.permanentNight) ids.Add("permanent-night");
            if (weather.options.fixedKind != WeatherKind.None)
                ids.Add("fixed-weather:" + weather.options.fixedKind.ToString().ToLowerInvariant() + ":" + weather.options.fixedLevel);
            return ids.ToArray();
        }
    }

    [Serializable]
    internal struct MatchCameraPose
    {
        public Vector2 focus;
        public float pitch, zoom, yaw;
        public bool hasYaw;

        internal bool Usable => float.IsFinite(focus.x) && float.IsFinite(focus.y) &&
            float.IsFinite(pitch) && float.IsFinite(zoom) && zoom > 0;
    }

    [Serializable]
    internal struct MapEvacuationState
    {
        internal const int CurrentVersion = 1;
        internal const string PlayerKind = "map01-player";
        public int version;
        public double elapsed;
        public bool ended, hasSite;
        public string siteId;
        public Vector3 site;
        public MapEvacuationSettings settings;
    }

    // A detached set of systems for verification only. It has no entity, reward, or spawn callbacks.
    internal sealed class MatchCheckpointPreview
    {
        internal readonly string RunId;
        internal readonly WorldClock World;
        internal readonly WeatherCycle Weather;
        internal readonly RegionalWeather Regional;
        internal readonly SurvivalWaveRun Waves;
        internal readonly RoamingRun Roaming;
        internal readonly MapEvacuation Evacuation;
        internal readonly MatchStatisticsSnapshot Statistics;
        internal IReadOnlyList<RestoredSquadMember> Squad { get; set; }
        internal SurvivalObjectives Objectives { get; set; }
        internal RestoredWorld Entities { get; set; }

        internal MatchCheckpointPreview(string id, WorldClock world, WeatherCycle weather, RegionalWeather regional,
            SurvivalWaveRun waves, RoamingRun roaming, MapEvacuation evacuation, MatchStatisticsSnapshot statistics)
        {
            RunId = id;
            World = world;
            Weather = weather;
            Regional = regional;
            Waves = waves;
            Roaming = roaming;
            Evacuation = evacuation;
            Statistics = statistics;
        }

        internal void AdvanceWeather(double seconds)
        {
            Weather.Advance(seconds);
            var active = Weather.Active;
            Regional.Sample(active, active.Age);
        }
    }
}
