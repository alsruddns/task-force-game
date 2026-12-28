using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Art.Preview
{
    /// <summary>Presentation-only proof: one rig, mutually exclusive render groups; no inventory/stats dependencies.</summary>
    public sealed class ArtEquipmentPreview : MonoBehaviour
    {
        [SerializeField] private ArtVisualCatalog catalog;
        [SerializeField] private string armorId, heldId;
        [SerializeField] private bool showPreviewControls;
        private Animator animator;
        private Renderer[] renderers;
        private bool walking;
        public string ArmorId => armorId;
        public string HeldId => heldId;
        public int ModelPartCount => Parts.Length;
        private Renderer[] Parts => renderers ??= GetComponentsInChildren<Renderer>(true).Where(r => !r.name.StartsWith("Face_", StringComparison.Ordinal)).ToArray();
        public void Configure(ArtVisualCatalog data, bool controls) { catalog = data; showPreviewControls = controls; }
        private static bool HasPrefix(Renderer r, string prefix) => !string.IsNullOrEmpty(prefix) && r.name.StartsWith(prefix + "_", StringComparison.Ordinal);
        private bool Resolve(string id, ArtVisualCatalog.Slot slot, out string prefix)
        {
            prefix = null;
            if (string.IsNullOrEmpty(id)) return true;
            if (catalog == null || !catalog.TryResolve(id,slot,out prefix)) return false;
            foreach (var part in Parts) if (HasPrefix(part,prefix)) return true; return false;
        }
        public bool ApplyEquipment(string armor, string held)
        {
            bool a = Resolve(armor, ArtVisualCatalog.Slot.Armor, out string ap);
            bool h = Resolve(held, ArtVisualCatalog.Slot.Held, out string hp);
            armorId = a ? armor : null;
            heldId = h ? held : null;
            foreach (var part in Parts)
                part.enabled = HasPrefix(part,"Base") || (a && HasPrefix(part,ap)) || (h && HasPrefix(part,hp));
            return a && h;
        }
        public int VisibleParts(string prefix) => Parts.Count(p => p.enabled && HasPrefix(p,prefix));
        private void Awake() { animator=GetComponent<Animator>(); ApplyEquipment(armorId,heldId); }
        public bool TriggerAttackVisual() => Trigger("AttackVisual");
        public bool TriggerHitVisual() => Trigger("HitVisual");
        private bool Trigger(string name)
        {
            animator ??= GetComponent<Animator>();
            if (animator==null || !animator.parameters.Any(p=>p.name==name && p.type==AnimatorControllerParameterType.Trigger)) return false;
            animator.SetTrigger(name); return true;
        }
        private void OnGUI()
        {
            if (!showPreviewControls) return;
            GUILayout.BeginArea(new Rect(15,15,350,275), GUI.skin.box);
            GUILayout.Label("TF-ART-02 | Cosmetic preview only");
            GUILayout.Label("Armor / held props (not game items)");
            if (GUILayout.Button("Light + Amber")) ApplyEquipment("visual.armor.light","visual.held.amber");
            if (GUILayout.Button("Reinforced + Ice")) ApplyEquipment("visual.armor.reinforced","visual.held.ice");
            if (GUILayout.Button("Unequip both")) ApplyEquipment(null,null);
            if (GUILayout.Button("Attack gesture")) TriggerAttackVisual();
            if (GUILayout.Button("Hit reaction")) TriggerHitVisual();
            if (GUILayout.Button(walking?"Idle":"Walk")) { walking=!walking; if(animator!=null) animator.SetFloat("Speed",walking?1:0); }
            GUILayout.EndArea();
        }
    }
}
