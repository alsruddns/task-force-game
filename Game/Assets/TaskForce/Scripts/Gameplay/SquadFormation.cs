using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    public sealed class SquadFormation
    {
        public sealed class Member
        {
            public int Id { get; }
            public string RoleId { get; }
            public string RoleLabel { get; }
            public Rank BaseRank { get; }

            internal Member(int id, FormationSettings.Role role)
            {
                Id = id;
                RoleId = role.id;
                RoleLabel = role.label;
                BaseRank = role.baseRank;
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

        public string Add(string roleId)
        {
            var role = Array.Find(settings.roles, candidate => candidate.id == roleId);
            if (role == null) return "Unknown role.";
            if (members.Count >= settings.maxSquadSize) return "Map capacity reached.";
            if (members.Count(member => member.RoleId == roleId) >= role.limit) return "Role limit reached.";
            members.Add(new Member(++nextId, role));
            return null;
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

        public string ValidationMessage()
        {
            if (string.IsNullOrWhiteSpace(TeamName)) return "Enter a team name.";
            if (TeamName.Any(char.IsControl) || TeamName.Trim().Length > settings.maxNameLength)
                return $"Use up to {settings.maxNameLength} characters with no control characters.";
            if (members.Count == 0) return "Add at least one member.";
            if (Leader == null) return "Choose one leader from the roster.";
            return null;
        }
    }
}
