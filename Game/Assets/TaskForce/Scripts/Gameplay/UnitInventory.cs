using System;

namespace TaskForce.Rts
{
    internal sealed class UnitInventory
    {
        private readonly GeneralItemDefinition[] generalSlots;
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

        internal SupplyActionResult UseTreatment(Combatant actor, string itemId)
        {
            if (actor == null || !actor.Alive || actor.Enemy || !actor.TryGetComponent<SquadUnit>(out var owner) ||
                !ReferenceEquals(owner.Inventory, this))
                return SupplyActionResult.SelectOneLivingMember;
            int slot = Array.FindIndex(generalSlots, item => item is TreatmentDefinition treatment && treatment.id == itemId);
            if (slot < 0) return SupplyActionResult.NoTreatment;
            var selectedTreatment = (TreatmentDefinition)generalSlots[slot];
            generalSlots[slot] = null;
            if (!actor.TryHeal(selectedTreatment.healthRestored))
            {
                generalSlots[slot] = selectedTreatment;
                return SupplyActionResult.HealingUnavailable;
            }
            Changed?.Invoke();
            return SupplyActionResult.Healed;
        }
    }
}
