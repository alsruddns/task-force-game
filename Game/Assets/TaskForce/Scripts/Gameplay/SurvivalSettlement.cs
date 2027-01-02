using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class SurvivalMatchRecord
    {
        internal const string MapId = "map-01", ModeId = "survival";
        // Advance this independently of the app version when Map01 survival balance changes.
        internal const string CurrentBalanceVersion = "map01-balance-1";
        public string runId;
        public string map = MapId, mode = ModeId, gameVersion, balanceVersion;
        public long endedUtcTicks, elapsedMilliseconds;
        public float evacuationCloseSeconds;
        public WeatherDifficulty difficulty;
        public EvacuationOutcome outcome;
        public int finalWave, waveCreated, waveDefeated, roamingCreated, roamingDefeated;
        public MatchMemberRecord[] members;
        public MatchMemberRecord[] temporaryRescue;
        public string detailedStatistics;
        public string[] completedObjectives;
        public string[] registeredObjectives;
        public bool hasObjectiveRegistration;

        internal void RecordObjectives(SurvivalObjectives objectives)
        {
            completedObjectives = objectives?.Capture();
            registeredObjectives = objectives?.Sites.Select(site => site.Id).ToArray();
            hasObjectiveRegistration = objectives != null;
        }

        private bool ValidObjectives => SurvivalObjectiveRules.ValidCompleted(completedObjectives) &&
            (!hasObjectiveRegistration || (registeredObjectives != null && completedObjectives != null &&
                SurvivalObjectiveRules.ValidCompleted(registeredObjectives) &&
                completedObjectives.All(id => registeredObjectives.Contains(id, StringComparer.Ordinal))));

        internal int Extracted => members.Count(member => member.state == EvacuationMemberState.Extracted);
        internal MatchMemberRecord? RescueMember => temporaryRescue is { Length: 1 } ? temporaryRescue[0] : null;
        internal bool RescueExtracted => RescueMember?.state == EvacuationMemberState.Extracted;

        internal static bool OnlyOriginalSquadExtracted(EvacuationOutcome outcome, EvacuationMemberState? rescueState) =>
            outcome == EvacuationOutcome.All && rescueState is EvacuationMemberState.Missing or EvacuationMemberState.Dead;

        private bool ValidRescue => temporaryRescue is null or { Length: 0 } ||
            (RescueMember is { } rescue && rescue.Valid && !rescue.leader &&
                rescue.role == SurvivalObjectiveRules.RescueRoleId &&
                rescue.unitId == SurvivalObjectiveRules.RescueMemberId(runId) &&
                completedObjectives?.Contains(SurvivalObjectiveRules.Rescue) == true &&
                members.All(member => member.id != rescue.id && member.unitId != rescue.unitId));
        private bool ValidElapsed
        {
            get
            {
                float close = evacuationCloseSeconds == 0 ? MapEvacuationSettings.DefaultCloseSeconds : evacuationCloseSeconds;
                return MapEvacuationSettings.ValidCloseSeconds(close) &&
                    elapsedMilliseconds >= 0 && elapsedMilliseconds <= Math.Floor((double)close * 1000);
            }
        }

        internal bool Valid => Guid.TryParseExact(runId, "N", out _) && map == MapId && mode == ModeId &&
            endedUtcTicks > 0 && endedUtcTicks <= DateTime.MaxValue.Ticks && ValidElapsed &&
            ValidObjectives && Enum.IsDefined(typeof(WeatherDifficulty), difficulty) && finalWave is >= 0 and <= 10 &&
            waveCreated >= 0 && waveDefeated >= 0 && waveCreated >= waveDefeated &&
            roamingCreated >= 0 && roamingDefeated >= 0 && roamingCreated >= roamingDefeated &&
            members is { Length: > 0 and <= 8 } &&
            members.All(member => member.Valid) && members.Select(member => member.id).Distinct().Count() == members.Length &&
            ValidRescue &&
            outcome == (Extracted == 0 ? EvacuationOutcome.Failed :
                Extracted == members.Length ? EvacuationOutcome.All : EvacuationOutcome.Partial);

        internal static SurvivalMatchRecord From(string runId, WeatherDifficulty difficulty, EvacuationResult result,
            SurvivalWaveRun waves, RoamingRun roam, float closeSeconds)
        {
            return new SurvivalMatchRecord
            {
                runId = runId, difficulty = difficulty, outcome = result.Outcome, endedUtcTicks = DateTime.UtcNow.Ticks,
                elapsedMilliseconds = (long)Math.Floor(result.Elapsed * 1000), gameVersion = Application.version,
                evacuationCloseSeconds = closeSeconds,
                finalWave = waves?.Wave ?? 0, waveCreated = waves?.Generated.Total ?? 0, waveDefeated = waves?.Defeated.Total ?? 0,
                roamingCreated = roam?.Created ?? 0, roamingDefeated = roam?.Defeated ?? 0,
                members = result.Members.Select(MatchMemberRecord.From).ToArray(),
                temporaryRescue = result.TemporaryRescue is { } rescued ? new[] { MatchMemberRecord.From(rescued) } : null
            };
        }
    }

    [Serializable]
    internal struct MatchMemberRecord
    {
        public int id;
        public long level;
        public string role, label, name, unitId;
        public bool leader;
        public EvacuationMemberState state;

        internal static MatchMemberRecord From(EvacuationMemberResult member) => new()
        {
            id = member.MemberId, role = member.RoleId, label = member.RoleLabel, level = member.Level, state = member.State,
            name = member.Name, unitId = member.UnitId, leader = member.Leader
        };

        internal bool Valid => id > 0 && level is >= 1 and <= 20 && !string.IsNullOrWhiteSpace(role) &&
            Enum.IsDefined(typeof(EvacuationMemberState), state);
    }

    [Serializable]
    internal sealed class SurvivalSettlement
    {
        public SurvivalMatchRecord match;
        public long time, boarding, rescueBoarding, bonus, mission, earned, before, after;
        public bool newResearchAchievement, nextMapUnlocked;
        public int multiplierPercent;
        public string[] newTraits;
        public WeatherDifficulty[] newDifficulties;

        internal bool Valid => match?.Valid == true && time >= 0 && boarding >= 0 && bonus >= 0 &&
            mission == SurvivalObjectiveRules.ExperienceFor(match.completedObjectives) * SurvivalRewards.UnitsPerExperience &&
            rescueBoarding == SurvivalRewards.RescueBoardingFor(match) &&
            earned >= 0 && before >= 0 && after >= before && after - before == earned && after <= SurvivalRewards.WalletLimit &&
            multiplierPercent > 0 && newDifficulties != null && newTraits != null;
    }

    internal static class SurvivalRewards
    {
        // One XP is 30 seconds of base survival time. The 20 subdivisions per millisecond
        // represent all five approved difficulty multipliers without discarding fractional XP.
        internal const long UnitsPerExperience = 600000;
        internal const long WalletLimit = (long)int.MaxValue * UnitsPerExperience + UnitsPerExperience - 1;
        private static readonly int[] MultiplierPercent = { 80, 100, 125, 150, 200 };

        internal const long RescueBoardingUnits = 10 * UnitsPerExperience;
        internal static long RescueBoardingFor(SurvivalMatchRecord match) => match.RescueExtracted ? RescueBoardingUnits : 0;

        internal static SurvivalSettlement Calculate(SurvivalMatchRecord match, long before)
        {
            long time = match.elapsedMilliseconds * 20;
            long boarding = 10 * UnitsPerExperience * match.Extracted;
            long bonus = UnitsPerExperience * (match.outcome == EvacuationOutcome.All ? 100 :
                match.outcome == EvacuationOutcome.Partial ? 50 : 0);
            int percent = MultiplierPercent[(int)match.difficulty];
            long mission = SurvivalObjectiveRules.ExperienceFor(match.completedObjectives) * UnitsPerExperience;
            long rescueBoarding = RescueBoardingFor(match);
            long earned = (time + boarding + rescueBoarding + bonus + mission) * percent / 100;
            return new SurvivalSettlement
            {
                match = match, time = time, boarding = boarding, rescueBoarding = rescueBoarding, bonus = bonus,
                mission = mission, multiplierPercent = percent,
                before = before, earned = earned, after = before + earned,
                newTraits = Array.Empty<string>(), newDifficulties = Array.Empty<WeatherDifficulty>()
            };
        }

        internal static decimal Experience(long units) => (decimal)units / UnitsPerExperience;
    }

    internal sealed partial class TraitProfile
    {
        private readonly List<SurvivalSettlement> history = new();
        private readonly Dictionary<string, SurvivalSettlement> settled = new(StringComparer.Ordinal);
        private long fractionalExperience;

        internal decimal ExactExperience => SurvivalRewards.Experience(BalanceUnits);
        private long BalanceUnits => Experience * SurvivalRewards.UnitsPerExperience + fractionalExperience;
        internal int MatchHistoryCount => history.Count;
        internal bool HasSettledRun(string runId) => !string.IsNullOrEmpty(runId) && settled.ContainsKey(runId);
        internal SurvivalSettlement MatchFromNewest(int index) => (uint)index < history.Count ? history[history.Count - 1 - index] : null;

        internal bool HasResearchAchievement => history.Any(entry =>
            entry.match.completedObjectives?.Contains(SurvivalObjectiveRules.Research) == true);

        internal bool NextMapUnlocked => CountObjectives(null) == SurvivalObjectiveRules.RequiredForNextMap;

        private int CountObjectives(string[] additional)
        {
            var completed = new HashSet<string>(additional ?? Array.Empty<string>(), StringComparer.Ordinal);
            foreach (var entry in history)
                if (entry.match.completedObjectives != null) completed.UnionWith(entry.match.completedObjectives);
            return completed.Count;
        }

        internal bool DifficultyUnlocked(WeatherDifficulty difficulty)
        {
            if (difficulty is WeatherDifficulty.Easy or WeatherDifficulty.Normal or WeatherDifficulty.Hard) return true;
            if (difficulty is not (WeatherDifficulty.Hell or WeatherDifficulty.Impossible)) return false;
            var requirement = difficulty == WeatherDifficulty.Hell ? WeatherDifficulty.Hard : WeatherDifficulty.Hell;
            return history.Exists(result => result.newDifficulties.Contains(difficulty) &&
                result.match.outcome == EvacuationOutcome.All && result.match.difficulty == requirement);
        }

        internal SurvivalSettlement Settle(SurvivalMatchRecord match)
        {
            if (!CanSave || match?.Valid != true) return null;
            if (settled.TryGetValue(match.runId, out var saved)) return saved;
            if (!DifficultyUnlocked(match.difficulty)) return null;
            var result = SurvivalRewards.Calculate(match, BalanceUnits);
            if (result.after > SurvivalRewards.WalletLimit) return null;
            result.newResearchAchievement = !HasResearchAchievement && match.completedObjectives?.Contains(SurvivalObjectiveRules.Research) == true;
            result.nextMapUnlocked = !NextMapUnlocked && CountObjectives(match.completedObjectives) == SurvivalObjectiveRules.RequiredForNextMap;

            if (match.outcome == EvacuationOutcome.All && match.elapsedMilliseconds >= 3000000 && match.finalWave == 10)
            {
                if (match.difficulty == WeatherDifficulty.Hell)
                {
                    var gained = new List<string>();
                    foreach (var member in match.members)
                        if (member.state == EvacuationMemberState.Extracted &&
                            TryRecordRoleClear(new TraitClearResult(member.role, TraitClearDifficulty.Hell, true), out var trait))
                            gained.Add(CommonTraits.Id(trait));
                    result.newTraits = gained.ToArray();
                }
                var next = match.difficulty == WeatherDifficulty.Hard ? WeatherDifficulty.Hell :
                    match.difficulty == WeatherDifficulty.Hell ? WeatherDifficulty.Impossible : WeatherDifficulty.Normal;
                if (next != WeatherDifficulty.Normal && !DifficultyUnlocked(next)) result.newDifficulties = new[] { next };
            }

            Experience = (int)(result.after / SurvivalRewards.UnitsPerExperience);
            fractionalExperience = result.after % SurvivalRewards.UnitsPerExperience;
            history.Add(result);
            settled.Add(match.runId, result);
            SaveIfPersistent();
            return result;
        }

        private bool RestoreSettlements(SurvivalSettlement[] records)
        {
            if (records == null) return false;
            foreach (var record in records)
            {
                if (record?.Valid != true || !settled.TryAdd(record.match.runId, record)) return false;
                history.Add(record);
            }
            return true;
        }

        // Probe and sandbox command-line options never open or mutate the regular profile.
        internal static bool RegularProfileAllowed => !UnitCommand.PackagedMap01RosterTest && !Application.isEditor && !Debug.isDebugBuild &&
            !Application.isBatchMode && !Environment.GetCommandLineArgs().Any(arg => arg.StartsWith("-tf", StringComparison.OrdinalIgnoreCase));

        internal static TraitProfile OpenForGame() => RegularProfileAllowed ? Load() : new TraitProfile();
    }
}
