using UnityEngine;

namespace MegaTanks
{
    public enum WeaponSkillFamily { None, Cannon, MachineGun, Mortar, Gatling, AntiTankMissile, AntiAirMissile, TwinAutocannon, Tesla, QuadAA, Flak88 }

    // Snapshot of MegaTankData / WeaponsSkills, 2026-12-01. Rank is the saved star rank.
    public static class WeaponSkills
    {
        public static int UnlockRank(int index) => (index + 1) * 5;
        public static int Tier(int rank) => Mathf.Clamp(rank / 5, 0, 3);
        public static bool Unlocked(int rank, int index) => index >= 0 && index < 3 && rank >= UnlockRank(index);
        public static void Apply(WeaponDefinition weapon, WeaponCombatStats stats, int rank)
        {
            int tier = Tier(rank);
            if (tier == 0) return;
            var gun = stats as GunStats;
            switch (weapon.skillFamily)
            {
                case WeaponSkillFamily.QuadAA:
                    stats.accuracy += 20;
                    if (tier >= 2) stats.reloadSpeed += 20;
                    if (tier >= 3 && gun != null) gun.salvoSize += 4;
                    break;
                case WeaponSkillFamily.Flak88:
                    if (gun != null)
                    {
                        gun.flakGroundPenetration = Mathf.Min(100, gun.flakGroundPenetration + 15);
                        if (tier >= 2) { gun.flakFullDamageRadius *= 1.25f; gun.flakHalfDamageRadius *= 1.25f; }
                        if (tier >= 3) gun.flakAirDamageMultiplier *= 1.25f;
                    }
                    break;
                case WeaponSkillFamily.TwinAutocannon:
                    stats.armorPenetration += 10;
                    if (tier >= 2) stats.criticalChance += 15;
                    if (tier >= 3 && gun != null) gun.salvoSize += 2;
                    break;
                case WeaponSkillFamily.Tesla:
                    if (gun != null)
                    {
                        gun.chainTargets++;
                        if (tier >= 2) gun.chainRange *= 1.25f;
                        if (tier >= 3) gun.overloadHits = Mathf.Max(2, gun.overloadHits - 1);
                    }
                    break;
                case WeaponSkillFamily.Cannon:
                    stats.armorPenetration += 10;
                    if (tier >= 2) { stats.criticalChance += 25; stats.criticalDamage += 100; }
                    break;
                case WeaponSkillFamily.MachineGun: stats.accuracy += 20; break;
                case WeaponSkillFamily.Gatling:
                    if (gun != null) { gun.salvoSize++; if (tier >= 2) gun.shotDelay *= .75f; }
                    break;
                case WeaponSkillFamily.AntiTankMissile:
                    stats.armorPenetration += 10;
                    if (tier >= 2) stats.damageBonus = (100 + stats.damageBonus) * 1.25f - 100;
                    break;
                case WeaponSkillFamily.AntiAirMissile:
                    if (gun != null) { gun.projectileSpeed *= 1.25f; gun.missileTurnRate *= 1.25f; if (tier >= 2) gun.salvoSize++; }
                    break;
                case WeaponSkillFamily.Mortar:
                    var mortar = stats as MortarStats;
                    if (mortar != null) { mortar.deviation *= .75f; if (tier >= 3) { mortar.fullDamageRadius *= 1.25f; mortar.halfDamageRadius *= 1.25f; } }
                    break;
            }
        }
        public static string Description(WeaponSkillFamily family, int index)
        {
            string[] descriptions;
            switch (family)
            {
                case WeaponSkillFamily.QuadAA: descriptions = new[]{"Increase accuracy by 20 percentage points.", "Increase reload speed by 20 percentage points.", "Fire 4 additional rounds per burst. Each round consumes ammo."}; break;
                case WeaponSkillFamily.Flak88: descriptions = new[]{"Increase ground-hit armor penetration by 15 percentage points, capped at 100% with other bonuses.", "Increase full and half airburst damage radii by 25%.", "Increase damage against all airborne blast targets by 25%. Ground damage is unchanged."}; break;
                case WeaponSkillFamily.TwinAutocannon: descriptions = new[]{"Increase armor penetration by 10 percentage points.", "+15 percentage points critical chance.", "Fire 2 additional alternating shells per salvo. Each shell consumes ammo."}; break;
                case WeaponSkillFamily.Tesla: descriptions = new[]{"Lightning can chain to 1 additional enemy.", "Increase lightning jump range by 25%.", "Overload requires 1 fewer consecutive primary hit, with a minimum of 2."}; break;
                case WeaponSkillFamily.Cannon: descriptions = new[]{"Increase armor penetration by 10%.", "+25% critical chance and +100% critical damage.", "25% chance to fire another shot immediately without using ammo."}; break;
                case WeaponSkillFamily.MachineGun: descriptions = new[]{"Increase accuracy by 20%.", "Every 5th bullet is a bright tracer dealing 200% damage. Count persists across salvos and reloads; resets each battle.", "Tracer rounds pierce one extra enemy for 50% normal bullet damage. No further piercing."}; break;
                case WeaponSkillFamily.Mortar: descriptions = new[]{"Reduce minimum and maximum scatter by 25%.", "Explosions trigger one aftershock after 0.4s for 25% damage, using the same damage zones.", "Increase full and half damage radii by 25%."}; break;
                case WeaponSkillFamily.Gatling: descriptions = new[]{"Fire 1 extra bullet per salvo, consuming 1 ammo.", "Reduce delay between salvo bullets by 25%. Reload time is unchanged.", "Every 4th salvo fires twice its current bullet count. Bonus bullets cost no ammo. Resets each battle."}; break;
                case WeaponSkillFamily.AntiTankMissile: descriptions = new[]{"Increase armor penetration by 10 percentage points.", "Missiles deal 25% more damage.", "Each impact triggers one secondary detonation after 0.15s for 30% pre-armor missile damage on the same target."}; break;
                case WeaponSkillFamily.AntiAirMissile: descriptions = new[]{"Missiles fly and turn 25% faster. Lifetime is unchanged.", "Launch 1 extra homing missile per salvo, consuming 1 ammo. Airborne targets only.", "Impacts hit up to 2 other nearby flying enemies within 2 units for 30% missile damage, nearest first."}; break;
                default: return "No weapon skill configured.";
            }
            return index >= 0 && index < descriptions.Length ? descriptions[index] : "";
        }
    }
}
