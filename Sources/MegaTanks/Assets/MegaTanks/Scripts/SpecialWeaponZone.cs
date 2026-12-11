using UnityEngine;

namespace MegaTanks
{
    public sealed class SpecialWeaponZone : MonoBehaviour
    {
        BattleGame battle;
        DamageAttack attack;
        Vector2 center, ground;
        float radius, interval, untilPulse;
        int pulses;
        bool storm;

        internal static void Deploy(BattleGame battle, Vector2 impact, GunStats stats, DamageAttack attack)
        {
            bool storm = stats.fireMode == GunFireMode.Thunderstorm;
            var zone = battle.CreateEncounterTransient<SpecialWeaponZone>(storm ? "Thunderstorm" : "Burning ground");
            zone.battle = battle;
            zone.attack = attack;
            zone.storm = storm;
            zone.ground = new Vector2(impact.x, BattleGame.GroundHeight);
            zone.center = storm ? impact : zone.ground;
            zone.transform.position = zone.center;
            zone.radius = Mathf.Max(.1f, stats.zoneRadius);
            zone.untilPulse = zone.interval = Mathf.Max(.1f, stats.zonePulseInterval);
            zone.pulses = Mathf.Max(1, stats.zonePulseCount);
            float duration = zone.interval * zone.pulses;
            if (storm)
                RankSkillCue.Show("Storm field", zone.center, new Color(.45f, .75f, 1, .7f), zone.radius, duration, zone.transform);
            else
                battle.Vfx.GroundFire(zone.ground, zone.radius * 2, duration);
        }

        void Update() => Tick(Time.deltaTime);

        internal void Tick(float delta)
        {
            if (battle == null || !battle.Running) return;
            untilPulse -= delta;
            while (untilPulse <= 0 && pulses > 0 && gameObject.activeInHierarchy && battle.Running)
            {
                untilPulse += interval;
                pulses--;
                Pulse();
            }
            if (pulses == 0) Destroy(gameObject);
        }

        void Pulse()
        {
            if (storm)
            {
                var flyers = battle.SkillTargets(center, null, radius, 2, false, true, EnemyKind.Flyer);
                foreach (var enemy in flyers)
                {
                    if (!battle.Running || !gameObject.activeInHierarchy) return;
                    TeslaArc.Show(center + Vector2.up * radius, enemy.transform.position);
                    enemy.ReceiveAttack(attack);
                }
                if (!battle.Running || !gameObject.activeInHierarchy) return;
                TeslaArc.Show(center + Vector2.up * radius, ground);
            }

            var groundAttack = attack.Scaled(storm ? .25f : 1f / 3, noCritical: true);
            foreach (var enemy in battle.SkillTargets(ground, null, radius, int.MaxValue, true))
            {
                if (!battle.Running || !gameObject.activeInHierarchy) return;
                if (storm) enemy.Weapon?.Disrupt(.45f);
                enemy.ReceiveAttack(groundAttack);
            }
        }

        void OnDestroy()
        {
            if (battle != null) battle.ForgetEncounterTransient(gameObject);
        }
    }
}
