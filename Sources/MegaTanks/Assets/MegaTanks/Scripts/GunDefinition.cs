using System;
using UnityEngine;

namespace MegaTanks
{
    public enum GunFireMode { Ballistic, TwinAutocannon, Tesla, QuadAA, Flak88, IncendiaryRocket, Thunderstorm }
    [Serializable]
    public sealed class GunStats : WeaponCombatStats
    {
        public EnemyKind preferredTarget = EnemyKind.Flyer;
        [Min(1), InspectorName("Base Damage")] public float damage = 6;
        [Min(1)] public float range = 35;
        [Min(1)] public int salvoSize = 3;
        [Min(.01f)] public float shotDelay = .1f;
        [Min(.02f),InspectorName("Base Reload Time"),Tooltip("Base duration before Reload Speed is applied. Reload starts after the final salvo shot.")] public float reloadTime = 1.25f;
        public float EffectiveReloadTime=>CalculateReloadTime(reloadTime,reloadSpeed);
        [Min(1)] public float projectileSpeed = 18;
        [Min(0)] public float gravity = .35f;
        [Min(0), InspectorName("Max Ammo")] public int reserveCapacity = 150;
        public bool heavyProjectile;
        [Header("Main weapon behavior")]
        public GunFireMode fireMode;
        [Header("Special weapon zone")]
        [Min(.1f)] public float zoneRadius = 2.5f;
        [Min(.1f)] public float zonePulseInterval = .75f;
        [Min(1)] public int zonePulseCount = 4;
        [Header("Flak 88")]
        [Min(0)] public float flakProximityRadius = .75f;
        [Min(0)] public float flakFullDamageRadius = 2.5f;
        [Min(0)] public float flakHalfDamageRadius = 4;
        [Range(0, 100), Tooltip("Additional armor penetration applied only to ground direct hits.")] public float flakGroundPenetration = 70;
        [Min(0)] public float flakAirDamageMultiplier = 1;
        [Min(0), Tooltip("Additional Tesla targets after the primary hit.")] public int chainTargets = 3;
        [Min(0)] public float chainRange = 3;
        [Range(0, 1)] public float chainDamageMultiplier = .65f;
        [Min(2)] public int overloadHits = 4;
        [Min(0), Tooltip("Additional same-target damage as a multiple of a normal strike.")] public float overloadDamageMultiplier = 1.5f;
        [Header("Missile guidance")]
        public bool homingMissile;
        public bool RequiresPreferredTarget => homingMissile && fireMode != GunFireMode.Thunderstorm;
        [Min(0), Tooltip("Maximum steering in degrees per second, including after retargeting.")]
        public float missileTurnRate = 240;
        [Min(.1f)] public float missileLifetime = 5;
        public Sprite projectileSprite;
        [Min(.01f)] public float projectileWidth = .65f;
        public GunStats Copy() => (GunStats)MemberwiseClone();
    }
    [CreateAssetMenu(menuName = "MegaTanks/Weapons/Gun Definition")]
    public sealed class GunDefinition : WeaponDefinition
    {
        public GunStats stats = new GunStats();
        [Tooltip("Optional replacement artwork for this weapon's tank mount.")]
        public GunArtwork artworkPrefab;
        public override EquipmentType Type => stats.homingMissile ? EquipmentType.Mortar
            : stats.fireMode == GunFireMode.QuadAA || stats.fireMode == GunFireMode.Flak88 ? EquipmentType.MachineGun
            : stats.heavyProjectile ? EquipmentType.Cannon : EquipmentType.MachineGun;
    }
}
