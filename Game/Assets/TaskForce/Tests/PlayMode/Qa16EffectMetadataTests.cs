using System;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class Qa16EffectMetadataTests
    {
        [Test]
        public void ApprovedEffectsHaveLocalizedSlotMetadataAndSupportEffectsStayQuiet()
        {
            GameDamageType[] types = Enum.GetValues(typeof(GameDamageType)).Cast<GameDamageType>()
                .Where(type => type != GameDamageType.None).ToArray();
            Assert.That(types.Length, Is.EqualTo(7));
            Assert.That(types.Select(type => UiText.DamageGlyph(type)).Distinct().Count(), Is.EqualTo(7));
            Assert.That(types.Select(type =>
                DevelopmentRosterPanel.EffectSlotContent("Slot", "", type, korean: true).tooltip),
                Is.All.Not.Empty);

            var pyro = Role("pyro-specialist");
            var burning = pyro.DamageClassification(GrowthSkill.Q);
            Assert.That(burning.Type, Is.EqualTo(GameDamageType.Fire));
            Assert.That(burning.Application, Is.EqualTo(GameDamageApplication.Sustained));
            Assert.That(burning.Policy, Is.EqualTo(GameDamagePolicy.Unspecified));
            var burningSlot = DevelopmentRosterPanel.EffectSlotContent("Q", "Detail", burning.Type, korean: true);
            Assert.That(burningSlot.text, Is.EqualTo("Q  [F]"));
            Assert.That(burningSlot.tooltip, Is.EqualTo("Detail\n피해 유형: 화염"));

            var orbital = Role("infiltration-specialist").DamageClassification(GrowthSkill.R);
            Assert.That(orbital.Type, Is.EqualTo(GameDamageType.Energy));
            Assert.That(orbital.Application, Is.EqualTo(GameDamageApplication.Unspecified));
            var installation = Role("demolition-specialist").DamageClassification(GrowthSkill.E);
            Assert.That(installation.Type, Is.EqualTo(GameDamageType.Explosive));
            Assert.That(installation.Source, Is.EqualTo(GameDamageSource.Installation));
            Assert.That(Role("advanced-weapons-specialist").DamageClassification(GrowthSkill.W).Type,
                Is.EqualTo(GameDamageType.Energy));
            Assert.That(pyro.DamageClassification(GrowthSkill.R).Type, Is.Null);
            Assert.That(Role("bio-enhanced-operative").DamageClassification(GrowthSkill.R).Type, Is.Null);
            Assert.That(pyro.DamageClassification(GrowthSkill.W).Type, Is.EqualTo(GameDamageType.None));

            foreach (string id in new[] { "energy", "health-up", "mobility-up", "stamina", "gear.medical",
                         "gear.night-vision", "gear.energy", "gear.backpack", "armor.light" })
            {
                var item = InventoryCatalog.FindPickup(id);
                Assert.That(item.DamageClassification.Source, Is.EqualTo(GameDamageSource.Item), id);
                Assert.That(item.DamageClassification.Type, Is.EqualTo(GameDamageType.None), id);
                var slot = DevelopmentRosterPanel.EffectSlotContent(id, "", item.DamageClassification.Type, korean: true);
                Assert.That(slot.text, Is.EqualTo(id));
                Assert.That(slot.tooltip, Is.Empty);
            }
            var unknownSlot = DevelopmentRosterPanel.EffectSlotContent("R", "Detail", null, korean: true);
            Assert.That(unknownSlot.text, Is.EqualTo("R"));
            Assert.That(unknownSlot.tooltip, Is.EqualTo("Detail"));
        }

        private static DevelopmentRole Role(string id) => DevelopmentRoleCatalog.Roles.Single(role => role.Id == id);
    }
}
