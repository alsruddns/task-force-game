using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;

namespace TaskForce.Tests.EditMode
{
    public sealed class SupplyCrateTests
    {
        private sealed class OtherItem : GeneralItemDefinition { }

        [Test]
        public void RequiresLivingRecipientInRangeAndCannotBeTakenTwice()
        {
            var item = new TreatmentDefinition { id = "aid", healthRestored = 3 };
            var crate = new SupplyCrate(Vector3.zero, item, 3);
            var first = new UnitInventory(5);
            var second = new UnitInventory(5);
            Assert.That(crate.Take(first, false, Vector3.zero), Is.EqualTo(SupplyActionResult.SelectOneLivingMember));
            Assert.That(crate.Take(first, true, Vector3.right * 3.01f), Is.EqualTo(SupplyActionResult.NoCrateInRange));
            Assert.That(crate.IsEmpty, Is.False);
            Assert.That(crate.Revision, Is.Zero);
            Assert.That(crate.Take(first, true, Vector3.right * 3), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(crate.Take(second, true, Vector3.zero), Is.EqualTo(SupplyActionResult.EmptyCrate));
            Assert.That(SupplyMarkers.TryMarkerPoint(crate, Vector2.zero, out _), Is.False);
            Assert.That(crate.Revision, Is.EqualTo(1));
            Assert.That(first.Count("aid"), Is.EqualTo(1));
            Assert.That(second.Count("aid"), Is.Zero);
        }

        [Test]
        public void FullGeneralSlotsLeaveCrateAvailable()
        {
            var item = new TreatmentDefinition { id = "aid" };
            var crate = new SupplyCrate(Vector3.zero, item, 3);
            var full = new UnitInventory(5);
            for (int index = 0; index < 5; index++)
                Assert.That(full.TryStore(new OtherItem { id = "spare" }), Is.True);
            Assert.That(crate.Take(full, true, Vector3.zero), Is.EqualTo(SupplyActionResult.InventoryFull));
            Assert.That(crate.IsEmpty, Is.False);
            Assert.That(crate.Revision, Is.Zero);
            Assert.That(full.Count("aid"), Is.Zero);
            Assert.That(SupplyMarkers.TryMarkerPoint(crate, Vector2.zero, out _), Is.True);
            Assert.That(crate.Take(new UnitInventory(5), true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
        }
    }
}
