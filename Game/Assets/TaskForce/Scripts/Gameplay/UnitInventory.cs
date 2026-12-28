using System;

namespace TaskForce.Rts
{
    internal sealed class UnitInventory
    {
        private readonly GeneralItemDefinition[] generalSlots;
        private const double UseSeconds = 1;
        private int pendingSlot = -1;
        private double completesAt;
        internal bool IsUsing => pendingSlot >= 0;
        internal int Capacity => generalSlots.Length;
        internal event Action Changed;

        internal UnitInventory(int capacity) => generalSlots = new GeneralItemDefinition[capacity];

        internal int Count(string itemId)
        {
            int count = 0;
            foreach (var item in generalSlots)
                if (item != null && item.id == itemId) count++;
            return count;
        }

        internal bool TryStore(GeneralItemDefinition item)
        {
            if (item == null || !item.IsValid) return false;
            int slot = Array.IndexOf(generalSlots, null);
            if (slot < 0) return false;
            generalSlots[slot] = item;
            Changed?.Invoke();
            return true;
        }

        internal SupplyActionResult UseItem(Combatant actor, string itemId)
        {
            if (actor == null || !actor.Alive || actor.Enemy || !actor.TryGetComponent<SquadUnit>(out var owner) ||
                !ReferenceEquals(owner.Inventory, this))
                return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked) return SupplyActionResult.ActionBlocked;
            if (IsUsing) return SupplyActionResult.Treating;
            int slot = Array.FindIndex(generalSlots, item => item != null && item.id == itemId);
            if (slot < 0) return SupplyActionResult.NoTreatment;
            if (!actor.UsesInjuries) return Complete(actor, slot);
            var availability = generalSlots[slot].UnavailableFor(actor);
            if (availability != SupplyActionResult.Treating) return availability;
            actor.SetOrder(Order.Stop);
            pendingSlot = slot;
            completesAt = UnityEngine.Time.timeAsDouble + UseSeconds;
            Changed?.Invoke();
            return SupplyActionResult.Treating;
        }

        internal void AdvanceUse(Combatant actor, double now)
        {
            if (!IsUsing) return;
            if (!actor.Alive || actor.ActionBlocked || actor.Current != Order.Stop)
            {
                CancelUse();
                return;
            }
            if (now < completesAt) return;
            int slot = pendingSlot;
            pendingSlot = -1;
            if (Complete(actor, slot) is not (SupplyActionResult.Healed or SupplyActionResult.InfectionCured))
                Changed?.Invoke();
        }

        internal bool CancelUse()
        {
            if (!IsUsing) return false;
            pendingSlot = -1;
            Changed?.Invoke();
            return true;
        }

        private SupplyActionResult Complete(Combatant actor, int slot)
        {
            var item = generalSlots[slot];
            generalSlots[slot] = null;
            var result = item.ApplyTo(actor);
            if (result is not (SupplyActionResult.Healed or SupplyActionResult.InfectionCured))
                generalSlots[slot] = item;
            else
                Changed?.Invoke();
            return result;
        }
    }
}
