using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class SquadGrowthPreset
    {
        internal const string RosterKey = "taskforce.formation-growth";
        private const string TemplatePrefix = "taskforce.role-growth.";
        private const int LegacyVersion = 1;
        private const int RosterVersion = 2;
        private const int TemplateVersion = 1;

        [Serializable]
        private sealed class Roster
        {
            public int version;
            public string teamName;
            public int leader;
            public Entry[] members;
        }

        [Serializable]
        private sealed class Entry
        {
            public string role, name;
            public int id;
            public AutomaticRecoveryItems recovery;
            public GrowthPlan plan;
            public string[] traits;
        }

        [Serializable]
        private sealed class Template
        {
            public int version;
            public GrowthPlan plan;
        }

        internal static string Encode(SquadFormation squad) => Encode(squad.TeamName, squad.Members, squad.Leader);

        internal static string Encode(string teamName, IReadOnlyList<SquadFormation.Member> roster,
            SquadFormation.Member teamLeader, IReadOnlyList<GrowthPlan> livePlans = null)
        {
            var members = new Entry[roster.Count];
            int leader = -1;
            for (int i = 0; i < members.Length; i++)
            {
                var member = roster[i];
                members[i] = new Entry
                {
                    role = member.RoleId, name = member.Name, plan = livePlans?[i] ?? member.Growth,
                    id = member.Id, recovery = member.RecoveryOptions,
                    traits = new[] { CommonTraits.Id(member.TraitAt(0)), CommonTraits.Id(member.TraitAt(1)) }
                };
                if (teamLeader == member) leader = i;
            }
            return JsonUtility.ToJson(new Roster { version = RosterVersion, teamName = teamName, leader = leader, members = members });
        }

        internal static SquadFormation Decode(string json, FormationSettings settings, TraitProfile profile = null,
            bool isolatedRoster = false)
        {
            var data = Read<Roster>(json);
            if (data == null || (data.version != LegacyVersion && data.version != RosterVersion) || data.members == null || data.members.Length > settings.maxSquadSize ||
                data.leader < 0 || data.leader >= data.members.Length) return null;

            var squad = new SquadFormation(settings, developmentTraits: isolatedRoster) { TeamName = data.teamName };
            foreach (var member in data.members)
            {
                if (member?.plan?.IsValid != true) return null;
                bool legacy = data.version == LegacyVersion;
                if ((!legacy && !member.recovery.Valid) ||
                    squad.TryAdd(member.role, legacy ? null : member.id) != FormationIssue.None)
                    return null;
                var added = squad.Members[squad.Members.Count - 1];
                added.Growth = member.plan;
                if (!legacy) added.RecoveryOptions = member.recovery;
                if (member.name != null && !added.TryRename(member.name)) return null;
                if (member.traits == null) continue;
                if (member.traits.Length > CommonTraits.Slots) return null;
                for (int i = 0; i < member.traits.Length; i++)
                {
                    if (!CommonTraits.TryParse(member.traits[i], out var trait, development: isolatedRoster)) return null;
                    bool equipped = isolatedRoster
                        ? UnitCommand.CanEquipIsolatedTrait(trait, added.RoleId) && added.TrySetTraitSelection(i, trait)
                        : added.TrySetTrait(i, trait, profile);
                    if (!equipped) return null;
                }
            }
            squad.SetLeader(squad.Members[data.leader]);
            return squad.ValidateRoster() == FormationIssue.None ? squad : null;
        }

        internal static bool Save(SquadFormation squad, FormationSettings settings, TraitProfile profile = null,
            string key = RosterKey)
        {
            if (UnitCommand.QaRolePreviewRequested || squad.ValidateRoster() != FormationIssue.None) return false;
            // Leave an unreadable, newer, or map-incompatible stored roster intact.
            if (PlayerPrefs.HasKey(key) && Load(settings, profile, key) == null) return false;
            PlayerPrefs.SetString(key, Encode(squad));
            PlayerPrefs.Save();
            return true;
        }

        internal static SquadFormation Load(FormationSettings settings, TraitProfile profile = null, string key = RosterKey) =>
            UnitCommand.QaRolePreviewRequested ? null : Decode(PlayerPrefs.GetString(key, ""), settings, profile);

        internal static GrowthPlan LoadTemplate(string role) =>
            UnitCommand.QaRolePreviewRequested ? null : ReadTemplate(PlayerPrefs.GetString(TemplatePrefix + role, ""))?.plan;

        internal static bool SaveTemplate(string role, GrowthPlan source)
        {
            if (UnitCommand.QaRolePreviewRequested) return false;
            string key = TemplatePrefix + role;
            if (PlayerPrefs.HasKey(key) && ReadTemplate(PlayerPrefs.GetString(key)) == null) return false;
            var template = source.Copy();
            template.Enabled = false;
            PlayerPrefs.SetString(key, JsonUtility.ToJson(new Template { version = TemplateVersion, plan = template }));
            PlayerPrefs.Save();
            return true;
        }

        private static Template ReadTemplate(string json)
        {
            var data = Read<Template>(json);
            return data?.version == TemplateVersion && data.plan?.IsValid == true ? data : null;
        }

        private static T Read<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }
    }
}
