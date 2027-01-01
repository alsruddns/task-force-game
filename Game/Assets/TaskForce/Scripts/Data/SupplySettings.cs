using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public abstract class GeneralItemDefinition
    {
        public string id;
        internal virtual bool IsValid => !string.IsNullOrWhiteSpace(id);
        internal virtual SupplyActionResult ApplyTo(Combatant actor, Combatant source = null) => SupplyActionResult.NoTreatment;
        internal virtual SupplyActionResult UnavailableFor(Combatant actor) => SupplyActionResult.NoTreatment;
    }

    [Serializable]
    public sealed class TreatmentDefinition : GeneralItemDefinition
    {
        [Min(1)] public int healthRestored = 30;

        internal override bool IsValid => base.IsValid && healthRestored > 0;

        internal override SupplyActionResult UnavailableFor(Combatant actor) =>
            actor.CurrentHealth < actor.Maximum || actor.CanTreat(InjuryTreatment.FirstAidItem)
                ? SupplyActionResult.Treating : SupplyActionResult.HealingUnavailable;

        internal override SupplyActionResult ApplyTo(Combatant actor, Combatant source = null)
        {
            bool healed = actor.TryHeal(healthRestored, source);
            bool treated = actor.TreatInjuries(InjuryTreatment.FirstAidItem, source);
            return healed || treated ? SupplyActionResult.Healed : SupplyActionResult.HealingUnavailable;
        }
    }

    [Serializable]
    public sealed class InfectionCureDefinition : GeneralItemDefinition
    {
        internal override SupplyActionResult UnavailableFor(Combatant actor) =>
            actor.IsInfected ? SupplyActionResult.Treating : SupplyActionResult.NotInfected;

        internal override SupplyActionResult ApplyTo(Combatant actor, Combatant source = null) =>
            actor.TryCureInfection(source) ? SupplyActionResult.InfectionCured : SupplyActionResult.NotInfected;
    }

    [Serializable]
    public sealed class SupplySettings
    {
        [Min(1)] public int generalSlots = 5;
        [Min(.01f)] public float pickupDistance = 3.5f;
        public TreatmentDefinition treatment = new() { id = "treatment" };
        public Vector3[] cratePositions = Array.Empty<Vector3>();
        public InfectionCureDefinition infectionCure = new() { id = "infection-cure" };
        public Vector3[] cureCratePositions = Array.Empty<Vector3>();

        [Serializable]
        public sealed class EquipmentPlacement
        {
            public string equipmentId;
            [Tooltip("Optional Map01 editor region. Empty uses the existing regional area at the position.")]
            public string region;
            public Vector3 position;
            [Min(1)] public int quantity = 1;
            [Min(1)] public int floor = 1;
        }

        public EquipmentPlacement[] equipment = Array.Empty<EquipmentPlacement>();

        internal int FixedPlacementCount =>
            (cratePositions?.Length ?? 0) + (cureCratePositions?.Length ?? 0) + (equipment?.Length ?? 0);

        internal bool IsValid => generalSlots > 0 && float.IsFinite(pickupDistance) &&
            pickupDistance > 0 && treatment != null && treatment.IsValid &&
            infectionCure != null && infectionCure.IsValid && treatment.id != infectionCure.id;
    }
}
