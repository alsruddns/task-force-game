using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public enum LocomotionAppearanceState { Idle = 0, Walk = 1, Jog = 2 }

    // Attach to a unit root when its visual rig consumes locomotion data.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnitNavigation))]
    public sealed class LocomotionAppearance : MonoBehaviour
    {
        private UnitNavigation navigation;

        public LocomotionAppearanceState State { get; private set; }
        public event Action<LocomotionAppearanceState> StateChanged;

        private void Awake() => navigation = GetComponent<UnitNavigation>();

        private void OnEnable() => Refresh();

        private void LateUpdate()
        {
            if (Time.timeScale > 0) Refresh();
        }

        private void OnDisable() => SetState(LocomotionAppearanceState.Idle);

        private void Refresh()
        {
            var state = !navigation.HasDestination || !navigation.IsReady || navigation.Agent.isStopped ||
                navigation.Agent.velocity.sqrMagnitude <= .0001f
                ? LocomotionAppearanceState.Idle
                : navigation.IsSprinting ? LocomotionAppearanceState.Jog : LocomotionAppearanceState.Walk;
            SetState(state);
        }

        private void SetState(LocomotionAppearanceState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
