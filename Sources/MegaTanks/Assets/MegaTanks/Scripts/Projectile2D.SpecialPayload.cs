using UnityEngine;

namespace MegaTanks
{
    public sealed partial class Projectile2D
    {
        GunStats missilePayload;
        Vector2 stormDestination;

        bool IsStormBeacon => missilePayload?.fireMode == GunFireMode.Thunderstorm;

        bool AdvanceStormBeacon(float step, bool launchingStraight)
        {
            if (launchingStraight)
            {
                transform.position += (Vector3)(velocity * step);
                return false;
            }

            Vector2 toDestination = stormDestination - (Vector2)transform.position;
            if (toDestination.sqrMagnitude <= radius * radius)
            {
                transform.position = stormDestination;
                ChargeImpact(stormDestination);
                DeployMissilePayload(stormDestination);
                FinishFlight();
                return true;
            }

            velocity = Steer(velocity, toDestination, turnRate, step);
            Vector2 heading = velocity.normalized;
            // Limit travel during sharp turns so the beacon closes in even at short range.
            float distance = Mathf.Clamp(Vector2.Dot(toDestination, heading), 0, velocity.magnitude * step);
            transform.position += (Vector3)(heading * distance);
            return false;
        }

        void DeployMissilePayload(Vector2 impact)
        {
            if (missilePayload == null) return;
            SpecialWeaponZone.Deploy(BattleGame.Instance, impact, missilePayload, Attack);
        }

        void HitGround()
        {
            var impact = new Vector2(transform.position.x, BattleGame.GroundHeight);
            ChargeImpact(impact);
            if (missilePayload?.fireMode == GunFireMode.IncendiaryRocket) DeployMissilePayload(impact);
            BattleGame.Instance.Vfx.Impact(impact, heavyProjectile);
            FinishFlight();
        }
    }
}
