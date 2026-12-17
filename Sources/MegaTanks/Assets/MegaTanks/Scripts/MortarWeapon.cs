using UnityEngine;

namespace MegaTanks
{
    [System.Serializable]
    public sealed class MortarStats : WeaponCombatStats
    {
        [Min(1), InspectorName("Base Damage")] public float damage = 60;
        [Min(.1f),InspectorName("Base Reload Time")] public float reloadTime = 6;
        public float EffectiveReloadTime=>CalculateReloadTime(reloadTime,reloadSpeed);
        [Min(1)] public float range = 80;
        [Range(46, 85)] public float launchAngle = 70;
        [Min(.1f)] public float gravity = 12;
        [Min(0), InspectorName("Max Ammo")] public int reserveCapacity = 20;
        public Vector2 deviation = new Vector2(1, 3);
        [Min(0)] public float fullDamageRadius = 2.5f;
        [Min(0)] public float halfDamageRadius = 5;
        [Min(.05f)] public float shellWidth = .45f;
        public MortarStats Copy() => (MortarStats)MemberwiseClone();
    }

    public sealed class MortarWeapon : MonoBehaviour
    {
        MortarStats stats;
        MortarArtwork artwork;
        float cooldown;
        public MortarStats Stats => stats;
        public MortarDefinition Definition { get; private set; }
        Sprite projectileSprite;
        int mortarAmmo,mortarShots;
        public int BattleSalvosFired { get; private set; }
        public void ResetBattleSkills(){BattleSalvosFired=0;if(IsMissile)MissileLauncher.ResetBattleSkills();}
        public int SkillTier { get; private set; }
        public AutoTurret MissileLauncher { get; private set; }
        public GunDefinition MissileDefinition { get; private set; }
        public bool IsMissile => MissileDefinition != null;
        public int Ammo { get => IsMissile?MissileLauncher.Ammo:mortarAmmo; private set => mortarAmmo=value; }
        public int ReserveCapacity => IsMissile?MissileLauncher.ReserveCapacity:Mathf.Max(0,stats.reserveCapacity);
        public int ShotsFired { get => IsMissile?MissileLauncher.ShotsFired:mortarShots; private set => mortarShots=value; }
        public Vector2 LastIntendedTarget { get; private set; }
        public Vector2 LastAimPoint { get; private set; }
        public Vector2 LastLaunchVelocity { get; private set; }
        public void Configure(MortarArtwork visual, MortarDefinition definition, PlayerProgression progression = null, float crewDamage = 0,float reloadSpeedBonus=0,float accuracyBonus=0,CrewDefinition crewMember=null,PlayerTech tech=null)
        { MissileDefinition=null; artwork = visual; Definition = definition; stats = definition.stats.Copy(); stats.reloadSpeed+=Mathf.Max(0,reloadSpeedBonus); stats.accuracy+=Mathf.Max(0,accuracyBonus); if (progression != null) stats.damage = progression.Damage(definition); if(crewMember!=null)crewMember.ApplyWeapon(stats,progression!=null?progression.Get(crewMember).Level:1,progression!=null?progression.Get(crewMember).Stars:0); SkillTier=WeaponSkills.Tier(progression!=null?progression.Get(definition).Stars:0); WeaponSkills.Apply(definition,stats,progression!=null?progression.Get(definition).Stars:0); if(BattleGame.Instance!=null)BattleGame.Instance.ApplyAccessoryWeaponSkills(stats); tech?.ApplyWeapon(stats); projectileSprite = definition.projectileSprite; ResetWeapon(); }
        public void ConfigureMissile(GunArtwork visual,GunDefinition definition,PlayerProgression progression,float reloadBonus,float accuracyBonus,CrewDefinition crew,PlayerTech tech=null)
        {
            if(MissileLauncher==null)MissileLauncher=gameObject.AddComponent<AutoTurret>();
            MissileLauncher.enabled=false;MissileLauncher.BindArtwork(visual);MissileLauncher.Configure(definition,progression,0,reloadBonus,accuracyBonus,crew,tech);
            MissileDefinition=definition;stats=JsonUtility.FromJson<MortarStats>(JsonUtility.ToJson(MissileLauncher.Stats));
        }
        public void ResetWeapon()
        {
            ResetBattleSkills();
            if(IsMissile){MissileLauncher.ResetWeapon();return;}
            Ammo = Mathf.Max(0, stats.reserveCapacity); ShotsFired = 0; cooldown = 0; artwork.ResetVisual();
        }
        public void Resupply(float fraction)
        {
            if(IsMissile){MissileLauncher.Resupply(fraction);return;}
            Ammo = Mathf.Min(stats.reserveCapacity, Ammo + Mathf.CeilToInt(stats.reserveCapacity * Mathf.Max(0, fraction)));
        }
        internal bool TryRestoreOneRound()
        {
            if(IsMissile)return MissileLauncher.TryRestoreOneRound();
            if(Ammo>=ReserveCapacity)return false;
            Ammo++;
            return true;
        }
        internal void ShortenCurrentReload(float fraction)
        {
            if(IsMissile)MissileLauncher.ShortenCurrentReload(fraction);
            else cooldown*=1-Mathf.Clamp01(fraction);
        }

        public static float SampleDeviation(Vector2 limits)
        {
            float low = Mathf.Max(0, Mathf.Min(limits.x, limits.y));
            float high = Mathf.Max(low, Mathf.Max(limits.x, limits.y));
            return Random.Range(low, high) * (Random.value < .5f ? -1 : 1);
        }

        // Choose launch speed for a fixed steep angle rather than allowing the ordinary low-arc solver.
        public static bool TryHighArc(Vector2 origin, Vector2 destination, float angle, float gravity,
            out Vector2 velocity, out float flightTime)
        {
            velocity = Vector2.zero; flightTime = 0;
            if (gravity <= 0 || angle <= 45 || angle >= 90) return false;
            float dx = destination.x - origin.x;
            if (Mathf.Abs(dx) < .01f) return false;
            float horizontal = Mathf.Abs(dx), dy = destination.y - origin.y;
            float radians = angle * Mathf.Deg2Rad;
            float denominator = 2 * Mathf.Cos(radians) * Mathf.Cos(radians) * (horizontal * Mathf.Tan(radians) - dy);
            if (denominator <= 0) return false;
            float speed = Mathf.Sqrt(gravity * horizontal * horizontal / denominator);
            velocity = new Vector2(Mathf.Sign(dx) * speed * Mathf.Cos(radians), speed * Mathf.Sin(radians));
            flightTime = horizontal / Mathf.Abs(velocity.x);
            return true;
        }

        internal void AddCrewBonuses(CrewDefinition member, ProgressionState state)
        {
            if (IsMissile)
            {
                MissileLauncher.AddCrewBonuses(member, state);
                stats = JsonUtility.FromJson<MortarStats>(JsonUtility.ToJson(MissileLauncher.Stats));
            }
            else member.ApplyWeapon(stats, state.Level, state.Stars);
        }

        public static bool TryTargetedShot(Vector2 origin, EnemyEntity target, MortarStats tuning, float scatter,
            out Vector2 intended, out Vector2 aim, out Vector2 launch, out float flightTime)
        {
            intended = aim = launch = Vector2.zero; flightTime = 0;
            float angle = Mathf.Clamp(tuning.launchAngle, 46, 85), gravity = Mathf.Max(.1f, tuning.gravity);
            // Include scatter in the flight-time solve. Solve for first ground contact at the shell's lower edge.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                float time = 0;
                for (int i = 0; i < 40; i++)
                {
                    Vector2 predicted = target.PredictPosition(time);
                    float height = Mathf.Abs(predicted.y - BattleGame.GroundHeight);
                    float radius = Mathf.Max(0, tuning.fullDamageRadius);
                    if (height > radius) return false;
                    float horizontalRadius = Mathf.Sqrt(Mathf.Max(0, radius * radius - height * height));
                    // Leave room for simulation-step timing; the primary must fit inside the full circle, not just its X extent.
                    float offset = attempt == 0 ? Mathf.Clamp(scatter, -horizontalRadius * .9f, horizontalRadius * .9f) : 0;
                    intended = new Vector2(predicted.x, BattleGame.GroundHeight);
                    aim = intended + Vector2.right * offset;
                    if (!TryHighArc(origin, aim + Vector2.up * Projectile2D.HeavyCollisionRadius, angle, gravity, out launch, out flightTime)) return false;
                    if (Mathf.Abs(flightTime - time) < .0001f) break;
                    time = Mathf.Lerp(time, flightTime, .5f);
                }
                if (Vector2.Distance(aim, target.PredictPosition(flightTime)) <= tuning.fullDamageRadius) return true;
            }
            return false;
        }

        void Update()
        {
            var game = BattleGame.Instance;
            if (game == null || !game.Running || (this == game.Mortar && !game.IsWeaponManned(CrewRole.WeaponSpecialist))) return;
            if (IsMissile) { MissileLauncher.TickWeapon(); return; }
            cooldown = Mathf.Max(0, cooldown - Time.deltaTime);
            if (cooldown > 0 || Ammo <= 0) return;
            Vector2 origin = artwork.Muzzle.position;
            var target = game.FindMortarTarget(origin, stats.range, stats.halfDamageRadius, stats.fullDamageRadius);
            if (target == null) return;
            if (!TryTargetedShot(origin, target, stats, SampleDeviation(stats.deviation), out Vector2 intended, out Vector2 aim, out Vector2 launch, out _)) return;
            float gravity = Mathf.Max(.1f, stats.gravity);
            LastIntendedTarget = intended;
            LastAimPoint = aim; LastLaunchVelocity = launch;
            int ammoBefore=Ammo;
            bool ammoSpent=!game.PreserveNormalAmmo();
            if(ammoSpent)
            {
                Ammo--;
                if(Ammo==0&&game.TryEmergencyResupply(CrewRole.WeaponSpecialist))Resupply(.10f);
            }
            ShotsFired++;BattleSalvosFired++;
            cooldown=game.SkillReloadDuration(CrewRole.WeaponSpecialist,BattleSalvosFired,stats.EffectiveReloadTime);
            var shell = Projectile2D.Spawn("Mortar shell");
            shell.InitializeMortar(origin, launch, stats.damage, gravity, stats.fullDamageRadius, stats.halfDamageRadius, stats.shellWidth, projectileSprite, stats);
            shell.ConfigureWeaponSkills(Definition.skillFamily,SkillTier);
            shell.ConfigureBehaviorCards(Definition);
            var context=game.TankShot(CrewRole.WeaponSpecialist,BattleSalvosFired,true,true,target,origin,ammoBefore,ReserveCapacity,ammoSpent);shell.ConfigureTankShot(context);
            if(game.LegacyCrewTier(CrewRole.WeaponSpecialist)>=3&&BattleSalvosFired%3==0)
            {
                var copy=stats.Copy();var sprite=projectileSprite;
                RankSkillDelay.Schedule(.2f,()=>{
                    if(game.LegacyCrewTier(CrewRole.WeaponSpecialist)<3)return;
                    var echo=Projectile2D.Spawn("Mochi mortar echo");
                    echo.InitializeMortar(origin,launch,copy.damage,gravity,copy.fullDamageRadius,copy.halfDamageRadius,copy.shellWidth,sprite,copy);
                    echo.ConfigureTankShot(new TankShotContext{role=CrewRole.WeaponSpecialist,salvo=context.salvo,abilitySource=context.abilitySource,damageMultiplier=context.damageMultiplier*.5f});
                });
            }
            artwork.Fire();
            if(game.Vfx.Catalog==null)game.Flash(origin, new Color(1, .8f, .3f), .35f);
        }
    }
}
