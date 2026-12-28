using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class RoleTraitTests
    {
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
