
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01GrowthTests
    {
        [UnityTest]
        public IEnumerator SelectedUnitInvestsThroughHudAndReceivesRuntimeBenefits()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[0];
            var other = selection.Units[1];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            Button("Unit Details Button").onClick.Invoke();
            Button("Growth Panel Button").onClick.Invoke();
            Assert.That(Button("Invest Health").interactable, Is.True);
            Assert.That(Button("Invest Health").targetGraphic.raycastTarget, Is.True);
            Assert.That(GameObject.Find("Unit Growth").GetComponent<Image>().raycastTarget, Is.True);
            if (UiText.KoreanAvailable)
            {
                string original = UiText.PreferredLanguage;
                try
                {
                    UiText.SetLanguage(UiText.KoreanCode);
                    Assert.That(GameObject.Find("Growth Health").GetComponent<Text>().text, Does.Contain("체력"));
                    UiText.SetLanguage(UiText.EnglishCode);
                    Assert.That(GameObject.Find("Growth Health").GetComponent<Text>().text, Does.Contain("Health"));
                }
                finally { UiText.SetLanguage(original); }
            }
            actor.Damage(50);
            Assert.That(actor.TrySpendEnergy(50), Is.True);
            Button("Invest Health").onClick.Invoke();
            Assert.That(actor.Maximum, Is.EqualTo(325));
            Assert.That(actor.CurrentHealth, Is.EqualTo(275));
            Assert.That(Button("Invest Health").interactable, Is.False);

            unit.Progression.AwardExperience(700);
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Energy, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(actor.MaximumEnergy, Is.EqualTo(225));
            Assert.That(actor.Energy, Is.EqualTo(175));
            actor.Recover(4);
            Assert.That(actor.CurrentHealth, Is.EqualTo(278));
            Assert.That(actor.Energy, Is.EqualTo(178));

            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Mobility, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(30.5f));
            Assert.That(command.MoveSelected(unit.transform.position + Vector3.forward * 12).Status,
                Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Defense, 0), Is.EqualTo(InvestmentResult.Applied));
            var lowChance = new InjuryProfile { overrideChance = true, chance = .025f };
            actor.ReceiveEnemyHit(100);
            Assert.That(actor.CurrentHealth, Is.EqualTo(278));
            Assert.That(actor.Shield, Is.Zero);
            actor.ReceiveAttack(new AttackProfile(65, 65), 1, 0, 0, 1, 0, true, injuryProfile: lowChance);
            Assert.That(actor.CurrentHealth, Is.EqualTo(268));
            Assert.That(actor.IsInfected, Is.False);
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true, injuryProfile: lowChance);
            Assert.That(actor.CurrentHealth, Is.EqualTo(267));

            actor.SetExternalVitalModifiers(50, 50);
            Assert.That(actor.Maximum, Is.EqualTo(375));
            Assert.That(actor.MaximumEnergy, Is.EqualTo(275));
            Assert.That(actor.CurrentHealth, Is.EqualTo(267));
            Assert.That(actor.Energy, Is.EqualTo(178));
            actor.SetExternalVitalModifiers(-100, -100);
            Assert.That(actor.CurrentHealth, Is.EqualTo(225));
            Assert.That(actor.Energy, Is.EqualTo(125));

            float deadline = Time.time + 2;
            while (unit.Navigation.Agent.velocity.sqrMagnitude < 1f && Time.time < deadline) yield return null;
            Assert.That(unit.Navigation.Agent.velocity.sqrMagnitude, Is.GreaterThanOrEqualTo(1f));
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(30.5f));

            Button("Growth SP Tab").onClick.Invoke();
            Assert.That(Button("Invest R").interactable, Is.False);
            Assert.That(GameObject.Find("Growth R").GetComponent<Text>().text, Does.Contain("6"));
            Button("Invest Q").onClick.Invoke();
            Assert.That(unit.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
            Assert.That(other.Progression.SkillRank(GrowthSkill.Q), Is.Zero);
            selection.SelectSingle(other, true);
            Assert.That(selection.Selected.Count, Is.EqualTo(2));
            Assert.That(GameObject.Find("Unit Growth"), Is.Null);
            Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Inactive));
            selection.SelectSingle(other, false);
            Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Inactive));
            other.HasExtracted = true;
            Assert.That(command.InvestSkill(other, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Inactive));
            other.HasExtracted = false;
            other.GetComponent<Combatant>().Damage(int.MaxValue);
            Assert.That(command.InvestSkill(other, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Inactive));
            Assert.That(other.Progression.AttributePoints, Is.EqualTo(1));
            Assert.That(other.Progression.SkillPoints, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ANewDeploymentStartsWithUnspentPointsAndNoRanks()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[0];
            selection.SelectSingle(unit, false);
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));

            yield return Deploy();
            var fresh = Object.FindFirstObjectByType<UnitSelection>().Units[0];
            Assert.That(fresh.Progression.AttributeRank(GrowthAttribute.Health), Is.Zero);
            Assert.That(fresh.Progression.SkillRank(GrowthSkill.W), Is.Zero);
            Assert.That(fresh.Progression.AttributePoints, Is.EqualTo(1));
            Assert.That(fresh.Progression.SkillPoints, Is.EqualTo(1));
        }

        private static IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(Object.FindFirstObjectByType<UnitCommand>().AcceptsWorldInput, Is.True);
        }

        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();
    }
}
