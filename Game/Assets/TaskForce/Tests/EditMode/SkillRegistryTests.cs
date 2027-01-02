using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SkillRegistryTests
    {
        private static readonly string[] Roles =
        {
            "rifleman", "medic", "scout", "radio-operator", "machine-gunner", "javelin", "engineer", "riot-control", "sniper"
        };

        [Test]
        public void DamageTypesRemainIndependentOfOriginPolicyAndSupportBindings()
        {
            var installation = ClassSkills.EngineerAirInstallation.DamageClassification;
            var area = ClassSkills.RifleAreaStatus.DamageClassification;
            Assert.That(installation.Type, Is.EqualTo(GameDamageType.Explosive));
            Assert.That(installation.Source, Is.EqualTo(GameDamageSource.Installation));
            Assert.That(installation.Policy, Is.EqualTo(GameDamagePolicy.Unspecified));
            Assert.That(area.Type, Is.EqualTo(installation.Type));
            Assert.That(area.Source, Is.EqualTo(GameDamageSource.Skill));
            Assert.That(area.Shape, Is.EqualTo(GameDamageShape.Area));
            Assert.That(area.Policy, Is.EqualTo(GameDamagePolicy.DirectHealth));
            Assert.That(ClassSkills.RifleAreaStatus.ForBinding(GrowthSkill.Training, 2).DamageClassification,
                Is.EqualTo(area));
            Assert.That(ClassSkills.MachineTimedArea.DamageClassification.Type, Is.EqualTo(GameDamageType.Physical));
            Assert.That(ClassSkills.MachineTimedArea.DamageClassification.Application, Is.EqualTo(GameDamageApplication.Sustained));
            Assert.That(ClassSkills.RiotStunArea.DamageClassification.Type, Is.EqualTo(GameDamageType.None));
            Assert.That(SkillCatalog.SelfAid.DamageClassification.Type, Is.EqualTo(GameDamageType.None));

            var typed = Enum.GetValues(typeof(GameDamageType)).Cast<GameDamageType>()
                .Where(type => type != GameDamageType.None).ToArray();
            Assert.That(typed.Select(type => UiText.DamageGlyph(type)).Distinct().Count(), Is.EqualTo(7));
            Assert.That(typed.All(type => !string.IsNullOrEmpty(UiText.DamageTooltip(type))), Is.True);
        }

        [TestCase("rifleman", "rifle-marksmanship,rifle-area-status,rifle-stimulant,rifle-focus-preview", "self-aid,training-flare,-,-")]
        [TestCase("medic", "medic-first-aid,medic-infection-aid,medic-stimulant,medic-resurrection", "self-aid,group-first-aid,-,-")]
        [TestCase("scout", "rifle-marksmanship,recon-radar,scout-item-radar,recon-leap", "self-aid,recon-stealth,training-binoculars,-")]
        [TestCase("radio-operator", "rifle-marksmanship,radio-network,radio-map-survey,radio-area-sequence-preview", "self-aid,training-flare,training-supply-support,-")]
        [TestCase("machine-gunner", "rifle-marksmanship,machine-incendiary,machine-firepower,machine-timed-area", "self-aid,-,-,-")]
        [TestCase("javelin", "javelin-explosive-training,javelin-air-area-status,javelin-area-rocket,javelin-heavy-area-status", "self-aid,-,training-binoculars,-")]
        [TestCase("engineer", "engineer-barricade,engineer-air-installation-preview,engineer-ground-installation-preview,engineer-support-companion", "self-aid,engineer-repair,placement-marker-recovery,-")]
        [TestCase("riot-control", "riot-suppression,riot-area-status,riot-stun-area,riot-breakthrough", "self-aid,-,-,-")]
        [TestCase("sniper", "sniper-marksmanship,sniper-vulnerability,sniper-mode-selector,sniper-focused-status", "self-aid,-,training-binoculars,-")]
        public void AuthoredRegistryPreservesEveryMappedAndEmptySlot(string role, string main, string auxiliary)
        {
            string[] Resolve(bool aux) => Enumerable.Range(0, 4)
                .Select(i => SkillCatalog.Resolve(role, (GrowthSkill)i, aux)?.Id ?? "-").ToArray();
            CollectionAssert.AreEqual(main.Split(','), Resolve(false));
            CollectionAssert.AreEqual(auxiliary.Split(','), Resolve(true));
            Assert.That(SkillCatalog.Resolve(role, GrowthSkill.Q, true), Is.SameAs(SkillCatalog.SelfAid));
        }

        [TestCase(GrowthSkill.W, 1)]
        [TestCase(GrowthSkill.W, 2)]
        [TestCase(GrowthSkill.W, 3)]
        [TestCase(GrowthSkill.W, 4)]
        [TestCase(GrowthSkill.E, 1)]
        [TestCase(GrowthSkill.E, 2)]
        [TestCase(GrowthSkill.E, 3)]
        [TestCase(GrowthSkill.E, 4)]
        public void EngineerInstallationsUseApprovedGenericPlacementMetadata(GrowthSkill slot, int level)
        {
            var skill = ClassSkills.Resolve(ClassSkills.Engineer, slot);
            Assert.That(skill, Is.SameAs(slot == GrowthSkill.W
                ? ClassSkills.EngineerAirInstallation : ClassSkills.EngineerGroundInstallation));
            Assert.That(skill.Implemented, Is.True);
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.Placement));
            Assert.That(skill.DetailsOnlyPreview, Is.False);
            Assert.That(skill.Apply, Is.Null);
            Assert.That(skill.TryCommit, Is.Not.Null);
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That(rank.InstallationPreview.HasValue, Is.True);
            var preview = rank.InstallationPreview.Value;
            Assert.That((rank.Energy, rank.Cooldown, rank.Range, rank.Preparation, rank.InstallationHealth),
                Is.EqualTo((40, 60d, Encounter.PlacementReach, 1.5d, 300)));
            Assert.That((preview.SimultaneousLimit, preview.ResourceCeiling, preview.PersistsUntilRemoved),
                Is.EqualTo((level, 300, true)));
        }

        [TestCase(1, 2000, 60)]
        [TestCase(2, 2500, 70)]
        [TestCase(3, 3000, 80)]
        [TestCase(4, 4000, 90)]
        public void RadioRUsesApprovedAreaSequenceTuning(int level, int hp, int mp)
        {
            var skill = ClassSkills.Resolve(ClassSkills.Radio, GrowthSkill.R);
            Assert.That(skill, Is.SameAs(ClassSkills.RadioAreaSequence));
            Assert.That(skill.Implemented, Is.True);
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(skill.TryCommit, Is.Not.Null);
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaRadius, rank.AreaHealthLoss, rank.AreaEventCount, rank.Energy, rank.Cooldown,
                rank.AreaSpacing, rank.Tick), Is.EqualTo((50f, hp, level, mp, 120d, 30f, .5d)));
        }

        [TestCase(1, 1, 50, 160)]
        [TestCase(2, 1, 60, 140)]
        [TestCase(3, 2, 70, 120)]
        [TestCase(4, 2, 80, 90)]
        public void RiflemanRUsesApprovedResourceRules(int level, int units, int mp, double seconds)
        {
            var skill = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.R);
            Assert.That(skill, Is.SameAs(ClassSkills.RifleFocus));
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.Monster));
            Assert.That(skill.Implemented, Is.True);
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.VirtualInventoryUnits, rank.Energy, rank.Cooldown), Is.EqualTo((units, mp, seconds)));
            Assert.That(skill.TryCommit, Is.Not.Null);
        }

        [TestCase(0, 100)]
        [TestCase(1, 105)]
        [TestCase(2, 110)]
        [TestCase(3, 115)]
        [TestCase(4, 120)]
        public void JavelinQPreviewsApprovedBurstCategoryOnly(int level, double value)
        {
            const double virtualAmount = 100;
            var skill = ClassSkills.Resolve("javelin", GrowthSkill.Q);
            Assert.That(skill.Id, Is.EqualTo("javelin-explosive-training"));
            Assert.That(skill.Passive, Is.True);
            Assert.That(skill.Implemented, Is.True);
            Assert.That(virtualAmount * skill.PassiveEffectMultiplier(GameEffectCategory.Burst, level),
                Is.EqualTo(value).Within(.00001));
            Assert.That(skill.PassiveEffectMultiplier(GameEffectCategory.Unclassified, level), Is.EqualTo(1));
            var other = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.Q);
            Assert.That(other.PassiveEffectMultiplier(GameEffectCategory.Burst, level), Is.EqualTo(1));
        }

        [TestCase(1, 1250)]
        [TestCase(2, 1750)]
        [TestCase(3, 2000)]
        [TestCase(4, 2500)]
        public void JavelinWUsesApprovedCategoryValues(int level, int hp)
        {
            var skill = ClassSkills.Resolve("javelin", GrowthSkill.W);
            Assert.That(skill, Is.SameAs(ClassSkills.JavelinAirAreaStatus));
            Assert.That(skill.Implemented, Is.True);
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaHealthLoss, rank.Energy, rank.Cooldown, rank.Range, rank.AreaRadius),
                Is.EqualTo((hp, 40, 30d, 600f, 60f)));
        }

        [Test]
        public void JavelinWCategoryRuleUsesCatalogAndExcludesUnclassifiedObjects()
        {
            var definitions = MonsterCatalog.Live.Definitions;
            var air = definitions.Where(creature => creature.Habitat == MonsterHabitat.Air).ToArray();
            Assert.That(air, Is.Not.Empty);
            Assert.That(air.Count(creature => creature.CanSpawnDirectWave), Is.EqualTo(4));
            float limit = 60f * 60f;
            foreach (var creature in definitions)
                Assert.That(Combatant.IncludesMonsterAreaStatus(creature, MonsterHabitat.Air, limit, limit),
                    Is.EqualTo(creature.Habitat == MonsterHabitat.Air), creature.Id);

            Assert.That(Combatant.IncludesMonsterAreaStatus(air[0], MonsterHabitat.Air, limit + 1, limit), Is.False);
            Assert.That(Combatant.IncludesMonsterAreaStatus(null, MonsterHabitat.Air, 0, limit), Is.False);
        }

        [TestCase(1, 2000)]
        [TestCase(2, 3000)]
        [TestCase(3, 4000)]
        [TestCase(4, 5000)]
        public void JavelinEUsesApprovedGenericAreaValues(int level, int hp)
        {
            var skill = ClassSkills.Resolve("javelin", GrowthSkill.E);
            Assert.That(skill, Is.SameAs(ClassSkills.JavelinAreaRocket));
            Assert.That(skill.Implemented, Is.True);
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(skill.Delivery, Is.EqualTo(SkillDelivery.Instant));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaHealthLoss, rank.Energy, rank.Cooldown, rank.Range, rank.AreaRadius),
                Is.EqualTo((hp, 40, 30d, 600f, 60f)));
        }

        [TestCase(1, 5000, 60)]
        [TestCase(2, 6000, 70)]
        [TestCase(3, 7000, 80)]
        [TestCase(4, 8000, 90)]
        public void JavelinRUsesApprovedGenericAreaValues(int level, int hp, int mp)
        {
            var skill = ClassSkills.Resolve("javelin", GrowthSkill.R);
            Assert.That(skill, Is.SameAs(ClassSkills.JavelinHeavyAreaStatus));
            Assert.That(skill.Implemented, Is.True);
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(skill.Delivery, Is.EqualTo(SkillDelivery.Instant));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaHealthLoss, rank.Energy, rank.Cooldown, rank.Range, rank.AreaRadius),
                Is.EqualTo((hp, mp, 30d, 900f, 15f)));
        }

        [TestCase(1, .10f)]
        [TestCase(2, .15f)]
        [TestCase(3, .20f)]
        [TestCase(4, .25f)]
        public void SniperEUsesApprovedGenericModeValues(int level, float slow)
        {
            var skill = ClassSkills.Resolve(ClassSkills.Sniper, GrowthSkill.E);
            Assert.That(skill, Is.SameAs(ClassSkills.SniperModeSelector));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.Energy, rank.Cooldown, rank.Duration, rank.SlowFraction, rank.SecondaryHealthFraction),
                Is.EqualTo((0, 0d, 3d, slow, .50d)));
            Assert.That(ClassSkills.SniperModeEventMP, Is.EqualTo(5));
        }

        [TestCase(1, 4000, 30)]
        [TestCase(2, 6000, 35)]
        [TestCase(3, 7000, 40)]
        [TestCase(4, 8000, 45)]
        public void SniperRUsesVerifiedGenericChargeAndHealthValues(int level, int hp, int energy)
        {
            var skill = ClassSkills.Resolve(ClassSkills.Sniper, GrowthSkill.R);
            Assert.That(skill, Is.SameAs(ClassSkills.SniperFocusedStatus));
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.Monster));
            Assert.That(skill.Delivery, Is.EqualTo(SkillDelivery.Instant));
            Assert.That(skill.UseLock, Is.EqualTo(.1));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.DirectHealthLoss, rank.Energy, rank.Charges, rank.Cooldown),
                Is.EqualTo((hp, energy, 4, 40d)));
        }

        [TestCase(1, 400)]
        [TestCase(2, 550)]
        [TestCase(3, 700)]
        [TestCase(4, 850)]
        public void RiotWUsesApprovedSingleAreaStatusValues(int level, int hp)
        {
            var skill = ClassSkills.Resolve(ClassSkills.Riot, GrowthSkill.W);
            Assert.That(skill, Is.SameAs(ClassSkills.RiotAreaStatus));
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(skill.Delivery, Is.EqualTo(SkillDelivery.Instant));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.Range, rank.AreaRadius, rank.AreaHealthLoss, rank.Energy, rank.Cooldown),
                Is.EqualTo((400f, 15f, hp, 30, 25d)));
        }

        [TestCase(1, 500, 60)]
        [TestCase(2, 600, 70)]
        [TestCase(3, 700, 80)]
        [TestCase(4, 800, 90)]
        public void RifleWUsesApprovedSingleAreaStatusValues(int level, int hp, int energy)
        {
            var skill = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.W);
            Assert.That(skill, Is.SameAs(ClassSkills.RifleAreaStatus));
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(skill.Delivery, Is.EqualTo(SkillDelivery.Instant));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaRadius, rank.AreaHealthLoss, rank.Energy, rank.Cooldown),
                Is.EqualTo((15f, hp, energy, 25d)));
        }

        [TestCase(1, .40)]
        [TestCase(2, .50)]
        [TestCase(3, .60)]
        [TestCase(4, .70)]
        public void MachineWDefinesVirtualSecondaryStatusValues(int level, double fraction)
        {
            var skill = SkillCatalog.Resolve(ClassSkills.MachineGunner, GrowthSkill.W, auxiliary: false);
            Assert.That(skill, Is.SameAs(ClassSkills.MachineIncendiary));
            Assert.That(skill.Implemented, Is.True);
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.Self));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaRadius, rank.SecondaryHealthFraction, rank.Energy, rank.Cooldown),
                Is.EqualTo((1f, fraction, 0, 0d)));
            Assert.That(ClassSkills.MachineSecondaryHealthEnergyPerSecond, Is.EqualTo(1d));
        }

        [TestCase(1, 4, 300, 60)]
        [TestCase(2, 5, 400, 70)]
        [TestCase(3, 6, 500, 80)]
        [TestCase(4, 7, 600, 90)]
        public void MachineTimedAreaUsesApprovedVirtualStatusValues(int level, double duration, int hp, int energy)
        {
            var skill = SkillCatalog.Resolve(ClassSkills.MachineGunner, GrowthSkill.R, auxiliary: false);
            Assert.That(skill, Is.SameAs(ClassSkills.MachineTimedArea));
            Assert.That(skill.Delivery, Is.EqualTo(SkillDelivery.Sustained));
            Assert.That(skill.StopsOnMovement, Is.True);
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaRadius, rank.Duration, rank.Tick, rank.AreaHealthLoss, rank.Energy, rank.Cooldown),
                Is.EqualTo((50f, duration, 1d, hp, energy, 90d)));
            var timing = new SkillTiming(skill.Delivery, rank, 10, Vector3.zero, Vector3.one);
            int ticks = 0;
            timing.Advance(10.99, () => ticks++);
            Assert.That(ticks, Is.Zero);
            timing.Advance(11 + duration, () => ticks++);
            Assert.That(ticks, Is.EqualTo((int)duration));
            Assert.That(timing.Complete, Is.True);
        }

        [TestCase(1, .15)]
        [TestCase(2, .20)]
        [TestCase(3, .25)]
        [TestCase(4, .30)]
        public void SniperVulnerabilityUsesApprovedStateRanks(int level, double fraction)
        {
            var skill = SkillCatalog.Resolve(ClassSkills.Sniper, GrowthSkill.W, false);
            Assert.That(skill, Is.SameAs(ClassSkills.SniperVulnerability));
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.Monster));
            Assert.That(skill.Investment, Is.EqualTo(GrowthSkill.W));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.HealthVulnerability, rank.Duration, rank.Energy, rank.Cooldown, rank.Range),
                Is.EqualTo((fraction, 30d, 50, 60d, 600f)));
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(3, 4)]
        [TestCase(4, 5)]
        public void RiotStunAreaUsesApprovedStateRanks(int level, double duration)
        {
            var skill = SkillCatalog.Resolve(ClassSkills.Riot, GrowthSkill.E, false);
            Assert.That(skill, Is.SameAs(ClassSkills.RiotStunArea));
            Assert.That(skill.Investment, Is.EqualTo(GrowthSkill.E));
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.AreaRadius, rank.Duration, rank.Energy, rank.Cooldown, rank.Range),
                Is.EqualTo((50f, duration, 30, 45d, 200f)));
        }

        [TestCase(1, 50, 300)]
        [TestCase(2, 60, 450)]
        [TestCase(3, 70, 600)]
        [TestCase(4, 80, 800)]
        public void RiotBreakthroughUsesApprovedMovementAndContactValues(int level, int energy, int contactHealthLoss)
        {
            var skill = SkillCatalog.Resolve(ClassSkills.Riot, GrowthSkill.R, false);
            Assert.That(skill.Id, Is.EqualTo(ClassSkills.RiotBreakthroughId));
            Assert.That(skill.Investment, Is.EqualTo(GrowthSkill.R));
            Assert.That(skill.TryGetRank(level, out var rank), Is.True);
            Assert.That((rank.Range, rank.Energy, rank.Cooldown, rank.ContactHealthLoss),
                Is.EqualTo((100f, energy, 60d, contactHealthLoss)));
            Assert.That(ClassSkills.RiotBreakthroughWidth, Is.EqualTo(3));
            Assert.That(ClassSkills.RiotBreakthroughStun, Is.EqualTo(2));
            Assert.That(ClassSkills.RiotBreakthroughPush, Is.EqualTo(3));
        }

        [Test]
        public void MedicMovementSupportKeepsExistingRanksAndAcceptsPresentationCheckpoint()
        {
            var skill = SkillCatalog.Resolve(ClassSkills.Medic, GrowthSkill.E, false);
            Assert.That(skill.Id, Is.EqualTo(ClassSkills.MedicStimulantId));
            Assert.That(skill.RequiresContact, Is.True);
            Assert.That(skill.Target, Is.EqualTo(SkillTargetKind.Support));
            Assert.That(skill.Investment, Is.EqualTo(GrowthSkill.E));
            Assert.That(skill.RequiredRank, Is.EqualTo(1));
            Assert.That(skill.ApplyPresentedSupport, Is.Not.Null);
            var movement = new[] { .05f, .1f, .15f, .2f };
            for (int level = 1; level <= movement.Length; level++)
            {
                Assert.That(skill.TryGetRank(level, out var rank), Is.True);
                Assert.That((rank.Energy, rank.Cooldown, rank.Range, rank.Duration, rank.Preparation),
                    Is.EqualTo((30, 45d, 1f, 7d, 0d)));
                Assert.That(rank.MovementBonus, Is.EqualTo(movement[level - 1]));
            }
            var saved = new PendingSquadAction { kind = "skill", skill = skill.Id, stage = 1 };
            Assert.That(saved.Valid, Is.True, "A legacy approach has no presentation ID.");
            saved.supportActionId = Guid.NewGuid().ToString("N");
            Assert.That(saved.Valid, Is.True);
            saved.supportActionId = "invalid";
            Assert.That(saved.Valid, Is.False);
            saved.supportActionId = Guid.NewGuid().ToString("N");
            saved.skill = ClassSkills.InfectionTreatmentId;
            Assert.That(saved.Valid, Is.False, "Unrelated skills cannot store this presentation ID.");
        }

        [Test]
        public void QaStatusDistinguishesAbsentDisabledAndLinkedDefinitions()
        {
            var rank = new[] { new SkillRankData(0, 0) };
            var disabled = new SkillDefinition("qa-disabled", GrowthSkill.W, 1, SkillDelivery.Instant,
                SkillTargetKind.Self, rank, null, implemented: false);
            var linked = new SkillDefinition("qa-linked", GrowthSkill.Training, 2, SkillDelivery.Instant,
                SkillTargetKind.Self, rank, null, passive: true);
            Assert.That(FormationPanel.QaSkillStatusKey(null), Is.EqualTo("QaSkillsEmpty"));
            Assert.That(FormationPanel.QaSkillStatusKey(disabled), Is.EqualTo("QaSkillsDisabled"));
            Assert.That(FormationPanel.QaSkillStatusKey(linked), Is.EqualTo("QaSkillsLinked"));
            Assert.That(linked.RequiredRank, Is.EqualTo(2));
            Assert.That(PrototypeHud.GrowthSkillSlotLabel("W", null), Is.EqualTo(UiText.Get("GrowthSkillEmptySlot", "W")));
            Assert.That(PrototypeHud.GrowthSkillSlotLabel("W", disabled), Is.EqualTo(UiText.Get("GrowthSkillDisabledSlot", "W")));
            Assert.That(PrototypeHud.GrowthSkillSlotLabel("W", linked), Is.EqualTo("W"));
        }

        [Test]
        public void GrowthSlotDisplaysRegistryAvailabilityForAllNineRoles()
        {
            Assert.That(Roles.Length, Is.EqualTo(9));
            foreach (string role in Roles)
            {
                foreach (var slot in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R })
                {
                    var definition = ClassSkills.Resolve(role, slot);
                    string status = FormationPanel.QaSkillStatusKey(definition);
                    string name = slot.ToString();
                    string expected = status switch
                    {
                        "QaSkillsEmpty" => UiText.Get("GrowthSkillEmptySlot", name),
                        "QaSkillsDisabled" => UiText.Get("GrowthSkillDisabledSlot", name),
                        _ => name
                    };
                    Assert.That(PrototypeHud.GrowthSkillSlotLabel(name, definition), Is.EqualTo(expected), $"{role} / {slot}");
                }
            }
        }

        [Test]
        public void AssetAndTestOnlyBindingsShareEffectButKeepTheirOwnGate()
        {
            var asset = Resources.Load<SkillDefinitionAsset>("Skills/SelfAid");
            Assert.That(asset, Is.Not.Null);
            var definition = asset.Build();
            var registry = new SkillRegistry(new[] { definition }, Array.Empty<SkillDefinition>(), CreateRoles(
                (0, Binding("self-aid")), (1, Binding("self-aid", GrowthSkill.E, 2))));
            var first = registry.Resolve("rifleman", GrowthSkill.Q, true);
            var second = registry.Resolve("medic", GrowthSkill.E, true);
            Assert.That(first, Is.SameAs(definition));
            Assert.That(first.Apply, Is.SameAs(second.Apply));
            Assert.That(first.Id, Is.EqualTo(second.Id));
            Assert.That(first.LabelKey, Is.EqualTo(second.LabelKey));
            Assert.That(first.Icon, Is.SameAs(second.Icon));

            var progress = MatchCoreRules.NewProgression();
            Assert.That(progress.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(first.TryRank(progress, out var rank), Is.True);
            Assert.That(second.TryRank(progress, out _), Is.False);
            Assert.That((rank.Energy, rank.Cooldown, rank.Healing), Is.EqualTo((20, 30d, 25)));
        }

        [Test]
        public void GroupFirstAidAssetCanUseAnotherRoleSlotWithoutChangingProductionBindings()
        {
            const string id = "group-first-aid";
            var asset = Resources.Load<SkillDefinitionAsset>("Skills/GroupFirstAid");
            Assert.That(asset, Is.Not.Null);
            var definition = asset.Build();
            var registry = new SkillRegistry(Array.Empty<SkillDefinition>(), new[] { definition }, CreateRoles(
                (1, Binding(id, GrowthSkill.W, 4)), (2, Binding(id, GrowthSkill.E, 2))));
            var medic = registry.Resolve("medic", GrowthSkill.W, true);
            var scout = registry.Resolve("scout", GrowthSkill.E, true);
            Assert.That(medic, Is.SameAs(definition));
            Assert.That(scout.Id, Is.EqualTo(id));
            Assert.That(scout.Apply, Is.SameAs(medic.Apply));
            Assert.That(scout.HasBenefit, Is.SameAs(medic.HasBenefit));
            Assert.That((medic.RequiredRank, scout.RequiredRank), Is.EqualTo((4, 2)));
            Assert.That(scout.TryGetRank(2, out var rank), Is.True);
            Assert.That((rank.Energy, rank.Cooldown, rank.Charges, rank.Healing, rank.AreaRadius),
                Is.EqualTo((60, 90d, 1, 40, 30f)));
            Assert.That(SkillCatalog.Assigned("medic", id), Is.SameAs(SkillCatalog.Resolve("medic", GrowthSkill.W, true)));
            Assert.That(SkillCatalog.Assigned("scout", id), Is.Null);
        }

        [Test]
        public void MedicFirstAidAssetSharesItsEffectAndFourRanksAcrossTestBindings()
        {
            const string id = "medic-first-aid";
            var asset = Resources.Load<SkillDefinitionAsset>("Skills/MedicFirstAid");
            Assert.That(asset, Is.Not.Null);
            var definition = asset.Build();
            var standard = new RoleSkillLoadoutsAsset.Binding
            {
                definitionId = id, slot = GrowthSkill.Q, investment = GrowthSkill.Q, requiredRank = 1
            };
            var alternate = new RoleSkillLoadoutsAsset.Binding
            {
                definitionId = id, slot = GrowthSkill.E, investment = GrowthSkill.E, requiredRank = 1
            };
            var registry = new SkillRegistry(Array.Empty<SkillDefinition>(), new[] { definition },
                CreateRoles((1, standard), (2, alternate)));
            var medic = registry.Resolve("medic", GrowthSkill.Q, false);
            var scout = registry.Resolve("scout", GrowthSkill.E, false);
            Assert.That(medic, Is.SameAs(definition));
            Assert.That(scout.Id, Is.EqualTo(id));
            Assert.That(scout.Apply, Is.SameAs(medic.Apply));
            Assert.That(scout.ApplyPresentedSupport, Is.Not.Null.And.SameAs(medic.ApplyPresentedSupport));
            Assert.That(scout.HasBenefit, Is.SameAs(medic.HasBenefit));
            Assert.That(scout.RequiresContact && scout.IsHealing, Is.True);
            var progress = MatchCoreRules.NewProgression();
            progress.AwardExperience(450);
            for (int rank = 1; rank <= 4; rank++)
            {
                Assert.That(progress.InvestSkill(GrowthSkill.E, rank - 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(scout.TryRank(progress, out var data), Is.True);
                Assert.That((data.Range, data.Healing, data.Energy, data.Cooldown, data.Charges),
                    Is.EqualTo((1f, 100 + rank * 50, 50 + rank * 10, 20d, 1)));
            }
            Assert.That(medic.TryRank(progress, out _), Is.False);
            Assert.That(SkillCatalog.Assigned("medic", id), Is.SameAs(SkillCatalog.Resolve("medic", GrowthSkill.Q, false)));
            Assert.That(SkillCatalog.Assigned("scout", id), Is.Null);
        }

        [Test]
        public void MedicRecoveryAndRevivalAssetsCanBeReferencedInOtherSlots()
        {
            const string recoveryId = "medic-infection-aid", revivalId = "medic-resurrection";
            var recovery = Resources.Load<SkillDefinitionAsset>("Skills/MedicRecovery").Build();
            var revival = Resources.Load<SkillDefinitionAsset>("Skills/MedicRevival").Build();
            var registry = new SkillRegistry(Array.Empty<SkillDefinition>(), new[] { recovery, revival }, CreateRoles(
                (1, new RoleSkillLoadoutsAsset.Binding
                    { slot = GrowthSkill.W, definitionId = recoveryId, investment = GrowthSkill.W, requiredRank = 1 }),
                (1, new RoleSkillLoadoutsAsset.Binding
                    { slot = GrowthSkill.R, definitionId = revivalId, investment = GrowthSkill.R, requiredRank = 1 }),
                (2, new RoleSkillLoadoutsAsset.Binding
                    { slot = GrowthSkill.Q, definitionId = recoveryId, investment = GrowthSkill.W, requiredRank = 1 }),
                (2, new RoleSkillLoadoutsAsset.Binding
                    { slot = GrowthSkill.E, definitionId = revivalId, investment = GrowthSkill.R, requiredRank = 1 })));

            Assert.That(registry.Resolve("medic", GrowthSkill.W, false), Is.SameAs(recovery));
            Assert.That(registry.Resolve("scout", GrowthSkill.Q, false), Is.SameAs(recovery));
            Assert.That(registry.Resolve("medic", GrowthSkill.R, false), Is.SameAs(revival));
            Assert.That(registry.Resolve("scout", GrowthSkill.E, false), Is.SameAs(revival));
            Assert.That(recovery.Apply, Is.Not.Null);
            Assert.That(revival.TryCommit, Is.Not.Null);
            Assert.That(recovery.RequiresContact && revival.RequiresContact, Is.True);
            Assert.That(SkillCatalog.Assigned("medic", recoveryId), Is.SameAs(SkillCatalog.Resolve("medic", GrowthSkill.W, false)));
            Assert.That(SkillCatalog.Assigned("medic", revivalId), Is.SameAs(SkillCatalog.Resolve("medic", GrowthSkill.R, false)));
            Assert.That(SkillCatalog.Assigned("scout", recoveryId), Is.Null);
            Assert.That(SkillCatalog.Assigned("scout", revivalId), Is.Null);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitionsRolesAndSlots()
        {
            var definition = SkillCatalog.SelfAid;
            var other = ClassSkills.FirstAid;
            Assert.Throws<InvalidOperationException>(() =>
                new SkillRegistry(new[] { definition }, new[] { definition }, CreateRoles()));
            Assert.Throws<InvalidOperationException>(() =>
                new SkillRegistry(new[] { definition }, Array.Empty<SkillDefinition>(), CreateRoles().Skip(1).ToArray()));
            var repeatedRole = CreateRoles();
            repeatedRole[1].id = repeatedRole[0].id;
            Assert.Throws<InvalidOperationException>(() =>
                new SkillRegistry(new[] { definition }, Array.Empty<SkillDefinition>(), repeatedRole));
            Assert.Throws<InvalidOperationException>(() =>
                new SkillRegistry(new[] { definition }, Array.Empty<SkillDefinition>(), CreateRoles((0, Binding("missing")))));
            Assert.Throws<InvalidOperationException>(() =>
                new SkillRegistry(new[] { definition, other }, Array.Empty<SkillDefinition>(),
                    CreateRoles((0, Binding(definition.Id)), (0, Binding(other.Id)))));
            Assert.Throws<InvalidOperationException>(() =>
                new SkillRegistry(new[] { definition }, Array.Empty<SkillDefinition>(),
                    CreateRoles((0, Binding(definition.Id, GrowthSkill.R)))));
        }

        [Test]
        public void RejectsInvalidMarksmanshipRanksAndLegacyIdCollisions()
        {
            var definition = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.Q);
            var shadow = new RoleSkillLoadoutsAsset.Alias { legacyId = definition.Id, definitionId = definition.Id };
            var missing = new RoleSkillLoadoutsAsset.Alias { legacyId = "old-q", definitionId = "missing-q" };
            foreach (var alias in new[] { shadow, missing })
                Assert.Throws<InvalidOperationException>(() => new SkillRegistry(new[] { definition },
                    Array.Empty<SkillDefinition>(), CreateRoles(), new[] { alias }));
            var legacy = new RoleSkillLoadoutsAsset.Alias { legacyId = "old-q", definitionId = definition.Id };
            Assert.Throws<InvalidOperationException>(() => new SkillRegistry(new[] { definition },
                Array.Empty<SkillDefinition>(), CreateRoles(), new[] { legacy, legacy }));
            foreach (var invalid in new[] { new SkillRankData(0, 0, accuracyBonus: 1.01),
                         new SkillRankData(0, 0, criticalDamageBonus: double.NaN) })
                Assert.Throws<ArgumentException>(() => new SkillDefinition("invalid-q", GrowthSkill.Q, 1,
                    SkillDelivery.Instant, SkillTargetKind.Self, Enumerable.Repeat(invalid, 4).ToArray(),
                    null, passive: true, marksmanship: true));
        }

        private static RoleSkillLoadoutsAsset.Binding Binding(string id, GrowthSkill slot = GrowthSkill.Q, int rank = 1) =>
            new() { definitionId = id, auxiliary = true, slot = slot, investment = GrowthSkill.Training, requiredRank = rank };

        private static RoleSkillLoadoutsAsset.Role[] CreateRoles(params (int Role, RoleSkillLoadoutsAsset.Binding Binding)[] values) =>
            Roles.Select((id, index) => new RoleSkillLoadoutsAsset.Role
            {
                id = id,
                bindings = values.Where(value => value.Role == index).Select(value => value.Binding).ToArray()
            }).ToArray();
    }
}
