using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed class Map01Probe : MonoBehaviour
    {
        [SerializeField] private Map01Layout layout;

        private static bool CoreSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore01A") >= 0;
        private static bool LayerSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfMap01Floors") >= 0;
        private static bool GrowthSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore01B") >= 0;
        private static bool PresetSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore01C") >= 0;
        private static bool DamageSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore02A") >= 0;
        private static bool InjurySmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore02B") >= 0;
        private static bool InventorySmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03A") >= 0;
        private static bool LogisticsSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03B") >= 0;
        private static bool FarmSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03C") >= 0;
        private static bool EquipmentSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03D") >= 0;
        private static bool SkillSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04A") >= 0;
        private static bool ClassSkillSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04B") >= 0;
        private static bool RevivalSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04C") >= 0;
        internal static bool Requested => InjurySmokeRequested || DamageSmokeRequested || GrowthSmokeRequested || LayerSmokeRequested || CoreSmokeRequested ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfMap01Measure") >= 0;

        private void Start()
        {
            if ((!Requested && !PresetSmokeRequested && !InventorySmokeRequested && !LogisticsSmokeRequested && !FarmSmokeRequested && !EquipmentSmokeRequested && !SkillSmokeRequested && !ClassSkillSmokeRequested && !RevivalSmokeRequested) || Application.isEditor) return;
            Application.runInBackground = true;
            StartCoroutine(RevivalSmokeRequested ? VerifyRevivalPlayer() : ClassSkillSmokeRequested ? VerifyClassSkillPlayer() : SkillSmokeRequested ? VerifySkillPlayer() : EquipmentSmokeRequested ? VerifyEquipmentPlayer() : FarmSmokeRequested ? VerifyFarmPlayer() :
                LogisticsSmokeRequested ? VerifyLogisticsPlayer() : InventorySmokeRequested ? VerifyInventoryPlayer() :
                InjurySmokeRequested ? VerifyInjuryPlayer() : DamageSmokeRequested ? VerifyDamagePlayer() :
                PresetSmokeRequested ? VerifyPresetPlayer() : GrowthSmokeRequested ? VerifyGrowthPlayer() :
                CoreSmokeRequested ? VerifyCorePlayer() : LayerSmokeRequested ? VerifyLayeredPlayer() : Measure());
        }

        private IEnumerator VerifyRevivalPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var input = FindFirstObjectByType<RtsInputController>();
            var nameField = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (nameField != null) nameField.text = "Revival probe";
            bool chosen = nameField != null && Press("Add Medic (2 max)") && Press("Add Rifleman (3 max)") &&
                Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!chosen || !command.AcceptsWorldInput || selection.Units.Count != 2)
            {
                Debug.LogError("TFCORE04C: formation did not deploy.");
                Application.Quit(2);
                yield break;
            }

            var medic = selection.Units[0];
            var ally = selection.Units[1];
            var target = ally.GetComponent<Combatant>();
            var healer = medic.GetComponent<Combatant>();
            var box = new ItemInstance(ItemDefinition.MagazineBox);
            medic.Progression.AwardExperience(1000);
            bool setup = medic.Progression.InvestSkill(GrowthSkill.Q, 0) == InvestmentResult.Applied &&
                medic.Progression.InvestSkill(GrowthSkill.R, 0) == InvestmentResult.Applied &&
                medic.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200)) &&
                ally.Navigation.Agent.Warp(new Vector3(-1050, 0, -1194)) && ally.Inventory.TryStore(box);
            selection.SelectSingle(medic, false);
            yield return new WaitForSeconds(.15f);
            target.ReceiveFixedAreaDamage(130);
            InflictProbeInjury(target, Injury.Critical);
            double health = target.CurrentHealth;
            bool aimed = setup && input != null && Press("Skill Q") &&
                input.SubmitAimedSkill(new SkillTarget(default, target)) == SkillResult.Moving;
            for (float end = Time.time + 8; medic.SkillOrders.Pending > 0 && Time.time < end;) yield return null;
            float treatmentDistance = Vector3.Distance(healer.transform.position, target.transform.position);
            bool treated = aimed && medic.SkillOrders.Result == SkillResult.Applied && !target.ActionBlocked &&
                target.CurrentHealth >= health + 60 && treatmentDistance <= 1;

            target.Damage(99999);
            var position = Camera.main.WorldToScreenPoint(target.transform.position + Vector3.up * .25f);
            bool picked = command.ActiveEncounter.PickCorpse(Camera.main, position) == target;
            var corpse = new SkillTarget(default, target);
            bool recovered = picked && command.RecoverCorpse(target, false) == SkillResult.Applied && medic.Inventory.At(0) == box;
            bool moved = medic.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200));
            bool started = moved && Press("Skill R") && input.SubmitAimedSkill(corpse) == SkillResult.Moving;
            for (float end = Time.time + 8; medic.SkillOrders.Pending > 0 && Time.time < end;) yield return null;
            float revivalDistance = Vector3.Distance(healer.transform.position, target.transform.position);
            bool revived = started && medic.SkillOrders.Result == SkillResult.Applied && target.Alive &&
                System.Math.Abs(target.CurrentHealth - 75) < .2 && target.Shield == 0 && target.Energy < .15 && ally.Inventory.At(0) == null &&
                medic.Inventory.At(0) == box && revivalDistance <= 1;
            bool ok = treated && recovered && revived;
            Debug.Log($"TFCORE04C: treatment={treated}; treatmentDistance={treatmentDistance:F3}; corpseMarker={picked}; recovery={recovered}; revival={revived}; revivalDistance={revivalDistance:F3}; HP={target.Health}; MP={target.Energy:F2}; shield={target.Shield:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyClassSkillPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var nameField = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (nameField != null) nameField.text = "Class skill probe";
            bool chosen = nameField != null && Press("Add Rifleman (3 max)") && Press("Add Medic (2 max)") &&
                Press("Add Scout (4 max)") && Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!chosen || !command.AcceptsWorldInput || selection.Units.Count != 3)
            {
                Debug.LogError("TFCORE04B: formation did not deploy with three roles.");
                Application.Quit(2);
                yield break;
            }

            var member = selection.Units[1];
            var medic = member.GetComponent<Combatant>();
            member.Progression.AwardExperience(250);
            bool trained = member.Progression.InvestSkill(GrowthSkill.Q, 0) == InvestmentResult.Applied &&
                member.Progression.InvestSkill(GrowthSkill.W, 0) == InvestmentResult.Applied &&
                member.Progression.InvestSkill(GrowthSkill.E, 0) == InvestmentResult.Applied;
            selection.SelectSingle(member, false);
            yield return new WaitForSeconds(.15f);
            medic.ReceiveFixedAreaDamage(140);
            InflictProbeInjury(medic, Injury.Infection);
            InflictProbeInjury(medic, Injury.LegFracture);
            double hp = medic.CurrentHealth;
            double mp = medic.Energy;
            bool treated = Press("Skill Q") && Press("Skill Q") && medic.HasInjury(Injury.Infection) && !medic.HasInjury(Injury.LegFracture);
            double healing = medic.CurrentHealth - hp;
            double aidCost = mp - medic.Energy;
            double cooldown = member.SkillOrders.Read(ClassSkills.FirstAid, Time.timeAsDouble).Seconds;
            hp = medic.CurrentHealth;
            bool cured = Press("Skill W") && Press("Skill W") && !medic.HasInjury(Injury.Infection) && medic.CurrentHealth == hp + 10;
            float movement = medic.WalkSpeed;
            float interval = medic.AttackInterval;
            bool stimulated = Press("Skill E") && Press("Skill E") && Mathf.Approximately(medic.WalkSpeed, movement + .5f) &&
                Mathf.Approximately(medic.AttackInterval, interval - .05f);

            var scout = selection.Units[2];
            var scoutActor = scout.GetComponent<Combatant>();
            bool unlocked = scout.Progression.InvestSkill(GrowthSkill.E, 0) == InvestmentResult.Applied;
            selection.SelectSingle(scout, false);
            yield return new WaitForSeconds(.15f);
            double initial = scoutActor.Energy;
            bool radar = Press("Skill E") && scoutActor.ItemRadarActive && scoutActor.Energy == initial &&
                command.ActiveEncounter.SupplyCrates.Any(command.ActiveEncounter.DetectsSupplyWithRadar);
            scoutActor.AdvanceClassSkills(Time.timeAsDouble, 2);
            double drained = initial - scoutActor.Energy;
            bool radarOff = Press("Skill E") && !scoutActor.ItemRadarActive;
            bool ok = trained && treated && healing == 60 && aidCost == 30 && cooldown >= 19.9 &&
                cured && stimulated && unlocked && radar && drained == 2 && radarOff;
            Debug.Log($"TFCORE04B: firstAid={treated}; healing={healing:F0}; MP={aidCost:F0}; CD={cooldown:F2}; infectionSeparate={cured}; stimulant={stimulated}; radar={radar}; radarDrain={drained:F0}; radarOff={radarOff}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private static void InflictProbeInjury(Combatant actor, Injury injury)
        {
            float[] weights = new float[InjuryRules.Count];
            weights[(int)injury] = 1;
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true,
                injuryProfile: new InjuryProfile { overrideChance = true, chance = 1, weights = weights });
        }

        private IEnumerator VerifySkillPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            yield return new WaitForSeconds(.15f);
            bool unlocked = command.InvestSkill(unit, GrowthSkill.Training, 0) == InvestmentResult.Applied;
            actor.ReceiveDirectHealthDamage(60);
            double health = actor.CurrentHealth;
            double energy = actor.Energy;
            bool activated = Press("Toggle Skills") && Press("Skill Q");
            var state = unit.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble);
            bool ok = opened && command.AcceptsWorldInput && unlocked && activated &&
                unit.SkillOrders.Result == SkillResult.Applied && actor.CurrentHealth == health + 25 &&
                actor.Energy == energy - 20 && state.Charges == 0 && state.Seconds >= 29.9;
            Debug.Log($"TFCORE04A: formation={opened}; unlocked={unlocked}; activated={activated}; healing={actor.CurrentHealth - health}; MP={energy - actor.Energy}; cooldown={state.Seconds:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyEquipmentPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var farm = encounter?.Farming;
            if (!opened || !command.AcceptsWorldInput || farm == null)
            {
                Debug.LogError("TFCORE03D: formation did not deploy with farming.");
                Application.Quit(2);
                yield break;
            }

            int initial = farm.Spawned;
            int initialConsumables = farm.SpawnedConsumables;
            int fixedCount = encounter.SupplyCrates.Count - initial;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            var crate = encounter.SupplyCrates.Skip(fixedCount).FirstOrDefault(item => item.Equipment?.Kind == ItemKind.Part);
            bool pickup = crate != null && unit.Navigation.Agent.Warp(crate.Position) && Press("Take Treatment Button") && crate.IsEmpty;
            var part = unit.Inventory.At(0);
            bool started = pickup && part?.Definition.Part != null && Press("Inventory F1") && unit.Inventory.IsUsing;
            yield return new WaitForSeconds(1.1f);
            bool mounted = started && part == unit.Inventory.At(UnitInventory.PrimarySlot).Attached(part.Definition.Part.Value.Class);
            var boost = new ItemInstance(EquipmentContent.Find("guard-up"));
            double baseline = actor.Defense;
            bool used = unit.Inventory.TryStore(boost) && Press("Inventory F1") && unit.Inventory.IsUsing;
            yield return new WaitForSeconds(.6f);
            bool boosted = used && actor.Defense == baseline + 20 && boost.Owner == null;
            encounter.AdvanceFarm(210);
            bool ok = mounted && boosted && fixedCount == 7 && farm.GuaranteedRolls == 175 && farm.Cycles == 2;
            Debug.Log($"TFCORE03D: start={initial}; start consumables={initialConsumables}; fixed={fixedCount}; total={farm.Spawned}; total consumables={farm.SpawnedConsumables}; draws={farm.GuaranteedRolls}; missing={farm.MissingDefinitions}; unplaced={farm.Unplaced}; pickup={pickup}; mounted={mounted}; boosted={boosted}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyFarmPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var farm = encounter?.Farming;
            if (!opened || !command.AcceptsWorldInput || farm == null)
            {
                Debug.LogError("TFCORE03C: formation did not deploy with farming.");
                Application.Quit(2);
                yield break;
            }

            int initial = farm.Spawned;
            int initialConsumables = farm.SpawnedConsumables;
            int fixedCount = encounter.SupplyCrates.Count - initial;
            var crate = encounter.SupplyCrates.Skip(fixedCount).FirstOrDefault(item => item.Equipment == ItemDefinition.MagazineBox);
            var member = selection.Units[0];
            selection.SelectSingle(member, false);
            bool pickup = crate != null && member.Navigation.Agent.Warp(crate.Position) &&
                Press("Take Treatment Button") && crate.IsEmpty && member.Inventory.At(0)?.BoxCount == 4;
            encounter.AdvanceFarm(210);
            bool ok = pickup && fixedCount == 7 && initial > 0 &&
                farm.GuaranteedRolls == 175 && farm.Spawned > initial && farm.Cycles == 2;
            Debug.Log($"TFCORE03C: start={initial}; start consumables={initialConsumables}; fixed={fixedCount}; total={farm.Spawned}; total consumables={farm.SpawnedConsumables}; draws={farm.GuaranteedRolls}; missing={farm.MissingDefinitions}; unplaced={farm.Unplaced}; pickup={pickup}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyLogisticsPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            if (!opened || !command.AcceptsWorldInput)
            {
                Debug.LogError("TFCORE03B: formation did not deploy.");
                Application.Quit(2);
                yield break;
            }

            var source = selection.Units[0];
            var target = selection.Units[1];
            selection.SelectSingle(source, false);
            bool picked = source.Navigation.Agent.Warp(new Vector3(-1055, 0, -1106)) &&
                Press("Take Treatment Button") && source.Inventory.At(0)?.BoxCount == 4;
            bool used = picked && Press("Inventory F1") && source.Inventory.ReserveCount == 12 &&
                source.Inventory.At(0).BoxCount == 0;
            bool stocked = used && source.Navigation.Agent.Warp(new Vector3(-1053, 0, -1112)) &&
                Press("Take Treatment Button") && source.Inventory.At(0).BoxCount == 15;
            float speed = source.Navigation.Agent.speed;
            target.Navigation.Agent.Warp(source.transform.position + Vector3.right * 7);
            bool moved = stocked && command.TransferInventory(source, target, 0, 1) == SupplyActionResult.ItemsTransferred &&
                target.Inventory.At(0)?.BoxCount == 15;
            bool ok = moved && source.Inventory.ReserveCount == 17 && Mathf.Approximately(speed, 29);
            Debug.Log($"TFCORE03B: box picked={picked}; used={used}; reserve={source.Inventory.ReserveCount}; speed={speed}; transferred={moved}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyInventoryPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            if (!opened || !command.AcceptsWorldInput)
            {
                Debug.LogError("TFCORE03A: formation did not deploy.");
                Application.Quit(2);
                yield break;
            }
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            bool picked = Press("Take Treatment Button") && unit.Inventory.Quantity(0) == 1;
            actor.ReceiveDirectHealthDamage(50);
            bool used = Press("Inventory F1") && unit.Inventory.IsUsing;
            yield return new WaitForSeconds(1.1f);
            bool ok = picked && used && actor.CurrentHealth == actor.Maximum && unit.Inventory.Quantity(0) == 0 &&
                unit.Inventory.TotalSlots == 8 && unit.Inventory.Quantity(UnitInventory.ReserveSlot) == 8 &&
                unit.Inventory.At(UnitInventory.PrimarySlot).LoadedMagazines == 1;
            Debug.Log($"TFCORE03A: slots={unit.Inventory.TotalSlots}; reserves={unit.Inventory.Quantity(UnitInventory.ReserveSlot)}; pickup={picked}; treatment={used}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyInjuryPlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            actor.ReceiveFixedAreaDamage(40);
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true, injuryDraw: .68);
            bool injured = actor.HasInjury(Injury.LegFracture) && !actor.CanSprintOrJump;
            yield return new WaitForSeconds(.15f);
            double before = actor.InjuryRemaining(Injury.LegFracture);
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true, injuryDraw: .68);
            bool refreshed = actor.InjuryRemaining(Injury.LegFracture) > before;
            float injuredSpeed = unit.Navigation.Agent.speed;
            var item = new TreatmentDefinition { id = command.TreatmentId, healthRestored = 150 };
            bool started = injured && unit.Inventory.TryStore(item) && command.UseTreatment() == SupplyActionResult.Treating;
            yield return new WaitForSeconds(1.1f);
            bool ok = started && refreshed && !actor.HasInjury(Injury.LegFracture) && unit.Inventory.Count(item.id) == 0 &&
                Mathf.Approximately(injuredSpeed, 27) && Mathf.Approximately(unit.Navigation.Agent.speed, 30);
            Debug.Log($"TFCORE02B: same injury refreshed={refreshed}; injured speed={injuredSpeed}; treated speed={unit.Navigation.Agent.speed}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyDamagePlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var actor = selection.Units[0].GetComponent<Combatant>();
            var attack = actor.ReceiveAttack(new AttackProfile(300, 300), 1, 0, 0, 1, 0);
            var area = selection.Units[1].GetComponent<Combatant>().ReceiveFixedAreaDamage(300);
            bool ok = attack.HealthLoss == 0 && actor.CurrentHealth == 300 && actor.Shield == 0 && area.HealthLoss == 260;
            Debug.Log($"TFCORE02A: defense={actor.Defense}; shield after attack={actor.Shield}; HP after attack={actor.CurrentHealth}; fixed HP loss={area.HealthLoss}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyPresetPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var input = GameObject.Find("Team Name")?.GetComponent<InputField>();
            bool ok = input != null;
            if (ok) input.text = "TF-CORE-01C";
            ok = ok && Press("Add Rifleman (3 max)") && Press("Add Medic (2 max)") &&
                Press("Leader 1") && Press("Formation Plan 1") && ChooseHealth() &&
                Press("Growth Plan Auto") && Press("Growth Plan Close") && Press("Start combat");
            yield return null;
            if (ok && command.AcceptsWorldInput)
            {
                var unit = selection.Units[0];
                var actor = unit.GetComponent<Combatant>();
                selection.SelectSingle(unit, false);
                ok = actor.Maximum == 325 && unit.Progression.AttributePoints == 0 &&
                    selection.Units[1].Progression.AttributePoints == 1 && Press("Unit Details Button") &&
                    Press("Growth Panel Button") && Press("Open Growth Plan") && !Press("Growth Plan AP 1");
                Debug.Log($"TFCORE01C: HP={actor.Maximum}; AP={unit.Progression.AttributePoints}; pass={ok}.");
            }
            else
            {
                ok = false;
                Debug.LogError("TFCORE01C: could not deploy through the formation plan.");
            }
            Application.Quit(ok ? 0 : 2);
        }

        private static bool ChooseHealth()
        {
            var control = GameObject.Find("Growth Plan AP 1")?.GetComponent<Button>();
            if (control == null) return false;
            var label = control.GetComponentInChildren<Text>();
            for (int i = 0; i < GrowthInvestment.AttributeCount && !label.text.EndsWith("—"); i++)
                control.onClick.Invoke();
            return label.text.EndsWith("—") && Press("Growth Plan AP 1");
        }

        private IEnumerator VerifyGrowthPlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            Press("Unit Details Button");
            Press("Growth Panel Button");
            bool ap = Press("Invest Health");
            Press("Growth SP Tab");
            bool sp = Press("Invest Q");
            bool ok = ap && sp && actor.Maximum == 325 &&
                unit.Progression.AttributeRank(GrowthAttribute.Health) == 1 &&
                unit.Progression.SkillRank(GrowthSkill.Q) == 1 &&
                unit.Progression.AttributePoints == 0 && unit.Progression.SkillPoints == 0 &&
                selection.Units[1].Progression.AttributePoints == 1 && selection.Units[1].Progression.SkillPoints == 1;
            Debug.Log($"TFCORE01B: HP={actor.Maximum}; Q rank={unit.Progression.SkillRank(GrowthSkill.Q)}; AP={unit.Progression.AttributePoints}; SP={unit.Progression.SkillPoints}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private static bool Press(string name)
        {
            var control = GameObject.Find(name);
            if (control == null || !control.TryGetComponent<Button>(out var button) || !button.interactable)
                return false;
            button.onClick.Invoke();
            return true;
        }

        private IEnumerator VerifyCorePlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            var enemy = encounter.Spawn(layout.formationStart + Vector3.forward * 15);
            if (enemy == null)
            {
                Debug.LogError("TFCORE01A: no ground at the test defeat position.");
                Application.Quit(2);
                yield break;
            }

            enemy.Damage(int.MaxValue);
            selection.SelectSingle(unit, false);
            bool ok = actor.Maximum == 300 && actor.MaximumEnergy == 200 &&
                Mathf.Approximately(unit.Navigation.Agent.speed, 30) && unit.Progression.Experience == .425m &&
                unit.Progression.SkillPoints == 1 && unit.Progression.AttributePoints == 1;
            Debug.Log(FormattableString.Invariant($"TFCORE01A: HP={actor.Maximum}; MP={actor.MaximumEnergy}; walk={unit.Navigation.Agent.speed}m/s; XP={unit.Progression.Experience}; SP={unit.Progression.SkillPoints}; AP={unit.Progression.AttributePoints}; pass={ok}."));
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyLayeredPlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var floors = command.FloorRules;
            if (floors == null)
            {
                Debug.LogError("MAP01C: layer preview is unavailable.");
                Application.Quit(2);
                yield break;
            }

            var unit = selection.Units[0];
            selection.SelectSingle(unit, false);
            Vector3 annex = layout.AnnexOrigin;
            float started = Time.time;
            for (int floor = 2; floor <= 3; floor++)
            {
                Vector3 destination = annex + Vector3.up * ((floor - 1) * layout.floorHeight);
                if (command.MoveSelected(destination).Status != MoveCommandStatus.Success)
                {
                    Debug.LogError($"MAP01C: no complete route to floor {floor}.");
                    Application.Quit(2);
                    yield break;
                }

                float deadline = Time.time + 25;
                while (Vector3.Distance(unit.transform.position, destination) > .65f && Time.time < deadline)
                    yield return null;
                if (Vector3.Distance(unit.transform.position, destination) > .65f || floors.FloorAt(unit.transform.position) != floor)
                {
                    Debug.LogError($"MAP01C: floor {floor} was not reached.");
                    Application.Quit(2);
                    yield break;
                }
                Debug.Log(FormattableString.Invariant($"MAP01C: reached floor {floor} at {Time.time - started:0.00}s."));
            }

            Vector3 marker = annex + new Vector3(-6, layout.floorHeight, 0);
            var placement = floors.RequestPlacement(marker);
            var duplicate = floors.RequestPlacement(marker);
            Debug.Log($"MAP01C: {Screen.width}x{Screen.height}; placement={placement}; duplicate={duplicate}.");
            Application.Quit(placement == MapPlacementResult.Placed && duplicate == MapPlacementResult.Occupied ? 0 : 2);
        }

        private IEnumerator Measure()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;

            var unit = selection.Units[0];
            var agent = unit.Navigation.Agent;
            if (!agent.Warp(layout.timingStart))
            {
                Debug.LogError("MAP01A measurement start is not walkable.");
                Application.Quit(2);
                yield break;
            }

            selection.SelectSingle(unit, false);
            if (command.MoveSelected(layout.timingEnd).Status != MoveCommandStatus.Success)
            {
                Debug.LogError("MAP01A measurement route could not be issued.");
                Application.Quit(2);
                yield break;
            }

            var samples = new List<float>(4096);
            double launched = Time.realtimeSinceStartupAsDouble;
            float runStart = Time.time;
            Vector3? firstAtSpeed = null;
            float atSpeedStart = 0, atSpeedDistance = 0, atSpeedSeconds = 0;
            float arrivalSeconds = -1;
            int focusedFrames = 0;
            while (Time.realtimeSinceStartupAsDouble - launched < 25)
            {
                yield return null;
                samples.Add(Time.unscaledDeltaTime * 1000);
                if (Application.isFocused) focusedFrames++;
                if (agent.velocity.magnitude >= layout.WalkMetersPerSecond * .98f)
                {
                    if (firstAtSpeed == null)
                    {
                        firstAtSpeed = unit.transform.position;
                        atSpeedStart = Time.time;
                    }

                    atSpeedDistance = Vector3.Distance(firstAtSpeed.Value, unit.transform.position);
                    atSpeedSeconds = Time.time - atSpeedStart;
                }
                if (arrivalSeconds < 0 && Vector3.Distance(unit.transform.position, layout.timingEnd) <= .35f)
                    arrivalSeconds = Time.time - runStart;
            }

            samples.Sort();
            float speed = atSpeedSeconds > 0 ? atSpeedDistance / atSpeedSeconds : 0;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "MAP01A {0}x{1}; {2}; {3}; samples={4}; avg={5:F3} ms; p95={6:F3} ms; p99={7:F3} ms; " +
                "distance={8:F1} m; arrival={9:F3} s (incl. accel); cruise={10:F2} m/s; normalized300m={11:F3} s; " +
                "allies={12}; enemies=0; vSync={13}; mode={14}; targetFPS={15}; focusedFrames={16}",
                Screen.width, Screen.height, SystemInfo.processorType, SystemInfo.graphicsDeviceName, samples.Count, samples.Average(),
                Percentile(samples, .95f), Percentile(samples, .99f), Vector3.Distance(layout.timingStart, layout.timingEnd),
                arrivalSeconds, speed, speed > 0 ? 300 / speed : 0, selection.Units.Count, QualitySettings.vSyncCount,
                Screen.fullScreenMode, Application.targetFrameRate, focusedFrames));
            Application.Quit(arrivalSeconds < 0 ? 2 : 0);
        }

        private static float Percentile(List<float> sorted, float p) => sorted[Mathf.CeilToInt(p * sorted.Count) - 1];
    }
}
