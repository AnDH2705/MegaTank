using UnityEngine;

namespace MegaTanks
{
    public sealed partial class Projectile2D
    {
        GunStats missilePayload;

        void DeployMissilePayload(Vector2 impact)
        {
            if (missilePayload == null) return;
            SpecialWeaponZone.Deploy(BattleGame.Instance, impact, missilePayload, Attack);
        }

        void HitGround()
        {
            var impact = new Vector2(transform.position.x, BattleGame.GroundHeight);
            if (missilePayload?.fireMode == GunFireMode.IncendiaryRocket) DeployMissilePayload(impact);
            BattleGame.Instance.Vfx.Impact(impact, heavyProjectile);
            FinishFlight();
        }
    }
}
