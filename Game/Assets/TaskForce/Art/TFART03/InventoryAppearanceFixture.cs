using TaskForce.Rts;
using TaskForce.Art.Preview;
using UnityEngine;

namespace TaskForce.Art.InventoryPreview
{
    // Isolated preview uses the real game inventory instance and operations, not invented item IDs.
    public sealed class InventoryAppearanceFixture : MonoBehaviour
    {
        [SerializeField] InventoryAppearanceBinding binding;
        [SerializeField] ArtEquipmentPreview visual;
        UnitInventory inventory;
        ItemInstance removedArmor, removedHeld;
        bool walking;
        public void Configure(InventoryAppearanceBinding b, ArtEquipmentPreview v){binding=b;visual=v;}
        void Awake()=>Initialize();
        public void Initialize()
        {
            if (inventory!=null) return;
            inventory=new UnitInventory("rifleman",null);
            binding.Bind(inventory);
        }
        public bool Equip(string id)
        {
            var definition=InventoryCatalog.FindPickup(id);
            return definition!=null && inventory.TryEquip(new ItemInstance(definition),out _);
        }
        public void UnequipBoth()
        {
            removedArmor=inventory.Unequip(UnitInventory.ArmorSlot);
            removedHeld=inventory.Unequip(UnitInventory.PrimarySlot);
        }
        public bool RestoreRemoved()
        {
            if(removedArmor==null || removedHeld==null)return false;
            bool a=inventory.TryEquip(removedArmor,out _);
            bool h=inventory.TryEquip(removedHeld,out _);
            if(a)removedArmor=null;if(h)removedHeld=null;return a&&h;
        }
        public bool HasSameInventoryAfterRefresh(){var before=inventory;binding.Bind(inventory);return ReferenceEquals(before,inventory);}
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(15,15,365,320),GUI.skin.box);
            GUILayout.Label("TF-ART-03 | Actual F7/F8 inventory");
            GUILayout.Label("F7: "+(binding.HeldItemId??"empty"));
            GUILayout.Label("F8: "+(binding.ArmorItemId??"empty"));
            if(GUILayout.Button("Light armor + light primary")){Equip("armor.light");Equip("primary.rifle-light");}
            if(GUILayout.Button("Reinforced armor + standard primary")){Equip("armor.reinforced");Equip("primary.rifle");}
            if(GUILayout.Button("Remove equipment"))UnequipBoth();
            if(GUILayout.Button("Restore removed instances"))RestoreRemoved();
            if(GUILayout.Button("Unsupported armor fallback"))Equip("armor.special");
            if(GUILayout.Button("Attack / hit visual")){visual.TriggerAttackVisual();}
            if(GUILayout.Button(walking?"Idle":"Walk")){walking=!walking;visual.GetComponent<Animator>().SetFloat("Speed",walking?1:0);}
            GUILayout.EndArea();
        }
    }
}
