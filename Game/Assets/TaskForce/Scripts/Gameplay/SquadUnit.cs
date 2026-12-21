using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [RequireComponent(typeof(UnitNavigation))]
    public sealed class SquadUnit : MonoBehaviour
    {
        [SerializeField] private string unitId;
        [SerializeField] private Transform selectionAnchor;
        [SerializeField] private SelectionIndicator selectionIndicator;
        [SerializeField] private UnitNavigation navigation;

        public string UnitId => unitId;
        public Vector3 SelectionPoint => selectionAnchor.position;
        public UnitNavigation Navigation => navigation;
        public bool IsSelected { get; private set; }
        public UnitProgression Progression { get; internal set; }
        public SquadFormation.Member DeploymentMember { get; internal set; }
        public bool IsLeader { get; internal set; }
        public Rank DisplayRank => IsLeader ? Rank.Officer : DeploymentMember?.BaseRank ?? Rank.Unspecified;

        public event Action<SquadUnit> Disabled;
        public event Action<SquadUnit> Destroyed;

        internal void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (selectionIndicator != null)
                selectionIndicator.SetSelected(selected);
        }

        private void OnDisable()
        {
            SetSelected(false);
            Disabled?.Invoke(this);
        }

        private void OnDestroy() => Destroyed?.Invoke(this);
    }
}
