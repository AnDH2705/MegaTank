using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class BattleGame
    {
        readonly Dictionary<EnemyEntity, int> kestrelHits = new Dictionary<EnemyEntity, int>();
        readonly HashSet<EnemyEntity> sableTargets = new HashSet<EnemyEntity>();
        readonly HashSet<int> specialDamagedSalvos = new HashSet<int>();
        readonly HashSet<CrewRole> junSpentSlots = new HashSet<CrewRole>();
        EnemyEntity flintDefeatedTarget;
        float flintReady, flintFollowUpUntil, sableReady, rivetReady;
        float tessStillTime, tessReady, junAdvanceTime, junReady, junSalvoUntil;
        int flintSalvo, tessSalvo, wrenchSalvo, bramHits;
        bool tessFiredAfterSettling, wrenchRefundUsed;
        internal float CrewCombatClock => skillClock;

        void ResetAdvancedCrew()
        {
            kestrelHits.Clear();
            sableTargets.Clear();
            specialDamagedSalvos.Clear();
            junSpentSlots.Clear();
            flintDefeatedTarget = null;
            flintReady = flintFollowUpUntil = sableReady = rivetReady = 0;
            tessStillTime = tessReady = junAdvanceTime = junReady = junSalvoUntil = 0;
            flintSalvo = tessSalvo = wrenchSalvo = -1;
            bramHits = 0;
            tessFiredAfterSettling = wrenchRefundUsed = false;
        }

        bool TessSettled => tessStillTime >= 2f && tankVelocity.sqrMagnitude <= .0001f;
        internal float FlyerRangeMultiplier(CrewRole role) => role == CrewRole.SubGunner
            && CrewTier(role, CrewSkillFamily.Kestrel) >= 1 ? 1.15f : 1f;

        float ApplyAdvancedCrewReload(CrewRole role, float duration)
            => role != CrewRole.WeaponSpecialist && TessSettled && CrewTier(CrewRole.Driver, CrewSkillFamily.Tess) >= 2
                ? duration * .90f : duration;

        void TickAdvancedCrew(float delta, bool moving)
        {
            if (CrewTier(CrewRole.Driver, CrewSkillFamily.Tess) < 1 || moving)
            {
                tessStillTime = 0;
                tessFiredAfterSettling = false;
            }
            else tessStillTime += delta;

            if (CrewTier(CrewRole.Driver, CrewSkillFamily.Jun) < 3 || !AdvancingInCombat)
            {
                junAdvanceTime = 0;
                return;
            }
            junAdvanceTime += delta;
            if (junAdvanceTime < 2f || skillClock < junReady) return;
            junReady = skillClock + 12f;
            junSalvoUntil = skillClock + 5f;
            junSpentSlots.Clear();
            RankSkillCue.Show("Jun assault push", TankAimPoint, Color.yellow, 1f, 1f, Artwork.transform);
        }

        static bool LowSpecialAmmo(int ammo, int reserve) => reserve > 0 && ammo < reserve * .30f;

        void ApplyAdvancedCrewShot(TankShotContext shot, EnemyEntity target, int ammo, int reserve)
        {
            int tess = CrewTier(CrewRole.Driver, CrewSkillFamily.Tess);
            int jun = CrewTier(CrewRole.Driver, CrewSkillFamily.Jun);
            if (tess >= 1 && TessSettled) shot.accuracyBonus += 8f;
            if (jun >= 2 && AdvancingInCombat) shot.accuracyBonus += 10f;
            if (shot.normal && shot.leading && jun >= 3 && skillClock < junSalvoUntil && junSpentSlots.Add(shot.role))
                salvoDamage[shot.role] *= 1.20f;
            shot.damageMultiplier = salvoDamage[shot.role];

            if (shot.role == CrewRole.Gunner && shot.normal)
            {
                int flint = CrewTier(CrewRole.Gunner, CrewSkillFamily.Flint);
                if (shot.leading && flint >= 2 && skillClock < flintFollowUpUntil && target != flintDefeatedTarget)
                {
                    flintSalvo = shot.salvo;
                    flintFollowUpUntil = 0;
                }
                if (flint >= 2 && flintSalvo == shot.salvo)
                {
                    shot.accuracyBonus += 10f;
                    if (flint >= 3) shot.damageMultiplier *= 1.25f;
                }

                if (shot.leading && tess >= 3 && TessSettled && !tessFiredAfterSettling)
                {
                    tessFiredAfterSettling = true;
                    if (skillClock >= tessReady)
                    {
                        tessSalvo = shot.salvo;
                        tessReady = skillClock + 12f;
                    }
                }
                if (tess >= 3 && tessSalvo == shot.salvo) shot.criticalBonus += 15f;
            }

            if (shot.role != CrewRole.WeaponSpecialist || !shot.normal) return;
            int wrench = CrewTier(shot.role, CrewSkillFamily.Wrench);
            shot.refundOnMiss = wrench >= 1 && shot.ammoSpent;
            if (wrench >= 2 && LowSpecialAmmo(ammo,reserve)) shot.accuracyBonus += 10f;
            if (wrench >= 3 && wrenchSalvo < 0 && shot.leading && LowSpecialAmmo(ammo,reserve)) wrenchSalvo = shot.salvo;
            if (wrench >= 3 && wrenchSalvo == shot.salvo) shot.damageMultiplier *= 1.25f;
        }

        internal DamageAttack ApplyCrewShotStats(DamageAttack attack,TankShotContext shot)
            => attack.WithBonuses(accuracy:shot.accuracyBonus, criticalChance:shot.criticalBonus, penetration:shot.abilityPenetration);

        DamageAttack PrepareAdvancedCrewHit(EnemyEntity target, DamageAttack attack, TankShotContext shot)
        {
            if (!shot.normal) return attack;
            if (shot.role == CrewRole.WeaponSpecialist) return PrepareSpecialCrewHit(target,attack,shot);
            if (shot.role == CrewRole.Gunner)
            {
                int sable = CrewTier(shot.role,CrewSkillFamily.Sable);
                shot.sableQualified = sable >= 2 && Vector2.Distance(shot.origin,target.transform.position) >= MainGun.MaxRange * (2f/3f);
                shot.sableBoosted = shot.sableQualified && sable >= 3 && skillClock >= sableReady && !sableTargets.Contains(target);
                if (!shot.sableQualified) return attack;
                attack = attack.WithBonuses(penetration:15f);
                return shot.sableBoosted ? attack.Scaled(1.35f) : attack;
            }
            if (shot.role != CrewRole.SubGunner) return attack;
            if (target.Kind == EnemyKind.Flyer)
            {
                int kestrel = CrewTier(shot.role,CrewSkillFamily.Kestrel);
                if (kestrel >= 3 && kestrelHits.TryGetValue(target,out int hits) && hits == 4) return attack.Scaled(1.75f);
                return kestrel >= 2 ? attack.Scaled(1.20f) : attack;
            }
            return target.Boss == null && CrewTier(shot.role,CrewSkillFamily.Bram) >= 1 ? attack.Scaled(1.12f) : attack;
        }

        void RecordAdvancedCrewHit(EnemyEntity target,TankShotContext shot)
        {
            if (!shot.normal) return;
            if (shot.role == CrewRole.WeaponSpecialist)
            {
                RecordSpecialCrewHit(target,shot);
                return;
            }
            if (shot.role == CrewRole.Gunner)
            {
                if (shot.sableQualified) sableTargets.Add(target);
                if (shot.sableBoosted) sableReady = skillClock + 8f;
                if (!target.Alive && skillClock >= flintReady && CrewTier(shot.role,CrewSkillFamily.Flint) >= 1)
                {
                    flintReady = skillClock + 8f;
                    flintDefeatedTarget = target;
                    flintFollowUpUntil = skillClock + 5f;
                    MainGun.ShortenCurrentReload(.20f);
                }
                return;
            }
            if (shot.role != CrewRole.SubGunner) return;
            if (target.Kind == EnemyKind.Flyer)
            {
                if (CrewTier(shot.role,CrewSkillFamily.Kestrel) >= 3)
                {
                    kestrelHits.TryGetValue(target,out int hits);
                    kestrelHits[target] = Mathf.Min(hits+1,5);
                }
                return;
            }
            int bram = CrewTier(shot.role,CrewSkillFamily.Bram);
            if (target.Boss != null || bram < 2 || ++bramHits % 6 != 0) return;
            if (target.Alive) target.ApplyBramSlow();
            if (bram >= 3)
            {
                int bramSpreadBudget = 2;
                foreach (var neighbor in SkillTargets(target.transform.position,target,2f,int.MaxValue,true))
                {
                    if (neighbor.Boss != null) continue;
                    neighbor.ApplyBramSlow();
                    if (--bramSpreadBudget == 0) break;
                }
            }
        }

        DamageAttack PrepareSpecialCrewHit(EnemyEntity target,DamageAttack attack,TankShotContext shot)
            => CrewTier(shot.role,CrewSkillFamily.Rivet) >= 2 && !specialDamagedSalvos.Contains(shot.salvo) && target.Data.armor > 0
                ? attack.Scaled(1.20f) : attack;

        void RecordSpecialCrewHit(EnemyEntity target,TankShotContext shot)
        {
            shot.damaged = true;
            specialDamagedSalvos.Add(shot.salvo);
            if (target.Alive || target.Data.armor <= 0 || skillClock < rivetReady || CrewTier(shot.role,CrewSkillFamily.Rivet) < 3) return;
            rivetReady = skillClock + 10f;
            Mortar.ShortenCurrentReload(.35f);
        }

        internal void CompleteCrewProjectile(TankShotContext shot)
        {
            if (!Running || shot == null || !shot.refundOnMiss || shot.damaged || wrenchRefundUsed) return;
            wrenchRefundUsed = Mortar.TryRestoreOneRound();
        }
    }
}
