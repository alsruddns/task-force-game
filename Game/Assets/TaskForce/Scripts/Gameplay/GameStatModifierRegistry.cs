using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal enum GameStatModifierOwner { Trait, CarriedItem, EquippedItem }

    internal readonly struct GameStatModifierRule
    {
        internal readonly string Id, OwnerId;
        internal readonly GameStatModifierOwner Owner;
        internal readonly GameDamageType Type;
        internal readonly GameDamageSource? Source;
        internal readonly GameDamageApplication? Application;
        internal readonly GameDamageShape? Shape;
        internal readonly GameDamagePolicy? Policy;
        internal readonly double Multiplier, Additive;

        internal GameStatModifierRule(string id, GameStatModifierOwner owner, string ownerId, GameDamageType type,
            double multiplier = 1, double additive = 0, GameDamageSource? source = null,
            GameDamageApplication? application = null, GameDamageShape? shape = null, GameDamagePolicy? policy = null)
        {
            Id = id;
            Owner = owner;
            OwnerId = ownerId;
            Type = type;
            Multiplier = multiplier;
            Additive = additive;
            Source = source;
            Application = application;
            Shape = shape;
            Policy = policy;
        }

        internal bool Valid => !string.IsNullOrWhiteSpace(Id) && !string.IsNullOrWhiteSpace(OwnerId) &&
            Enum.IsDefined(typeof(GameStatModifierOwner), Owner) &&
            (Owner != GameStatModifierOwner.Trait ||
                (CommonTraits.TryParse(OwnerId, out var trait) && trait != CommonTrait.None)) &&
            Type is >= GameDamageType.Physical and <= GameDamageType.Environmental &&
            double.IsFinite(Multiplier) && Multiplier >= 0 && double.IsFinite(Additive) &&
            (!Source.HasValue || Enum.IsDefined(typeof(GameDamageSource), Source.Value)) &&
            (!Application.HasValue || Enum.IsDefined(typeof(GameDamageApplication), Application.Value)) &&
            (!Shape.HasValue || Enum.IsDefined(typeof(GameDamageShape), Shape.Value)) &&
            (!Policy.HasValue || Enum.IsDefined(typeof(GameDamagePolicy), Policy.Value));

        internal bool Matches(GameDamageClassification definition) =>
            definition.Type == Type &&
            (!Source.HasValue || Source == definition.Source) &&
            (!Application.HasValue || Application == definition.Application) &&
            (!Shape.HasValue || Shape == definition.Shape) &&
            (!Policy.HasValue || Policy == definition.Policy);

        internal bool IsOwned(UnitInventory inventory, TraitRun traits)
        {
            if (Owner == GameStatModifierOwner.Trait)
                return traits != null && CommonTraits.TryParse(OwnerId, out var trait) && traits.Equipped(trait);
            return inventory?.OwnsModifierItem(OwnerId, requireEquipped: Owner == GameStatModifierOwner.EquippedItem) == true;
        }
    }

    internal sealed class GameStatModifierRegistry
    {
        // Production has no approved category-specific modifiers yet.
        internal static readonly GameStatModifierRegistry Approved = new();
        private readonly GameStatModifierRule[] rules;

        internal GameStatModifierRegistry(params GameStatModifierRule[] rules)
        {
            this.rules = (GameStatModifierRule[])rules.Clone();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rule in this.rules)
                if (!rule.Valid || !ids.Add(rule.Id))
                    throw new ArgumentException("Invalid or duplicate game stat modifier.", nameof(rules));
        }

        internal (double Multiplier, double Additive) Resolve(GameDamageClassification definition,
            UnitInventory inventory = null, TraitRun traits = null)
        {
            if (definition.Type is null or GameDamageType.None) return (1, 0);
            double multiplier = 1, additive = 0;
            foreach (var rule in rules)
            {
                if (!rule.Matches(definition) || !rule.IsOwned(inventory, traits)) continue;
                multiplier *= rule.Multiplier;
                additive += rule.Additive;
            }
            return (multiplier, additive);
        }
    }
}
