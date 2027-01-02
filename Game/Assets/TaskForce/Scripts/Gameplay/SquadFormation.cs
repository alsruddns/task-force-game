using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum FormationIssue
    {
        None, UnknownRole, MapFull, RoleLimit, EnterTeamName, TeamNameLength, AddMember, ChooseLeader, InvalidMemberId, InvalidTraitLoadout
    }

    public sealed class SquadFormation
    {
        public sealed class Member
        {
            public int Id { get; }
            public string RoleId { get; }
            public string RoleLabel { get; }
            public Rank BaseRank { get; }
            public string Name { get; private set; }
            private string defaultName;

            internal void SetDefaultName(string value)
            {
                defaultName = value;
                Name = value;
            }

            internal bool TryRename(string value)
            {
                value = value?.Trim();
                if (string.IsNullOrEmpty(value)) value = defaultName;
                if (string.IsNullOrWhiteSpace(value) || value.Length > 24 || value.Any(char.IsControl)) return false;
                Name = value;
                return true;
            }
            internal GrowthPlan Growth { get; set; } = new();
            internal AutomaticRecoveryItems RecoveryOptions { get; set; }
            private readonly CommonTrait[] traits = new CommonTrait[CommonTraits.Slots];
            private readonly bool developmentTraits;
            internal CommonTrait TraitAt(int slot) => traits[slot];
            internal int TraitSlotOf(CommonTrait trait) => Array.IndexOf(traits, trait);

            internal int FindAvailableTraitSlot(CommonTrait trait)
            {
                for (int slot = 0; slot < traits.Length; slot++)
                    if (traits[slot] == CommonTrait.None && CanSetTraitSelection(slot, trait)) return slot;
                return -1;
            }

            internal bool ValidTraits => CommonTraits.ValidLoadout(RoleId, traits[0], traits[1], developmentTraits);

            internal bool CanSetTraitSelection(int slot, CommonTrait trait) => (uint)slot < traits.Length &&
                CommonTraits.ValidLoadout(RoleId, slot == 0 ? trait : traits[0], slot == 1 ? trait : traits[1], developmentTraits);

            internal bool CanSetTrait(int slot, CommonTrait trait, TraitProfile profile) =>
                (trait == CommonTrait.None || profile?.IsUnlocked(trait) == true) && CanSetTraitSelection(slot, trait);

            internal bool TrySetTrait(int slot, CommonTrait trait, TraitProfile profile) =>
                (trait == CommonTrait.None || profile?.IsUnlocked(trait) == true) && TrySetTraitSelection(slot, trait);

            internal bool TrySetTraitSelection(int slot, CommonTrait trait)
            {
                if (!CanSetTraitSelection(slot, trait)) return false;
                traits[slot] = trait;
                return true;
            }

            internal bool TryRestoreTraits(TraitRun run)
            {
                if (run == null || !CommonTraits.ValidLoadout(RoleId, run.At(0), run.At(1), developmentTraits)) return false;
                traits[0] = run.At(0);
                traits[1] = run.At(1);
                return true;
            }

            internal Member(int id, FormationSettings.Role role, bool developmentTraits = false)
                : this(id, role.id, role.label, role.baseRank, developmentTraits) { }

            internal Member(int id, string roleId, string label, Rank rank, bool developmentTraits = false)
            {
                this.developmentTraits = developmentTraits;
                Id = id;
                RoleId = roleId;
                RoleLabel = label;
                BaseRank = rank;
                SetDefaultName(label);
            }
        }

        private readonly FormationSettings settings;
        private readonly bool developmentTraits;
        private readonly List<Member> members = new();
        private int nextId;

        public IReadOnlyList<Member> Members { get; }
        public string TeamName { get; set; } = "";
        public Member Leader { get; private set; }

        public SquadFormation(FormationSettings settings) : this(settings, false) { }

        internal SquadFormation(FormationSettings settings, bool developmentTraits)
        {
            this.developmentTraits = developmentTraits;
            if (settings.maxSquadSize <= 0 || settings.maxNameLength <= 0 || settings.roles.Length == 0 ||
                settings.roles.Any(role => string.IsNullOrWhiteSpace(role.id) || role.limit <= 0) ||
                settings.roles.Select(role => role.id).Distinct().Count() != settings.roles.Length)
                throw new ArgumentException("Invalid prototype formation settings.", nameof(settings));
            this.settings = settings;
            Members = members.AsReadOnly();
        }

        public string Add(string roleId) => DescribeEnglish(TryAdd(roleId));

        internal FormationIssue TryAdd(string roleId, int? presetId = null, bool equipRookie = false)
        {
            var role = settings.FindRole(roleId);
            if (role == null) return FormationIssue.UnknownRole;
            if (members.Count >= settings.maxSquadSize) return FormationIssue.MapFull;
            if (members.Count(member => member.RoleId == roleId) >= role.limit) return FormationIssue.RoleLimit;
            int id = presetId ?? nextId + 1;
            if (id <= 0 || id == int.MaxValue || (presetId.HasValue && members.Any(member => member.Id == id)))
                return FormationIssue.InvalidMemberId;
            nextId = Math.Max(nextId, id);
            var member = new Member(id, role, developmentTraits);
            if (equipRookie) member.TrySetTraitSelection(0, CommonTrait.Rookie);
            string name = string.IsNullOrEmpty(role.defaultName) ? role.label : role.defaultName;
            member.SetDefaultName(members.Any(other => other.Name == name) ? $"{name} {member.Id}" : name);
            members.Add(member);
            return FormationIssue.None;
        }

        internal bool RolesAvailable(TraitProfile profile, FormationSettings current, bool qaRolePreview = false)
        {
            if (members.Count > current.maxSquadSize) return false;
            foreach (var group in members.GroupBy(member => member.RoleId))
            {
                var role = current.FindRole(group.Key);
                if (role == null || group.Count() > role.limit ||
                    (!qaRolePreview && role.unlockExperience > 0 && profile?.HasRole(role) != true)) return false;
            }
            return true;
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
            if (members.Any(member => !member.ValidTraits)) return FormationIssue.InvalidTraitLoadout;
            return FormationIssue.None;
        }
    }
}
