using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private void DrawDevelopmentTraits(DevelopmentRosterMember member)
        {
            GUILayout.Label(Local("훈련 공통 특성", "Training common traits"));
            for (int slot = 0; slot < CommonTraits.Slots; slot++)
            {
                var trait = member.DevelopmentTraitAt(slot);
                bool equipped = trait != CommonTrait.None;
                string title = equipped ? UiText.Get(CommonTraits.Find(trait).LabelKey) : Local("비어 있음", "Empty");
                double remaining = member.DevelopmentTraitCooldown(trait);
                GUILayout.Label($"{slot + 1}. {title}" + (remaining > 0 ? $" · {remaining:0.0}s" : ""));
                if (!roster.CanEditDevelopmentTraits) continue;
                GUILayout.BeginHorizontal();
                foreach (var definition in CommonTraits.Definitions)
                {
                    if (!DevelopmentRosterMember.IsDevelopmentTrait(definition.Trait)) continue;
                    GUI.enabled = trait != definition.Trait && member.DevelopmentTraitAt(1 - slot) != definition.Trait;
                    if (GUILayout.Button(new GUIContent(UiText.Get(definition.LabelKey), UiText.Get(definition.LabelKey + "Info"))))
                        roster.SetDevelopmentTrait(member, slot, definition.Trait);
                }
                GUI.enabled = equipped;
                if (GUILayout.Button(Local("해제", "Clear"))) roster.SetDevelopmentTrait(member, slot, CommonTrait.None);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }
    }
}
