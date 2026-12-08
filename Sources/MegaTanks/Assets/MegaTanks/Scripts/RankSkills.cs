using UnityEngine;
namespace MegaTanks
{
    public enum ArmorSkillFamily { None, Basic, Light, Heavy, TrackGuard, FieldService, Compartmented, Counterfire }
    public static class RankSkills
    {
        static readonly string[][] ArmorDescriptions = {
            new[]{"Increase maximum HP by 10%.","After taking damage, take 15% less damage for 3 seconds.","Once per battle, gain a 15% HP shield for 5 seconds when HP falls to 30%."},
            new[]{"Increase movement speed by 10%.","Increase evasion by 5%.","After dodging, your next weapon salvo within 3 seconds deals 25% more damage. Can trigger every 6 seconds."},
            new[]{"Increase armor by 20%.","Take 30% less bonus damage from critical hits.","When hit, release a shockwave dealing 40% of HP lost to nearby ground enemies, up to 5% of your maximum HP. Can trigger every 8 seconds."},
            new[]{"Gain 10% movement speed while advancing in combat.","Taking hull damage while advancing grants 5% evasion for 3 seconds. 12-second cooldown.","After advancing for 2 seconds, the next reload started within 4 seconds takes 20% less time. One charge shared across weapons. 12-second cooldown."},
            new[]{"Restore 25 hull HP after each completed combat round.","Restore 15 extra hull HP if the tank ends the round below 50% HP.","The first time a surviving hit drops the tank below 25% hull HP, restore 45 HP over 5 seconds. Once per battle."},
            new[]{"The first time a surviving hit drops the tank below 60% hull HP, restore 40 HP over 4 seconds.","The first time a surviving hit drops the tank below 35% hull HP, each weapon's next reload takes 25% less time.","The first time a surviving hit drops the tank below 20% hull HP, restore 60 HP over 6 seconds. Queues after the 60% repair if still active."},
            new[]{"Taking hull damage cuts the main gun's remaining reload time by 20%. 10-second cooldown.","The same trigger cuts the sub-weapon's remaining reload time by 20%.","If the triggering hit costs at least 8% of maximum hull HP, the next normal main-gun salvo within 5 seconds deals 30% more damage."}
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
        static readonly string[][] AdvancedAccessoryDescriptions =
        {
            new[]{"Each weapon's first reload of the round takes 20% less time.","Weapons ending a combat round below 25% ammo restore an extra 5% of their maximum reserve.","Once per battle per weapon, running out of ammo immediately restores 10% of its maximum reserve."},
            new[]{"Automatically intercept a rocket or mortar round headed for the tank every 14 seconds. Starts ready.","Can also intercept cannon shells. Recharges in 10 seconds.","Start battle with two intercept charges. Restore one charge every 10 seconds, up to two."},
            new[]{"Every 12 seconds, spot up to three enemies in weapon range for 6 seconds. Prioritizes enemies the tank hasn't hit.","The first normal direct hit against each spotted enemy deals 25% more damage and consumes its spot.","When a tank weapon destroys a drone-tagged enemy within 6 seconds of tagging, spot another nearby enemy for 6 seconds. Up to two transfers per scan."}
        };
        static readonly string[][] AdvancedCrewDescriptions =
        {
            new[]{"A normal main-gun kill cuts its remaining reload by 20%. 8-second cooldown.","The first normal salvo at a different enemy within 5 seconds of that kill gains 10% accuracy.","That follow-up salvo also deals 25% more damage."},
            new[]{"After 2 seconds stationary in combat, gain 8% weapon accuracy until the tank moves.","While settled, main and sub weapons reload in 10% less time.","The first normal main-gun salvo after settling gains 15% critical chance. 12-second cooldown."},
            new[]{"Normal sub-weapon hits deal 12% more damage to regular ground enemies.","Every sixth normal sub-weapon hit on a regular ground enemy slows it by 25% for 2 seconds.","The slowing hit also slows up to two regular ground enemies within 2 units."},
            new[]{"Once per round, refund one spent special round that damages zero enemies.","Below 30% special ammo, gain 10% special-weapon accuracy.","The first normal special salvo fired below 30% ammo each round deals 25% more damage."},
            new[]{"Deal 15% more integrated-weapon damage to enemies within 3 units of the tank.","Move 20% faster when returning to the tank.","After a nearby enemy damages the hull, your next hit against it within 4 seconds deals 40% more damage. 10-second cooldown."},
            new[]{"Increase main-weapon range by 10%.","Normal main-weapon hits in the outer third of its range gain 15% armor penetration.","Your first qualifying hit on a target deals 35% more damage. 8-second shared cooldown."},
            new[]{"Move 15% faster while advancing in combat.","Gain 10% tank weapon accuracy while advancing.","After advancing for 2 seconds, each weapon's next normal salvo within 5 seconds deals 20% more damage. 12-second cooldown."},
            new[]{"Increase sub-weapon range against flying enemies by 15%.","Normal sub-weapon hits deal 20% more damage to flying enemies.","The fifth normal direct sub-weapon hit on each flyer deals 75% more damage."},
            new[]{"Increase mortar and missile range by 12%.","The first enemy damaged by each normal special salvo takes 20% more damage if it has armor.","A normal special salvo that destroys an armored enemy cuts remaining special reload by 35%. 10-second cooldown."},
            new[]{"The first integrated-weapon hit against each enemy deals 35% more damage.","A kill while deployed restores 60 of Fern's HP. 8-second cooldown.","A kill makes the next three attack intervals 25% shorter. Once per deployment. Rearms after 20 continuous seconds aboard."}
        };
        public static bool Has(Object item) => item is WeaponDefinition w ? w.skillFamily!=WeaponSkillFamily.None : item is ArmorDefinition a ? a.skillFamily!=ArmorSkillFamily.None : item is AccessoryDefinition || item is CrewDefinition;
        public static string Description(Object item,int index)
        {
            if(index<0||index>2)return "";
            if(item is WeaponDefinition w)return WeaponSkills.Description(w.skillFamily,index);
            if(item is ArmorDefinition a && a.skillFamily!=ArmorSkillFamily.None)return ArmorDescriptions[(int)a.skillFamily-1][index];
            if(item is AccessoryDefinition accessory)
            {
                if(accessory.skillFamily!=AccessorySkillFamily.Legacy)
                    return AdvancedAccessoryDescriptions[(int)accessory.skillFamily-1][index];
                int bonus=(int)accessory.bonusType;
                return bonus<AccessoryDescriptions.Length?AccessoryDescriptions[bonus][index]:"";
            }
            if(item is CrewDefinition crew)return crew.UsesLegacySkills?CrewDescriptions[(int)crew.role][index]:AdvancedCrewDescriptions[(int)crew.skillFamily-1][index];
            return "";
        }
    }
}

