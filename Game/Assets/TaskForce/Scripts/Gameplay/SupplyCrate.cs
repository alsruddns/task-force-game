using UnityEngine;

namespace TaskForce.Rts
{
    internal enum SupplyActionResult
    {
        SelectOneLivingMember, NoCrateInRange, EmptyCrate, InventoryFull, Collected,
        NoTreatment, HealingUnavailable, Healed, InfectionCured, NotInfected, Treating, ActionBlocked
    }

    internal sealed class SupplyCrate
    {
        private readonly GeneralItemDefinition item;
        private readonly float rangeSquared;

        internal Vector3 Position { get; }
        internal bool IsEmpty { get; private set; }
        internal bool ContainsInfectionCure => item is InfectionCureDefinition;

        internal SupplyCrate(Vector3 position, GeneralItemDefinition item, float pickupDistance)
        {
            Position = position;
            this.item = item;
            rangeSquared = pickupDistance * pickupDistance;
        }

        internal bool InRange(Vector3 origin) => (origin - Position).sqrMagnitude <= rangeSquared;

        internal SupplyActionResult Take(UnitInventory inventory, bool alive, Vector3 origin)
        {
            if (!alive || inventory == null) return SupplyActionResult.SelectOneLivingMember;
            if (!InRange(origin)) return SupplyActionResult.NoCrateInRange;
            if (IsEmpty) return SupplyActionResult.EmptyCrate;
            IsEmpty = true;
            if (!inventory.TryStore(item))
            {
                IsEmpty = false;
                return SupplyActionResult.InventoryFull;
            }
            return SupplyActionResult.Collected;
        }
    }
}
