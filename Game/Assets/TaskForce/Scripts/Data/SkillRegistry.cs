using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal sealed class SkillRegistry
    {
        private readonly Dictionary<string, SkillDefinition> definitions = new(StringComparer.Ordinal);
        private readonly Dictionary<string, SkillDefinition> aliases = new(StringComparer.Ordinal);
        private readonly Dictionary<(string Role, bool Auxiliary, GrowthSkill Slot), SkillDefinition> slots = new();

        internal SkillRegistry(IEnumerable<SkillDefinition> builtIn, IEnumerable<SkillDefinition> assets,
            RoleSkillLoadoutsAsset.Role[] roles, RoleSkillLoadoutsAsset.Alias[] aliases = null)
        {
            foreach (var skill in builtIn) Register(skill);
            foreach (var skill in assets) Register(skill);
            if (aliases != null)
                foreach (var alias in aliases) RegisterAlias(alias);

            if (roles == null) throw new InvalidOperationException("Skill role loadouts are missing.");
            var seenRoles = new HashSet<string>(StringComparer.Ordinal);
            foreach (var role in roles)
            {
                if (role == null || role.id == null || !MatchCoreRules.HasRole(role.id) || !seenRoles.Add(role.id))
                    throw new InvalidOperationException($"Invalid or duplicate skill loadout role '{role?.id}'.");
                RegisterBindings(role);
            }
            if (seenRoles.Count != MatchCoreRules.RoleCount)
                throw new InvalidOperationException("A playable role is missing its skill loadout.");
        }

        private void Register(SkillDefinition skill)
        {
            if (skill == null || !definitions.TryAdd(skill.Id, skill))
                throw new InvalidOperationException($"Missing skill definition or duplicate ID '{skill?.Id}'.");
        }

        private void RegisterAlias(RoleSkillLoadoutsAsset.Alias alias)
        {
            if (string.IsNullOrWhiteSpace(alias.legacyId) || string.IsNullOrWhiteSpace(alias.definitionId) ||
                definitions.ContainsKey(alias.legacyId) || !definitions.TryGetValue(alias.definitionId, out var definition) ||
                !aliases.TryAdd(alias.legacyId, definition))
                throw new InvalidOperationException($"Invalid skill alias '{alias.legacyId}' → '{alias.definitionId}'.");
        }

        private void RegisterBindings(RoleSkillLoadoutsAsset.Role role)
        {
            if (role.bindings == null)
                throw new InvalidOperationException($"Skill loadout '{role.id}' has no bindings array.");

            var seenSkills = new HashSet<string>(StringComparer.Ordinal);
            foreach (var binding in role.bindings)
            {
                var key = (role.id, binding.auxiliary, binding.slot);
                if (binding.slot is < GrowthSkill.Q or > GrowthSkill.R ||
                    (binding.auxiliary && binding.slot == GrowthSkill.R) ||
                    binding.investment is < GrowthSkill.Q or > GrowthSkill.Training ||
                    binding.requiredRank is < 1 or > 4 ||
                    string.IsNullOrWhiteSpace(binding.definitionId))
                    throw new InvalidOperationException($"Invalid skill binding '{role.id}'/{binding.slot}.");
                var definition = Find(binding.definitionId);
                if (definition == null)
                    throw new InvalidOperationException($"Unknown skill ID '{binding.definitionId}' for '{role.id}'.");
                if (!seenSkills.Add(definition.Id) ||
                    !slots.TryAdd(key, definition.ForBinding(binding.investment, binding.requiredRank)))
                    throw new InvalidOperationException($"Duplicate skill or slot '{binding.definitionId}' for '{role.id}'.");
            }
        }

        internal SkillDefinition Find(string id) =>
            id != null && (definitions.TryGetValue(id, out var definition) || aliases.TryGetValue(id, out definition))
                ? definition : null;

        internal SkillDefinition Resolve(string role, GrowthSkill slot, bool auxiliary) =>
            slots.TryGetValue((role ?? MatchCoreRules.DefaultRoleId, auxiliary, slot), out var skill) ? skill : null;
    }
}
