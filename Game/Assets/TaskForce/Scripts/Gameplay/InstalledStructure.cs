using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum InstallationKind { Barricade, Light, Generator }

    internal sealed class InstalledStructure : MonoBehaviour
    {
        internal InstallationKind Kind { get; private set; }
        internal SquadUnit Owner { get; private set; }
        internal ItemInstance Item { get; private set; }
        internal double MaximumHealth { get; private set; }
        internal double Health { get; private set; }
        internal double Energy { get; private set; }
        internal double MaximumEnergy => Kind == InstallationKind.Light ? 300 : Kind == InstallationKind.Generator ? 250 : 0;
        internal bool LightOn { get; private set; }
        internal bool Active { get; private set; }
        internal bool Recoverable => Active && (Item == null || Health >= MaximumHealth * .5);
        internal readonly List<Combatant> Charging = new();
        private Action<InstalledStructure> remove;

        internal void Initialize(InstallationKind kind, SquadUnit owner, ItemInstance item, double maximumHealth,
            Action<InstalledStructure> remove)
        {
            Kind = kind;
            Owner = owner;
            Item = item;
            MaximumHealth = item?.InstallationMaximum ?? maximumHealth;
            Health = item?.InstallationHealth ?? MaximumHealth;
            Energy = item?.InstallationEnergy ?? (kind == InstallationKind.Light ? 300 : kind == InstallationKind.Generator ? 100 : 0);
            this.remove = remove;
            Active = true;
        }

        internal void ToggleLight()
        {
            if (Active && Kind == InstallationKind.Light) LightOn = !LightOn && Energy > 0;
        }

        internal void Advance(float seconds)
        {
            if (!Active || seconds <= 0) return;
            Heal(seconds);
            if (Kind == InstallationKind.Light && LightOn)
            {
                Energy = Math.Max(0, Energy - seconds);
                if (Energy == 0) LightOn = false;
            }
            else Energy = Math.Min(MaximumEnergy, Energy + 1.5 * seconds);
        }

        internal double TransferEnergy(double amount)
        {
            double value = Math.Min(Energy, amount);
            Energy -= value;
            return value;
        }

        // Existing shared sight only uses this while the light is running.
        internal bool Illuminates(Vector3 point)
        {
            if (!Active || !LightOn) return false;
            Vector3 offset = point - transform.position;
            offset.y = 0;
            const float radius = 400;
            const float cosineOfHalfAngle = .70710678f; // 90° prototype cone, pending design.
            return offset.sqrMagnitude <= radius * radius &&
                Vector3.Dot(transform.forward, offset) >= offset.magnitude * cosineOfHalfAngle;
        }

        internal void Heal(double amount) => Health = Math.Min(MaximumHealth, Health + amount);

        internal void Damage(double amount)
        {
            if (!Active || amount <= 0 || !double.IsFinite(amount)) return;
            Health = Math.Max(0, Health - amount);
            if (Health == 0) Remove();
        }

        internal void Remove()
        {
            if (!Active) return;
            Active = false;
            LightOn = false;
            Charging.Clear();
            remove(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
