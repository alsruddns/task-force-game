using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum FormationIssue
    {
        None, UnknownRole, MapFull, RoleLimit, EnterTeamName, TeamNameLength, AddMember, ChooseLeader
    }

    public sealed class SquadFormation
    {
        public sealed class Member
        {
            public int Id { get; }
            public string RoleId { get; }
            public string RoleLabel { get; }
            public Rank BaseRank { get; }
            internal GrowthPlan Growth { get; set; } = new();
            private readonly CommonTrait[] traits = new CommonTrait[CommonTraits.Slots];
            internal CommonTrait TraitAt(int slot) => traits[slot];

            internal bool TrySetTrait(int slot, CommonTrait trait, TraitProfile profile)
            {
                if ((uint)slot >= traits.Length) return false;
                if (trait != CommonTrait.None)
                {
                    var definition = CommonTraits.Find(trait);
                    if (profile?.IsUnlocked(trait) != true || definition?.RuntimeAvailable != true ||
                        !definition.Fits(RoleId) || traits[1 - slot] == trait) return false;
                }
                traits[slot] = trait;
                return true;
            }

            internal Member(int id, FormationSettings.Role role) : this(id, role.id, role.label, role.baseRank) { }

            internal Member(int id, string roleId, string label, Rank rank)
            {
                Id = id;
                RoleId = roleId;
                RoleLabel = label;
                BaseRank = rank;
            }
        }

        private readonly FormationSettings settings;
        private readonly List<Member> members = new();
        private int nextId;

        public IReadOnlyList<Member> Members { get; }
        public string TeamName { get; set; } = "";
        public Member Leader { get; private set; }

        public SquadFormation(FormationSettings settings)
        {
            if (settings.maxSquadSize <= 0 || settings.maxNameLength <= 0 || settings.roles.Length == 0 ||
                settings.roles.Any(role => string.IsNullOrWhiteSpace(role.id) || role.limit <= 0) ||
                settings.roles.Select(role => role.id).Distinct().Count() != settings.roles.Length)
                throw new ArgumentException("Invalid prototype formation settings.", nameof(settings));
            this.settings = settings;
            Members = members.AsReadOnly();
        }

        public string Add(string roleId) => DescribeEnglish(TryAdd(roleId));

        internal FormationIssue TryAdd(string roleId)
        {
            var role = Array.Find(settings.roles, candidate => candidate.id == roleId);
            if (role == null) return FormationIssue.UnknownRole;
            if (members.Count >= settings.maxSquadSize) return FormationIssue.MapFull;
            if (members.Count(member => member.RoleId == roleId) >= role.limit) return FormationIssue.RoleLimit;
            members.Add(new Member(++nextId, role));
            return FormationIssue.None;
        }

        public void Remove(Member member)
        {
            if (members.Remove(member) && Leader == member)
                Leader = null;
        }

        public bool SetLeader(Member member)
        {
            if (!members.Contains(member)) return false;
            Leader = member;
            return true;
        }

        public Rank DisplayRank(Member member) => member == Leader ? Rank.Officer : member.BaseRank;

        public string ValidationMessage() => DescribeEnglish(ValidateRoster());

        private string DescribeEnglish(FormationIssue issue) =>
            issue == FormationIssue.None ? null : UiText.English(issue.ToString(), settings.maxNameLength);

        internal FormationIssue ValidateRoster()
        {
            if (string.IsNullOrWhiteSpace(TeamName)) return FormationIssue.EnterTeamName;
            if (TeamName.Any(char.IsControl) || TeamName.Trim().Length > settings.maxNameLength)
                return FormationIssue.TeamNameLength;
            if (members.Count == 0) return FormationIssue.AddMember;
            if (Leader == null) return FormationIssue.ChooseLeader;
            return FormationIssue.None;
        }
    }
}
