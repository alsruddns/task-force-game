using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private (int Member, Guid Entity, int Revision, bool Locker)? developmentRemoval;
        internal bool DevelopmentRemovalPending => developmentRemoval.HasValue &&
            developmentRemoval.Value.Member == DevelopmentSkillMember?.Member.Id;

        private bool CanChooseDevelopmentRemoval => !DevelopmentTrainingPaused &&
            DevelopmentSkillMember is { Health: > 0, DevelopmentActionLocked: false, Inventory: { IsUsing: false } } &&
            !selection.Selected[0].HasExtracted;

        internal IEnumerable<SupplyCrate> DevelopmentRemovableGroundSupplies()
        {
            if (!CanChooseDevelopmentRemoval) yield break;
            var origin = selection.Selected[0].transform.position;
            foreach (var crates in DevelopmentGroundSupplyLists())
                foreach (var crate in crates)
                    if (crate.ItemCount > 0 && crate.InRange(origin) &&
                        SameDevelopmentInventoryFloor(origin, crate.Position)) yield return crate;
        }

        private IEnumerable<List<SupplyCrate>> DevelopmentGroundSupplyLists()
        {
            yield return trainingRoster.TrainingSupplies;
            yield return trainingRoster.FixedSupplies;
            yield return trainingRoster.ScheduledSupplies;
            yield return trainingRoster.DroppedGear;
        }

        internal IEnumerable<InstalledStructure> DevelopmentRemovableLockers()
        {
            if (!CanChooseDevelopmentRemoval) yield break;
            foreach (var site in DevelopmentInstallations)
                if (site.Kind == InstallationKind.SupplyStorage && CanReachDevelopmentInstallation(selection.Selected[0], site))
                    yield return site;
        }

        internal bool ChooseDevelopmentGroundRemoval(Guid id)
        {
            var crate = DevelopmentRemovableGroundSupplies().FirstOrDefault(item => item.EntityId == id);
            if (crate == null) return false;
            ClearDevelopmentPointAim();
            developmentRemoval = (DevelopmentSkillMember.Member.Id, id, crate.Revision, false);
            return true;
        }

        internal bool ChooseDevelopmentLockerRemoval(Guid id)
        {
            if (!DevelopmentRemovableLockers().Any(site => site.EntityId == id)) return false;
            ClearDevelopmentPointAim();
            developmentRemoval = (DevelopmentSkillMember.Member.Id, id, 0, true);
            return true;
        }

        internal bool CancelDevelopmentRemoval()
        {
            if (!DevelopmentRemovalPending) return false;
            developmentRemoval = null;
            return true;
        }

        internal bool ConfirmDevelopmentRemoval()
        {
            if (!DevelopmentRemovalPending) return false;
            var (_, id, revision, locker) = developmentRemoval.Value;
            developmentRemoval = null;
            if (locker)
            {
                var site = DevelopmentRemovableLockers().FirstOrDefault(value => value.EntityId == id);
                return site?.SetDevelopmentLockerRemoved() == true;
            }

            var crate = DevelopmentRemovableGroundSupplies().FirstOrDefault(value => value.EntityId == id && value.Revision == revision);
            if (crate == null || !crate.RemoveContents()) return false;
            foreach (var crates in DevelopmentGroundSupplyLists())
                if (crates.Remove(crate)) break;
            return true;
        }

        private void OnDevelopmentInstallationRemoved(DevelopmentRoster roster, InstalledStructure site)
        {
            if (site.WasDestroyed && site.Storage != null)
                foreach (var items in site.Storage.DrainStorage())
                    roster.DroppedGear.Add(new SupplyCrate(site.transform.position, items, settings.supplies.pickupDistance, SupplySource.Dropped));

            foreach (int owner in roster.InstallationOrders.Where(entry => entry.Value.Target == site)
                .Select(entry => entry.Key).ToArray()) roster.InstallationOrders.Remove(owner);
        }
    }
}
