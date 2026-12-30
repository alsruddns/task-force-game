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

        [Test]
        public void SharedMetadataCoversFarmGearLegacySlotsAndExistingStatusDefinitions()
        {
            Assert.That(InventoryCatalog.FarmDisplayEquipment.Count, Is.EqualTo(14));
            foreach (var item in InventoryCatalog.FarmDisplayEquipment)
            {
                var classification = item.DamageClassification;
                Assert.That(classification.Type, Is.EqualTo(GameDamageType.Physical), item.Id);
                Assert.That(classification.Source, Is.EqualTo(GameDamageSource.Item), item.Id);
                var tooltip = UiText.DamageTooltip(classification.Type, korean: true);
                Assert.That(UiText.AppendDamageTooltip("상세", tooltip), Is.EqualTo("상세\n피해 유형: 일반"));
                Assert.That(DevelopmentRosterPanel.EffectSlotContent(item.Id, "", classification.Type, true).text,
                    Is.EqualTo($"{item.Id}  [P]"));
            }

            var type = DevelopmentRosterPanel.RosterSkillDamageType("engineer", null, GrowthSkill.W);
            Assert.That(type, Is.EqualTo(GameDamageType.Explosive));
            Assert.That(DevelopmentRosterPanel.RosterSkillDamageType("medic", null, GrowthSkill.Q), Is.EqualTo(GameDamageType.None));
            Assert.That(DevelopmentRosterPanel.RosterSkillDamageType("machine-gunner", null, GrowthSkill.W), Is.Null);
            var pyro = Role("pyro-specialist");
            Assert.That(DevelopmentRosterPanel.RosterSkillDamageType(pyro.Id, pyro, GrowthSkill.Q), Is.EqualTo(GameDamageType.Fire));
            Assert.That(DevelopmentRosterPanel.RosterSkillDamageType(pyro.Id, pyro, GrowthSkill.R), Is.Null);

            foreach (var injury in new[] { Injury.Infection, Injury.AdvancedInfection, Injury.Bleeding, Injury.AdvancedBleeding })
            {
                var classification = InjuryRules.DamageClassification(injury);
                bool infection = injury is Injury.Infection or Injury.AdvancedInfection;
                Assert.That(classification.Source, Is.EqualTo(GameDamageSource.Status));
                var content = DevelopmentRosterPanel.EffectSlotContent("상태", "", classification.Type, true);
                Assert.That(content.text, Is.EqualTo(infection ? "상태  [I]" : "상태  [B]"));
                Assert.That(content.tooltip, Is.EqualTo(infection ? "피해 유형: 감염" : "피해 유형: 출혈"));
            }
            Assert.That(InjuryRules.DamageClassification(Injury.Critical).Type, Is.Null);
            Assert.That(InjuryRules.DamageClassification(Injury.LegFracture).Type, Is.EqualTo(GameDamageType.None));

            foreach (var kind in new[] { WeatherKind.Snow, WeatherKind.Tornado, WeatherKind.Earthquake })
            {
                var classification = WeatherCycle.DamageClassification(kind);
                Assert.That(classification.Type, Is.EqualTo(GameDamageType.Environmental));
                Assert.That(classification.Source, Is.EqualTo(GameDamageSource.Environment));
                Assert.That(UiText.DamageTooltip(classification.Type, true), Is.EqualTo("피해 유형: 환경"));
            }
            Assert.That(WeatherCycle.DamageClassification(WeatherKind.Thunderstorm).Type, Is.EqualTo(GameDamageType.None));
        }

        private static DevelopmentRole Role(string id) => DevelopmentRoleCatalog.Roles.Single(role => role.Id == id);
    }
}
