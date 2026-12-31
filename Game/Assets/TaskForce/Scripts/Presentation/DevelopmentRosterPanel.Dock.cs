using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private bool trainingDetailsOpen;
        private bool trainingTraitTab;

        internal static float TrainingDockScale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);

        private static Rect TrainingDockRect(float left, float bottom, float width, float height)
        {
            float scale = TrainingDockScale;
            float inset = (Screen.width - 1280 * scale) * .5f;
            return new Rect(inset + left * scale, Screen.height - (bottom + height) * scale, width * scale, height * scale);
        }

        internal static Rect TrainingDetailsRect => new(Screen.width - TrainingPanelWidth + 8, 151,
            TrainingPanelWidth - 16, Mathf.Max(1, Screen.height - 165 - 168 * TrainingDockScale));

        private static Rect TrainingRosterDock => TrainingDockRect(208, 12, 360, 166);
        private static Rect TrainingInventoryDock => TrainingDockRect(604, 12, 318, 166);
        private static Rect TrainingCommandDock => TrainingDockRect(934, 12, 334, 166);

        private bool TrainingDockContains(Vector2 guiPoint) =>
            TrainingRosterDock.Contains(guiPoint) || TrainingInventoryDock.Contains(guiPoint) ||
            TrainingCommandDock.Contains(guiPoint) || (trainingDetailsOpen && TrainingDetailsRect.Contains(guiPoint)) ||
            (trainingTraitTab && TrainingTraitCard.Contains(guiPoint));

        private static Rect TrainingTraitCard => TrainingDockRect(934, 184, 334, 77);

        private void DrawTrainingDock()
        {
            var canvasSize = new Vector2(Screen.width, Screen.height);
            float scale = TrainingDockScale;
            float inset = (canvasSize.x - 1280 * scale) * .5f;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(inset, canvasSize.y - 720 * scale, 0), Quaternion.identity,
                new Vector3(scale, scale, 1)) * matrix;

            var member = CurrentSkillMember;
            var unit = command.DevelopmentSelectedUnits.Count > 0 ? command.DevelopmentSelectedUnits[0] : null;
            bool eligible = member != null && !member.DevelopmentActionLocked && !command.DevelopmentTrainingPaused;
            DrawTrainingDockUnit(member, unit);
            DrawTrainingDockInventory(member, eligible);
            DrawTrainingDockCommands(member, eligible);
            GUI.matrix = matrix;
        }

        private void DrawTrainingDockUnit(DevelopmentRosterMember member, SquadUnit unit)
        {
            GUI.Box(new Rect(208, 542, 360, 166), GUIContent.none);
            if (GUI.Button(new Rect(459, 550, 101, 24), UiText.Get(trainingDetailsOpen ? "HideDetails" : "Details")))
                trainingDetailsOpen = !trainingDetailsOpen;
            if (member == null)
            {
                GUI.Label(new Rect(224, 552, 230, 24), UiText.Get("InventoryChooseSource"));
                return;
            }

            GUI.Box(new Rect(219, 572, 57, 57), "◯ " + PrototypeHud.DockPortraitText(member.Member.Name));
            int number = 0;
            for (int index = 0; index < roster.Formation.Members.Count; index++)
                if (roster.Formation.Members[index] == member.Member) { number = index + 1; break; }
            GUI.Label(new Rect(286, 550, 170, 25), $"{number} {member.Member.Name}");
            GUI.Label(new Rect(286, 578, 270, 24), UiText.Get("HudDockVitals",
                member.Health, member.MaximumHealth, member.Energy, member.MaximumEnergy));
            double defense = member.Inventory.At(UnitInventory.ArmorSlot)?.Definition.Armor.Defense ?? 0;
            GUI.Label(new Rect(286, 601, 270, 24), UiText.Get("HudDockTrainingStats", defense, unit.Navigation.WalkSpeed));
            GUI.Label(new Rect(286, 626, 270, 22), UiText.Get("HudDockStamina", member.Stamina, member.StaminaCapacity));
            var aura = ReceivedAuraIcons.ReadTraining(roster, member, unit);
            int offset = 0;
            foreach (var badge in ReceivedAuraIcons.Badges)
            {
                if ((aura & badge.Effect) == 0) continue;
                GUI.Box(new Rect(220 + offset, 669, 33, 21), new GUIContent(badge.Badge, UiText.Format(badge.LabelKey, korean)));
                offset += 36;
            }
        }

        internal static string TrainingStarterLine(DevelopmentRosterMember member, bool korean)
        {
            if (member?.Inventory.DevelopmentStartingItem is not { } starter ||
                !ApprovedEquipmentCatalog.TryGet(starter.Definition.Id, out var entry)) return null;
            return UiText.Format("DevelopmentStartingItemRecord", korean, starter.Definition.Level,
                korean ? entry.Korean : entry.English);
        }

        private void DrawTrainingDockInventory(DevelopmentRosterMember member, bool eligible)
        {
            GUI.Box(new Rect(604, 542, 318, 166), GUIContent.none);
            string inventoryTitle = TrainingStarterLine(member, korean) ?? UiText.Get("InventoryTitle");
            GUI.Label(new Rect(616, 549, 292, 23), new GUIContent(inventoryTitle, inventoryTitle));
            bool previous = GUI.enabled;
            GUI.enabled = previous && eligible && !InvestmentOpen;
            for (int slot = 0; slot < UnitInventory.SlotCount; slot++)
            {
                var item = member?.Inventory.ItemForInventoryUi(slot);
                string name = item == null ? "–" : UiText.Get(item.Definition.LabelKey);
                string label = item == null ? name : $"{name} ×{member.Inventory.Quantity(slot)}";
                if (GUI.Button(new Rect(614 + slot % 2 * 150, 576 + slot / 2 * 30, 147, 26),
                    new GUIContent($"F{slot + 1} {label}", label)) && slot < UnitInventory.GeneralSlots && item != null)
                    message = command.SelectManualInventorySlot(slot).ToString();
            }
            GUI.enabled = previous;
        }

        private void DrawTrainingDockCommands(DevelopmentRosterMember member, bool eligible)
        {
            GUI.Box(new Rect(934, 542, 334, 166), GUIContent.none);
            if (GUI.Button(new Rect(942, 549, 100, 28), UiText.Get("HudDockUse")))
            {
                CloseSkillInvestment();
                trainingTraitTab = false;
            }
            if (GUI.Button(new Rect(1050, 549, 100, 28), UiText.Get("HudDockInvest")))
            {
                trainingTraitTab = false;
                if (!InvestmentOpen) HandleSkillInput(true, false, null);
            }
            if (GUI.Button(new Rect(1158, 549, 102, 28), UiText.Get("HudDockTraits")))
            {
                CloseSkillInvestment();
                trainingTraitTab = !trainingTraitTab;
            }

            bool previous = GUI.enabled;
            GUI.enabled = previous && eligible && !trainingTraitTab;
            for (int i = 0; i < SkillSlots.Length; i++)
            {
                GrowthSkill slot = SkillSlots[i];
                string key = slot == GrowthSkill.Training ? "B" : slot.ToString();
                int rank = member?.Progression.SkillRank(slot) ?? 0;
                var info = member == null ? null : member.Design?.Skill(slot);
                string title = info.HasValue ? korean ? info.Value.Korean : info.Value.Id : key;
                if (GUI.Button(new Rect(942 + i * 64, 587, 61, 51), new GUIContent($"{key}\n{rank}/4", title)))
                    HandleSkillInput(false, false, slot);
            }
            GUI.enabled = previous;
            string status = InvestmentOpen ? $"{UiText.Get("HudDockInvest")} · SP {member.Progression.SkillPoints}" : message;
            if (!string.IsNullOrWhiteSpace(status))
                GUI.Label(new Rect(944, 647, 310, 51), status);
            if (!trainingTraitTab) return;
            GUI.Box(new Rect(934, 459, 334, 77), GUIContent.none);
            if (member == null) return;
            for (int slot = 0; slot < CommonTraits.Slots; slot++)
            {
                var trait = member.DevelopmentTraitAt(slot);
                string label = trait == CommonTrait.None ? "–" : UiText.Get(CommonTraits.Find(trait).LabelKey);
                GUI.Label(new Rect(946, 466 + slot * 25, 309, 24), $"{slot + 1}. {label}");
            }
        }
    }
}
