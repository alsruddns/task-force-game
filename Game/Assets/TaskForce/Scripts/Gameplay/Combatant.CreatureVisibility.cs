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
        internal bool AbyssWormSurfaced { get; private set; }
        internal bool IsBuriedAbyssWorm => IsAbyssWorm && !AbyssWormSurfaced;
        internal bool HasCreaturePresentationOverride => HasCreatureConcealment || IsAbyssWorm;
        internal Vector3 CreatureMarkerPosition => IsBuriedAbyssWorm ? creatureNavigation.Snapshot.anchor : transform.position;

        // The emergence event owns both transitions. This flag leaves the movement path unchanged.
        internal bool SetAbyssWormSurfaced(bool surfaced)
        {
            if (!IsAbyssWorm || !Alive) return false;
            AbyssWormSurfaced = surfaced;
            SetCreaturePresentationVisible(surfaced && encounter.IsCreaturePresented(this));
            return true;
        }

        private void InitializeCreatureVisibility(double now)
        {
            lastCreatureActivityAt = now;
            lastCreatureVisibilityPosition = transform.position;
            lastCreatureActionClock = nextHit;
            if (!HasCreaturePresentationOverride) return;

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
            AbyssWormSurfaced = false;
            if (HasCreaturePresentationOverride) SetCreaturePresentationVisible(true);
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
