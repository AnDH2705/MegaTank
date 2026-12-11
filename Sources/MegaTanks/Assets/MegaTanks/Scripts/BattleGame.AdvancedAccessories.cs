using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MegaTanks
{
    public enum IncomingProjectile { Other, Cannon, Rocket, Mortar }

    public sealed partial class BattleGame
    {
        readonly HashSet<CrewRole> firstReloadUsed = new HashSet<CrewRole>();
        readonly HashSet<CrewRole> emergencyResupplyUsed = new HashSet<CrewRole>();
        readonly HashSet<EnemyEntity> tankHitTargets = new HashSet<EnemyEntity>();
        readonly Dictionary<EnemyEntity, ReconTag> reconTags = new Dictionary<EnemyEntity, ReconTag>();
        int protectionCharges;
        float nextProtectionCharge, reconTime;
        const string ReconSpotCue = "Recon spot";
        static readonly Color ReconColor = new Color(.45f, .9f, 1f);

        sealed class ReconScan
        {
            public readonly HashSet<EnemyEntity> tagged = new HashSet<EnemyEntity>();
            public int transfers;
        }

        sealed class ReconTag
        {
            public ReconScan scan;
            public float expires;
            public bool spent;
        }

        AccessoryDefinition EquippedAccessory(AccessorySkillFamily family)
        {
            if (Equipment == null) return null;
            for (int i = 0; i < Equipment.AccessorySlotCount; i++)
            {
                var item = Equipment.Accessories[i];
                if (item != null && item.skillFamily == family) return item;
            }
            return null;
        }

        int AdvancedAccessoryTier(AccessorySkillFamily family)
        {
            var item = EquippedAccessory(family);
            return item != null && Progression != null ? WeaponSkills.Tier(Progression.Get(item).Stars) : 0;
        }

        void ResetAdvancedAccessories()
        {
            firstReloadUsed.Clear();
            emergencyResupplyUsed.Clear();
            tankHitTargets.Clear();
            reconTags.Clear();
            reconTime = nextProtectionCharge = 0;
            protectionCharges = AdvancedAccessoryTier(AccessorySkillFamily.ActiveProtection) >= 3 ? 2 : 1;
        }

        float FirstRoundReload(CrewRole role, float duration)
            => AdvancedAccessoryTier(AccessorySkillFamily.FieldResupply) >= 1 && firstReloadUsed.Add(role)
                ? duration * .8f : duration;

        // Called after a real ammo expenditure, including a shot that empties a partly fired salvo.
        internal bool TryEmergencyResupply(CrewRole role)
            => AdvancedAccessoryTier(AccessorySkillFamily.FieldResupply) >= 3 && emergencyResupplyUsed.Add(role);

        void ResupplyAfterCompletedRound()
        {
            float fraction = Equipment.AccessoryBonus(AccessoryBonusType.AmmoResupply, Progression) * .01f;
            if (fraction <= 0) return;
            bool lowAmmoBonus = AdvancedAccessoryTier(AccessorySkillFamily.FieldResupply) >= 2;
            float Refill(int ammo, int capacity)
                => fraction + (lowAmmoBonus && ammo < capacity * .25f ? .05f : 0f);

            MachineGun.Resupply(Refill(MachineGun.Ammo, MachineGun.ReserveCapacity));
            MainGun.Resupply(Refill(MainGun.Ammo, MainGun.ReserveCapacity));
            Mortar.Resupply(Refill(Mortar.Ammo, Mortar.ReserveCapacity));
        }

        internal bool TryInterceptProjectile(IncomingProjectile projectile, Vector2 impact)
        {
            if (!Running || projectile == IncomingProjectile.Other) return false;
            int tier = AdvancedAccessoryTier(AccessorySkillFamily.ActiveProtection);
            if (tier < 1 || (projectile == IncomingProjectile.Cannon && tier < 2)) return false;

            int capacity = tier >= 3 ? 2 : 1;
            float interval = tier >= 2 ? 10f : 14f;
            while (protectionCharges < capacity && skillClock >= nextProtectionCharge)
            {
                protectionCharges++;
                nextProtectionCharge += interval;
            }
            if (protectionCharges <= 0) return false;
            if (protectionCharges == capacity) nextProtectionCharge = skillClock + interval;
            protectionCharges--;
            RankSkillCue.Show("Active protection intercept", impact, new Color(1f, .65f, .2f), .85f, .4f);
            Flash(impact, new Color(1f, .82f, .45f), .75f);
            return true;
        }

        bool InReconRange(EnemyEntity enemy)
        {
            Vector2 position = enemy.transform.position;
            bool InRange(Vector2 origin, float range) => (position - origin).sqrMagnitude <= range * range;
            float subRange = MachineGun.MaxRange * (enemy.Kind == EnemyKind.Flyer ? FlyerRangeMultiplier(CrewRole.SubGunner) : 1f);
            if (InRange(MachineGun.transform.position, subRange)
                || InRange(MainGun.transform.position, MainGun.MaxRange)) return true;
            if (Mortar.IsMissile)
                return (!Mortar.MissileDefinition.stats.RequiresPreferredTarget || enemy.Kind == Mortar.MissileDefinition.stats.preferredTarget)
                    && InRange(Mortar.MissileLauncher.transform.position, Mortar.Stats.range);
            return Mathf.Abs(position.y - GroundHeight) <= Mortar.Stats.fullDamageRadius
                && InRange(Artwork.Mortar.Muzzle.position, Mortar.Stats.range);
        }

        IEnumerable<EnemyEntity> ReconCandidates()
            => enemies.Where(enemy => enemy != null && enemy.Alive && enemy.gameObject.activeInHierarchy && InReconRange(enemy));

        void MarkReconTarget(EnemyEntity enemy, ReconScan scan)
        {
            scan.tagged.Add(enemy);
            reconTags[enemy] = new ReconTag { scan = scan, expires = skillClock + 6f };
            RankSkillCue.Cancel(ReconSpotCue, enemy.transform);
            RankSkillCue.Show(ReconSpotCue, enemy.transform.position, ReconColor, .75f, 6f, enemy.transform);
        }

        void TickReconDrone(float delta)
        {
            var drone = EquippedAccessory(AccessorySkillFamily.ReconDrone);
            if (drone == null || WeaponSkills.Tier(Progression.Get(drone).Stars) < 1) return;
            reconTime += delta;
            if (reconTime < 12f) return;
            reconTime %= 12f;

            Vector2 origin = TankAimPoint;
            var scan = new ReconScan();
            foreach (var enemy in ReconCandidates().OrderBy(enemy => tankHitTargets.Contains(enemy))
                .ThenBy(enemy => ((Vector2)enemy.transform.position - origin).sqrMagnitude).Take(3))
                MarkReconTarget(enemy, scan);

            if (scan.tagged.Count > 0)
                RankSkillCue.Show("Recon Drone", origin + Vector2.up * 2f, ReconColor, .55f, 1.6f, Artwork.transform, drone.icon);
        }

        bool HasReconDamageBonus(EnemyEntity target)
            => reconTags.TryGetValue(target, out var tag) && !tag.spent && skillClock < tag.expires
                && AdvancedAccessoryTier(AccessorySkillFamily.ReconDrone) >= 2;

        void ConsumeReconSpot(EnemyEntity target)
        {
            if (!HasReconDamageBonus(target)) return;
            reconTags[target].spent = true;
            RankSkillCue.Cancel(ReconSpotCue, target.transform);
        }

        internal void RecordReconTankHit(EnemyEntity target, bool lethal)
        {
            int tier = AdvancedAccessoryTier(AccessorySkillFamily.ReconDrone);
            if (tier < 1) return;
            tankHitTargets.Add(target);
            if (!lethal || !reconTags.TryGetValue(target, out var tag)) return;
            reconTags.Remove(target);
            RankSkillCue.Cancel(ReconSpotCue, target.transform);
            if (tier < 3 || skillClock >= tag.expires || tag.scan.transfers >= 2) return;

            Vector2 origin = target.transform.position;
            var next = ReconCandidates().Where(enemy => enemy != target && !tag.scan.tagged.Contains(enemy)
                && (!reconTags.TryGetValue(enemy, out var existing) || skillClock >= existing.expires))
                .OrderBy(enemy => ((Vector2)enemy.transform.position - origin).sqrMagnitude).FirstOrDefault();
            if (next == null) return;
            tag.scan.transfers++;
            MarkReconTarget(next, tag.scan);
        }
    }
}
