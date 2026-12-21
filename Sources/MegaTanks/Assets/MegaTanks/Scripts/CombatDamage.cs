using UnityEngine;

namespace MegaTanks
{
    // Shots retain a value snapshot of the firing weapon's stats.
    public readonly struct DamageAttack
    {
        public readonly float BaseDamage,DamageBonus,Accuracy,ArmorPenetration,CriticalChance,CriticalDamage;
        public readonly DamageType DamageType;
        public readonly bool TankWeapon;
        public readonly bool ForcedMiss;
        public readonly EnemyEntity Source;

        public DamageAttack(float baseDamage, WeaponCombatStats stats, EnemyEntity source = null)
        {
            TankWeapon = false;
            ForcedMiss = false;
            BaseDamage = baseDamage;
            DamageBonus = stats.damageBonus;
            Accuracy = stats.accuracy;
            ArmorPenetration = stats.armorPenetration;
            CriticalChance = stats.criticalChance;
            CriticalDamage = stats.criticalDamage;
            DamageType = stats.damageType;
            Source = source;
        }

        DamageAttack(DamageAttack source, float multiplier, bool noCritical = false, bool tankWeapon = false,
            float accuracy = 0, float criticalChance = 0, float penetration = 0, bool forcedMiss = false)
        {
            BaseDamage = source.BaseDamage * Mathf.Max(0, multiplier);
            DamageBonus = source.DamageBonus;
            Accuracy = source.Accuracy + accuracy;
            ArmorPenetration = penetration == 0 ? source.ArmorPenetration : Mathf.Clamp(source.ArmorPenetration + penetration, 0, 100);
            CriticalChance = noCritical ? 0 : source.CriticalChance + criticalChance;
            CriticalDamage = source.CriticalDamage;
            DamageType = source.DamageType;
            TankWeapon = source.TankWeapon || tankWeapon;
            ForcedMiss = source.ForcedMiss || forcedMiss;
            Source = source.Source;
        }

        public DamageAttack Scaled(float multiplier, bool noCritical = false) => new DamageAttack(this, multiplier, noCritical);
        public DamageAttack AsTankWeapon() => new DamageAttack(this, 1, tankWeapon: true);
        public DamageAttack AsMiss() => new DamageAttack(this, 1, forcedMiss: true);
        public DamageAttack WithBonuses(float accuracy = 0, float criticalChance = 0, float penetration = 0)
            => new DamageAttack(this, 1, accuracy: accuracy, criticalChance: criticalChance, penetration: penetration);
        public float WeaponDamage => Mathf.Max(0,BaseDamage)*Mathf.Max(0,1+DamageBonus/100);
    }
    public readonly struct DamageResult
    {
        public readonly bool Hit,Critical;
        public readonly float Damage;
        public readonly DamageType DamageType;
        public DamageResult(bool hit,bool critical,float damage,DamageType type)
        {
            Hit=hit;Critical=critical;
            // Apply to final results too, so armor, reductions and shields cannot turn a hit into zero HP damage.
            Damage=hit?Mathf.Max(1,damage):0;DamageType=type;
        }
    }
    public static class CombatDamage
    {
        static bool Roll(float chance,float value)
        {chance=Mathf.Clamp(chance,0,100);return chance>=100||(chance>0&&value<chance/100);}
        public static DamageResult Resolve(DamageAttack attack,UnitDefenseStats target,float areaMultiplier=1)
            => Calculate(attack,target,Random.value,Random.value,areaMultiplier);
        public static DamageResult Calculate(DamageAttack attack,UnitDefenseStats target,float hitRoll,float criticalRoll,float areaMultiplier=1)
        {
            // Evasion reduces accuracy once; a second evade roll would count it twice.
            if(attack.ForcedMiss||!Roll(attack.Accuracy-target.evasion,hitRoll))
                return new DamageResult(false,false,0,attack.DamageType);
            bool critical=Roll(attack.CriticalChance-target.criticalChanceReduction,criticalRoll);
            float criticalBonus=critical?Mathf.Max(0,attack.CriticalDamage-target.criticalDamageReduction)*target.criticalBonusMultiplier:0;
            float damage=attack.WeaponDamage*(1+criticalBonus/100)*Mathf.Max(0,areaMultiplier);
            float armor=Mathf.Max(0,target.armor)*(1-attack.ArmorPenetration/100);
            return new DamageResult(true,critical,Mathf.Max(0,damage-armor),attack.DamageType);
        }
    }
}
