using UnityEngine;
using System.Collections.Generic;

namespace MegaTanks
{
    public enum ProjectileTeam { Player, Enemy }

    [DefaultExecutionOrder(50)]
    public sealed partial class Projectile2D : MonoBehaviour
    {
        public const float HeavyCollisionRadius = .14f;
        const float MissileStraightLaunchDistance = 1f;
        const float MissileHullClearance = .05f;
        const int PoolCapacity=128;
        const string EnemyHitboxLayer="Enemy Hitbox", AlliedHitboxLayer="Allied Hitbox";
        static readonly Queue<Projectile2D> pool=new Queue<Projectile2D>();
        static readonly List<Projectile2D> active=new List<Projectile2D>();
        static int syncedFrame=-1;
        Vector2 velocity, launchOrigin;
        float radius, maxRange, gravity;
        float groundHitRange;
        public DamageAttack Attack { get; private set; }
        public Vector2 Velocity => velocity;
        Color color;
        LineRenderer trail;
        Vector3[] trailPoints;
        int trailCount,trailPointLimit;
        float trailTimer;
        Transform shellVisual;
        SpriteRenderer visual;
        Transform motor;
        BattleVfxEffect projectileEffect;
        float age;
        const float SafetyLifetime = 30f;
        bool released;
        bool reusable;
        int activeIndex=-1,releaseFrame;
        ContactFilter2D hitFilter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRegistry(){pool.Clear();active.Clear();syncedFrame=-1;}

        internal static void SetHitboxLayer(GameObject target,ProjectileTeam targetTeam)
        {
            int layer=TargetLayer(targetTeam);
            if(layer>=0)target.layer=layer;
        }

        static int TargetLayer(ProjectileTeam targetTeam) => LayerMask.NameToLayer(targetTeam==ProjectileTeam.Enemy?EnemyHitboxLayer:AlliedHitboxLayer);

        internal static Projectile2D Spawn(string name)
        {
            while(pool.Count>0&&pool.Peek()==null)pool.Dequeue();
            // A hit can synchronously clear its own encounter. Reuse only after that frame unwinds.
            var projectile=pool.Count>0&&pool.Peek().releaseFrame<Time.frameCount
                ? pool.Dequeue() : new GameObject(name).AddComponent<Projectile2D>();
            projectile.gameObject.name=name;
            projectile.reusable=true;
            projectile.released=false;
            projectile.age=0;
            projectile.IsMortar=projectile.IsMissile=projectile.IsTracer=projectile.detonated=projectile.pierceRemaining=false;
            projectile.IsFlak88=false;
            projectile.missilePayload=null;
            projectile.LockedTarget=projectile.piercedEnemy=null;
            projectile.tankShot=null;
            projectile.crewBurstOwner=null;
            projectile.crewBurst=false;
            projectile.Attack=default; projectile.cardMask=projectile.cardHits=0; projectile.cardVisited.Clear();
            projectile.skillFamily=WeaponSkillFamily.None;
            projectile.skillTier=0;
            projectile.enabled=true;
            projectile.gameObject.SetActive(true);
            return projectile;
        }

        internal static void ClearActive()
        {
            while(active.Count>0)active[active.Count-1].Release();
        }

        void Unregister()
        {
            if(activeIndex<0)return;
            int last=active.Count-1;
            if(activeIndex!=last)
            {
                active[activeIndex]=active[last];
                active[activeIndex].activeIndex=activeIndex;
            }
            active.RemoveAt(last);
            activeIndex=-1;
        }

        void Release()
        {
            if(released)return;
            released=true;
            Unregister();
            DetachEffect();
            gameObject.SetActive(false);
            if(reusable&&pool.Count<PoolCapacity)
            {
                releaseFrame=Time.frameCount;
                pool.Enqueue(this);
            }
            else Destroy(gameObject);
        }
        void FinishFlight()
        {
            if(!released)BattleGame.Instance?.CompleteCrewProjectile(tankShot);
            Release();
        }

        void OnDestroy()=>Unregister();
        void OnDisable()
        {
            DetachEffect();
            if (chargeTrail != null) chargeTrail.gameObject.SetActive(false);
        }
        void ChargeImpact(Vector2 point)
        {
            if (tankShot?.abilitySource != null)
                CrewAbilityEffect.Burst(point, tankShot.abilitySource, true);
        }
        void DetachEffect()
        {
            if(projectileEffect!=null)projectileEffect.DetachFrom(IsMissile?motor:shellVisual,transform.position);
            projectileEffect=null;
        }
        ProjectileTeam team;
        IncomingProjectile incoming;
        static readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(32);
        public ProjectileTeam Team => team;
        public bool IsMortar { get; private set; }
        public bool IsMissile { get; private set; }
        public EnemyEntity LockedTarget { get; private set; }
        EnemyKind missileTargetKind;
        float turnRate, missileLifetime, lockRange, straightLaunchTime;
        WeaponSkillFamily skillFamily;
        int skillTier;
        bool pierceRemaining;
        TankShotContext tankShot;
        CrewAbilityEffect chargeTrail;
        CommandoUnit crewBurstOwner;
        bool crewBurst;
        public void ConfigureTankShot(TankShotContext context)
        {
            tankShot=context;
            if (context.abilitySource != null)
            {
                // Keep the weapon's original artwork in front of the charge and smoke.
                visual.enabled = true;
                visual.sortingOrder = 88;
                if (chargeTrail == null) chargeTrail = CrewAbilityEffect.Create(transform, "Crew ability trail");
                chargeTrail.Launch(velocity, context.leading, context.abilitySource);
            }
            Attack=BattleGame.Instance.ApplyCrewShotStats(Attack.AsTankWeapon().Scaled(context.damageMultiplier),context);
            if(context.role==CrewRole.Gunner&&BattleGame.Instance.LegacyCrewTier(CrewRole.Gunner)>=1)Attack=Attack.Scaled(1.10f);
            if(context.forcedMiss)Attack=Attack.AsMiss();
        }
        public void ConfigureCrewBurst(CommandoUnit owner,bool burst){crewBurstOwner=owner;crewBurst=burst;}
        internal void LimitGroundHitRange(float range) => groundHitRange = range;
        EnemyEntity piercedEnemy;
        public bool IsTracer { get; private set; }
        public void ConfigureWeaponSkills(WeaponSkillFamily family, int tier, bool tracer=false)
        {
            skillFamily=family; skillTier=tier; IsTracer=tracer;
            if(!tracer) return;
            Attack=Attack.Scaled(2);
            pierceRemaining=tier>=3;
            // Keep tracers visible even when ordinary bullet VFX hide the fallback art.
            DetachEffect();
            visual.enabled=true; visual.color=Color.yellow;
            ShowTrail(transform.position);
            trail.startColor=Color.yellow; trail.startWidth=.07f;
        }

        public void InitializeMissile(Vector2 origin, Vector2 forward, GunStats stats, EnemyEntity target)
        {
            IsMissile = true;
            missilePayload = stats.fireMode == GunFireMode.IncendiaryRocket || stats.fireMode == GunFireMode.Thunderstorm
                ? stats : null;
            missileTargetKind = !stats.RequiresPreferredTarget && target != null ? target.Kind : stats.preferredTarget;
            turnRate = Mathf.Max(0, stats.missileTurnRate);
            missileLifetime = Mathf.Max(.1f, stats.missileLifetime);
            lockRange = stats.range;
            LockedTarget = !IsStormBeacon && target != null && target.Kind == missileTargetKind ? target : null;
            Initialize(origin, forward, stats.projectileSpeed, stats.damage, new Color(.8f,.8f,.75f), true,
                float.PositiveInfinity, 0, ProjectileTeam.Player, stats.projectileSprite, stats.projectileWidth, false, stats);
            shellVisual.localScale = Vector3.Scale(shellVisual.localScale, new Vector3(.7f, 1, 1));
            var game = BattleGame.Instance;
            if (IsStormBeacon)
                stormDestination = SpecialWeaponZone.StormCloudPosition(game, target != null ? target.transform.position.x : origin.x, stats.zoneRadius);
            straightLaunchTime = velocity.sqrMagnitude > 0 ? MissileStraightLaunchDistance / velocity.magnitude : 0;
            if (velocity.y > 0 && game.HullHitbox != null && game.HullHitbox.TryGetComponent<Collider2D>(out var hull))
            {
                float riseToClearHull = hull.bounds.max.y + MissileHullClearance - visual.bounds.min.y;
                straightLaunchTime = Mathf.Max(straightLaunchTime, riseToClearHull / velocity.y);
            }
            if(motor==null)
            {
                motor=new GameObject("Missile exhaust socket").transform;
                motor.SetParent(shellVisual,false);
            }
            motor.gameObject.SetActive(true);
            motor.localPosition = Vector3.left * visual.sprite.bounds.extents.x;
            projectileEffect = game.Vfx.Play(BattleVfxKind.Smoke, motor.position, .6f,
                -forward, motor, missileLifetime);
        }

        public static Vector2 Steer(Vector2 currentVelocity, Vector2 desiredDirection, float degreesPerSecond, float delta)
        {
            if (desiredDirection.sqrMagnitude < .000001f) return currentVelocity;
            float angle = Mathf.Atan2(currentVelocity.y,currentVelocity.x)*Mathf.Rad2Deg;
            float desired = Mathf.Atan2(desiredDirection.y,desiredDirection.x)*Mathf.Rad2Deg;
            angle = Mathf.MoveTowardsAngle(angle,desired,Mathf.Max(0,degreesPerSecond)*delta)*Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*currentVelocity.magnitude;
        }
        bool detonated;
        bool heavyProjectile;
        float fullDamageRadius, halfDamageRadius;
        public void InitializeMortar(Vector2 origin, Vector2 launchVelocity, float hitDamage, float downwardGravity,
            float fullRadius, float halfRadius, float width, Sprite projectileSprite = null, WeaponCombatStats combatStats = null, ProjectileTeam faction = ProjectileTeam.Player,
            EnemyEntity attackSource=null)
        {
            Initialize(origin, launchVelocity.normalized, launchVelocity.magnitude, hitDamage, new Color(1, .8f, .3f), true,
                float.PositiveInfinity, downwardGravity, faction, projectileSprite, width, faction == ProjectileTeam.Player, combatStats,attackSource:attackSource);
            IsMortar = true; fullDamageRadius = fullRadius; halfDamageRadius = halfRadius;
            if(faction==ProjectileTeam.Enemy)incoming=IncomingProjectile.Mortar;
            shellVisual.localScale = Vector3.one * (width / visual.sprite.bounds.size.x);
        }
        void Detonate(Vector2 position)
        {
            if (detonated) return;
            detonated = true;
            if (team == ProjectileTeam.Player)
            {
                ChargeImpact(position);
                BattleGame.Instance.DetonateMortar(position, Attack, fullDamageRadius, halfDamageRadius,tankShot);
                if (!released) MortarCardEffects(position);
                if(skillFamily==WeaponSkillFamily.Mortar && skillTier>=2)
                    WeaponSkillEffect.Aftershock(position,Attack,fullDamageRadius,halfDamageRadius);
            }
            else
            {
                var game = BattleGame.Instance;
                float distance = Vector2.Distance(position, game.HullHitbox.GetComponent<Collider2D>().ClosestPoint(position));
                if(distance<=halfDamageRadius)
                {
                    if(game.TryInterceptProjectile(incoming,position)){Release();return;}
                    game.ReceiveAttack(Attack,distance<=fullDamageRadius?1:.5f,incoming);
                }
                foreach (var unit in game.AlliedCrew)
                    unit.ReceiveBlast(position, Attack, fullDamageRadius, halfDamageRadius);
                if(game.Vfx.Catalog!=null)game.Vfx.Blast(position,true,position.y<=BattleGame.GroundHeight+.3f);
                else game.Flash(position, color, Mathf.Max(.3f, halfDamageRadius));
            }
            FinishFlight();
        }
        public void Initialize(Vector2 origin, Vector2 forward, float speed, float hitDamage, Color tint, bool heavy, float maxDistance, float downwardGravity = 0,
            ProjectileTeam faction = ProjectileTeam.Player, Sprite projectileSprite = null, float projectileWidth = -1, bool inheritCannonArt = true, WeaponCombatStats combatStats = null,
            IncomingProjectile incomingProjectile = IncomingProjectile.Other,EnemyEntity attackSource=null)
        {
            transform.position = origin;
            // Direct reinitialization must obey the same registry lifecycle as pool Spawn.
            released = false;
            IsFlak88 = false;
            team = faction;
            incoming = incomingProjectile;
            heavyProjectile=heavy;
            launchOrigin = origin;
            velocity = forward.normalized * speed;
            maxRange = maxDistance;
            groundHitRange = float.PositiveInfinity;
            gravity = Mathf.Max(0, downwardGravity);
            Attack = new DamageAttack(hitDamage,combatStats??new WeaponCombatStats(),attackSource);
            color = tint;
            radius = heavy ? HeavyCollisionRadius : .055f;
            if(activeIndex<0){activeIndex=active.Count;active.Add(this);}
            int targetLayer=TargetLayer(faction==ProjectileTeam.Player?ProjectileTeam.Enemy:ProjectileTeam.Player);
            hitFilter=new ContactFilter2D().NoFilter();
            if(targetLayer>=0)hitFilter.SetLayerMask(1<<targetLayer);
            var game = BattleGame.Instance;
            Sprite sprite = projectileSprite != null ? projectileSprite : heavy && inheritCannonArt ? game.CannonProjectileSprite : null;
            if(visual==null)
            {
                var shell=new GameObject("Shell");
                shell.transform.SetParent(transform, false);
                visual=shell.AddComponent<SpriteRenderer>();
                shellVisual=visual.transform;
            }
            visual.sortingOrder=70;
            if(motor!=null)motor.gameObject.SetActive(false);
            visual.sprite=sprite!=null?sprite:ShapeFactory.CircleSprite;
            visual.color=sprite!=null?Color.white:color;
            float scale=sprite!=null?(projectileWidth>0?projectileWidth:game.CannonProjectileWidth)/sprite.bounds.size.x:radius*2;
            shellVisual.localScale=Vector3.one*scale;
            shellVisual.localRotation=Quaternion.identity;
            AlignVisual();
            visual.enabled=IsMissile||!game.Vfx.Projectile(shellVisual,heavy,out projectileEffect);
            if(visual.enabled)ShowTrail(origin);
            else if(trail!=null)trail.enabled=false;
        }

        void ShowTrail(Vector2 origin)
        {
            if(trail==null)
            {
                trail=gameObject.AddComponent<LineRenderer>();
                trail.useWorldSpace=true;
                trail.sortingOrder=69;
                trailPoints=new Vector3[24];
            }
            trail.enabled=true;
            trail.sharedMaterial=visual.sharedMaterial;
            trail.startWidth = heavyProjectile ? .055f : .022f;
            trail.endWidth = 0;
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0);
            trailPointLimit=heavyProjectile?24:7;
            trailPoints[0] = origin;
            trailCount = 1;
            trailTimer=0;
            trail.positionCount = 1;
            trail.SetPosition(0, origin);
        }

        void AlignVisual()
        {
            if (velocity.sqrMagnitude > .000001f)
                shellVisual.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        }

        void Update()
        {
            if(released||BattleGame.Instance==null||!BattleGame.Instance.Running)return;
            // Gameplay movement updates first. All projectile sweeps then use the same synced hitboxes.
            if(!IsMortar&&syncedFrame!=Time.frameCount)
            {
                Physics2D.SyncTransforms();
                syncedFrame=Time.frameCount;
            }
            TickFlight(Time.deltaTime);
        }

        void Tick(float delta)
        {
            if(!IsMortar)Physics2D.SyncTransforms();
            TickFlight(delta);
        }

        void TickFlight(float delta)
        {
            if (released || BattleGame.Instance==null || !BattleGame.Instance.Running) return;
            age+=delta;
            if(IsMissile && age>=missileLifetime){FinishFlight();return;}
            if(age>=SafetyLifetime){FinishFlight();return;}
            // Contact is at the shell's lower edge, rather than waiting for its center to sink below ground.
            if (transform.position.y - radius <= BattleGame.GroundHeight)
            {
                if (IsMortar) Detonate(new Vector2(transform.position.x, BattleGame.GroundHeight));
                else HitGround();
                return;
            }
            // Small exact ballistic steps keep curved sweeps accurate even on slow frames.
            float remainingTime = delta;
            bool stormBeacon = IsMissile && IsStormBeacon;
            while (remainingTime > 0)
            {
                float step = Mathf.Min(remainingTime, 1f / 120);
                bool launchingStraight = IsMissile && straightLaunchTime > 0;
                if (IsMissile)
                {
                    if (!stormBeacon && (LockedTarget == null || !LockedTarget.Alive || !LockedTarget.gameObject.activeInHierarchy || LockedTarget.Kind != missileTargetKind))
                        LockedTarget = BattleGame.Instance.FindTarget(transform.position, missileTargetKind, lockRange, true);
                    if (launchingStraight)
                    {
                        // Finish the straight launch before applying any steering in this frame.
                        step = Mathf.Min(step, straightLaunchTime);
                        straightLaunchTime -= step;
                    }
                    else if (LockedTarget != null)
                        velocity = Steer(velocity, (Vector2)LockedTarget.transform.position-(Vector2)transform.position, turnRate, step);
                }
                remainingTime -= step;
                if (stormBeacon)
                {
                    if (AdvanceStormBeacon(step, launchingStraight)) return;
                    continue;
                }
                Vector2 displacement = velocity * step + Vector2.down * (.5f * gravity * step * step);
                velocity += Vector2.down * (gravity * step);
                Vector2 offset = (Vector2)transform.position - launchOrigin;
                bool expired = (offset + displacement).sqrMagnitude >= maxRange * maxRange;
                if (expired && displacement.sqrMagnitude > 0)
                {
                    // Clip to a radius around the launch point, not the longer curved path length.
                    float b = Vector2.Dot(offset, displacement);
                    float c = offset.sqrMagnitude - maxRange * maxRange;
                    float fraction = (-b + Mathf.Sqrt(Mathf.Max(0, b * b - displacement.sqrMagnitude * c))) / displacement.sqrMagnitude;
                    displacement *= Mathf.Clamp01(fraction);
                }
                bool hitGround = displacement.y < 0 && transform.position.y + displacement.y - radius <= BattleGame.GroundHeight;
                if (hitGround)
                {
                    // Clip the sweep at first ground contact so fast rounds cannot tunnel below it
                    // or damage an enemy beyond the ground impact point.
                    float fraction = (transform.position.y - radius - BattleGame.GroundHeight) / -displacement.y;
                    displacement *= Mathf.Clamp01(fraction);
                }
                // Mortar shells pass through every unit; only the ground sweep can detonate them.
                if(!IsMortar)
                {
                    Physics2D.CircleCast(transform.position, radius, displacement.normalized, hitFilter, hits, displacement.magnitude);
                    float closest = float.PositiveInfinity;
                    EnemyEntity targetEnemy = null;
                    TankHitbox targetHull = null;
                    CommandoUnit targetCommando = null;
                    Vector2 impact = Vector2.zero;
                    foreach (var hit in hits)
                    {
                        if(hit.distance>=closest)continue;
                        EnemyEntity enemy=null;
                        TankHitbox hull=null;
                        CommandoUnit commando=null;
                        if(team==ProjectileTeam.Player)
                        {
                            if(!hit.collider.TryGetComponent(out enemy)||!enemy.Alive||enemy==piercedEnemy||cardVisited.Contains(enemy)
                                ||(enemy.Kind==EnemyKind.Ground&&(hit.point-launchOrigin).sqrMagnitude>groundHitRange*groundHitRange)
                                ||(IsMissile&&enemy.Kind!=missileTargetKind))continue;
                        }
                        else if(!hit.collider.TryGetComponent(out hull)&&(!hit.collider.TryGetComponent(out commando)||!commando.Active))continue;
                        closest=hit.distance;
                        targetEnemy=enemy;
                        targetHull=hull;
                        targetCommando=commando;
                        impact=hit.point;
                    }
                    if (IsFlak88 && team == ProjectileTeam.Player)
                        FindFlakAirburst(displacement, ref closest, ref targetEnemy, ref impact);
                    if (targetEnemy != null || targetHull != null || targetCommando!=null)
                    {
                        if (IsFlak88 && team == ProjectileTeam.Player && targetEnemy != null)
                        {
                            ChargeImpact(impact);
                            ResolveFlak88(targetEnemy, impact);
                            transform.position = impact;
                            FinishFlight();
                            return;
                        }
                        if (team == ProjectileTeam.Player)
                        {
                            ChargeImpact(impact);
                            DeployMissilePayload(impact);
                            // Capture flak recipients before the primary hit can remove enemies.
                            var flak = IsMissile && skillFamily==WeaponSkillFamily.AntiAirMissile && skillTier>=3
                                ? BattleGame.Instance.NearbyAirTargets(impact,targetEnemy,2,2) : null;
                            var direct=tankShot!=null?BattleGame.Instance.PrepareTankDirectHit(targetEnemy,Attack,tankShot):Attack;
                            if(crewBurstOwner!=null)direct=crewBurstOwner.PrepareIntegratedCrewHit(targetEnemy,direct);
                            var result=targetEnemy.ReceiveAttack(direct);
                            if(tankShot!=null)BattleGame.Instance.OnTankDirectHit(targetEnemy,Attack,tankShot,result);
                            if (ResolveCardHit(targetEnemy, impact, result)) { remainingTime += step; continue; }
                            if(crewBurstOwner!=null)crewBurstOwner.OnIntegratedSkillHit(targetEnemy,Attack,crewBurst,result);
                            if(IsMissile && skillFamily==WeaponSkillFamily.AntiTankMissile && skillTier>=3 && targetEnemy.Alive)
                                WeaponSkillEffect.SecondaryDetonation(targetEnemy,Attack);
                            if(flak!=null) foreach(var other in flak)
                                if(other!=null && other.Alive) { other.ReceiveAttack(Attack.Scaled(.3f)); BattleGame.Instance.Vfx.Impact(other.transform.position,false); }
                        }
                        else if(targetCommando!=null)targetCommando.ReceiveAttack(Attack);
                        else
                        {
                            var game=BattleGame.Instance;
                            if(game.TryInterceptProjectile(incoming,impact))
                            {
                                transform.position=impact;
                                Release();
                                return;
                            }
                            game.ReceiveAttack(Attack,1,incoming);
                        }
                        if(BattleGame.Instance.Vfx.Catalog!=null)BattleGame.Instance.Vfx.Impact(impact,heavyProjectile);
                        else BattleGame.Instance.Flash(impact, color, .22f);
                        if(released)return;
                        if(team==ProjectileTeam.Player && pierceRemaining)
                        {
                            pierceRemaining=false; piercedEnemy=targetEnemy;
                            // The tracer was 200%; its single secondary hit is 50% of a normal bullet.
                            Attack=Attack.Scaled(.25f);
                            if(tankShot!=null)tankShot=new TankShotContext{role=tankShot.role,salvo=tankShot.salvo};
                            // Repeat this short sweep, excluding the first collider, so overlapping
                            // or very close enemies in the same physics step cannot be skipped.
                            velocity-=Vector2.down*(gravity*step);
                            remainingTime+=step;
                            continue;
                        }
                        transform.position=impact;
                        FinishFlight();
                        return;
                    }
                }
                transform.position += (Vector3)displacement;
                if (hitGround && IsMortar) { Detonate(new Vector2(transform.position.x, BattleGame.GroundHeight)); return; }
                if (expired || hitGround)
                {
                    if (hitGround) HitGround();
                    else FinishFlight();
                    return;
                }
            }
            AlignVisual();
            if(trail==null||!trail.enabled)return;
            trailTimer -= delta;
            if (trailTimer <= 0)
            {
                trailTimer = .02f;
                trailCount = Mathf.Min(trailCount + 1, trailPointLimit);
                for (int i = trailCount - 1; i > 0; i--) trailPoints[i] = trailPoints[i - 1];
                trailPoints[0] = transform.position;
                trail.positionCount = trailCount;
                for (int i = 0; i < trailCount; i++) trail.SetPosition(i, trailPoints[i]);
            }
        }
    }
}
