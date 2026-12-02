using UnityEngine;
namespace MegaTanks
{
    public enum ArmorSkillFamily { None, Basic, Light, Heavy }
    public static class RankSkills
    {
        static readonly string[][] ArmorDescriptions = {
            new[]{"Increase maximum HP by 10%.","After taking damage, take 15% less damage for 3 seconds.","Once per battle, gain a 15% HP shield for 5 seconds when HP falls to 30%."},
            new[]{"Increase movement speed by 10%.","Increase evasion by 5%.","After dodging, your next weapon salvo within 3 seconds deals 25% more damage. Can trigger every 6 seconds."},
            new[]{"Increase armor by 20%.","Take 30% less bonus damage from critical hits.","When hit, release a shockwave dealing 40% of HP lost to nearby ground enemies, up to 5% of your maximum HP. Can trigger every 8 seconds."}
        };
        static readonly string[][] AccessoryDescriptions = {
            new[]{"Reduce weapon reload times by 10%.","15% chance to fire a round without using ammo.","Every 5th salvo reloads 50% faster afterward."},
            new[]{"Gain 5% critical chance and +50% critical damage.","Hits mark enemies for 3 seconds, making them take 10% more weapon damage.","Hit the same enemy 3 times within 3 seconds to lock on. Your next direct hit deals 50% more damage. Each enemy can be locked every 5 seconds."},
            new[]{"Increase evasion by 5%.","After 4 seconds without HP damage, take 15% less damage from the next hit.","When hit, release smoke granting 15% extra evasion for 3 seconds. Can trigger every 12 seconds."},
            new[]{"Repair an extra 2% of maximum HP between rounds.","After 5 seconds without HP damage, repair 1% of maximum HP each second.","Once per battle, repair drones restore 15% of maximum HP over 5 seconds when HP falls to 25%."},
            new[]{"Increase Medikit's crew regeneration bonus by 10%.","Crew below 50% HP heal an extra 2% of their maximum HP each second while inside the tank.","Every 10 seconds in combat, a medical pulse heals all crew inside the tank for 10% of their maximum HP."}
        };
        static readonly string[][] CrewDescriptions = {
            new[]{"Main weapon deals 10% more damage.","Land 3 main-weapon salvos on one enemy to deal 30% more main-weapon damage to it. Switching targets or 4 seconds without a hit ends the bonus.","Every 4th main-weapon salvo creates a shockwave, dealing 40% damage to nearby enemies."},
            new[]{"Increase tank movement speed by 10%.","After taking damage, gain 10% evasion for 3 seconds. Can trigger every 8 seconds.","After stopping for 1 second, deploy cover that reduces damage by 20% for 3 seconds. Moving ends the cover. Can trigger every 10 seconds."},
            new[]{"Increase sub-weapon range by 15%.","Consecutive sub-weapon hits gain 5% damage per hit, up to 25%. Switching targets or 3 seconds without a hit resets the bonus.","Every 8th sub-weapon bullet fires free side rounds at up to 2 other enemies for 50% damage each."},
            new[]{"Reduce special-weapon reload time by 10%.","Increase special-weapon armor penetration by 10%.","Every 3rd special-weapon salvo launches a free echo round for 50% damage."},
            new[]{"Increase Olive's maximum HP by 15%.","Reduce the delay between Olive's attacks by 15%.","Every 4th attack creates an impact burst, hitting up to 2 nearby ground enemies for 50% damage."}
        };
        public static bool Has(Object item) => item is WeaponDefinition w ? w.skillFamily!=WeaponSkillFamily.None : item is ArmorDefinition a ? a.skillFamily!=ArmorSkillFamily.None : item is AccessoryDefinition || item is CrewDefinition;
        public static string Description(Object item,int index)
        {
            if(index<0||index>2)return "";
            if(item is WeaponDefinition w)return WeaponSkills.Description(w.skillFamily,index);
            if(item is ArmorDefinition a && a.skillFamily!=ArmorSkillFamily.None)return ArmorDescriptions[(int)a.skillFamily-1][index];
            if(item is AccessoryDefinition accessory)return AccessoryDescriptions[(int)accessory.bonusType][index];
            if(item is CrewDefinition crew)return CrewDescriptions[crew.role==CrewRole.Gunner?0:crew.role==CrewRole.Driver?1:crew.role==CrewRole.SubGunner?2:crew.role==CrewRole.WeaponSpecialist?3:4][index];
            return "";
        }
    }
}

