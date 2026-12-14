using UnityEngine;

namespace MegaTanks
{
    public enum EquipmentType { MachineGun, Cannon, Mortar, Armor, Accessory }
    public abstract class EquipmentDefinition : ScriptableObject
    {
        public string displayName;
        public UnitRarity rarity = UnitRarity.Rare;
        public Sprite icon;
        [Tooltip("Artwork for the three rank skills, in rank 5 / 10 / 15 order.")]
        public Sprite[] skillIcons = new Sprite[3];
        public abstract EquipmentType Type { get; }
        public static string SlotName(EquipmentType type) => type == EquipmentType.Cannon ? "Main Gun"
            : type == EquipmentType.MachineGun ? "Anti Air" : type.ToString();
    }
}
