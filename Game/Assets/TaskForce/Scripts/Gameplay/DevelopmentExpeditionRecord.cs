using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum DevelopmentObjectiveState { NotRegistered, Incomplete, Completed }

    internal sealed class DevelopmentExpeditionRecord
    {
        internal readonly struct MemberRow
        {
            internal readonly EvacuationMemberResult Result;
            internal readonly long AttributePoints, SkillPoints;
            internal readonly double Health;
            internal readonly int MaximumHealth;

            internal MemberRow(EvacuationMemberResult result, DevelopmentRosterMember member)
            {
                Result = result;
                AttributePoints = member.Progression.AttributePoints;
                SkillPoints = member.Progression.SkillPoints;
                Health = member.Health;
                MaximumHealth = member.MaximumHealth;
            }
        }

        internal EvacuationResult Rescue { get; }
        internal IReadOnlyList<MemberRow> Members { get; }
        internal IReadOnlyList<(string Id, DevelopmentObjectiveState State)> Objectives { get; }

        internal DevelopmentExpeditionRecord(EvacuationResult result, DevelopmentRoster roster)
        {
            Rescue = result;
            Members = System.Array.AsReadOnly(result.Members.Select(member =>
                new MemberRow(member, roster.StateFor(roster.Formation.Members.First(row => row.Id == member.MemberId))))
                .ToArray());
            Objectives = System.Array.AsReadOnly(new[]
            {
                ReadObjective(SurvivalObjectiveRules.Research), ReadObjective(SurvivalObjectiveRules.Rescue),
                ReadObjective(SurvivalObjectiveRules.Facility)
            });

            (string, DevelopmentObjectiveState) ReadObjective(string id)
            {
                var site = roster.ExplorationObjectives?.Sites.FirstOrDefault(candidate => candidate.Id == id);
                return (id, site == null ? DevelopmentObjectiveState.NotRegistered : site.Completed
                    ? DevelopmentObjectiveState.Completed : DevelopmentObjectiveState.Incomplete);
            }
        }
    }
}
