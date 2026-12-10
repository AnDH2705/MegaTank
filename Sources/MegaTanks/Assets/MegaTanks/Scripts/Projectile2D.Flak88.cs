using UnityEngine;

namespace MegaTanks
{
    public sealed partial class Projectile2D
    {
        public bool IsFlak88 { get; private set; }
        float flakProximity, flakInner, flakOuter, flakGroundPenetration, flakAirMultiplier;

        public void ConfigureFlak88(GunStats stats)
        {
            IsFlak88 = true;
            flakProximity = Mathf.Max(0, stats.flakProximityRadius);
            flakInner = Mathf.Max(flakProximity, stats.flakFullDamageRadius);
            flakOuter = Mathf.Max(flakInner, stats.flakHalfDamageRadius);
            flakGroundPenetration = Mathf.Clamp(stats.flakGroundPenetration, 0, 100);
            flakAirMultiplier = Mathf.Max(0, stats.flakAirDamageMultiplier);
        }

        // Compare the proximity fuse with the ordinary collision sweep, so a nearer
        // ground vehicle can still intercept a shell before it reaches an aircraft.
        void FindFlakAirburst(Vector2 displacement, ref float closest, ref EnemyEntity target, ref Vector2 impact)
        {
            if (flakProximity <= radius) return;
            Physics2D.CircleCast(transform.position, flakProximity, displacement.normalized, hitFilter, hits, displacement.magnitude);
            foreach (var hit in hits)
            {
                if (hit.distance >= closest || !hit.collider.TryGetComponent<EnemyEntity>(out var enemy)
                    || !enemy.Alive || enemy.Kind != EnemyKind.Flyer) continue;
                closest = hit.distance; target = enemy;
                impact = (Vector2)transform.position + displacement.normalized * hit.distance;
            }
        }

        void ResolveFlak88(EnemyEntity primary, Vector2 impact)
        {
            var game = BattleGame.Instance;
            bool air = primary.Kind == EnemyKind.Flyer;
            // Capture recipients before the primary hit can remove enemies or finish combat.
            var others = air ? game.SkillTargets(impact, primary, flakOuter, int.MaxValue, false, true, EnemyKind.Flyer) : null;
            var attack = air ? Attack.Scaled(flakAirMultiplier) : Attack.WithBonuses(penetration: flakGroundPenetration);
            var direct = tankShot != null ? game.PrepareTankDirectHit(primary, attack, tankShot) : attack;
            var result = primary.ReceiveAttack(direct);
            if (tankShot != null) game.OnTankDirectHit(primary, attack, tankShot, result);
            if (others != null)
            {
                foreach (var other in others)
                {
                    if (other == null || !other.Alive || !other.gameObject.activeInHierarchy) continue;
                    float distance = Vector2.Distance(impact, other.transform.position);
                    other.ReceiveAttack(attack.Scaled(distance <= flakInner ? 1 : .5f));
                }
                game.Vfx.Blast(impact, false, false, flakOuter / 2.5f);
            }
            else game.Vfx.Impact(impact, true);
        }
    }
}
