using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private TraitProfile traitProfile;
        private SquadFormation.Member traitMember;
        private GameObject traitOverlay;
        private Text traitTitle, traitBalance, traitClose;
        private readonly Button[] traitPurchases = new Button[CommonTraits.Definitions.Count];
        private readonly Button[] traitEquips = new Button[CommonTraits.Definitions.Count];
        private readonly Text[] traitDescriptions = new Text[CommonTraits.Definitions.Count];

        internal void UseTraitProfile(TraitProfile profile) => traitProfile = profile;

        private void CreateTraitPanel()
        {
            var shade = Element<Image>(overlay.transform, "Trait Loadout", Vector2.zero, Vector2.zero);
            traitOverlay = shade.gameObject;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.color = new Color(.025f, .045f, .055f, .9f);
            var card = Element<Image>(shade.transform, "Trait Card", new Vector2(530, 350), Vector2.zero);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(.5f, .5f);
            card.color = new Color(.065f, .10f, .12f);
            traitTitle = Label(card.transform, "", 16, 12, 396, 36, 20);
            traitBalance = Label(card.transform, "", 16, 55, 490, 30, 15);
            traitClose = ActionButton(card.transform, "Close Traits", 414, 18, 100, () =>
            {
                traitOverlay.SetActive(false);
                EventSystem.current?.SetSelectedGameObject(null);
            }).GetComponentInChildren<Text>();

            for (int i = 0; i < traitDescriptions.Length; i++)
            {
                var definition = CommonTraits.Definitions[i];
                int top = 95 + i * 39;
                traitDescriptions[i] = Label(card.transform, "", 16, top - 2, 226, 35, 13);
                traitPurchases[i] = ActionButton(card.transform, "Unlock " + definition.Id, 250, top, 126, () =>
                {
                    traitProfile.TryPurchase(definition.Trait);
                    RefreshTraits();
                });
                traitEquips[i] = ActionButton(card.transform, "Equip " + definition.Id, 388, top, 126, () =>
                {
                    ToggleTrait(definition.Trait);
                    RefreshTraits();
                });
            }
            traitOverlay.SetActive(false);
        }

        private void OpenTraits(int index)
        {
            if ((uint)index >= formation.Members.Count) return;
            traitMember = formation.Members[index];
            traitOverlay.transform.SetAsLastSibling();
            traitOverlay.SetActive(true);
            RefreshTraits();
        }

        private void ToggleTrait(CommonTrait trait)
        {
            if (traitMember.TraitAt(0) == trait) traitMember.TrySetTrait(0, CommonTrait.None, traitProfile);
            else if (traitMember.TraitAt(1) == trait) traitMember.TrySetTrait(1, CommonTrait.None, traitProfile);
            else if (traitMember.TraitAt(0) == CommonTrait.None) traitMember.TrySetTrait(0, trait, traitProfile);
            else if (traitMember.TraitAt(1) == CommonTrait.None) traitMember.TrySetTrait(1, trait, traitProfile);
        }

        private void RefreshTraits()
        {
            if (traitOverlay == null || !traitOverlay.activeSelf) return;
            traitTitle.text = UiText.Get("TraitsTitle", UiText.Role(traitMember.RoleId, traitMember.RoleLabel));
            int count = (traitMember.TraitAt(0) == CommonTrait.None ? 0 : 1) +
                (traitMember.TraitAt(1) == CommonTrait.None ? 0 : 1);
            traitBalance.text = UiText.Get("TraitBalance", traitProfile.Experience, count);
            traitClose.text = UiText.Get("PlanClose");
            for (int i = 0; i < traitDescriptions.Length; i++)
            {
                var definition = CommonTraits.Definitions[i];
                bool unlocked = traitProfile.IsUnlocked(definition.Trait);
                bool equipped = traitMember.TraitAt(0) == definition.Trait || traitMember.TraitAt(1) == definition.Trait;
                traitDescriptions[i].text = UiText.Get(definition.LabelKey) + "\n" + UiText.Get(definition.LabelKey + "Info");
                traitPurchases[i].interactable = !unlocked && traitProfile.CanSave && traitProfile.Experience >= definition.UnlockExperience;
                traitPurchases[i].GetComponentInChildren<Text>().text =
                    unlocked ? UiText.Get("TraitUnlocked") : UiText.Get("TraitUnlock", definition.UnlockExperience);
                traitEquips[i].interactable = unlocked && (equipped || count < CommonTraits.Slots);
                traitEquips[i].GetComponentInChildren<Text>().text = UiText.Get(equipped ? "TraitUnequip" : "TraitEquip");
            }
        }
    }
}
