using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private int editingTraitSlot = -1;

        private void DrawDevelopmentTraits(DevelopmentRosterMember member)
        {
            GUILayout.Label(Local("훈련 공용 특성", "Training common traits"));
            bool canEdit = roster.CanEditDevelopmentTraits;
            for (int slot = 0; slot < CommonTraits.Slots; slot++)
            {
                var trait = member.DevelopmentTraitAt(slot);
                var approved = ApprovedCommonTraits.Find(trait);
                bool equipped = trait != CommonTrait.None;
                string title = approved?.Title(UiText.IsKorean) ??
                    (equipped ? UiText.Get(CommonTraits.Find(trait).LabelKey) : Local("빈 슬롯", "Empty"));
                if (equipped)
                    title = UiText.TraitRuntimeCaption(member.DevelopmentRunTraits, trait, title, member.Clock,
                        member.DevelopmentInjuryRemaining(Injury.Critical) > 0);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{slot + 1}. {title}");
                if (canEdit && GUILayout.Button(Local("선택", "Choose")))
                    editingTraitSlot = editingTraitSlot == slot ? -1 : slot;
                if (canEdit && equipped && GUILayout.Button(Local("해제", "Clear")))
                    roster.SetDevelopmentTrait(member, slot, CommonTrait.None);
                GUILayout.EndHorizontal();
            }
            if (!canEdit || editingTraitSlot < 0) return;
            bool previous = GUI.enabled;
            foreach (var entry in ApprovedCommonTraits.Entries)
            {
                GUI.enabled = previous && entry.active &&
                    member.DevelopmentTraitAt(editingTraitSlot) != entry.Trait &&
                    member.CanSetDevelopmentTrait(editingTraitSlot, entry.Trait);
                string status = !entry.active ? Local("미사용", "Inactive") :
                    DevelopmentRosterMember.HasDevelopmentTraitEffect(entry.Trait) ? Local("상태 훈련", "Training effect") :
                    Local("정의만", "Definition only");
                if (!GUILayout.Button(new GUIContent($"{entry.Title(UiText.IsKorean)} · {status}", entry.Details(UiText.IsKorean))))
                    continue;
                roster.SetDevelopmentTrait(member, editingTraitSlot, entry.Trait);
                editingTraitSlot = -1;
                break;
            }
            if (editingTraitSlot >= 0)
            {
                GUI.enabled = previous && member.DevelopmentTraitAt(editingTraitSlot) != CommonTrait.SurvivalInstinct &&
                    member.CanSetDevelopmentTrait(editingTraitSlot, CommonTrait.SurvivalInstinct);
                if (GUILayout.Button(new GUIContent(UiText.Get("TraitSurvivalInstinct"), UiText.Get("TraitSurvivalInstinctInfo"))))
                {
                    roster.SetDevelopmentTrait(member, editingTraitSlot, CommonTrait.SurvivalInstinct);
                    editingTraitSlot = -1;
                }
            }
            GUI.enabled = previous;
        }
    }
}
