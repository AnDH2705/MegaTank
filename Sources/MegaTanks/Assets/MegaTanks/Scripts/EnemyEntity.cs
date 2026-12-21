using UnityEngine;

namespace MegaTanks
{
    public enum EnemyKind { Ground, Flyer }

    public sealed class EnemyEntity : MonoBehaviour
    {
        public EnemyKind Kind { get; private set; }
        public int WaveNumber { get; private set; }
        public int Difficulty { get; private set; }
        public EnemyDefinition Data { get; private set; }
        public EnemyWeapon Weapon { get; private set; }
        public EnemyVehicleArtwork Artwork { get; private set; }
        public BossTank Boss { get; private set; }
        public BossTank CommandoOwner { get; set; }
        public CommandoArtwork CommandoArtwork { get; private set; }
        TrojanScrapCat carrier;
        bool UsesCommandoMovement => CommandoOwner != null || Data.melee;
        Vector2 commandoVelocity;
        bool diving;
        bool helicopterRangeEntered, helicopterDeparting;
        bool UsesHelicopterFlight => Data.id == "FlyingEnemyHelicopter1";
        Vector2 diveVelocity;
        float corpseTime;
        public int ScrapsReward => Data.baseScraps;
        public float Health { get; private set; }
        float baseMoveSpeed, bramSlowUntil, stunnedUntil;
        public bool Stunned => stunnedUntil > (BattleGame.Instance?.CrewCombatClock ?? 0);
        internal void Stun(float seconds)
        {
            stunnedUntil = BattleGame.Instance.CrewCombatClock + seconds;
            RankSkillCue.Show("Stunned", (Vector2)transform.position + Vector2.up, Color.yellow,.3f,seconds,transform);
        }
        public float Speed
        {
            get => baseMoveSpeed * (bramSlowUntil > (BattleGame.Instance?.CrewCombatClock ?? 0) ? .75f : 1f);
            private set => baseMoveSpeed=value;
        }
        internal void ApplyBramSlow()
        {
            bramSlowUntil=BattleGame.Instance.CrewCombatClock+2f;
            RankSkillCue.Cancel("Bram suppression",transform);
            RankSkillCue.Show("Bram suppression",transform.position,new Color(1f,.7f,.25f),.60f,2f,transform);
        }
        public bool Alive => Health > 0;
        public bool InWeaponRange => Boss != null ? Boss.AllWeaponsInRange : Weapon != null &&
            Vector2.Distance(transform.position, BattleGame.Instance.TankAimPoint) <= Data.weapon.range + .001f;
        public float ApproachDirection { get; private set; }
        public Vector2 Velocity
        {
            get
            {
                if (!Alive || Stunned || !BattleGame.Instance.Running) return Vector2.zero;
                if (UsesHelicopterFlight && (helicopterDeparting || (Weapon != null && Weapon.Ammo == 0)))
                    return Vector2.right * (ApproachDirection * Speed);
                if (diving) return diveVelocity;
                if (UsesCommandoMovement) return commandoVelocity;
                return (StoppingX - transform.position.x) * ApproachDirection > .0001f
                    ? Vector2.right * (ApproachDirection * Speed) : Vector2.zero;
            }
        }
        public float AdvanceInsideRange { get; private set; }
        public Vector2 PredictPosition(float seconds)
        {
            Vector2 position = transform.position, velocity = Velocity;
            Vector2 predicted = position + velocity * Mathf.Max(0, seconds);
            bool fliesThrough = UsesHelicopterFlight && (helicopterDeparting || (Weapon != null && Weapon.Ammo == 0));
            if (!diving && !fliesThrough && !UsesCommandoMovement)
            {
                if (velocity.x < 0) predicted.x = Mathf.Max(StoppingX, predicted.x);
                else if (velocity.x > 0) predicted.x = Mathf.Min(StoppingX, predicted.x);
            }
            return predicted;
        }
        float stoppingX;
        public float StoppingX
        {
            get => Boss != null ? transform.position.x + ApproachDirection * Boss.AdvanceDistanceNeeded
                : carrier != null ? BattleGame.Instance.TankAimPoint.x : stoppingX;
            private set => stoppingX = value;
        }
        float maxHealth;
        SpriteRenderer body;
        EnemyHealthBarUI healthBar;
        public EnemyHealthBarUI HealthBar=>healthBar;
        Color color;
        float hitUntil;

        public void Initialize(EnemyKind kind, int wave)
        {
            Initialize(BattleGame.Instance.EnemyDatabase.Get(kind).AtDifficulty(BattleGame.Instance.BattleDifficulty), wave, BattleGame.Instance.BattleDifficulty);
        }

        public void Initialize(EnemyDefinition definition, int wave, int difficulty=0)
            => Initialize(definition, wave, difficulty, null);

        internal void Initialize(EnemyDefinition definition, int wave, int difficulty, CommandoArtwork existingCommando)
        {
            definition=definition.Copy();Data = definition;
            Kind = definition.kind;
            WaveNumber = wave;
            Difficulty = difficulty;
            gameObject.name = definition.id;
            ApproachDirection = transform.position.x < BattleGame.Instance.TankAimPoint.x ? 1 : -1;
            maxHealth = definition.baseHealth;
            Health = maxHealth;
            Speed = definition.baseSpeed;
            bramSlowUntil=0;
            if(!Alive)return;
            Projectile2D.SetHitboxLayer(gameObject,ProjectileTeam.Enemy);
            color = definition.color;
            float healthY = .51f, artworkWidth=1.4f;
            Boss = GetComponent<BossTank>();
            if (Boss != null)
            {
                var bounds = Boss.BuildArtwork();
                var collider = gameObject.AddComponent<BoxCollider2D>();
                collider.offset = bounds.center; collider.size = bounds.size; collider.isTrigger = true;
                healthY = bounds.max.y; artworkWidth = bounds.size.x;
            }
            else if(definition.commandoPrefab!=null)
            {
                CommandoArtwork = existingCommando != null ? existingCommando : Instantiate(definition.commandoPrefab, transform, false);
                if (existingCommando != null)
                {
                    CommandoArtwork.transform.SetParent(transform, false);
                    var original = definition.commandoPrefab.transform;
                    CommandoArtwork.transform.SetLocalPositionAndRotation(original.localPosition, original.localRotation);
                    CommandoArtwork.transform.localScale = original.localScale;
                }
                CommandoArtwork.ResetVisual();
                CommandoArtwork.Face(ApproachDirection);
                if (existingCommando != null) CommandoArtwork.Advance(0);
                var collider=gameObject.AddComponent<BoxCollider2D>();collider.size=new Vector2(.65f,.9f);collider.isTrigger=true;
                healthY=.9f;artworkWidth=.9f;
            }
            else if (definition.artworkPrefab != null)
            {
                Artwork = Instantiate(definition.artworkPrefab, transform);
                Artwork.Attach(this, definition.ScaledArtworkWidth);
                carrier = Artwork.GetComponent<TrojanScrapCat>();
                carrier?.InitializeOccupants();
                var bounds = Artwork.OwnerLocalBounds;
                var collider = gameObject.AddComponent<BoxCollider2D>();
                collider.offset = bounds.center; collider.size = bounds.size; collider.isTrigger = true;
                healthY = bounds.max.y;
                artworkWidth = bounds.size.x;
            }
            else
            {
                body = ShapeFactory.Create(Kind.ToString(), transform, Vector2.zero, Vector2.one * .8f, color, Kind == EnemyKind.Ground, 10);
                if (Kind == EnemyKind.Flyer) body.transform.localRotation = Quaternion.Euler(0, 0, 45);
                ShapeFactory.Create("Core", transform, Vector2.zero, Vector2.one * .22f, new Color(.15f, .1f, .18f), true, 11);
                var collider = gameObject.AddComponent<CircleCollider2D>(); collider.radius = .46f; collider.isTrigger = true;
            }
            if (Kind == EnemyKind.Ground)
                GroundUnitShadow.Attach(gameObject, GetComponent<Collider2D>(), artworkWidth);
            float minimumAdvance = Mathf.Max(0, Mathf.Min(definition.advanceInsideRange.x, definition.advanceInsideRange.y));
            float maximumAdvance = Mathf.Max(minimumAdvance, Mathf.Max(definition.advanceInsideRange.x, definition.advanceInsideRange.y));
            AdvanceInsideRange = Random.Range(minimumAdvance, maximumAdvance);
            Vector2 target = BattleGame.Instance.TankAimPoint;
            float height = transform.position.y - target.y;
            float rangeEdgeX = target.x - ApproachDirection*Mathf.Sqrt(Mathf.Max(0, definition.weapon.range * definition.weapon.range - height * height));
            // Choose once per enemy so the destination stays stable while the tank idles.
            StoppingX = ApproachDirection>0 ? Mathf.Min(target.x,rangeEdgeX+AdvanceInsideRange) : Mathf.Max(target.x,rangeEdgeX-AdvanceInsideRange);
            var healthPrefab=BattleGame.Instance.EnemyDatabase.healthBarPrefab;
            if(healthPrefab==null)throw new System.InvalidOperationException("Assign EnemyHealthBar.prefab on the Enemy Data Manager.");
            healthBar=Instantiate(healthPrefab,transform,false);
            if(CommandoArtwork!=null)healthBar.ConfigureCommando(healthY,new Color(.96f,.37f,.4f),BattleGame.Instance.TankCamera);
            else healthBar.Configure(healthY,artworkWidth,color,BattleGame.Instance.TankCamera);
            if (Boss == null && carrier == null)
            {
                Weapon = gameObject.AddComponent<EnemyWeapon>();
                Weapon.Configure(this, definition.weapon);
            }
        }

        void Update()=>Tick(Time.deltaTime);
        public void Tick(float deltaTime)
        {
            var game = BattleGame.Instance;
            if(!Alive)
            {
                // The last kill ends combat immediately, but its death animation must
                // still finish during the wave break, camp approach or reward screen.
                if(CommandoArtwork!=null && !game.Paused)
                {
                    corpseTime-=Mathf.Max(0,deltaTime);
                    if(corpseTime<=0 || !game.Deployed)Destroy(gameObject);
                    else CommandoArtwork.Advance(deltaTime);
                }
                return;
            }
            if (!game.Running || Stunned) return;
            tracerRemaining = Mathf.Max(0, tracerRemaining - deltaTime);
            if (UsesHelicopterFlight)
            {
                if (TickHelicopter(deltaTime)) return;
            }
            else if (Kind == EnemyKind.Flyer && (diving || (Weapon != null && Weapon.ShotsFired > 0 && Weapon.Ammo == 0)))
            {
                diving = true;
                Weapon.enabled = false;
                Vector2 origin = transform.position;
                Vector2 impact = game.HullHitbox.ClosestHullPoint(origin);
                float diveSpeed = Mathf.Max(.5f, Speed * 2f);
                diveVelocity = (impact - origin).normalized * diveSpeed;
                Artwork?.FaceFlightDirection(diveVelocity);
                Vector2 next = Vector2.MoveTowards(origin, impact, diveSpeed * deltaTime);
                transform.position = new Vector3(next.x, next.y, transform.position.z);
                if (next == impact)
                {
                    // Apply impact before removing the last enemy so lethal crashes resolve as defeat.
                    game.DamageHull(Health,this);
                    Defeat(true);
                    return;
                }
            }
            else if(UsesCommandoMovement)
            {
                commandoVelocity=Vector2.zero;
                if(Weapon!=null&&Weapon.IsMelee)
                {
                    var body=GetComponent<Collider2D>();var target=CommandoMelee.PlayerTarget(game,body);
                    if(target!=null&&!(CommandoArtwork!=null&&CommandoArtwork.IsAttacking))
                    {
                        float direction=target.bounds.center.x-transform.position.x;if(Mathf.Abs(direction)>.0001f)ApproachDirection=direction<0?-1:1;
                        commandoVelocity=CommandoMelee.Approach(body,target,Speed,deltaTime);
                    }
                }
                else
                {
                    Vector2 target=game.TankAimPoint;
                    if(game.Commando!=null&&game.Commando.Active&&Vector2.Distance(transform.position,game.Commando.AimPoint)<Vector2.Distance(transform.position,target))target=game.Commando.AimPoint;
                    float direction=target.x-transform.position.x;ApproachDirection=direction<0?-1:1;
                    if(Vector2.Distance(transform.position,target)>Data.weapon.range)
                    {
                        Vector3 position=transform.position;position.x=Mathf.MoveTowards(position.x,target.x,Speed*deltaTime);
                        if(deltaTime>0)commandoVelocity=Vector2.right*((position.x-transform.position.x)/deltaTime);transform.position=position;
                    }
                }
            }
            else if ((StoppingX-transform.position.x)*ApproachDirection > 0)
            {
                Vector3 position = transform.position;
                position.x = Mathf.MoveTowards(position.x,StoppingX,Speed*deltaTime);
                transform.position = position;
            }
            if (carrier != null && carrier.InReleaseRange(GetComponent<Collider2D>(), game.HullHitbox.GetComponent<Collider2D>()))
            {
                Defeat(false);
                return;
            }
            carrier?.AnimateOccupants(Velocity.sqrMagnitude > .00001f, deltaTime);
            if (Boss != null) Boss.SetHitFlash(Time.time < hitUntil);
            else if (Artwork != null) Artwork.SetHitFlash(Time.time < hitUntil);
            else if(CommandoArtwork!=null){if(!CommandoArtwork.IsAttacking)CommandoArtwork.Face(ApproachDirection);CommandoArtwork.Locomotion(Velocity.sqrMagnitude>.00001f);CommandoArtwork.Advance(deltaTime);}
            else body.color = Time.time < hitUntil ? Color.white : color;
        }

        bool TickHelicopter(float deltaTime)
        {
            var game = BattleGame.Instance;
            helicopterDeparting |= Weapon != null && Weapon.Ammo == 0;
            if (helicopterDeparting)
            {
                Weapon.enabled = false;
                transform.position += Vector3.right * (ApproachDirection * Speed * Mathf.Max(0, deltaTime));
                var body = GetComponent<Collider2D>();
                // Use the current transform for the center; physics bounds may still reflect the previous simulation step.
                float trailingEdge = transform.TransformPoint(body.offset).x - ApproachDirection * body.bounds.extents.x;
                float edge = game.TankCamera.ViewportToWorldPoint(new Vector3(ApproachDirection < 0 ? 0 : 1, .5f, 0)).x;
                if (ApproachDirection < 0 ? trailingEdge < edge : trailingEdge > edge)
                {
                    // Escaping is not a kill: remove it from the wave without damage, rewards or an explosion.
                    Defeat(false);
                    if (game.EnemyCount == 0) game.Stage.OnWaveCleared();
                    return true;
                }
                return false;
            }
            if (!helicopterRangeEntered)
            {
                Vector2 target = game.TankAimPoint;
                float height = transform.position.y - target.y;
                float rangeEdge = target.x - ApproachDirection * Mathf.Sqrt(Mathf.Max(0, Data.weapon.range * Data.weapon.range - height * height));
                // Follow the current range edge until first entry, then keep one stable drift destination.
                StoppingX = (InWeaponRange ? transform.position.x : rangeEdge) + ApproachDirection * AdvanceInsideRange;
                helicopterRangeEntered = InWeaponRange;
            }
            Vector3 position = transform.position;
            position.x = Mathf.MoveTowards(position.x, StoppingX, Speed * Mathf.Max(0, deltaTime));
            transform.position = position;
            helicopterRangeEntered |= InWeaponRange;
            return false;
        }

        float tracerRemaining;
        public void MarkWithTracer() { tracerRemaining = 3; }
        public DamageResult ReceiveAttack(DamageAttack attack,float areaMultiplier=1)
        {
            if(!Alive)return new DamageResult(false,false,0,attack.DamageType);
            if(attack.TankWeapon)attack=attack.Scaled(BattleGame.Instance.MarkDamageMultiplier(this));
            if (tracerRemaining > 0 && attack.TankWeapon) attack = attack.WithBonuses(accuracy: 20);
            var result=CombatDamage.Resolve(attack,Data,areaMultiplier);
            if(!result.Hit)BattleGame.Instance.ShowDamageNumber(DamageNumberPosition,0,false,true);
            if(result.Hit&&attack.TankWeapon)BattleGame.Instance.RecordReconTankHit(this,result.Damage>=Health);
            Damage(result.Damage);return result;
        }

        Vector2 DamageNumberPosition => (Vector2)transform.position + Vector2.up * (Artwork != null ? Artwork.OwnerLocalBounds.max.y + .3f : .8f);

        // Direct HP loss remains available for scripted effects and debug helpers.
        public void Damage(float damage)
        {
            if (!Alive || damage <= 0) return;
            BattleGame.Instance.ShowDamageNumber(DamageNumberPosition, Mathf.Min(Health, damage));
            Health = Mathf.Max(0, Health - damage);
            hitUntil = Time.time + .07f;
            healthBar.SetHealth(Health / maxHealth);
            if (Alive) return;
            Defeat(true);
        }

        void Defeat(bool destroyed)
        {
            var game = BattleGame.Instance;
            Health = 0;
            carrier?.Release(this, game);
            GetComponent<Collider2D>().enabled = false;
            Boss?.RecallCommando();
            if(CommandoOwner!=null)CommandoOwner.OnCommandoDefeated(this);
            game.RemoveEnemy(this, destroyed);
            if(CommandoArtwork!=null)
            {
                healthBar.gameObject.SetActive(false);
                corpseTime=CommandoArtwork.Die();
                game.TrackEncounterTransient(gameObject);
                return;
            }
            if(destroyed && game.Vfx.Catalog!=null)
            {
                Vector2 origin=transform.position;
                if(Kind==EnemyKind.Ground)origin.y=BattleGame.GroundHeight;
                game.Vfx.Blast(origin,false,Kind==EnemyKind.Ground,Boss!=null?1.5f:1);
            }
            else if(destroyed) game.Flash(transform.position, color, .7f);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if(BattleGame.Instance!=null)BattleGame.Instance.ForgetEncounterTransient(gameObject);
        }
    }
}
