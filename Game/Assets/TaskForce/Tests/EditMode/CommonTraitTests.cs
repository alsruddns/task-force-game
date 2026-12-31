using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class CommonTraitTests
    {
        [Test]
        public void SupportDiscountIsCommittedOnlyAfterSuccessfulRadioPreparationAndSurvivesResume()
        {
            var role = ClassSkills.Radio;
            var settings = new FormationSettings { maxSquadSize = 2, maxNameLength = 24,
                roles = new[] { new FormationSettings.Role { id = role, label = "Radio", limit = 2 } } };
            var roster = new DevelopmentRoster(settings, 100);
            Assert.That(roster.Add(role), Is.EqualTo(FormationIssue.None));
            var actor = roster.Selected;
            Assert.That(roster.SetDevelopmentTrait(actor, 0, CommonTrait.EnergyCycle), Is.True);
            actor.Progression.AwardExperience(3000);
            Assert.That(actor.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(roster.Start(), Is.EqualTo(FormationIssue.None));

            var point = UnityEngine.Vector3.one;
            Assert.That(actor.DevelopmentSkillEnergyCost(GrowthSkill.W), Is.EqualTo(15));
            Assert.That(actor.BeginRadioPreparation(GrowthSkill.W, point), Is.True);
            Assert.That(actor.CancelRadioPreparation(), Is.True);
            Assert.That(actor.DevelopmentTraitCooldown(CommonTrait.EnergyCycle), Is.Zero);
            double startingEnergy = actor.Energy;
            Assert.That(actor.BeginRadioPreparation(GrowthSkill.W, point), Is.True);
            roster.Advance(2);
            Assert.That(actor.AdvanceRadioPreparation(_ => false, (_, _) => false), Is.False);
            Assert.That(actor.Energy, Is.EqualTo(startingEnergy));
            Assert.That(actor.DevelopmentTraitCooldown(CommonTrait.EnergyCycle), Is.Zero);

            var host = new UnityEngine.GameObject("Isolated support resource checkpoint");
            try
            {
                host.SetActive(false);
                var nav = host.AddComponent<UnitNavigation>();
                Assert.That(actor.BeginRadioPreparation(GrowthSkill.W, point), Is.True);
                var resumed = Restore(actor);
                Assert.That(resumed.RadioPreparationRemaining, Is.EqualTo(actor.RadioPreparationRemaining));
                resumed.Advance(2);
                int deliveries = 0;
                Assert.That(resumed.AdvanceRadioPreparation(placed => { deliveries++; return placed == point; }, (_, _) => false), Is.True);
                Assert.That(resumed.Energy, Is.EqualTo(startingEnergy - 15));
                Assert.That(resumed.AdvanceRadioPreparation(_ => true, (_, _) => true), Is.False);
                Assert.That(deliveries, Is.EqualTo(1));
                Assert.That(resumed.DevelopmentTraitCooldown(CommonTrait.EnergyCycle), Is.EqualTo(60));

                resumed = Restore(resumed);
                Assert.That(resumed.DevelopmentSkillEnergyCost(GrowthSkill.W), Is.EqualTo(30));
                resumed.Advance(59);
                Assert.That(resumed.DevelopmentTraitCooldown(CommonTrait.EnergyCycle), Is.EqualTo(1));
                resumed.Advance(1);
                Assert.That(resumed.DevelopmentSkillEnergyCost(GrowthSkill.W), Is.EqualTo(15));

                DevelopmentRosterMember Restore(DevelopmentRosterMember source)
                {
                    var row = source.CaptureMember(nav);
                    var bytes = DevelopmentTrainingStore.Encode(new DevelopmentTrainingCheckpoint { Members = new[] { row } });
                    return DevelopmentRosterMember.RestoreMember(DevelopmentTrainingStore.Decode(bytes).Members[0],
                        actor.Member, actor.Design, 100, InventoryCatalog.FindPickup,
                        new System.Collections.Generic.HashSet<System.Guid>(), _ => true, 1);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ApprovedTraitsUseQaFormationResourcesAndCheckpointWithoutAccountUnlocks()
        {
            Assert.That(System.Linq.Enumerable.Count(ApprovedCommonTraits.Entries, item => item.active), Is.EqualTo(23));
            Assert.That(ApprovedCommonTraits.Find(CommonTrait.EnergyStorage).active, Is.False);
            Assert.That(CommonTraits.Id(CommonTrait.QuickHands), Is.EqualTo("quick-hands"));
            var account = new TraitProfile(1000);
            Assert.That(account.TryPurchase(CommonTrait.Physical), Is.False);
            Assert.That(account.Experience, Is.EqualTo(1000));
            Assert.That(CommonTraits.ValidLoadout("rifleman", CommonTrait.Physical, CommonTrait.Vaccine), Is.False);

            var settings = new FormationSettings { maxSquadSize = 2, maxNameLength = 24,
                roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 2 } } };
            var roster = new DevelopmentRoster(settings, 100);
            Assert.That(roster.Add("rifleman"), Is.EqualTo(FormationIssue.None));
            var member = roster.Selected;
            int baseHealth = member.MaximumHealth;
            float baseMove = member.Move;
            Assert.That(roster.SetDevelopmentTrait(member, 0, CommonTrait.Physical), Is.True);
            Assert.That(roster.SetDevelopmentTrait(member, 1, CommonTrait.Physical), Is.False);
            Assert.That(roster.SetDevelopmentTrait(member, 1, CommonTrait.EnergyStorage), Is.False);
            Assert.That(roster.SetDevelopmentTrait(member, 1, CommonTrait.Vaccine), Is.True);
            Assert.That(roster.Start(), Is.EqualTo(FormationIssue.None));
            Assert.That(member.MaximumHealth, Is.EqualTo(baseHealth + 50));
            Assert.That(member.Move, Is.EqualTo(baseMove + .075f).Within(.0001));
            Assert.That(member.TryApplyDevelopmentInjury(Injury.Infection), Is.False);
            Assert.That(member.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
            Assert.That(roster.SetDevelopmentTrait(member, 1, CommonTrait.LongMarch), Is.False);

            var host = new UnityEngine.GameObject("Isolated trait checkpoint");
            try
            {
                host.SetActive(false);
                var row = member.CaptureMember(host.AddComponent<UnitNavigation>());
                var bytes = DevelopmentTrainingStore.Encode(new DevelopmentTrainingCheckpoint { Members = new[] { row } });
                var decoded = DevelopmentTrainingStore.Decode(bytes).Members[0];
                var restored = DevelopmentRosterMember.RestoreMember(decoded, member.Member, member.Design, 100,
                    InventoryCatalog.FindPickup, new System.Collections.Generic.HashSet<System.Guid>(), _ => true, 1);
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored.MaximumHealth, Is.EqualTo(member.MaximumHealth));
                Assert.That(restored.ImmuneToGameInfection, Is.True);
                Assert.That(decoded.DevelopmentTraits.equipped, Is.EqualTo(new[] { "physical", "vaccine" }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }

            var secondRoster = new DevelopmentRoster(settings, 100);
            Assert.That(secondRoster.Add("rifleman"), Is.EqualTo(FormationIssue.None));
            var second = secondRoster.Selected;
            int baselineEnergy = second.MaximumEnergy;
            Assert.That(secondRoster.SetDevelopmentTrait(second, 0, CommonTrait.EnergyCirculation), Is.True);
            Assert.That(secondRoster.SetDevelopmentTrait(second, 1, CommonTrait.LongMarch), Is.True);
            Assert.That(second.MaximumEnergy, Is.EqualTo(baselineEnergy + 100));
            Assert.That(second.StaminaCapacity, Is.EqualTo(130));
        }

        [Test]
        public void EscapeRequiresAnotherCrossingAfterItsCooldown()
        {
            var run = new TraitRun(CommonTrait.Escape, CommonTrait.None);
            Assert.That(run.ObserveLowHealth(true, true, 50), Is.True);
            Assert.That(run.ObserveLowHealth(true, true, 170), Is.False);
            Assert.That(run.ObserveLowHealth(false, true, 170), Is.False);
            Assert.That(run.ObserveLowHealth(true, true, 170), Is.True);
        }

        [Test]
        public void UnlocksAndPresetSlotsSaveStableIdsButRuntimeUseIsIndependent()
        {
            var profile = new TraitProfile(450);
            Assert.That(profile.TryPurchase(CommonTrait.LastStand), Is.True);
            Assert.That(profile.TryPurchase(CommonTrait.EnergyCycle), Is.True);
            Assert.That(profile.TryPurchase(CommonTrait.ResourceRecovery), Is.False);
            Assert.That(profile.TryPurchase(CommonTrait.LastStand), Is.False);
            Assert.That(profile.Experience, Is.Zero);
            var restoredProfile = TraitProfile.Decode(profile.Encode());
            Assert.That(restoredProfile.IsUnlocked(CommonTrait.LastStand), Is.True);
            Assert.That(restoredProfile.IsUnlocked(CommonTrait.EnergyCycle), Is.True);

            var settings = new FormationSettings { maxSquadSize = 2, maxNameLength = 20,
                roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 2 } } };
            var roster = new SquadFormation(settings) { TeamName = "Trait test" };
            Assert.That(roster.TryAdd("rifleman"), Is.EqualTo(FormationIssue.None));
            roster.SetLeader(roster.Members[0]);
            var member = roster.Members[0];
            Assert.That(member.TrySetTrait(0, CommonTrait.LastStand, profile), Is.True);
            Assert.That(member.TrySetTrait(1, CommonTrait.LastStand, profile), Is.False);
            Assert.That(member.TrySetTrait(2, CommonTrait.EnergyCycle, profile), Is.False);
            Assert.That(member.TrySetTrait(1, CommonTrait.EnergyCycle, profile), Is.True);
            string saved = SquadGrowthPreset.Encode(roster);
            StringAssert.Contains("last-stand", saved);
            var restored = SquadGrowthPreset.Decode(saved, settings, restoredProfile);
            Assert.That(restored.Members[0].TraitAt(0), Is.EqualTo(CommonTrait.LastStand));
            Assert.That(restored.Members[0].TraitAt(1), Is.EqualTo(CommonTrait.EnergyCycle));
            Assert.That(SquadGrowthPreset.Decode(saved, settings, new TraitProfile()), Is.Null);

            var firstRun = new TraitRun(CommonTrait.LastStand, CommonTrait.EnergyCycle);
            var secondRun = new TraitRun(CommonTrait.LastStand, CommonTrait.EnergyCycle);
            Assert.That(firstRun.TrySaveLife(100), Is.True);
            Assert.That(firstRun.TrySaveLife(100), Is.False);
            Assert.That(secondRun.TrySaveLife(100), Is.True);
            Assert.That(firstRun.TrySpend(CommonTrait.EnergyCycle, 100), Is.True);
            Assert.That(firstRun.Ready(CommonTrait.EnergyCycle, 159.99), Is.False);
            Assert.That(firstRun.Ready(CommonTrait.EnergyCycle, 160), Is.True);
            Assert.That(secondRun.Ready(CommonTrait.EnergyCycle, 100), Is.True);
            Assert.That(SquadGrowthPreset.Encode(roster), Is.EqualTo(saved));
        }
    }
}
