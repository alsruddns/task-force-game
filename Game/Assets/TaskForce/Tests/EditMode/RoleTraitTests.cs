using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class RoleTraitTests
    {
        [Test]
        public void ExtraRoleDefinitionsPageByOwnerWithoutChangingPublishedTraits()
        {
            var extra = new[]
            {
                new CommonTraitDefinition(CommonTrait.None, "fixture-support-two", requiredRole: ClassSkills.Medic),
                new CommonTraitDefinition(CommonTrait.None, "fixture-support-three", requiredRole: ClassSkills.Medic)
            };
            var catalog = CommonTraits.Definitions.Concat(extra).ToArray();
            var rows = new CommonTraitDefinition[CommonTraits.PanelRows];
            Assert.That(CommonTraits.CopyTraitPage(catalog, ClassSkills.Medic, 0, rows), Is.EqualTo(2));
            Assert.That(rows.Last().Id, Is.EqualTo("medic-healing-charges"));
            Assert.That(CommonTraits.CopyTraitPage(catalog, ClassSkills.Medic, 1, rows), Is.EqualTo(2));
            Assert.That(rows.Where(row => row != null).Select(row => row.Id), Is.EqualTo(extra.Select(row => row.Id)));
            Assert.That(CommonTraits.CopyTraitPage(catalog, ClassSkills.Rifleman, 1, rows), Is.EqualTo(1));
            Assert.That(rows.All(row => row == null), Is.True);
            Assert.That(CommonTraits.TryParse(extra[0].Id, out _), Is.False);
        }

        [Test]
        public void SupportChargeReferenceUsesTheStableSkillId()
        {
            var scoped = new SupportChargeOverride(3, ClassSkills.FirstAid.Id);
            Assert.That(scoped.Apply(ClassSkills.FirstAid, 1), Is.EqualTo(3));
            Assert.That(scoped.Apply(ClassSkills.FirstAid, 4), Is.EqualTo(4));
            Assert.That(scoped.Apply(ClassSkills.InfectionTreatment, 1), Is.EqualTo(1));
            var state = new TraitRun(CommonTrait.HealingCharges, CommonTrait.LastStand);
            Assert.That(state.SupportChargesFor(ClassSkills.Medic, ClassSkills.FirstAid, 1), Is.EqualTo(2));
            Assert.That(state.SupportChargesFor(ClassSkills.Rifleman, ClassSkills.FirstAid, 1), Is.EqualTo(1));
            Assert.That(TraitRun.FromCheckpoint(state.CaptureTraits(0), ClassSkills.Rifleman, 0), Is.Null);
        }

        [Test]
        public void OnlyMatchingCompletedHellRunUnlocksAndSharedSlotsRejectIncompatibleTraits()
        {
            var account = new TraitProfile(250);
            Assert.That(CommonTraits.Definitions.Count(x => x.RequiresHellClear), Is.EqualTo(9));
            Assert.That(account.TryPurchase(CommonTrait.CombatInstinct), Is.False);
            Assert.That(account.RecordRoleClear(new TraitClearResult("rifleman", TraitClearDifficulty.Unspecified, true)), Is.False);
            Assert.That(account.RecordRoleClear(new TraitClearResult("rifleman", TraitClearDifficulty.Hell, false)), Is.False);
            Assert.That(account.RecordRoleClear(new TraitClearResult(null, TraitClearDifficulty.Hell, true)), Is.False);
            Assert.That(account.IsUnlocked(CommonTrait.CombatInstinct), Is.False);
            Assert.That(account.RecordRoleClear(new TraitClearResult("rifleman", TraitClearDifficulty.Hell, true)), Is.True);
            Assert.That(account.RecordRoleClear(new TraitClearResult("scout", TraitClearDifficulty.Hell, true)), Is.True);
            Assert.That(account.RecordRoleClear(new TraitClearResult("sniper", TraitClearDifficulty.Hell, true)), Is.True);
            Assert.That(account.TryPurchase(CommonTrait.LastStand), Is.True);
            account = TraitProfile.Decode(account.Encode());
            Assert.That(account.IsUnlocked(CommonTrait.CombatInstinct), Is.True);
            Assert.That(account.IsUnlocked(CommonTrait.EfficientRadar), Is.True);

            var member = new SquadFormation.Member(1, new FormationSettings.Role { id = "rifleman" });
            Assert.That(member.TrySetTrait(0, CommonTrait.EfficientRadar, account), Is.False);
            Assert.That(member.TrySetTrait(0, CommonTrait.CombatInstinct, account), Is.True);
            Assert.That(member.TrySetTrait(1, CommonTrait.CombatInstinct, account), Is.False);
            Assert.That(member.TrySetTrait(1, CommonTrait.LastStand, account), Is.True);
            Assert.That(member.TrySetTrait(2, CommonTrait.EfficientRadar, account), Is.False);
            var sniper = new SquadFormation.Member(2, new FormationSettings.Role { id = "sniper" });
            Assert.That(sniper.TrySetTrait(0, CommonTrait.FocusRecharge, account), Is.False);
        }

        [Test]
        public void CombatInstinctStacksRefreshCapAndExpireIndependently()
        {
            var first = new TraitRun(CommonTrait.CombatInstinct, CommonTrait.None);
            var second = new TraitRun(CommonTrait.CombatInstinct, CommonTrait.None);
            first.RecordCombatInstinctDefeat(5);
            first.RecordCombatInstinctDefeat(55);
            Assert.That(first.CombatInstinctBonus(65), Is.EqualTo(.02).Within(.001));
            Assert.That(second.CombatInstinctBonus(65), Is.Zero);
            for (int i = 0; i < 60; i++) first.RecordCombatInstinctDefeat(66);
            Assert.That(first.CombatInstinctBonus(125.99), Is.EqualTo(.5).Within(.001));
            Assert.That(first.CombatInstinctBonus(126), Is.Zero);
            first.RecordCombatInstinctDefeat(126);
            Assert.That(first.CombatInstinctBonus(126), Is.EqualTo(.01).Within(.001));
        }
    }
}
