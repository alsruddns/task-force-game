using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SkillTests
    {
        [UnityTest]
        public IEnumerator FormationAndTrainingHudUseUnlockedSelfAidOnlyForActiveMember()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[0];
            var other = selection.Units[1];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            selection.SelectSingle(other, true);
            yield return new WaitForSeconds(.15f);
            Press("Toggle Skills");
            Press("Skill Q");
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Locked));
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            actor.ReceiveDirectHealthDamage(60);
            double hp = actor.CurrentHealth;
            double energy = actor.Energy;
            Press("Skill Q");
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.CurrentHealth, Is.EqualTo(hp + 25));
            Assert.That(actor.Energy, Is.EqualTo(energy - 20));
            Assert.That(unit.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.01));
            Assert.That(other.SkillOrders.Result, Is.EqualTo(SkillResult.None));
            Press("Skill Q");
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Cooldown));
            command.CycleActiveSkillUnit();
            Assert.That(command.ActiveSkillUnit, Is.SameAs(other));
            Press("Skill Q");
            Assert.That(other.SkillOrders.Result, Is.EqualTo(SkillResult.Locked));
        }

        [UnityTest]
        public IEnumerator SelfAidPreservesMovementWhenUnavailableAndClearsMinorBleedingAtFullHealth()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var skill = SkillCatalog.SelfAid;
            var origin = new Vector3(-1050, 0, -1200);
            selection.SelectSingle(unit, false);
            Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));

            command.QueueSelectedMove(origin + Vector3.left * 45);
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
            double energy = actor.Energy;
            Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum));
            Assert.That(command.UseSkill(unit, skill, default, append: false), Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(1));

            Assert.That(actor.TryApplyInjury(Injury.Bleeding, Time.timeAsDouble), Is.True);
            Assert.That(command.UseSkill(unit, skill, default, append: false), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.CanTreat(InjuryTreatment.SelfAid), Is.False);
            Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum));
            Assert.That(actor.Energy, Is.EqualTo(energy - 20));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.01));

            command.QueueSelectedMove(origin + Vector3.left * 45);
            Assert.That(command.UseSkill(unit, skill, default, append: false), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
            Assert.That(actor.Energy, Is.EqualTo(energy - 20));
        }

        [UnityTest]
        public IEnumerator NavMeshQueueSkipsUnreachableMoveAndCompletesGroundSupportInRange()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var orders = unit.SkillOrders;
            selection.SelectSingle(unit, false);
            unit.Progression.InvestSkill(GrowthSkill.Training, 0);
            Assert.That(unit.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200)), Is.True);
            command.QueueSelectedMove(new Vector3(-1050, 0, -1180));
            command.QueueSelectedMove(new Vector3(99999, 0, 99999));
            var target = new SkillTarget(new Vector3(-1050, 0, -1160));
            int effects = 0;
            var support = new SkillDefinition("test-support", GrowthSkill.Training, 1, SkillDelivery.Instant, SkillTargetKind.Point,
                new[] { new SkillRankData(20, 5, range: 6) },
                (caster, aim, _) =>
                {
                    Assert.That(Vector3.Distance(caster.transform.position, aim.Point), Is.LessThanOrEqualTo(6));
                    effects++;
                });
            double energy = actor.Energy;
            command.UseSkill(unit, support, target, append: true);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            float deadline = Time.time + 8;
            while (orders.Pending > 0 && Time.time < deadline) yield return null;
            Assert.That(orders.Pending, Is.Zero);
            Assert.That(effects, Is.EqualTo(1));
            Assert.That(orders.LastFailure, Is.EqualTo(SkillResult.NoPath));
            Assert.That(actor.Energy, Is.LessThan(energy));
        }

        [UnityTest]
        public IEnumerator PreparationAndDelayedEffectRespectPauseAndCommitBoundary()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var orders = unit.SkillOrders;
            selection.SelectSingle(unit, false);
            unit.Progression.InvestSkill(GrowthSkill.Training, 0);
            int applied = 0;
            var support = new SkillDefinition("test-light", GrowthSkill.Training, 1, SkillDelivery.Delayed, SkillTargetKind.Self,
                new[] { new SkillRankData(20, 8, preparation: .5, delay: 1) }, (_, _, _) => applied++);
            double energy = actor.Energy;
            Assert.That(command.UseSkill(unit, support, default, false), Is.EqualTo(SkillResult.Preparing));
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.55f);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(orders.Result, Is.EqualTo(SkillResult.Preparing));
            }
            finally { Time.timeScale = scale; }
            Assert.That(command.CancelSelectedSkills(), Is.True);
            Assert.That(orders.Read(support, Time.timeAsDouble).Charges, Is.EqualTo(1));

            Assert.That(command.UseSkill(unit, support, default, false), Is.EqualTo(SkillResult.Preparing));
            orders.Advance(Time.timeAsDouble + .6);
            Assert.That(actor.Energy, Is.EqualTo(energy - 20));
            Assert.That(orders.Result, Is.EqualTo(SkillResult.Active));
            command.Issue(Order.Stop);
            orders.Advance(Time.timeAsDouble + 2);
            Assert.That(applied, Is.Zero);
            Assert.That(actor.Energy, Is.EqualTo(energy - 20));
            Assert.That(orders.Read(support, Time.timeAsDouble).Charges, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SkillKeysRespectUiFocusAndRemainSeparateFromInventory()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            unit.Progression.InvestSkill(GrowthSkill.Training, 0);
            actor.ReceiveDirectHealthDamage(60);
            var background = InputSystem.settings.backgroundBehavior;
            var mode = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width * .5f, Screen.height * .55f) });
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Canvas.ForceUpdateCanvases();
                EventSystem.current.SetSelectedGameObject(GameObject.Find("Unit Details Button"));
                yield return KeyPress(keyboard, Key.B);
                Assert.That(command.AuxiliarySkills, Is.False);
                EventSystem.current.SetSelectedGameObject(null);
                yield return KeyPress(keyboard, Key.B);
                Assert.That(command.AuxiliarySkills, Is.True);
                yield return KeyPress(keyboard, Key.F1);
                Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.None));
                yield return KeyPress(keyboard, Key.Q);
                Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = mode;
            }
        }

        private static IEnumerator KeyPress(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            Press("Use default squad");
            yield return null;
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
