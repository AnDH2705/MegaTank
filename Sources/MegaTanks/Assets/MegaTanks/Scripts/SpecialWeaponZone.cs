using UnityEngine;

namespace MegaTanks
{
    public sealed class SpecialWeaponZone : MonoBehaviour
    {
        BattleGame battle;
        DamageAttack attack;
        Vector2 center, ground, stormStrikeOrigin;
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
                zone.ShowStormCloud();
            else
                battle.Vfx.GroundFire(zone.ground, zone.radius * 2, duration);
        }

        void ShowStormCloud()
        {
            stormStrikeOrigin = center + Vector2.up * radius;
            var sprite = Resources.Load<Sprite>("Art/ThunderstormCloud");
            if (sprite == null) return;

            float scale = radius * 1.5f / sprite.bounds.size.x;
            float halfHeight = sprite.bounds.extents.y * scale;
            var cloudCenter = stormStrikeOrigin + Vector2.up * halfHeight;
            var camera = battle.TankCamera;
            if (camera != null)
                cloudCenter.y = Mathf.Min(cloudCenter.y, camera.transform.position.y + camera.orthographicSize - halfHeight - .35f);

            var cloud = new GameObject("Thundercloud").AddComponent<SpriteRenderer>();
            cloud.transform.SetParent(transform, false);
            cloud.transform.position = cloudCenter;
            cloud.transform.localScale = Vector3.one * scale;
            cloud.sprite = sprite;
            cloud.sortingOrder = 96;
            stormStrikeOrigin = cloudCenter - Vector2.up * (halfHeight * .7f);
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
                    TeslaArc.Show(stormStrikeOrigin, enemy.transform.position);
                    enemy.ReceiveAttack(attack);
                }
            }

            var groundAttack = attack.Scaled(storm ? .25f : 1f / 3, noCritical: true);
            foreach (var enemy in battle.SkillTargets(ground, null, radius, int.MaxValue, true))
            {
                if (!battle.Running || !gameObject.activeInHierarchy) return;
                if (storm)
                {
                    TeslaArc.Show(stormStrikeOrigin, enemy.transform.position);
                    enemy.Weapon?.Disrupt(.45f);
                }
                enemy.ReceiveAttack(groundAttack);
            }
        }

        void OnDestroy()
        {
            if (battle != null) battle.ForgetEncounterTransient(gameObject);
        }
    }
}
