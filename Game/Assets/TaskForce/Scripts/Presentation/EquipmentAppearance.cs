using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [DisallowMultipleComponent]
    public sealed class EquipmentAppearance : MonoBehaviour
    {
        [SerializeField] private EquipmentAppearanceCatalog catalog;
        [SerializeField] private string defaultSkinId;
        [SerializeField] private Transform skinAnchor, armorAnchor, heldItemAnchor;
        [SerializeField] private Renderer[] fallbackSkin = Array.Empty<Renderer>();

        private UnitInventory inventory;
        private string skinOverride;
        private bool initialized;
        private MeshFilter skinModel, armorModel, heldItemModel;
        private Renderer previewTorso;
        private MaterialPropertyBlock previewBlock;
        private int previewColorProperty;
        private Color previewBaseColor;
        private bool previewTinted;
        private bool[] fallbackVisibility;

        public string SkinId { get; private set; }
        public string ArmorId { get; private set; }
        public string HeldItemId { get; private set; }
        internal Color? PrototypeTint { get; private set; }
        public event Action<EquipmentAppearance> AppearanceChanged;

        // The profile/skin selector owns this value. Clearing it uses the authored default.
        public void SetSkinId(string id)
        {
            skinOverride = string.IsNullOrEmpty(id) ? null : id;
            Refresh();
        }

        internal void Bind(UnitInventory next)
        {
            if (inventory != next)
            {
                if (inventory != null) inventory.EquipmentChanged -= Refresh;
                inventory = next;
                if (inventory != null) inventory.EquipmentChanged += Refresh;
            }
            Refresh();
        }

        private void Refresh()
        {
            string skin = skinOverride ?? defaultSkinId;
            string armor = inventory?.At(UnitInventory.ArmorSlot)?.Definition.Id;
            string held = inventory?.At(UnitInventory.PrimarySlot)?.Definition.Id;
            if (initialized && SkinId == skin && ArmorId == armor && HeldItemId == held) return;

            if (!initialized || SkinId != skin)
            {
                bool replaced = ApplyModel(AppearanceSlot.Skin, skin, skinAnchor, ref skinModel, defaultSkinId);
                ApplySkinFallback(replaced);
            }
            if (!initialized || ArmorId != armor)
            {
                ApplyModel(AppearanceSlot.Armor, armor, armorAnchor, ref armorModel);
                if (catalog == null) ApplyPrototypeTint(armor);
            }
            if (!initialized || HeldItemId != held)
                ApplyModel(AppearanceSlot.HeldItem, held, heldItemAnchor, ref heldItemModel);

            initialized = true;
            SkinId = skin;
            ArmorId = armor;
            HeldItemId = held;
            AppearanceChanged?.Invoke(this);
        }

        private bool ApplyModel(AppearanceSlot slot, string id, Transform anchor, ref MeshFilter model, string fallbackId = null)
        {
            if (catalog == null || anchor == null || !anchor.IsChildOf(transform) ||
                (!catalog.TryResolve(slot, id, out var entry) &&
                    (id == fallbackId || !catalog.TryResolve(slot, fallbackId, out entry))))
            {
                if (model != null)
                {
                    model.gameObject.SetActive(false);
                    model.sharedMesh = null;
                    model.GetComponent<MeshRenderer>().sharedMaterial = null;
                }
                return false;
            }

            if (model == null)
            {
                var visual = new GameObject(slot + " appearance", typeof(MeshFilter), typeof(MeshRenderer));
                visual.layer = anchor.gameObject.layer;
                visual.transform.SetParent(anchor, false);
                model = visual.GetComponent<MeshFilter>();
            }
            model.sharedMesh = entry.mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = entry.material;
            model.gameObject.SetActive(true);
            return true;
        }

        private void ApplySkinFallback(bool replaced)
        {
            if (fallbackSkin == null) return;
            fallbackVisibility ??= Array.ConvertAll(fallbackSkin, renderer => renderer != null && renderer.forceRenderingOff);
            for (int i = 0; i < fallbackSkin.Length; i++)
            {
                var renderer = fallbackSkin[i];
                if (renderer != null && renderer.transform.IsChildOf(transform))
                    renderer.forceRenderingOff = replaced || fallbackVisibility[i];
            }
        }

        private void ApplyPrototypeTint(string armor)
        {
            Color? color = armor switch
            {
                "armor.light" => new Color(.27f, .56f, .58f, 1),
                "armor.reinforced" => new Color(.46f, .43f, .58f, 1),
                _ => null
            };
            PrototypeTint = color;
            if (!color.HasValue && !previewTinted) return;
            if (previewBlock == null && !FindPrototypeTorso()) return;
            if (previewTorso == null) return;
            previewTorso.GetPropertyBlock(previewBlock);
            previewBlock.SetColor(previewColorProperty, color ?? previewBaseColor);
            previewTorso.SetPropertyBlock(previewBlock);
            previewTinted = color.HasValue;
        }

        private bool FindPrototypeTorso()
        {
            previewTorso = transform.Find("VisualModel/Torso")?.GetComponent<Renderer>();
            var material = previewTorso != null ? previewTorso.sharedMaterial : null;
            if (material == null) return false;
            string property = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            if (!material.HasProperty(property)) return false;
            previewColorProperty = Shader.PropertyToID(property);
            previewBlock = new MaterialPropertyBlock();
            previewTorso.GetPropertyBlock(previewBlock);
            previewBaseColor = previewBlock.HasColor(previewColorProperty)
                ? previewBlock.GetColor(previewColorProperty) : material.GetColor(previewColorProperty);
            return true;
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.EquipmentChanged -= Refresh;
            if (catalog == null) ApplyPrototypeTint(null);
            if (fallbackVisibility != null) ApplySkinFallback(false);
            if (skinModel != null) Destroy(skinModel.gameObject);
            if (armorModel != null) Destroy(armorModel.gameObject);
            if (heldItemModel != null) Destroy(heldItemModel.gameObject);
        }
    }
}
