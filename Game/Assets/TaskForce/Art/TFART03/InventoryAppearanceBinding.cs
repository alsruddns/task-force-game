using TaskForce.Rts;
using TaskForce.Art.Preview;
using UnityEngine;

namespace TaskForce.Art.InventoryPreview
{
    public sealed class InventoryAppearanceBinding : MonoBehaviour
    {
        [SerializeField] ArtEquipmentPreview appearance;
        UnitInventory inventory;
        bool subscribed;
        public void Configure(ArtEquipmentPreview visual) => appearance=visual;
        public void BindSquad(SquadUnit owner) => Bind(owner == null ? null : owner.Inventory);
        internal void Bind(UnitInventory value)
        {
            Detach(); inventory=value;
            Attach(); Refresh();
        }
        void Attach()
        {
            if (!isActiveAndEnabled || inventory == null || subscribed) return;
            inventory.EquipmentChanged += Refresh; subscribed=true;
        }
        void Detach()
        {
            if (subscribed && inventory != null) inventory.EquipmentChanged -= Refresh;
            subscribed=false;
        }
        void OnEnable(){Attach();Refresh();}
        void OnDisable()=>Detach();
        void OnDestroy()=>Detach();
        public string ArmorItemId => inventory?.At(UnitInventory.ArmorSlot)?.Definition.Id;
        public string HeldItemId => inventory?.At(UnitInventory.PrimarySlot)?.Definition.Id;
        public void Refresh()
        {
            if (appearance == null) return;
            appearance.ApplyEquipment(ArmorVisual(ArmorItemId), HeldVisual(HeldItemId));
        }
        public static string ArmorVisual(string id) => id switch
        {
            "armor.basic" or "armor.light" => "visual.armor.light",
            "armor.reinforced" => "visual.armor.reinforced",
            _ => null
        };
        public static string HeldVisual(string id) => id switch
        {
            "primary.rifle-light" => "visual.held.amber",
            "primary.rifle" => "visual.held.ice",
            _ => null
        };
    }
}
