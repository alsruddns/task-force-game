using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public abstract class GeneralItemDefinition
    {
        public string id;
        internal virtual bool IsValid => !string.IsNullOrWhiteSpace(id);
    }

    [Serializable]
    public sealed class TreatmentDefinition : GeneralItemDefinition
    {
        [Min(1)] public int healthRestored = 30;

        internal override bool IsValid => base.IsValid && healthRestored > 0;
    }

    [Serializable]
    public sealed class SupplySettings
    {
        [Min(1)] public int generalSlots = 5;
        [Min(.01f)] public float pickupDistance = 3.5f;
        public TreatmentDefinition treatment = new() { id = "treatment" };
        public Vector3[] cratePositions = Array.Empty<Vector3>();

        internal bool IsValid => generalSlots > 0 && float.IsFinite(pickupDistance) &&
            pickupDistance > 0 && treatment != null && treatment.IsValid;
    }
}
