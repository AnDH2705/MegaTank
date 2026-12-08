using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class CommandoUnit
    {
        readonly HashSet<EnemyEntity> fernHitTargets = new HashSet<EnemyEntity>();
        EnemyEntity mossAttacker;
        float mossReady, mossAttackUntil, fernHealReady, fernAboardTime;
        bool fernRushReady;
        int fernRushAttacks;

        int IntegratedCrewTier(CrewSkillFamily family)
            => Role == CrewRole.Commando && member != null && member.skillFamily == family
                ? WeaponSkills.Tier(game.Progression.Get(member).Stars) : 0;

        void ResetAdvancedCommandoBattle()
        {
            fernHitTargets.Clear();
            fernHealReady = mossReady = mossAttackUntil = 0;
            mossAttacker = null;
        }

        void ResetAdvancedCommandoRun()
        {
            fernAboardTime = 0;
            fernRushReady = true;
            fernRushAttacks = 0;
        }

        bool IsNearTank(EnemyEntity target) => ((Vector2)target.transform.position - game.TankAimPoint).sqrMagnitude <= 9f;

        internal void RecordCrewHullAttacker(EnemyEntity target)
        {
            if (!Active || IntegratedCrewTier(CrewSkillFamily.Moss) < 3 || !IsNearTank(target)
                || game.CrewCombatClock < mossReady) return;
            mossReady = game.CrewCombatClock + 10f;
            mossAttackUntil = game.CrewCombatClock + 4f;
            mossAttacker = target;
        }

        internal DamageAttack PrepareIntegratedCrewHit(EnemyEntity target, DamageAttack attack)
        {
            if (!Active) return attack;
            int moss = IntegratedCrewTier(CrewSkillFamily.Moss);
            if (moss >= 1 && IsNearTank(target)) attack = attack.Scaled(1.15f);
            if (moss >= 3 && target == mossAttacker && game.CrewCombatClock < mossAttackUntil) attack = attack.Scaled(1.40f);
            if (IntegratedCrewTier(CrewSkillFamily.Fern) >= 1 && !fernHitTargets.Contains(target)) attack = attack.Scaled(1.35f);
            return attack;
        }

        void RecordIntegratedCrewHit(EnemyEntity target)
        {
            if (!Active) return;
            if (target == mossAttacker) mossAttacker = null;
            int fern = IntegratedCrewTier(CrewSkillFamily.Fern);
            if (fern < 1) return;
            fernHitTargets.Add(target);
            if (target.Alive) return;
            if (fern >= 2 && game.CrewCombatClock >= fernHealReady)
            {
                fernHealReady = game.CrewCombatClock + 8f;
                Health = Mathf.Min(MaxHealth,Health + 60f);
                healthBar?.SetHealth(Health / MaxHealth);
            }
            if (fern >= 3 && fernRushReady)
            {
                fernRushReady = false;
                fernRushAttacks = 3;
            }
        }

        float IntegratedAttackInterval()
        {
            float interval = weapon.EffectiveReloadTime;
            if (fernRushAttacks <= 0) return interval;
            fernRushAttacks--;
            return interval * .75f;
        }

        void TickFernAboard(float delta)
        {
            if (!InsideTank || IntegratedCrewTier(CrewSkillFamily.Fern) < 3 || fernRushReady) return;
            fernRushAttacks = 0;
            fernAboardTime += delta;
            if (fernAboardTime >= 20f) fernRushReady = true;
        }

        bool ReturnMossToTank(float delta)
        {
            if (motion != CrewMotion.Returning)
            {
                artwork?.ResetVisual();
                motion = CrewMotion.Returning;
            }
            var exit = ExitPoint();
            var previous = transform.position;
            float speed = defense.advanceSpeed * (IntegratedCrewTier(CrewSkillFamily.Moss) >= 2 ? 1.20f : 1f);
            transform.position = Vector3.MoveTowards(previous,exit,speed * delta);
            Velocity = delta > 0 ? (transform.position - previous) / delta : Vector2.zero;
            float direction = exit.x - previous.x;
            artwork?.Face(direction);
            if (artwork == null && Mathf.Abs(direction) > .0001f) portrait.flipX = direction < 0;
            artwork?.Locomotion(true);
            artwork?.Advance(delta);
            return transform.position == exit;
        }
    }
}
