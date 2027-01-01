using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ClassSkillTests
    {
        [UnityTest]
        public IEnumerator MedicKeepsTreatmentsSeparateAndUsesTrainingBonuses()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[1];
            var medic = unit.GetComponent<Combatant>();
            var ally = selection.Units[0].GetComponent<Combatant>();
            EarnSkills(unit, GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.Training, GrowthSkill.Training, GrowthSkill.Training);
            Assert.That(medic.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(1));
            Assert.That(medic.MaximumEnergy, Is.EqualTo(350));
            Assert.That(medic.Energy, Is.EqualTo(250));
            selection.SelectSingle(unit, false);
            yield return new WaitForSeconds(.15f);
            medic.ReceiveFixedAreaDamage(130);
            Inflict(medic, Injury.AdvancedInfection);
            Inflict(medic, Injury.LegFracture);

            double hp = medic.CurrentHealth;
            double mp = medic.Energy;
            Press("Skill W");
            Press("Skill W");
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(medic.CurrentHealth, Is.EqualTo(hp).Within(.001));
            Assert.That(medic.MedicRecoveryAt(Time.timeAsDouble).Rate, Is.EqualTo(2.4).Within(.0001));
            Assert.That(medic.Energy, Is.EqualTo(mp - 60));
            Assert.That(medic.HasInjury(Injury.AdvancedInfection), Is.False);
            Assert.That(medic.HasInjury(Injury.LegFracture), Is.True);
            Assert.That(unit.SkillOrders.Read(ClassSkills.InfectionTreatment, Time.timeAsDouble).Seconds, Is.EqualTo(25).Within(.01));

            Inflict(medic, Injury.Infection);
            medic.ReceiveDirectHealthDamage(20);
            hp = medic.CurrentHealth;
            mp = medic.Energy;
            Press("Skill Q");
            Press("Skill Q");
            Assert.That(medic.CurrentHealth, Is.EqualTo(System.Math.Min(medic.Maximum, hp + 180)).Within(.001));
            Assert.That(medic.Energy, Is.EqualTo(mp - 60));
            Assert.That(medic.HasInjury(Injury.Infection), Is.True);
            Assert.That(medic.HasInjury(Injury.LegFracture), Is.False);
            Assert.That(unit.SkillOrders.Read(ClassSkills.FirstAid, Time.timeAsDouble).Seconds, Is.EqualTo(20).Within(.01));

            float walk = medic.WalkSpeed;
            Press("Skill E");
            Press("Skill E");
            Assert.That(medic.WalkSpeed, Is.EqualTo(walk + .5).Within(.001));
            Press("Toggle Skills");
            medic.ReceiveDirectHealthDamage(50);
            hp = medic.CurrentHealth;
            Press("Skill Q");
            Assert.That(medic.CurrentHealth, Is.EqualTo(hp + 30).Within(.001));

            ally.ReceiveFixedAreaDamage(120);
            Inflict(ally, Injury.Critical);
            Inflict(ally, Injury.Infection);
            Assert.That(ally.ActionBlocked, Is.True);
            Assert.That(command.UseSkill(unit, ClassSkills.FirstAid, new SkillTarget(default, ally), false), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(ally.ActionBlocked, Is.True);
            Assert.That(medic.ApplySkillTreatment(ally, InjuryTreatment.MedicAid, 60), Is.True);
            Assert.That(ally.ActionBlocked, Is.False);
            Assert.That(ally.HasInjury(Injury.Infection), Is.True);
            selection.Units[0].HasExtracted = true;
            Assert.That(medic.ApplySkillTreatment(ally, InjuryTreatment.InfectionCure, 10), Is.False);
            ally.ReceiveDirectHealthDamage(1000);
            Assert.That(medic.ApplySkillTreatment(ally, InjuryTreatment.MedicAid, 60), Is.False);
        }

        [UnityTest]
        public IEnumerator RifleAutoGrowthAppliesPassivesAndStimulantRestoresBaseStats()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var previous = actor.AttackProfile;
            unit.AutoGrowth.Plan.SetChoice(true, 0, (int)GrowthSkill.Q + 1);
            unit.AutoGrowth.Plan.Enabled = true;
            unit.AutoGrowth.Apply();
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(previous.Accuracy).Within(.001));
            Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(previous.CriticalChance + .05).Within(.001));
            Assert.That(actor.AttackProfile.CriticalMultiplier, Is.EqualTo(previous.CriticalMultiplier + 2).Within(.001));

            unit.Progression.AwardExperience(100);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            selection.SelectSingle(unit, false);
            yield return new WaitForSeconds(.15f);
            float speed = actor.WalkSpeed;
            float interval = actor.AttackInterval;
            double mp = actor.Energy;
            double started = Time.timeAsDouble;
            Press("Skill E");
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed + .5).Within(.001));
            Assert.That(actor.AttackInterval, Is.EqualTo(interval - .05).Within(.001));
            Assert.That(actor.Energy, Is.EqualTo(mp - 80));
            Assert.That(ClassSkills.Resolve(ClassSkills.Medic, GrowthSkill.E).TryRank(unit.Progression, out var repeated), Is.True);
            Assert.That(actor.ApplyStimulant(repeated, started + 1), Is.True);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed + .5).Within(.001));
            actor.AdvanceClassSkills(started + 7.1, 0);
            Assert.That(actor.StimulantActive, Is.True);
            var stronger = new SkillRankData(30, 45, duration: 7, movementBonus: .1f, intervalReduction: .075f);
            Assert.That(actor.ApplyStimulant(stronger, started + 7.2), Is.True);
            Assert.That(actor.ApplyStimulant(repeated, started + 7.3), Is.False);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed + 1).Within(.001));
            Assert.That(actor.AttackInterval, Is.EqualTo(interval - .075).Within(.001));
            actor.AdvanceClassSkills(started + 14.19, 0);
            Assert.That(actor.StimulantActive, Is.True);
            actor.AdvanceClassSkills(started + 14.21, 0);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.001));
            Assert.That(actor.AttackInterval, Is.EqualTo(interval).Within(.001));
        }

        [UnityTest]
        public IEnumerator ScoutRadarDetectsOnlyItemsAndPausesDrain()
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var unit = selection.Units[2];
            var actor = unit.GetComponent<Combatant>();
            var previous = actor.AttackProfile;
            EarnSkills(unit, GrowthSkill.Q, GrowthSkill.E);
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(previous.Accuracy).Within(.001));
            Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(previous.CriticalChance + .05).Within(.001));

            selection.SelectSingle(unit, false);
            yield return new WaitForSeconds(.15f);
            var encounter = command.ActiveEncounter;
            var weather = encounter.Weather.Snapshot;
            weather.hasPlans = false;
            weather.options.fixedKind = WeatherKind.Fog;
            Assert.That(encounter.RestoreWeather(weather), Is.True);
            var near = new SupplyCrate(unit.transform.position + Vector3.right * 240,
                new TreatmentDefinition { id = "radar-fixture", healthRestored = 20 }, 9);
            var far = new SupplyCrate(unit.transform.position + Vector3.right * 251,
                new TreatmentDefinition { id = "radar-far", healthRestored = 20 }, 9);
            Assert.That(encounter.CanSquadSee(near.Position), Is.False);
            Assert.That(encounter.DetectsSupplyWithRadar(near), Is.False);
            double mp = actor.Energy;
            Press("Skill E");
            Assert.That(actor.ItemRadarActive, Is.True);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(encounter.DetectsSupplyWithRadar(near), Is.True);
            Assert.That(encounter.DetectsSupplyWithRadar(far), Is.False);
            Assert.That(encounter.CanSquadSee(near.Position), Is.False);
            actor.AdvanceClassSkills(Time.timeAsDouble, 2);
            Assert.That(actor.Energy, Is.EqualTo(mp - 2));
            float saved = Time.timeScale;
            try
            {
                mp = actor.Energy;
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(actor.ItemRadarActive, Is.True);
            }
            finally { Time.timeScale = saved; }
            Press("Skill E");
            Assert.That(encounter.DetectsSupplyWithRadar(near), Is.False);
            Press("Skill E");
            actor.AdvanceClassSkills(Time.timeAsDouble, 300);
            Assert.That(actor.ItemRadarActive, Is.False);
            Assert.That(actor.Energy, Is.Zero);
        }

        private static IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Class Skill Test";
            Press("Add Rifleman (3 max)");
            Press("Add Medic (2 max)");
            Press("Add Scout (4 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;
        }

        internal static void Inflict(Combatant actor, Injury injury)
        {
            float[] weights = new float[InjuryRules.Count];
            weights[(int)injury] = 1;
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true,
                injuryProfile: new InjuryProfile { overrideChance = true, chance = 1, weights = weights });
            Assert.That(actor.HasInjury(injury), Is.True);
        }

        private static void EarnSkills(SquadUnit unit, params GrowthSkill[] slots)
        {
            if (slots.Length > 1) unit.Progression.AwardExperience(1000);
            foreach (var slot in slots)
                Assert.That(unit.Progression.InvestSkill(slot, unit.Progression.SkillRank(slot)), Is.EqualTo(InvestmentResult.Applied));
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
