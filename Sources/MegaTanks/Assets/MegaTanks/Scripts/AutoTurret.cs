using UnityEngine;

namespace MegaTanks
{
    public sealed partial class AutoTurret : MonoBehaviour
    {
        string displayName = "MG / AA";
        GunStats stats = new GunStats();
        float initialDamageBonus;
        public GunDefinition Definition { get; private set; }
        public GunStats Stats => stats;
        EnemyKind preferredTarget => stats.preferredTarget;
        float reloadTime => stats.EffectiveReloadTime*(TankSkillSource?BattleGame.Instance.TankSkillReloadMultiplier(SkillRole):1);
        bool TankSkillSource => BattleGame.Instance!=null&&(this==BattleGame.Instance.MainGun||this==BattleGame.Instance.MachineGun||this==BattleGame.Instance.Mortar?.MissileLauncher);
        CrewRole SkillRole => this==BattleGame.Instance?.MainGun?CrewRole.Gunner:this==BattleGame.Instance?.MachineGun?CrewRole.SubGunner:CrewRole.WeaponSpecialist;
        int salvoSize => stats.salvoSize;
        float shotDelay => stats.shotDelay;
        float range => stats.range;
        float projectileSpeed => stats.projectileSpeed;
        float projectileGravity => stats.gravity;
        public float MaxRange => range;
        [SerializeField, Min(0), Tooltip("Minimum forward distance from the mount for the player's Main Gun and Anti Air. Close targets are left to the commando.")]
        float minimumForwardRange = 2.5f;
        public float MinimumRange => BattleGame.Instance != null &&
            (this == BattleGame.Instance.MainGun || this == BattleGame.Instance.MachineGun)
            ? minimumForwardRange : 0;
        public float ProjectileGravity => projectileGravity;
        [SerializeField] GunArtwork artwork;
        public GunArtwork Artwork => artwork;
        public string DisplayName => displayName;
        public float DamagePerShot => new DamageAttack(stats.damage,stats).WeaponDamage;
        public float ReloadTime => reloadTime;
        public float BaseReloadTime=>stats.reloadTime;
        public float ReloadSpeed=>stats.reloadSpeed;
        public int SalvoSize => salvoSize;
        public float ShotDelay => shotDelay;
        public int ShotsFired { get; private set; }
        public int Ammo { get; private set; }
        public int ReserveCapacity { get; private set; }
        public event System.Action<float> ShotFired;
        public EnemyEntity Target { get; private set; }
        public float CooldownFraction => Mathf.Clamp01(cooldown / (shotsRemaining + freeShotsRemaining > 0 ? shotDelay : reloadTime));
        float cooldown;
        float aimDelay;
        int shotsRemaining, freeShotsRemaining;
        public int SkillTier { get; private set; }
        public int BattleBulletsFired { get; private set; }
        public int BattleSalvosFired { get; private set; }
        public int NormalBulletsFired { get; private set; }
        public void ResetBattleSkills() { BattleBulletsFired=NormalBulletsFired=0; BattleSalvosFired=0; shotsRemaining=0; freeShotsRemaining=0; ResetTesla(); }
        Color shotColor;

        public void BindArtwork(GunArtwork visual) { artwork = visual; artwork.ResetVisual(); }

        public void Configure(GunDefinition definition, PlayerProgression progression = null, float crewDamage = 0,float reloadSpeedBonus=0,float accuracyBonus=0,CrewDefinition crewMember=null,PlayerTech tech=null)
        {
            Definition = definition;
            displayName = definition.displayName;
            stats = definition.stats.Copy();
            stats.reloadSpeed+=Mathf.Max(0,reloadSpeedBonus);
            stats.accuracy+=Mathf.Max(0,accuracyBonus);
            if (progression != null) stats.damage = progression.Damage(definition);
            if(crewMember!=null)crewMember.ApplyWeapon(stats,progression!=null?progression.Get(crewMember).Level:1,progression!=null?progression.Get(crewMember).Stars:0);
            SkillTier = WeaponSkills.Tier(progression != null ? progression.Get(definition).Stars : 0);
            WeaponSkills.Apply(definition, stats, progression != null ? progression.Get(definition).Stars : 0);
            if(TankSkillSource)BattleGame.Instance.ApplyAccessoryWeaponSkills(stats);
            tech?.ApplyWeapon(stats);
            initialDamageBonus = stats.damageBonus;
            ReserveCapacity = Mathf.Max(0, stats.reserveCapacity);
            shotColor = stats.heavyProjectile ? new Color(1, .72f, .28f) : new Color(.34f, .91f, 1);
            ResetWeapon();
        }

        public void Configure(string label, EnemyKind priority, float reload, float hitDamage, int shotsPerSalvo, float delayBetweenShots, float maximumRange, float gravity)
        {
            displayName = label;
            stats = stats.Copy();
            stats.preferredTarget = priority;
            stats.reloadTime = Mathf.Max(.02f, reload);
            stats.damage = hitDamage;
            initialDamageBonus = stats.damageBonus;
            stats.salvoSize = Mathf.Max(1, shotsPerSalvo);
            stats.shotDelay = Mathf.Max(.01f, delayBetweenShots);
            stats.range = Mathf.Max(1, maximumRange);
            stats.gravity = Mathf.Max(0, gravity);
            if (Definition == null) stats.heavyProjectile = priority == EnemyKind.Ground;
            shotColor = stats.heavyProjectile ? new Color(1, .72f, .28f) : new Color(.34f, .91f, 1);
            ResetWeapon();
        }

        public void ResetWeapon()
        {
            cooldown = 0; shotsRemaining = 0; freeShotsRemaining = 0; ResetBattleSkills(); ShotsFired = 0; Target = null;
            aimDelay=0; heatShots=0; lastHeatShot=float.NegativeInfinity;
            Ammo = ReserveCapacity;
            stats.damageBonus = initialDamageBonus;
            if (artwork != null) artwork.ResetVisual();
        }

        public void ConfigureAmmunition(int capacity) { stats.reserveCapacity = ReserveCapacity = Mathf.Max(0, capacity); Ammo = ReserveCapacity; }
        public bool TryConsumeRound() { if (Ammo <= 0) return false; Ammo--; return true; }
        internal bool TryRestoreOneRound() { if(Ammo>=ReserveCapacity)return false; Ammo++; return true; }
        public void Resupply(float fraction) { Ammo = Mathf.Min(ReserveCapacity, Ammo + Mathf.CeilToInt(ReserveCapacity * Mathf.Max(0, fraction))); }
        internal void ShortenCurrentReload(float fraction)
        {
            if(shotsRemaining==0&&freeShotsRemaining==0)cooldown*=1-Mathf.Clamp01(fraction);
        }
        public void IncreaseDamage(float fraction) { stats.damageBonus += 100*Mathf.Max(0,fraction); }

        internal void AddCrewBonuses(CrewDefinition member, ProgressionState state)
        {
            float previous = stats.damageBonus;
            member.ApplyWeapon(stats, state.Level, state.Stars);
            if(Definition!=null && Definition.skillFamily==WeaponSkillFamily.AntiTankMissile && SkillTier>=2)
                stats.damageBonus=previous+(stats.damageBonus-previous)*1.25f;
            initialDamageBonus += stats.damageBonus - previous;
        }

        void Update() => TickWeapon();

        public void TickWeapon()
        {
            BattleGame game = BattleGame.Instance;
            if (game == null) return;
            if ((this == game.MainGun && !game.IsWeaponManned(CrewRole.Gunner))
                || (this == game.MachineGun && !game.IsWeaponManned(CrewRole.SubGunner))
                || (this == game.Mortar?.MissileLauncher && !game.IsWeaponManned(CrewRole.WeaponSpecialist)))
            {
                if (Target != null) artwork.ResetVisual();
                ResetTeslaCharge();
                Target = null;
                return;
            }
            if (game.Running) cooldown = Mathf.Max(0, cooldown - Time.deltaTime);
            var previousTarget=Target;
            float flyerRange=TankSkillSource?game.FlyerRangeMultiplier(SkillRole):1f;
            Target = game.FindTarget(transform.position, preferredTarget, range, stats.RequiresPreferredTarget,flyerRange,MinimumRange);
            if (stats.fireMode == GunFireMode.Tesla && Target != teslaTarget) ResetTeslaCharge();
            if (Target == null)
            {
                if(!ReferenceEquals(previousTarget,null))artwork.ResetVisual();
                return;
            }
            if (!game.Running) return;
            artwork.SelectBarrel(stats.fireMode == GunFireMode.TwinAutocannon || stats.fireMode == GunFireMode.QuadAA ? BattleBulletsFired : 0);
            // Compensate for gravity and enemy movement from the rotating artwork's actual muzzle.
            if (stats.homingMissile) artwork.Aim(Vector2.up);
            else if (stats.fireMode == GunFireMode.Tesla) artwork.Aim((Vector2)(Target.transform.position - artwork.Muzzle.position));
            else if(!AimBallistic(previousTarget!=Target))return;
            if (cooldown > 0) return;
            bool free = shotsRemaining == 0 && freeShotsRemaining > 0;
            if(!free&&Ammo<=0)return;
            int ammoBefore=Ammo;
            bool ammoSpent=false;
            if(!free&&!(TankSkillSource&&game.PreserveNormalAmmo()))
            {
                if(!TryConsumeRound())return;
                ammoSpent=true;
                if(TankSkillSource&&Ammo==0&&game.TryEmergencyResupply(SkillRole))Resupply(.10f);
            }
            // Preserve partial salvos while reacquiring. Bonus rounds never advance the salvo counter.
            if (shotsRemaining == 0 && !free)
            {
                shotsRemaining = salvoSize;
                BattleSalvosFired++;
                if (Definition != null && Definition.skillFamily == WeaponSkillFamily.Gatling && SkillTier >= 3 && BattleSalvosFired % 4 == 0)
                    freeShotsRemaining = salvoSize;
            }
            if (free) freeShotsRemaining--; else shotsRemaining--;
            bool leading=!free&&shotsRemaining==salvoSize-1;
            cooldown = shotsRemaining + freeShotsRemaining > 0 ? shotDelay : TankSkillSource?BattleGame.Instance.SkillReloadDuration(SkillRole,BattleSalvosFired,stats.EffectiveReloadTime):reloadTime;
            FireProjectile(!free,leading,ammoBefore,ammoSpent,Target.Kind==EnemyKind.Flyer?range*flyerRange:range);
            if (Definition != null && Definition.skillFamily == WeaponSkillFamily.Cannon && SkillTier >= 3 && Random.value < .25f)
                FireProjectile(false,false,ammoBefore,false,range); // One immediate free shot, without another bonus roll.
            if (TankSkillSource && shotsRemaining + freeShotsRemaining == 0)
                ShortenCurrentReload(BattleGame.Instance.AbilityReloadCut(SkillRole,BattleSalvosFired));
            artwork.Fire(stats.heavyProjectile);
            ShotFired?.Invoke(Time.time);
        }

        bool AimBallistic(bool targetChanged)
        {
            aimDelay-=Time.deltaTime;
            if(cooldown>0&&!targetChanged&&aimDelay>0)return true;
            aimDelay=Ballistics2D.VisualAimInterval;
            Vector2 target=Target.transform.position, velocity=Target.Velocity;
            for(int i=0;i<5;i++)
            {
                Vector2 muzzle=(Vector2)artwork.Muzzle.position+artwork.FireDirection*.04f;
                if(!Ballistics2D.TryIntercept(muzzle,target,velocity,projectileSpeed,projectileGravity,out var launch))return false;
                artwork.Aim(launch);
                Vector2 adjusted=(Vector2)artwork.Muzzle.position+artwork.FireDirection*.04f;
                if((adjusted-muzzle).sqrMagnitude<Ballistics2D.MuzzleConvergenceSquared)break;
            }
            return true;
        }

        float lastHeatShot; int heatShots;
        void FireProjectile(bool normal,bool leading,int ammoBefore,bool ammoSpent,float shotRange, bool swarmCopy = false)
        {
            if (!swarmCopy) { ShotsFired++; BattleBulletsFired++; }
            if(normal)NormalBulletsFired++;
            if (stats.fireMode == GunFireMode.Tesla) { FireTesla(normal, leading); return; }
            bool tracer = Definition != null && Definition.skillFamily == WeaponSkillFamily.MachineGun && SkillTier >= 2 && BattleBulletsFired % 5 == 0;
            Vector2 direction = stats.homingMissile ? Vector2.up : artwork.FireDirection;
            Vector2 origin = (Vector2)artwork.Muzzle.position + direction * .04f;
            if (swarmCopy) origin += Vector2.right * Random.Range(-.2f,.2f);
            var shell = Projectile2D.Spawn(displayName + (tracer ? " tracer" : " shell"));
            if (stats.homingMissile) shell.InitializeMissile(origin, direction, stats, Target);
            else shell.Initialize(origin, direction, projectileSpeed, stats.damage, tracer ? Color.yellow : shotColor, stats.heavyProjectile, shotRange, projectileGravity,
                ProjectileTeam.Player, stats.projectileSprite, stats.projectileWidth, false, stats);
            if (TankSkillSource)
            {
                var game = BattleGame.Instance; shell.ConfigureBehaviorCards(Definition);
                if (game.HasBehavior(Definition, CardBehavior.Heat)) { heatShots = Time.time-lastHeatShot > 2 ? 1 : Mathf.Min(10, heatShots+1); lastHeatShot=Time.time; shell.ScaleCardDamage(1 + heatShots*.05f); }
                if (!swarmCopy && game.HasBehavior(Definition, CardBehavior.Swarm)) { FireProjectile(false,false,ammoBefore,false,shotRange,true); FireProjectile(false,false,ammoBefore,false,shotRange,true); shell.ScaleCardDamage(.5f); }
                if (swarmCopy) shell.ScaleCardDamage(.5f);
            }
            if(shotRange>range)shell.LimitGroundHitRange(range);
            if (stats.fireMode == GunFireMode.Flak88) shell.ConfigureFlak88(stats);
            shell.ConfigureWeaponSkills(Definition != null ? Definition.skillFamily : WeaponSkillFamily.None, SkillTier, tracer);
            if(TankSkillSource)
            {
                var game=BattleGame.Instance;var context=game.TankShot(SkillRole,BattleSalvosFired,normal,leading,Target,transform.position,ammoBefore,ReserveCapacity,ammoSpent);shell.ConfigureTankShot(context);
                if(normal&&SkillRole==CrewRole.SubGunner&&game.LegacyCrewTier(SkillRole)>=3&&NormalBulletsFired%8==0)
                {
                    foreach(var other in game.SkillTargets(transform.position,Target,range,2,false,stats.homingMissile,stats.preferredTarget))
                    {
                        if(!Ballistics2D.TryIntercept(origin,other.transform.position,other.Velocity,projectileSpeed,projectileGravity,out var launch))continue;
                        var side=Projectile2D.Spawn("Ember side round");
                        side.Initialize(origin,launch,projectileSpeed,stats.damage*.5f,Color.cyan,false,range,projectileGravity,ProjectileTeam.Player,stats.projectileSprite,stats.projectileWidth,false,stats);
                        side.ConfigureTankShot(new TankShotContext{role=SkillRole,salvo=BattleSalvosFired,abilitySource=context.abilitySource,damageMultiplier=context.damageMultiplier});
                    }
                }
                if(normal&&leading&&SkillRole==CrewRole.WeaponSpecialist&&game.LegacyCrewTier(SkillRole)>=3&&BattleSalvosFired%3==0)
                {
                    var copy=stats.Copy();var target=Target;
                    RankSkillDelay.Schedule(.2f,()=>{
                        if(game.LegacyCrewTier(CrewRole.WeaponSpecialist)<3)return;
                         var echo=Projectile2D.Spawn("Mochi missile echo");
                        echo.InitializeMissile(origin,direction,copy,target);
                        echo.ConfigureTankShot(new TankShotContext{role=CrewRole.WeaponSpecialist,salvo=context.salvo,abilitySource=context.abilitySource,damageMultiplier=context.damageMultiplier*.5f});
                    });
                }
            }
        }
    }
}
