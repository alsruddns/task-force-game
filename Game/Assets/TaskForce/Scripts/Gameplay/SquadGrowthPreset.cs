using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class SquadGrowthPreset
    {
        internal const string RosterKey = "taskforce.formation-growth";
        private const string TemplatePrefix = "taskforce.role-growth.";
        private const int Version = 1;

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
            public string role;
            public GrowthPlan plan;
        }

        [Serializable]
        private sealed class Template
        {
            public int version;
            public GrowthPlan plan;
        }

        internal static string Encode(SquadFormation squad)
        {
            var members = new Entry[squad.Members.Count];
            int leader = -1;
            for (int i = 0; i < members.Length; i++)
            {
                var member = squad.Members[i];
                members[i] = new Entry { role = member.RoleId, plan = member.Growth };
                if (squad.Leader == member) leader = i;
            }
            return JsonUtility.ToJson(new Roster { version = Version, teamName = squad.TeamName, leader = leader, members = members });
        }

        internal static SquadFormation Decode(string json, FormationSettings settings)
        {
            var data = Read<Roster>(json);
            if (data?.version != Version || data.members == null || data.members.Length > settings.maxSquadSize ||
                data.leader < 0 || data.leader >= data.members.Length) return null;

            var squad = new SquadFormation(settings) { TeamName = data.teamName };
            foreach (var member in data.members)
            {
                if (member?.plan?.IsValid != true || squad.TryAdd(member.role) != FormationIssue.None)
                    return null;
                squad.Members[squad.Members.Count - 1].Growth = member.plan;
            }
            squad.SetLeader(squad.Members[data.leader]);
            return squad.ValidateRoster() == FormationIssue.None ? squad : null;
        }

        internal static bool Save(SquadFormation squad, FormationSettings settings)
        {
            if (squad.ValidateRoster() != FormationIssue.None) return false;
            // Leave an unreadable, newer, or map-incompatible stored roster intact.
            if (PlayerPrefs.HasKey(RosterKey) && Load(settings) == null) return false;
            PlayerPrefs.SetString(RosterKey, Encode(squad));
            PlayerPrefs.Save();
            return true;
        }

        internal static SquadFormation Load(FormationSettings settings) =>
            Decode(PlayerPrefs.GetString(RosterKey, ""), settings);

        internal static GrowthPlan LoadTemplate(string role) =>
            ReadTemplate(PlayerPrefs.GetString(TemplatePrefix + role, ""))?.plan;

        internal static bool SaveTemplate(string role, GrowthPlan source)
        {
            string key = TemplatePrefix + role;
            if (PlayerPrefs.HasKey(key) && ReadTemplate(PlayerPrefs.GetString(key)) == null) return false;
            var template = source.Copy();
            template.Enabled = false;
            PlayerPrefs.SetString(key, JsonUtility.ToJson(new Template { version = Version, plan = template }));
            PlayerPrefs.Save();
            return true;
        }

        private static Template ReadTemplate(string json)
        {
            var data = Read<Template>(json);
            return data?.version == Version && data.plan?.IsValid == true ? data : null;
        }

        private static T Read<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }
    }
}
