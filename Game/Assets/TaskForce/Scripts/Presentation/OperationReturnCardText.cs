using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace TaskForce.Rts
{
    internal static class OperationReturnCardText
    {
        internal static bool HasMemorial(SurvivalMatchRecord match) =>
            match?.outcome is EvacuationOutcome.Partial or EvacuationOutcome.Failed &&
            match.members?.Any(IsUnreturned) == true;

        internal static MatchMemberRecord[] MemorialMembers(SurvivalMatchRecord match) =>
            HasMemorial(match) ? match.members.Where(IsUnreturned).ToArray() : Array.Empty<MatchMemberRecord>();

        private static bool IsUnreturned(MatchMemberRecord member) =>
            member.state is EvacuationMemberState.Missing or EvacuationMemberState.Dead;

        internal static string NoteKey(EvacuationOutcome outcome, EvacuationMemberState state,
            EvacuationMemberState? rescueState = null) => state switch
        {
            EvacuationMemberState.Extracted when SurvivalMatchRecord.OnlyOriginalSquadExtracted(outcome, rescueState)
                => "ReturnCardAllOriginal",
            EvacuationMemberState.Extracted when outcome == EvacuationOutcome.All => "ReturnCardAll",
            EvacuationMemberState.Extracted => "ReturnCardExtracted",
            EvacuationMemberState.Dead => "ReturnCardDead",
            _ => "ReturnCardMissing"
        };

        internal static bool HasSurvivalTime(SurvivalMatchRecord match, MatchMemberRecord member, MemberMatchStats stats) =>
            stats?.id == member.id && CheckpointNumber.Time(stats.aliveSeconds) &&
            stats.aliveSeconds <= match.elapsedMilliseconds / 1000d + 1;

        internal static string Describe(SurvivalMatchRecord match, MatchMemberRecord member, MemberMatchStats stats, bool showDialogue = true)
        {
            var culture = CultureInfo.GetCultureInfo(UiText.IsKorean ? "ko-KR" : "en-US");
            string date = match.endedUtcTicks > 0 && match.endedUtcTicks <= DateTime.MaxValue.Ticks
                ? new DateTime(match.endedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm", culture)
                : UiText.Get("ReturnCardUnknown");
            string map = match.map == SurvivalMatchRecord.MapId ? UiText.Get("ReturnCardMap01") : match.map;
            var text = new StringBuilder(UiText.Get("ReturnCardContext", date, map, UiText.Get("Difficulty" + match.difficulty)));
            text.AppendLine().AppendLine(string.IsNullOrWhiteSpace(member.unitId)
                ? UiText.Get("ReturnCardLegacyId", member.id)
                : UiText.Get("ReturnCardIdentity", member.unitId, member.id));
            text.AppendLine(UiText.Get("ReturnCardOutcome",
                SurvivalSettlementText.Outcome(match.outcome, match.RescueMember?.state), UiText.Get("EvacuationState" + member.state)));
            string note = showDialogue && member.state == EvacuationMemberState.Extracted ? MissionDialogue.ResultLine(match) : null;
            text.AppendLine().AppendLine(UiText.Get(note ?? NoteKey(match.outcome, member.state, match.RescueMember?.state)));

            text.AppendLine().Append(UiText.Get("ReturnCardLevel", member.level));
            if (!HasSurvivalTime(match, member, stats)) return text.ToString();

            text.AppendLine().Append(UiText.Get("ReturnCardSurvival", UiText.MinutesSeconds((int)stats.aliveSeconds)));
            if (stats.allyHp > 0 && double.IsFinite(stats.allyHp))
                text.AppendLine().Append(UiText.Get("ReturnCardHealing", stats.allyHp.ToString("#,0.##", culture)));
            return text.ToString();
        }
    }
}
