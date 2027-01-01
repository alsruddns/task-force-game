using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double lastCreatureActivityAt;
        private Vector3 lastCreatureVisibilityPosition;
        private float lastCreatureActionClock;
        private Renderer[] creatureVisibilityRenderers;
        private bool[] creatureVisibilityDefaults;

        internal bool CreatureConcealed { get; private set; }
        internal bool HasCreatureConcealment => Monster?.IdleConcealmentDelay > 0;
        internal bool IsAbyssWorm => Monster?.Id == Map01MonsterDesignCatalog.AbyssWormId;
        private AbyssWormEmergence abyssWormEmergence;
        internal bool IsBuriedAbyssWorm => IsBuriedAbyssWormAt(Time.timeAsDouble);
        internal bool IsBuriedAbyssWormAt(double now) => IsAbyssWorm &&
            abyssWormEmergence.PhaseAt(now) != AbyssWormEmergencePhase.Exposed;
        internal Vector3 CreatureMarkerPosition => IsAbyssWorm ? creatureNavigation.Snapshot.anchor : transform.position;

        // A caller may request a presentation event; this entry point does not schedule one.
        internal bool TryStartAbyssWormEmergence() =>
            IsAbyssWorm && isActiveAndEnabled && CanReceiveMatchEffects && Time.timeScale > 0 &&
            abyssWormEmergence.TryStart(Time.timeAsDouble);

        internal void DrawAbyssWormEmergence(Camera view, double now, bool positionVisible)
        {
            if (!IsAbyssWorm || !isActiveAndEnabled || !CanReceiveMatchEffects) return;
            var phase = abyssWormEmergence.PhaseAt(now);
            // The brief ground warning is independent of the continuous position marker.
            if (phase == AbyssWormEmergencePhase.Warning ||
                (phase == AbyssWormEmergencePhase.Exposed && positionVisible))
                CreatureTerrainVisual.DrawWorm(view, creatureNavigation.Snapshot.anchor, phase, abyssWormEmergence.Remaining(now));
        }

        private void InitializeCreatureVisibility(double now)
        {
            lastCreatureActivityAt = now;
            lastCreatureVisibilityPosition = transform.position;
            lastCreatureActionClock = nextHit;
            if (!Enemy) return;

            if (creatureVisibilityRenderers == null)
            {
                creatureVisibilityRenderers = GetComponentsInChildren<Renderer>(true);
                creatureVisibilityDefaults = Array.ConvertAll(creatureVisibilityRenderers, renderer => renderer.forceRenderingOff);
            }
            SetCreaturePresentationVisible(false);
        }

        private void ResetCreatureVisibility()
        {
            CreatureConcealed = false;
            abyssWormEmergence = default;
            SetCreaturePresentationVisible(true);
        }

        private void RecordCreatureActivity(double now)
        {
            if (!HasCreatureConcealment) return;
            lastCreatureActivityAt = now;
            if (!CreatureConcealed) return;

            CreatureConcealed = false;
            SetCreaturePresentationVisible(encounter.IsCreaturePresented(this));
        }

        private void AdvanceCreatureVisibility(double now)
        {
            if (IsAbyssWorm)
            {
                RefreshAbyssWormPresentation(now);
                return;
            }
            if (!HasCreatureConcealment) return;
            var position = transform.position;
            // Observe ordinary movement and the existing action clock without driving either system.
            if (position != lastCreatureVisibilityPosition || nextHit != lastCreatureActionClock)
                RecordCreatureActivity(now);
            lastCreatureVisibilityPosition = position;
            lastCreatureActionClock = nextHit;

            if (CreatureConcealed || now - lastCreatureActivityAt < Monster.IdleConcealmentDelay) return;
            CreatureConcealed = true;
            SetCreaturePresentationVisible(false);
        }

        internal void RefreshAbyssWormPresentation(double now) =>
            SetCreaturePresentationVisible(!IsBuriedAbyssWormAt(now) && encounter.TryReadAbyssWormMarker(this, now, out _));

        internal void SetCreaturePresentationVisible(bool visible)
        {
            if (creatureVisibilityRenderers == null) return;
            for (int i = 0; i < creatureVisibilityRenderers.Length; i++)
                if (creatureVisibilityRenderers[i] != null)
                    creatureVisibilityRenderers[i].forceRenderingOff = !visible || creatureVisibilityDefaults[i];
        }

        private double CaptureCreatureIdle(double now) => !HasCreatureConcealment ? 0 :
            CreatureConcealed ? Monster.IdleConcealmentDelay :
            Math.Clamp(now - lastCreatureActivityAt, 0, Monster.IdleConcealmentDelay);

        private void RestoreCreatureVisibility(double idle, double now)
        {
            if (!HasCreatureConcealment) return;

            lastCreatureActivityAt = now - idle;
            lastCreatureVisibilityPosition = transform.position;
            lastCreatureActionClock = nextHit;
            CreatureConcealed = idle >= Monster.IdleConcealmentDelay;
            SetCreaturePresentationVisible(encounter.IsCreaturePresented(this));
        }
    }
}
