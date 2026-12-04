using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks
{
    public sealed class PlayerUnlocks
    {
        public const string SaveKey = "MegaTanks.ItemUnlocks";
        [Serializable] sealed class SaveData { public List<string> items = new List<string>(); }
        readonly StageCompletionRewards rewards;
        readonly WeaponLoadout defaults;
        readonly FrontendCatalog catalog;
        readonly Func<TankDefinition> selectedTank;
        readonly HashSet<string> acquired = new HashSet<string>();

        public PlayerUnlocks(StageCompletionRewards rewards, WeaponLoadout defaults, FrontendCatalog catalog, Func<TankDefinition> selectedTank)
        {
            this.rewards = rewards;
            this.defaults = defaults;
            this.catalog = catalog;
            this.selectedTank = selectedTank;
            try
            {
                var saved = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey, "{}"));
                acquired.UnionWith(saved?.items ?? new List<string>());
            }
            catch (ArgumentException) { }
        }

        public int RequiredLevel(Object item)
        {
            var tank = selectedTank();
            if (item == defaults.cannon) return Mathf.Max(1, tank.mainGunUnlockLevel);
            if (item == defaults.machineGun) return Mathf.Max(1, tank.subGunUnlockLevel);
            if (item == defaults.mortar) return Mathf.Max(1, tank.specialWeaponUnlockLevel);
            return item is CrewDefinition member ? member.role switch
            {
                CrewRole.Gunner => Mathf.Max(1, tank.mainGunUnlockLevel),
                CrewRole.SubGunner => Mathf.Max(1, tank.subGunUnlockLevel),
                CrewRole.WeaponSpecialist => Mathf.Max(1, tank.specialWeaponUnlockLevel),
                CrewRole.Commando => 4,
                _ => 1
            } : 0;
        }

        public bool IsSlotOpen(EquipmentType type)
        {
            var tank = selectedTank();
            int level = Mathf.Max(tank.startingLevel, rewards.AccountProgress.Level);
            return type switch
            {
                EquipmentType.Cannon => tank.IsWeaponSlotOpen(CrewRole.Gunner, level),
                EquipmentType.MachineGun => tank.IsWeaponSlotOpen(CrewRole.SubGunner, level),
                EquipmentType.Mortar => tank.IsWeaponSlotOpen(CrewRole.WeaponSpecialist, level),
                _ => true
            };
        }

        public bool IsUnlocked(Object item)
        {
            if (item == null) return false;
            string acquiredKey = ItemKey(item);
            if (acquiredKey != null && acquired.Contains(acquiredKey)) return true;
            int required = RequiredLevel(item);
            if (required > 0) return Mathf.Max(selectedTank().startingLevel, rewards.AccountProgress.Level) >= required;
            if (item == catalog.tanks?.FirstOrDefault(tank => tank != null)) return true;
            string key = ItemKey(item);
            return key != null && acquired.Contains(key);
        }

        // Rewards and other acquisition systems grant optional items independently of levels.
        public bool TryUnlock(Object item)
        {
            if (item == null || RequiredLevel(item) > 0 || !InCatalog(item)) return false;
            string key = ItemKey(item);
            if (key == null) return false;
            if (!acquired.Add(key)) return true;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData { items = acquired.OrderBy(id => id).ToList() }));
            PlayerPrefs.Save();
            return true;
        }

        bool InCatalog(Object item) => item is TankDefinition tank
            ? catalog.tanks != null && catalog.tanks.Contains(tank)
            : item is CrewDefinition member ? catalog.crew?.members != null && catalog.crew.members.Contains(member)
            : item is EquipmentDefinition equipment && catalog.inventory != null && catalog.inventory.Contains(equipment);

        static string ItemKey(Object item)
        {
            string id;
            string category;
            switch (item)
            {
                case WeaponDefinition weapon: id = weapon.id; category = "weapon"; break;
                case ArmorDefinition armor: id = armor.id; category = "armor"; break;
                case AccessoryDefinition accessory: id = accessory.id; category = "accessory"; break;
                case TankDefinition tank: id = tank.id; category = "tank"; break;
                case CrewDefinition crew: id = crew.id; category = "crew"; break;
                default: return null;
            }
            return string.IsNullOrWhiteSpace(id) ? null : category + ":" + id;
        }

        internal string SnapshotWithUnlocks(IEnumerable<Object> units)
        {
            var result = new HashSet<string>(acquired);
            foreach (var unit in units)
            {
                if (!InCatalog(unit) || ItemKey(unit) == null) throw new ArgumentException("Unknown unlock unit.");
                result.Add(ItemKey(unit));
            }
            return JsonUtility.ToJson(new SaveData { items = result.OrderBy(id => id).ToList() });
        }
        internal void ReloadAfterGacha()
        {
            acquired.Clear();
            acquired.UnionWith(JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)).items);
        }
        public string Requirement(Object item)
        {
            int level = RequiredLevel(item);
            return level > 0 ? "LOCKED • ACCOUNT LEVEL " + level : "LOCKED • NOT ACQUIRED";
        }

        public string SlotRequirement(EquipmentType type)
        {
            var item = type == EquipmentType.Cannon ? (Object)defaults.cannon
                : type == EquipmentType.MachineGun ? defaults.machineGun : defaults.mortar;
            return "SLOT LOCKED • ACCOUNT LEVEL " + RequiredLevel(item);
        }
    }
}
