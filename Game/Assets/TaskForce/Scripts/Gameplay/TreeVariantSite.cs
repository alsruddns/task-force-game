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

        internal const float InfectedReactionRadius = 3f;
        internal bool Valid => CheckpointNumber.Vector(position) && variant is TreeVariant.Normal or TreeVariant.Infected;
        internal bool IsInReactionRange(Vector3 point) => variant == TreeVariant.Infected &&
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

        internal void Show(TreeVariant variant)
        {
            normalVisual.enabled = variant == TreeVariant.Normal;
            infectedVisual.enabled = variant == TreeVariant.Infected;
        }
    }
}
