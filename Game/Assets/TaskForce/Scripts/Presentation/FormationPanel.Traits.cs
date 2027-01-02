using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private TraitProfile traitProfile;
        private SquadFormation.Member traitMember;
        private int traitMemberNumber;
        private GameObject traitOverlay;
        private RectTransform traitCard;
        private Text traitTitle, traitBalance, traitClose;
        private readonly Button[] traitPurchases = new Button[CommonTraits.PanelRows];
        private readonly Button[] traitEquips = new Button[CommonTraits.PanelRows];
        private readonly Text[] traitDescriptions = new Text[CommonTraits.PanelRows];
        private readonly CommonTraitDefinition[] visibleTraits = new CommonTraitDefinition[CommonTraits.PanelRows];

        private ApprovedCommonTraits.Entry[] testTraits;
        private Button[] testTraitSlots;
        private Button traitsPrevious, traitsNext, testTraitClear;
        private Text traitPageLabel;
        private int testTraitReplaceSlot = -1, traitPage, traitPageCount;

        internal void UseTraitProfile(TraitProfile profile)
        {
            traitProfile = profile;
            RefreshDifficulty();
            if (status != null) Refresh();
        }

        private void CreateTraitPanel()
        {
            var shade = Element<Image>(overlay.transform, "Trait Loadout", Vector2.zero, Vector2.zero);
            traitOverlay = shade.gameObject;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.color = new Color(.025f, .045f, .055f, .9f);
            bool test = command.Map01RosterTest;
            var card = Element<Image>(shade.transform, "Trait Card", new Vector2(530, test ? 479 : 389), Vector2.zero);
            traitCard = card.rectTransform;
            traitCard.anchorMin = traitCard.anchorMax = traitCard.pivot = new Vector2(.5f, .5f);
            card.color = new Color(.065f, .10f, .12f);
            traitTitle = Label(card.transform, "", 16, 12, 396, 36, 20);
            traitTitle.gameObject.name = "Trait member title";
            if (test)
            {
                traitTitle.resizeTextForBestFit = true;
                traitTitle.resizeTextMinSize = 14;
                traitTitle.resizeTextMaxSize = 20;
            }
            traitBalance = Label(card.transform, "", 16, 55, 490, 30, 15);
            traitClose = ActionButton(card.transform, "Close Traits", 414, 18, 100, () =>
            {
                traitOverlay.SetActive(false);
                EventSystem.current?.SetSelectedGameObject(null);
            }).GetComponentInChildren<Text>();

            if (test) CreateTestTraitControls(card.transform);
            CreateTraitPaging(card.transform, test);
            for (int i = 0; i < traitDescriptions.Length; i++)
            {
                int row = i;
                int top = (test ? 134 : 95) + i * 39;
                traitDescriptions[i] = Label(card.transform, "", 16, top - 2, test ? 364 : 226, 35, 13);
                if (!test)
                    traitPurchases[i] = ActionButton(card.transform, "Unlock Trait", 250, top, 126, () =>
                    {
                        if (visibleTraits[row] != null) traitProfile.TryPurchase(visibleTraits[row].Trait);
                        RefreshTraits();
                    });
                traitEquips[i] = ActionButton(card.transform, "Equip Trait", 388, top, 126, () =>
                {
                    if (test) ChooseTestTrait(row);
                    else if (visibleTraits[row] != null) ToggleTrait(visibleTraits[row].Trait);
                    RefreshTraits();
                });
            }
            traitOverlay.SetActive(false);
        }

        private void CreateTestTraitControls(Transform card)
        {
            testTraits = ApprovedCommonTraits.Entries.Where(entry => entry.active).ToArray();
            testTraitSlots = new Button[CommonTraits.Slots];
            for (int slot = 0; slot < testTraitSlots.Length; slot++)
            {
                int index = slot;
                testTraitSlots[index] = ActionButton(card, "Test trait slot " + (index + 1), 16 + 252 * index, 89, 242, () =>
                {
                    testTraitReplaceSlot = testTraitReplaceSlot == index ? -1 : index;
                    RefreshTraits();
                });
            }
            testTraitClear = ActionButton(card, "Clear test trait slot", 324, 423, 190, () =>
            {
                if (testTraitReplaceSlot >= 0)
                    traitMember.TrySetTraitSelection(testTraitReplaceSlot, CommonTrait.None);
                testTraitReplaceSlot = -1;
                RefreshTraits();
            });
        }

        private void CreateTraitPaging(Transform card, bool test)
        {
            int top = test ? 423 : 380;
            traitsPrevious = ActionButton(card, test ? "Previous test traits" : "Previous traits", 16, top, 93, () => ChangeTraitPage(-1));
            traitsNext = ActionButton(card, test ? "Next test traits" : "Next traits", 213, top, 93, () => ChangeTraitPage(1));
            traitPageLabel = Label(card, "", 119, top, 88, 30, 15);
        }

        private void ChangeTraitPage(int offset)
        {
            traitPage = Mathf.Clamp(traitPage + offset, 0, traitPageCount - 1);
            RefreshTraits();
        }

        private void RefreshTraitPaging(int pages, bool alwaysShow)
        {
            traitPageCount = Mathf.Max(1, pages);
            bool visible = alwaysShow || pages > 1;
            traitsPrevious.gameObject.SetActive(visible);
            traitsNext.gameObject.SetActive(visible);
            traitPageLabel.gameObject.SetActive(visible);
            if (!alwaysShow)
                traitCard.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, visible ? 430 : 389);
            SetCaption(traitsPrevious, "SavePrevious");
            SetCaption(traitsNext, "SaveNext");
            traitsPrevious.interactable = traitPage > 0;
            traitsNext.interactable = traitPage + 1 < traitPageCount;
            traitPageLabel.text = UiText.Get("TraitTestPage", traitPage + 1, traitPageCount);
        }

        private ApprovedCommonTraits.Entry TestTraitAt(int row)
        {
            int index = traitPage * traitDescriptions.Length + row;
            return index < testTraits.Length ? testTraits[index] : null;
        }

        private void ChooseTestTrait(int row)
        {
            var entry = TestTraitAt(row);
            if (entry == null || !UnitCommand.CanEquipIsolatedTrait(entry.Trait, traitMember.RoleId) ||
                traitMember.TraitSlotOf(entry.Trait) >= 0) return;

            int slot = TestTraitEquipSlot(entry.Trait);
            if (traitMember.TrySetTraitSelection(slot, entry.Trait)) testTraitReplaceSlot = -1;
        }

        private int TestTraitEquipSlot(CommonTrait trait)
        {
            if (testTraitReplaceSlot < 0) return traitMember.FindAvailableTraitSlot(trait);
            return traitMember.CanSetTraitSelection(testTraitReplaceSlot, trait) ? testTraitReplaceSlot : -1;
        }

        private void RefreshTestTraits()
        {
            bool full = traitMember.TraitSlotOf(CommonTrait.None) < 0;
            traitBalance.text = testTraitReplaceSlot >= 0
                ? UiText.Get("TraitTestEditingSlot", testTraitReplaceSlot + 1)
                : UiText.Get(full ? "TraitTestSlotsFull" : "TraitTestEquipFirstFree");
            RefreshTraitPaging(Mathf.CeilToInt((float)testTraits.Length / traitDescriptions.Length), alwaysShow: true);
            SetCaption(testTraitClear, "TraitTestClearSlot");
            testTraitClear.interactable = testTraitReplaceSlot >= 0 &&
                traitMember.TraitAt(testTraitReplaceSlot) != CommonTrait.None;
            for (int slot = 0; slot < testTraitSlots.Length; slot++)
            {
                var entry = ApprovedCommonTraits.Find(traitMember.TraitAt(slot));
                testTraitSlots[slot].GetComponentInChildren<Text>().text = UiText.Get(
                    slot == testTraitReplaceSlot ? "TraitTestSlotEditing" : "TraitTestSlot", slot + 1,
                    entry?.Title(UiText.IsKorean) ?? UiText.Get("SettlementNone"));
            }
            for (int row = 0; row < traitDescriptions.Length; row++)
            {
                var entry = TestTraitAt(row);
                var button = traitEquips[row];
                traitDescriptions[row].gameObject.SetActive(entry != null);
                button.gameObject.SetActive(entry != null);
                if (entry == null) continue;
                traitDescriptions[row].text = entry.Title(UiText.IsKorean) + "\n" + entry.Details(UiText.IsKorean);
                button.name = "Test trait " + entry.id;
                bool available = UnitCommand.CanEquipIsolatedTrait(entry.Trait, traitMember.RoleId);
                if (entry.Trait == CommonTrait.LuckyDraw && !available)
                    traitDescriptions[row].text += "\n" + UiText.Get(LuckyDrawReward.UnavailableReason(traitMember.RoleId));
                bool equipped = traitMember.TraitSlotOf(entry.Trait) >= 0;
                bool canEquip = available && !equipped && TestTraitEquipSlot(entry.Trait) >= 0;
                button.interactable = canEquip;
                string actionLabel = "TraitEquip";
                if (!available)
                    actionLabel = entry.Trait == CommonTrait.LuckyDraw ? "LuckyDrawIneligible" :
                        entry.Trait == CommonTrait.Adrenaline ? "TraitTestPending" : "TraitTestUnconnected";
                else if (equipped) actionLabel = "TraitTestEquipped";
                else if (!canEquip)
                    actionLabel = full && testTraitReplaceSlot < 0 ? "TraitTestNoEmptySlot" : "TraitTestIncompatible";
                else if (testTraitReplaceSlot >= 0 && traitMember.TraitAt(testTraitReplaceSlot) != CommonTrait.None)
                    actionLabel = "TraitTestReplace";
                SetCaption(button, actionLabel);
            }
        }

        private void OpenTraits(int index)
        {
            if ((uint)index >= formation.Members.Count) return;
            traitMember = formation.Members[index];
            traitMemberNumber = index + 1;
            traitPage = 0;
            testTraitReplaceSlot = -1;
            traitOverlay.transform.SetAsLastSibling();
            traitOverlay.SetActive(true);
            RefreshTraits();
        }

        private void ToggleTrait(CommonTrait trait)
        {
            int equippedSlot = traitMember.TraitSlotOf(trait);
            if (equippedSlot >= 0) traitMember.TrySetTrait(equippedSlot, CommonTrait.None, traitProfile);
            else traitMember.TrySetTrait(traitMember.FindAvailableTraitSlot(trait), trait, traitProfile);
        }

        private void RefreshTraits()
        {
            if (traitOverlay == null || !traitOverlay.activeSelf) return;
            traitTitle.text = command.Map01RosterTest
                ? UiText.Get("FormationMemberTraitsTitle", traitMemberNumber, traitMember.Name)
                : UiText.Get("TraitsTitle", UiText.Role(traitMember.RoleId, traitMember.RoleLabel));
            traitClose.text = UiText.Get("PlanClose");
            if (command.Map01RosterTest)
            {
                RefreshTestTraits();
                return;
            }
            RefreshTraitPaging(CommonTraits.CopyTraitPage(CommonTraits.Definitions, traitMember.RoleId, traitPage, visibleTraits),
                alwaysShow: false);
            int count = (traitMember.TraitAt(0) == CommonTrait.None ? 0 : 1) +
                (traitMember.TraitAt(1) == CommonTrait.None ? 0 : 1);
            traitBalance.text = UiText.Get("TraitBalance", SurvivalSettlementText.Experience(traitProfile.ExactExperience), count);
            for (int i = 0; i < traitDescriptions.Length; i++)
            {
                var definition = visibleTraits[i];
                traitDescriptions[i].gameObject.SetActive(definition != null);
                traitPurchases[i].gameObject.SetActive(definition != null);
                traitEquips[i].gameObject.SetActive(definition != null);
                if (definition == null) continue;
                traitPurchases[i].name = "Unlock " + definition.Id;
                traitEquips[i].name = "Equip " + definition.Id;
                bool unlocked = traitProfile.IsUnlocked(definition.Trait);
                bool equipped = traitMember.TraitAt(0) == definition.Trait || traitMember.TraitAt(1) == definition.Trait;
                traitDescriptions[i].text = UiText.Get(definition.LabelKey) + "\n" + TraitDescription(definition);
                traitPurchases[i].interactable = !definition.RequiresHellClear && !unlocked && traitProfile.CanSave &&
                    traitProfile.Experience >= definition.UnlockExperience;
                traitPurchases[i].GetComponentInChildren<Text>().text = unlocked ? UiText.Get("TraitUnlocked") :
                    definition.RequiresHellClear ? UiText.Get("TraitHellClear") : UiText.Get("TraitUnlock", definition.UnlockExperience);
                int emptySlot = traitMember.FindAvailableTraitSlot(definition.Trait);
                traitEquips[i].interactable = equipped || traitMember.CanSetTrait(emptySlot, definition.Trait, traitProfile);
                string actionLabel = "TraitEquip";
                if (equipped) actionLabel = "TraitUnequip";
                else if (!definition.RuntimeAvailable) actionLabel = "TraitPending";
                else if (unlocked && emptySlot < 0)
                    actionLabel = traitMember.TraitSlotOf(CommonTrait.None) < 0 ? "TraitTestNoEmptySlot" : "TraitTestIncompatible";
                traitEquips[i].GetComponentInChildren<Text>().text = UiText.Get(actionLabel);
            }
        }
    }
}
