using UnityEngine;

namespace MegaTanks
{
    public sealed class TankHitbox : MonoBehaviour
    {
        BoxCollider2D hull;
        public Vector2 AimPoint => transform.TransformPoint(hull.offset);

        public Vector2 ClosestHullPoint(Vector2 position)
        {
            Vector2 local = (Vector2)transform.InverseTransformPoint(position) - hull.offset;
            Vector2 halfSize = hull.size * .5f;
            local.x = Mathf.Clamp(local.x, -halfSize.x, halfSize.x);
            local.y = Mathf.Clamp(local.y, -halfSize.y, halfSize.y);
            return transform.TransformPoint(local + hull.offset);
        }

        internal Vector3 AnchorPoint(Vector2 normalizedPosition)
        {
            Vector2 localPoint = hull.offset + Vector2.Scale(hull.size, normalizedPosition - Vector2.one * .5f);
            return transform.TransformPoint(localPoint);
        }

        public void Configure(Vector2 size)
        {
            Projectile2D.SetHitboxLayer(gameObject,ProjectileTeam.Player);
            hull = gameObject.AddComponent<BoxCollider2D>();
            hull.size = size;
            hull.isTrigger = true;
        }
    }
}
