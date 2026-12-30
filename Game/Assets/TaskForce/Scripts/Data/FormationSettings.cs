using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public enum Rank { Unspecified, Enlisted, Officer }

    [Serializable]
    public sealed class FormationSettings
    {
        [Serializable]
        public sealed class Role
        {
            public string id;
            public string label;
            public Rank baseRank;
            [Min(1)] public int limit;
            public string defaultName;
            [Min(0)] public int unlockExperience;
            public string buttonName;
        }

        [Min(1)] public int maxSquadSize;
        [Min(1)] public int maxNameLength;
        public Role[] roles = Array.Empty<Role>();

        internal Role FindRole(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Array.Find(roles, role => role != null && string.Equals(role.id, id, StringComparison.Ordinal));
        }
    }
}
