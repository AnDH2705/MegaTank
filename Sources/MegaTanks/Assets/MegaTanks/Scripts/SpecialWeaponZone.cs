using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed class SpecialWeaponZone : MonoBehaviour
    {
        const float StormStrikeInterval = .1f;

        BattleGame battle;
        DamageAttack attack;
        Vector2 center, ground, stormStrikeOrigin;
        Queue<EnemyEntity> stormTargets;
        float radius, interval, untilPulse, untilStormStrike;
        int pulses;
        bool storm;

        internal static void Deploy(BattleGame battle, Vector2 position, GunStats stats, DamageAttack attack)
        {
            bool storm = stats.fireMode == GunFireMode.Thunderstorm;
            var zone = battle.CreateEncounterTransient<SpecialWeaponZone>(storm ? "Thunderstorm" : "Burning ground");
            zone.battle = battle;
            zone.attack = attack;
            zone.storm = storm;
            zone.ground = new Vector2(position.x, BattleGame.GroundHeight);
            zone.center = storm ? new Vector2(position.x, battle.FlyingEnemyHeight) : zone.ground;
            zone.transform.position = zone.center;
            zone.radius = Mathf.Max(.1f, stats.zoneRadius);
            zone.untilPulse = zone.interval = Mathf.Max(.1f, stats.zonePulseInterval);
            zone.pulses = Mathf.Max(1, stats.zonePulseCount);
            float duration = zone.interval * zone.pulses;
            if (storm)
            {
                zone.stormTargets = new Queue<EnemyEntity>();
                zone.ShowStormCloud(position);
            }
            else
                battle.Vfx.GroundFire(zone.ground, zone.radius * 2, duration);
        }

        internal static Vector2 StormCloudPosition(BattleGame battle, float x, float radius)
        {
            radius = Mathf.Max(.1f, radius);
            var sprite = Resources.Load<Sprite>("Art/ThunderstormCloud");
            float halfHeight = sprite == null ? 0 : sprite.bounds.extents.y * StormCloudScale(sprite, radius);
            float height = battle.FlyingEnemyHeight + radius + halfHeight;
            var camera = battle.TankCamera;
            if (camera != null)
                height = Mathf.Min(height, camera.transform.position.y + camera.orthographicSize - halfHeight - .35f);
            return new Vector2(x, height);
        }

        static float StormCloudScale(Sprite sprite, float radius) => radius * 1.5f / sprite.bounds.size.x;

        void ShowStormCloud(Vector2 cloudCenter)
        {
            stormStrikeOrigin = cloudCenter;
            var sprite = Resources.Load<Sprite>("Art/ThunderstormCloud");
            if (sprite == null) return;

            float scale = StormCloudScale(sprite, radius);
            var cloud = new GameObject("Thundercloud").AddComponent<SpriteRenderer>();
            cloud.transform.SetParent(transform, false);
            cloud.transform.position = cloudCenter;
            cloud.transform.localScale = Vector3.one * scale;
            cloud.sprite = sprite;
            cloud.sortingOrder = 96;
            stormStrikeOrigin -= Vector2.up * (sprite.bounds.extents.y * scale * .7f);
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
            if (storm && gameObject.activeInHierarchy && battle.Running)
                TickStormStrikes(delta);
            if (pulses == 0 && (!storm || (stormTargets.Count == 0 && untilStormStrike == 0))) Destroy(gameObject);
        }

        void Pulse()
        {
            if (storm)
            {
                foreach (var enemy in battle.SkillTargets(center, null, radius, 2, false, true, EnemyKind.Flyer))
                    stormTargets.Enqueue(enemy);
                foreach (var enemy in battle.SkillTargets(ground, null, radius, int.MaxValue, true))
                    stormTargets.Enqueue(enemy);
                return;
            }

            var groundAttack = attack.Scaled(1f / 3, noCritical: true);
            foreach (var enemy in battle.SkillTargets(ground, null, radius, int.MaxValue, true))
            {
                if (!battle.Running || !gameObject.activeInHierarchy) return;
                enemy.ReceiveAttack(groundAttack);
            }
        }

        void TickStormStrikes(float delta)
        {
            untilStormStrike = Mathf.Max(0, untilStormStrike - delta);
            if (untilStormStrike > 0) return;

            while (stormTargets.Count > 0)
            {
                var enemy = stormTargets.Dequeue();
                if (enemy == null || !enemy.Alive || !enemy.gameObject.activeInHierarchy) continue;

                bool isGround = enemy.Kind == EnemyKind.Ground;
                Vector2 target = enemy.transform.position;
                Vector2 rangeOrigin = isGround ? ground : center;
                if ((target - rangeOrigin).sqrMagnitude > radius * radius) continue;

                untilStormStrike = StormStrikeInterval;
                TeslaArc.ShowStorm(stormStrikeOrigin, target, StormStrikeInterval);
                if (isGround) enemy.Weapon?.Disrupt(.45f);
                enemy.ReceiveAttack(isGround ? attack.Scaled(.25f, noCritical: true) : attack);
                return;
            }
        }

        void OnDestroy()
        {
            if (battle != null) battle.ForgetEncounterTransient(gameObject);
        }
    }
}
