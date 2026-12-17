using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class Projectile2D
    {
        int cardMask, cardHits, cardBounces;
        readonly HashSet<EnemyEntity> cardVisited = new HashSet<EnemyEntity>();
        bool Card(CardBehavior effect) => (cardMask & (1 << (int)effect)) != 0;
        public void ScaleCardDamage(float multiplier) { Attack = Attack.Scaled(multiplier); }
        public void ConfigureBehaviorCards(WeaponDefinition weapon)
        {
            cardMask = cardHits = cardBounces = 0; cardVisited.Clear();
            foreach (CardBehavior effect in System.Enum.GetValues(typeof(CardBehavior)))
                if (BattleGame.Instance.HasBehavior(weapon, effect)) cardMask |= 1 << (int)effect;
            if (Card(CardBehavior.SmartWarhead)) turnRate *= 1.75f;
        }
        void MortarCardEffects(Vector2 position)
        {
            var game = BattleGame.Instance;
            if (Card(CardBehavior.Cluster))
                for (int i = -1; i <= 1; i++)
                    WeaponSkillEffect.Aftershock(position + Vector2.right * i * 1.2f, Attack, fullDamageRadius * .6f, halfDamageRadius * .6f);
            if (Card(CardBehavior.Napalm))
                SpecialWeaponZone.Deploy(game, position, new GunStats { zoneRadius = fullDamageRadius, zonePulseInterval = 1, zonePulseCount = 4 }, Attack.Scaled(.6f));
        }
        bool ResolveCardHit(EnemyEntity enemy, Vector2 impact, DamageResult result)
        {
            if (cardMask == 0) return false;
            cardVisited.Add(enemy);
            var game = BattleGame.Instance;
            if (result.Hit)
            {
                if (Card(CardBehavior.Tracer)) enemy.MarkWithTracer();
                if (Card(CardBehavior.Incendiary))
                    for (int i = 1; i <= 3; i++)
                    {
                        var victim = enemy; var burn = Attack.Scaled(.15f, noCritical: true);
                        RankSkillDelay.Schedule(i, () => { if (victim != null && victim.Alive) { victim.ReceiveAttack(burn); game.Vfx.Impact(victim.transform.position, false); } });
                    }
                if (Card(CardBehavior.Explosive))
                    foreach (var other in game.SkillTargets(impact, enemy, 1.5f, int.MaxValue, false))
                        if (other != null && other.Alive) other.ReceiveAttack(Attack.Scaled(.35f));
            }
            if (released || !game.Running) return false;
            if (Card(CardBehavior.Overpenetration) && cardHits++ < 2)
            {
                Attack = Attack.Scaled(.7f); return true;
            }
            if (Card(CardBehavior.Ricochet) && cardBounces++ < 2)
                foreach (var next in game.SkillTargets(impact, enemy, 5, int.MaxValue, false))
                    if (!cardVisited.Contains(next))
                    {
                        transform.position = impact;
                        velocity = ((Vector2)next.transform.position - impact).normalized * velocity.magnitude;
                        gravity = 0; Attack = Attack.Scaled(.7f); return true;
                    }
            return false;
        }
    }
}
