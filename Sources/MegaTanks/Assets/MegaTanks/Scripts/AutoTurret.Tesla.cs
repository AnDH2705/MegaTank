using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class AutoTurret
    {
        EnemyEntity teslaTarget;
        int teslaHits;
        public int TeslaCharge => teslaHits;
        public int TeslaOverloads { get; private set; }
        public int LastChainHits { get; private set; }
        void ResetTeslaCharge() { teslaTarget = null; teslaHits = 0; }
        void ResetTesla() { ResetTeslaCharge(); TeslaOverloads = LastChainHits = 0; }

        void FireTesla(bool normal, bool leading)
        {
            var game = BattleGame.Instance;
            var primary = Target;
            LastChainHits = 0;
            if (primary == null || !primary.Alive || !primary.gameObject.activeInHierarchy) return;
            var attack = new DamageAttack(stats.damage, stats);
            TankShotContext context = null;
            if (TankSkillSource)
            {
                context = game.TankShot(SkillRole, BattleSalvosFired, normal, leading, primary, transform.position);
                attack = game.ApplyCrewShotStats(attack.AsTankWeapon().Scaled(context.damageMultiplier),context);
                if (SkillRole == CrewRole.Gunner && game.LegacyCrewTier(SkillRole) >= 1) attack = attack.Scaled(1.10f);
            }
            Vector2 from = artwork.Muzzle.position;
            Vector2 impact = primary.transform.position;
            if (context?.abilitySource != null)
            {
                if (leading) CrewAbilityEffect.Burst(from, context.abilitySource, false);
                CrewAbilityEffect.Burst(impact, context.abilitySource, true);
            }
            TeslaArc.Show(from, impact);
            var direct = context != null ? game.PrepareTankDirectHit(primary, attack, context) : attack;
            var result = primary.ReceiveAttack(direct);
            if (context != null) game.OnTankDirectHit(primary, attack, context, result);
            if (!result.Hit) { ResetTeslaCharge(); return; }
            LastChainHits = 1;
            if (teslaTarget != primary) { teslaTarget = primary; teslaHits = 0; }
            teslaHits++;
            if (teslaHits >= Mathf.Max(2, stats.overloadHits))
            {
                teslaHits = 0;
                TeslaOverloads++;
                if (primary.Alive) primary.ReceiveAttack(attack.Scaled(stats.overloadDamageMultiplier));
                TeslaArc.Show(from, impact, true);
            }
            // Each target is visited once. Secondary hits cannot advance crew passives
            // or build overload charge, and retain the firing weapon's damage snapshot.
            var visited = new HashSet<EnemyEntity> { primary };
            var current = primary;
            float multiplier = 1;
            for (int bounce = 0; bounce < Mathf.Clamp(stats.chainTargets, 0, 16); bounce++)
            {
                EnemyEntity next = null;
                foreach (var candidate in game.SkillTargets(impact, current, Mathf.Max(0, stats.chainRange), int.MaxValue, false))
                    if (!visited.Contains(candidate)) { next = candidate; break; }
                if (next == null) break;
                visited.Add(next);
                Vector2 nextImpact = next.transform.position;
                TeslaArc.Show(impact, nextImpact);
                multiplier *= Mathf.Clamp01(stats.chainDamageMultiplier);
                if (!next.ReceiveAttack(attack.Scaled(multiplier)).Hit) break;
                LastChainHits++;
                current = next;
                impact = nextImpact;
            }
            if (!primary.Alive) ResetTeslaCharge();
        }
    }
}
