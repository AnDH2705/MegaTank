using UnityEngine;
namespace MegaTanks
{
    // Use body edges, so wide tanks are reached at their hull rather than their center.
    public static class CommandoMelee
    {
        public const float Reach=.15f;
        const float StandingGap=.08f;
        static Vector2 Gaps(Bounds a,Bounds b)=>new Vector2(Mathf.Max(0,Mathf.Max(a.min.x-b.max.x,b.min.x-a.max.x)),Mathf.Max(0,Mathf.Max(a.min.y-b.max.y,b.min.y-a.max.y)));
        public static bool Valid(Collider2D target)=>target!=null&&target.enabled&&target.gameObject.activeInHierarchy;
        public static bool VerticallyReachable(Collider2D attacker,Collider2D target)
        {
            Physics2D.SyncTransforms();return Valid(attacker)&&Valid(target)&&Gaps(attacker.bounds,target.bounds).y<=Reach;
        }
        public static float DistanceSquared(Collider2D attacker,Collider2D target)
        {
            Physics2D.SyncTransforms();return Gaps(attacker.bounds,target.bounds).sqrMagnitude;
        }
        internal static bool TryReachableDistance(Bounds attacker,Collider2D target,out float distance)
        {
            distance=float.PositiveInfinity;
            if(!Valid(target))return false;
            var gaps=Gaps(attacker,target.bounds);
            distance=gaps.sqrMagnitude;
            return gaps.y<=Reach;
        }
        public static bool InReach(Collider2D attacker,Collider2D target)=>Valid(attacker)&&Valid(target)&&DistanceSquared(attacker,target)<=Reach*Reach;
        public static Vector2 Approach(Collider2D attacker,Collider2D target,float speed,float deltaTime)
        {
            if(!Valid(attacker)||!Valid(target)||deltaTime<=0)return Vector2.zero;
            Physics2D.SyncTransforms();
            var body=attacker.bounds;var other=target.bounds;
            var gaps=Gaps(body,other);
            if(gaps.y>Reach||gaps.sqrMagnitude<=Reach*Reach)return Vector2.zero;
            float offset=body.center.x-attacker.transform.position.x;
            float x=other.center.x>=body.center.x?other.min.x-body.extents.x-StandingGap-offset:other.max.x+body.extents.x+StandingGap-offset;
            var position=attacker.transform.position;float before=position.x;position.x=Mathf.MoveTowards(before,x,Mathf.Max(0,speed)*deltaTime);
            attacker.transform.position=position;return Vector2.right*((position.x-before)/deltaTime);
        }
        public static Collider2D PlayerTarget(BattleGame game,Collider2D attacker)
        {
            if(!Valid(attacker))return null;
            Physics2D.SyncTransforms();
            var bounds=attacker.bounds;
            var hull=game.HullHitbox.GetComponent<Collider2D>();
            Collider2D target=TryReachableDistance(bounds,hull,out var hullDistance)?hull:null;
            float best=target!=null?hullDistance:float.PositiveInfinity;
            foreach (var unit in game.AlliedCrew)
            {
                if (!unit.Active) continue;
                var crew=unit.GetComponent<Collider2D>();
                if(TryReachableDistance(bounds,crew,out var distance)&&distance<best){target=crew;best=distance;}
            }
            return target;
        }
    }
}
