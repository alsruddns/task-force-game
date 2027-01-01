using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum TreeVariant { Normal, Infected }

    [Serializable]
    internal sealed class TreeVariantCheckpoint
    {
        public string id;
        public Vector3 position;
        public TreeVariant variant;
        public bool hasCreatureState, removed;
        public double health, stun;
        public CreatureResourceCheckpoint resources;
        public CreatureDisruptionCheckpoint disruption;

        internal const float InfectedReactionRadius = 3f;
        internal bool Valid => CheckpointNumber.Vector(position) && (variant is TreeVariant.Normal or TreeVariant.Infected) &&
            (!disruption.Present || (hasCreatureState && !removed && disruption.Valid)) &&
            CheckpointNumber.Time(stun) && (stun == 0 || (hasCreatureState && !removed)) &&
            (hasCreatureState ? variant == TreeVariant.Infected &&
                (!resources.Present || (resources.Valid && resources.maximumMana == 0)) &&
                (removed ? health == 0 : double.IsFinite(health) && health > 0 &&
                    health <= (resources.Present ? resources.maximumHealth : MonsterDefinition.FixedTreeCreature.Health)) :
                !resources.Present && !removed && health == 0);
        internal bool IsInReactionRange(Vector3 point) => variant == TreeVariant.Infected && !removed &&
            (point - position).sqrMagnitude <= InfectedReactionRadius * InfectedReactionRadius;
    }

    [DisallowMultipleComponent]
    [AddComponentMenu("Task Force/Tree Variant Site")]
    public sealed class TreeVariantSite : MonoBehaviour
    {
        [SerializeField] internal string siteId;
        [SerializeField] internal Renderer normalVisual;
        [SerializeField] internal Renderer infectedVisual;

        internal bool TryGetId(out Guid id) =>
            Guid.TryParseExact(siteId, "N", out id) && id != Guid.Empty && normalVisual != null &&
            infectedVisual != null && normalVisual != infectedVisual &&
            normalVisual.transform.IsChildOf(transform) && infectedVisual.transform.IsChildOf(transform);

        internal void Show(TreeVariant variant, bool removed = false)
        {
            normalVisual.enabled = variant == TreeVariant.Normal;
            infectedVisual.enabled = variant == TreeVariant.Infected && !removed;
        }
    }
}
