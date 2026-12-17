using System;
using UnityEngine;
namespace MegaTanks
{
    // Fixed station identifiers; do not reorder saved roles.
    public enum CrewRole { Gunner, Driver, SubGunner, WeaponSpecialist, Commando }
    public enum CrewSkillFamily { Legacy, Flint, Tess, Bram, Wrench, Moss, Sable, Jun, Kestrel, Rivet, Fern }
    [Serializable]
    public sealed class CrewStat
    {
        [Min(0)] public float value;
        [Min(0), Tooltip("Amount added for each level after level 1.")] public float gain;
        public float AtLevel(int level,int stars=0) => ProgressionRules.Scale(value,gain,level,stars);
    }
    [Serializable]
    public sealed class CrewStats
    {
        public CrewStat accuracy=new CrewStat(), damageBonus=new CrewStat(), reloadSpeed=new CrewStat();
        public CrewStat criticalChance=new CrewStat(), criticalDamage=new CrewStat();
        public CrewStat hp=new CrewStat(), evasion=new CrewStat(), speed=new CrewStat();
        public CrewStat damage=new CrewStat(), armor=new CrewStat(), armorPenetration=new CrewStat();
        public CrewStat criticalChanceReduction=new CrewStat(), criticalDamageReduction=new CrewStat();
        public CrewStat weaponRange=new CrewStat(), baseReloadTime=new CrewStat(), projectileSpeed=new CrewStat();
        public CrewStat activationRange=new CrewStat();
        [Tooltip("Player commando HP restored each second aboard the tank.")]
        public CrewStat healthRegeneration=new CrewStat();
    }
    [CreateAssetMenu(menuName="MegaTanks/Crew/Crew Member")]
    public sealed class CrewDefinition : ScriptableObject
    {
        public string id;
        [HideInInspector] public float baseDamage; // Legacy serialization only; no longer contributes to combat.
        public string displayName;
        public UnitRarity rarity = UnitRarity.Rare;
        public CrewRole role;
        public CrewSkillFamily skillFamily;
        [Header("Automatic ability")]
        public string abilityName;
        public Sprite abilityIcon;
        [Min(1)] public float abilityCooldown = 12;
        [TextArea] public string abilityDescription;
        public Sprite supplyDropArt;
        public bool UsesLegacySkills => skillFamily == CrewSkillFamily.Legacy;
        [Tooltip("Unlock this member in the crew inventory by rescuing them and clearing the stage.")]
        public bool requiresRescue;
        [HideInInspector] public string specialty;
        [TextArea] public string description;
        public Sprite portrait;
        [Tooltip("Artwork for this crew member's rank 5 / 10 / 15 skills.")]
        public Sprite[] skillIcons = new Sprite[3];
        [Tooltip("Transparent full-body sprite used at the tank station in the equip screen and battle.")]
        public Sprite equippedSprite;
        public CommandoArtwork commandoPrefab;
        [Tooltip("Optional material using the same atlas layout as the combat prefab.")]
        public Material combatMaterial;
        public Color combatTint = Color.white;
        public CrewStats stats=new CrewStats();
        public string RoleName=>RoleLabel(role);
        public static string RoleLabel(CrewRole role)=>role==CrewRole.SubGunner?"Sub gunner":role==CrewRole.WeaponSpecialist?"Weapon specialist":role.ToString();
        public static string AssociatedSlot(CrewRole role)=>role==CrewRole.Gunner?"Main Gun":role==CrewRole.SubGunner?"Anti Air":role==CrewRole.WeaponSpecialist?"Special weapon (mortar)":role==CrewRole.Driver?"Main hull":"Independent unit / integrated weapon";
        public void ApplyWeapon(WeaponCombatStats weapon,int level,int stars=0)
        {
            if(role==CrewRole.Driver||role==CrewRole.Commando)return;
            weapon.accuracy+=stats.accuracy.AtLevel(level,stars);weapon.damageBonus+=stats.damageBonus.AtLevel(level,stars);
            weapon.reloadSpeed+=stats.reloadSpeed.AtLevel(level,stars);weapon.criticalChance+=stats.criticalChance.AtLevel(level,stars);
            weapon.criticalDamage+=stats.criticalDamage.AtLevel(level,stars);
            if(UsesLegacySkills&&role==CrewRole.SubGunner&&stars>=5&&weapon is GunStats gun)gun.range*=1.15f;
            if(UsesLegacySkills&&role==CrewRole.WeaponSpecialist&&stars>=10)weapon.armorPenetration+=10;
            float rangeMultiplier = skillFamily == CrewSkillFamily.Sable && stars >= 5 ? 1.10f
                : skillFamily == CrewSkillFamily.Rivet && stars >= 5 ? 1.12f : 1f;
            if(weapon is GunStats ranged)ranged.range*=rangeMultiplier;
            else if(weapon is MortarStats mortar)mortar.range*=rangeMultiplier;
        }
        public void ApplyHull(TankStats hull,int level,int stars=0)
        {
            if(role!=CrewRole.Driver)return;
            hull.maxHull+=stats.hp.AtLevel(level,stars);hull.evasion+=stats.evasion.AtLevel(level,stars);hull.advanceSpeed+=stats.speed.AtLevel(level,stars);
        }
        public TankStats CommandoHull(int level,int stars=0)=>new TankStats {
            maxHull=stats.hp.AtLevel(level,stars)*(UsesLegacySkills&&role==CrewRole.Commando&&stars>=5?1.15f:1),advanceSpeed=stats.speed.AtLevel(level,stars),evasion=stats.evasion.AtLevel(level,stars),
            armor=stats.armor.AtLevel(level,stars),criticalChanceReduction=stats.criticalChanceReduction.AtLevel(level,stars),criticalDamageReduction=stats.criticalDamageReduction.AtLevel(level,stars)
        };
        public GunStats CommandoWeapon(int level,int stars=0)=>new GunStats {
            damage=stats.damage.AtLevel(level,stars),damageBonus=stats.damageBonus.AtLevel(level,stars),accuracy=stats.accuracy.AtLevel(level,stars),
            reloadSpeed=stats.reloadSpeed.AtLevel(level,stars),criticalChance=stats.criticalChance.AtLevel(level,stars),criticalDamage=stats.criticalDamage.AtLevel(level,stars),
            armorPenetration=stats.armorPenetration.AtLevel(level,stars),range=stats.weaponRange.AtLevel(level,stars),reloadTime=stats.baseReloadTime.AtLevel(level)*(UsesLegacySkills&&role==CrewRole.Commando&&stars>=10?.85f:1),
            projectileSpeed=stats.projectileSpeed.AtLevel(level,stars),gravity=0,salvoSize=1,reserveCapacity=0
        };
        void OnValidate() { if (string.IsNullOrWhiteSpace(id)) id = System.Guid.NewGuid().ToString("N"); }
    }
}
