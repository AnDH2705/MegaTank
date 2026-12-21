using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public enum TankStance { Defensive, Aggressive }

    [DefaultExecutionOrder(-100)]
    public sealed partial class BattleGame : MonoBehaviour
    {
        public static BattleGame Instance { get; private set; }
        [Header("Player configuration")]
        [SerializeField] TankDefinition tankDefinition;
        [SerializeField] WeaponLoadout startingLoadout;
        public TankDefinition TankProfile => tankDefinition;
        public const string SelectedTankSaveKey="MegaTanks.SelectedTank";
        public WeaponLoadout StartingLoadout => startingLoadout;
        public BossEncounterSettings BossSettings => (Stage != null ? Stage.Definition : stageDefinition)?.boss;
        public BossTankProfile BossProfile => BossSettings?.template;
        TankStats tankStats = new TankStats();
        public TankStats BaseTankStats => tankStats;
        [Header("Cards and shop")]
        [SerializeField] CardCatalog cardCatalog;
        public CardRewardSystem Rewards { get; private set; }
        [Header("Stage progression")]
        [SerializeField] StageDefinition stageDefinition;
        public StageProgression Stage { get; private set; }
        [Header("Battle backgrounds")]
        [SerializeField] BattleBackgroundCatalog backgroundCatalog;
        [Header("Battle effects")]
        [SerializeField] BattleVfxCatalog battleVfxCatalog;
        public BattleVfx Vfx { get; private set; }
        public BattleBackgroundController Backgrounds { get; private set; }
        public MortarWeapon Mortar { get; private set; }
        public float TankAdvanceSpeed => AdvanceSpeed(AdvancingInCombat);
        float AdvanceSpeed(bool advancingInCombat)
        {
            float speed = tankStats.advanceSpeed;
            if (speed <= 0) return speed;
            if (LegacyCrewTier(CrewRole.Driver) >= 1) speed *= 1.10f;
            if (advancingInCombat && CrewTier(CrewRole.Driver,CrewSkillFamily.Jun) >= 1) speed *= 1.15f;
            if (advancingInCombat && ArmorTier(ArmorSkillFamily.TrackGuard) >= 1) speed *= 1.10f;
            return speed;
        }
        public float ReloadSpeedBonus=>Equipment!=null?Equipment.ReloadSpeedBonus(Progression):0;
        public float AccuracyBonus=>Equipment!=null?Equipment.AccessoryBonus(AccessoryBonusType.Accuracy,Progression):0;
        public float EvasionBonus=>Equipment!=null?Equipment.AccessoryBonus(AccessoryBonusType.Evasion,Progression):0;
        public TankStance Stance { get; private set; } = TankStance.Aggressive;
        Vector2 tankVelocity;
        Vector3 tankStartPosition;
        public Vector2 TankVelocity => Stage?.Mode == StageMode.ApproachingEvent || Stage?.Mode == StageMode.Advancing
            || (Running && Stance == TankStance.Aggressive) ? tankVelocity : Vector2.zero;
        internal float TankTravelThisFrame { get; private set; }
        public bool AllWeaponsInRange => FindTarget(MachineGun.transform.position, EnemyKind.Flyer, MachineGun.MaxRange,flyerRangeMultiplier:FlyerRangeMultiplier(CrewRole.SubGunner)) != null
            && FindTarget(MainGun.transform.position, EnemyKind.Ground, MainGun.MaxRange) != null
            && (Mortar.IsMissile?FindTarget(Artwork.MissilePack.transform.position,Mortar.MissileDefinition.stats.preferredTarget,Mortar.Stats.range,Mortar.MissileDefinition.stats.RequiresPreferredTarget)!=null:
                 HasMortarTarget(Artwork.Mortar.Muzzle.position, Mortar.Stats.range, Mortar.Stats.fullDamageRadius));
        // Enemy cannon art and legacy projectile helpers still share the equipped cannon's visual.
        public Sprite CannonProjectileSprite => MainGun != null ? MainGun.Stats.projectileSprite : startingLoadout.cannon.stats.projectileSprite;
        public float CannonProjectileWidth => MainGun != null ? MainGun.Stats.projectileWidth : startingLoadout.cannon.stats.projectileWidth;
        [Header("Enemy approach")]
        [SerializeField] EnemyDataManager enemyDataManager;
        public EnemyDataManager EnemyDatabase => enemyDataManager;
        public int BattleDifficulty { get; private set; }
        readonly Dictionary<string,EnemyDefinition> battleEnemyStats=new Dictionary<string,EnemyDefinition>();
        readonly List<EnemyDefinition> groundWaveEnemies = new List<EnemyDefinition>();
        readonly List<EnemyDefinition> flyingWaveEnemies = new List<EnemyDefinition>();
        EnemyDefinition waveCarrier;
        public TankHitbox HullHitbox { get; private set; }
        public Vector2 TankAimPoint => HullHitbox.AimPoint;
        [SerializeField, Min(1), Tooltip("Horizontal distance from the tank anchor to the front of each wave.")] float enemySpawnDistance = 90;
        public float EnemySpawnDistance => enemySpawnDistance;
        [SerializeField, Tooltip("Flying enemy lanes stay below the top battle HUD.")] float flyingEnemyHeight=2.1f;
        [SerializeField, Min(0)] float flyingEnemyLaneSpacing=.45f;
        internal float FlyingEnemyHeight => flyingEnemyHeight - BattleCameraDrop;
        // Enemies spawn ahead of the right-facing tank; Aggressive advances toward them.
        public float EnemySpawnDirection => 1;
        public Camera TankCamera => battleCamera;
        public BattleCameraPan CameraPan { get; private set; }
        [SerializeField, Range(.1f,.4f), Tooltip("Tank spawn position across the battle view at stage start. 0 is the left edge.")]
        float tankStartViewportX=.18f;
        public float TankStartViewportX => tankStartViewportX;
        [Header("Tank artwork")]
        [SerializeField] TankArtwork tankArtworkPrefab;
        [SerializeField, Tooltip("Default tank anchor, including the approved 2-unit downward adjustment.")]
        Vector3 tankSpawnPosition=new Vector3(-7.3f,-4.483333f,0);
        public Vector3 TankSpawnPosition => tankSpawnPosition;
        float tankScale => tankStats.scale;
        public const float ReferenceWidth = 1920;
        public const float ReferenceHeight = 1080;
        public const float GroundHeight = -5.05f;
        // Backdrop placement stays fixed while gameplay entities use the lowered ground lane.
        public const float SceneryGroundHeight = -3.05f;
        public const float SceneryCameraY = -.05f;
        // Reserve the bottom 16% for the skill row and a margin below the tracks.
        const float BattleCameraDrop = 1.1f;
        public sealed class DamageNumber
        {
            public Vector2 Position { get; internal set; }
            public float Amount { get; internal set; }
            public float Age { get; internal set; }
            public bool IsTank { get; internal set; }
            public bool IsMiss { get; internal set; }
            public string DisplayText => IsMiss ? "Miss" : "-" + Mathf.FloorToInt(Amount);
        }
        readonly List<DamageNumber> damageNumbers = new List<DamageNumber>();
        public IReadOnlyList<DamageNumber> DamageNumbers => damageNumbers;
        public const float DamageNumberLifetime = 1.1f;
        public TankArtwork Artwork { get; private set; }
        public AutoTurret MachineGun { get; private set; }
        public AutoTurret MainGun { get; private set; }
        public bool Running => deployed && !paused && !OnboardingDialogueOpen && !UpgradeRevealOpen && Hull > 0 && (Rewards == null || !Rewards.IsOpen)
            && (Stage == null || Stage.Mode == StageMode.Combat);
        float BaseHull => tankStats.maxHull;
        public float StartingMaxHull => BaseHull;
        public float Hull { get; private set; } = 100;
        public float MaxHull { get; private set; } = 100;
        public int Score { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public int RunId { get; private set; }
        public int Wave { get; private set; }
        public int EnemyCount => enemies.Count;
        public bool Paused => paused;
        public bool Deployed => deployed;
        public PlayerUnlocks Unlocks { get; private set; }
        public PlayerEquipment Equipment { get; private set; }
        public PlayerCrew Crew { get; private set; }
        public CommandoUnit Commando { get; private set; }
        public IReadOnlyList<CommandoUnit> AlliedCrew => alliedCrew;
        readonly List<CommandoUnit> alliedCrew = new List<CommandoUnit>();
        public LocalGachaService Gacha { get; private set; }
        public PlayerWallet Wallet { get; private set; }
        public PlayerProgression Progression { get; private set; }
        public PlayerTech Tech { get; private set; }
        public StageCompletionRewards StageRewards { get; private set; }
        public CanvasGameUI UI { get; private set; }
        [SerializeField] FrontendCatalog frontendCatalog;
        public FrontendCatalog Frontend => frontendCatalog;
        readonly List<EnemyEntity> enemies = new List<EnemyEntity>();
        readonly List<FlashEffect> effects = new List<FlashEffect>();
        Transform scenery;
        Camera battleCamera;
        bool deployed, paused;
        float lastVibration=-1;
        int best;

        readonly Color navy = new Color(.035f, .065f, .105f);

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            best = PlayerPrefs.GetInt("MegaTanks.Best2D", 0);
            Physics2D.queriesHitTriggers = true;
            LocalGachaTransaction.Recover();
            Wallet = new PlayerWallet();
            Crew = new PlayerCrew(frontendCatalog?.crew, assignStarterGunner: true);
            Progression = new PlayerProgression(frontendCatalog, Wallet);
            StageRewards = new StageCompletionRewards(Wallet, crew: Crew, progression: Progression);
            Tech = new PlayerTech(Resources.Load<TechTreeDefinition>("TechTree"), Wallet,
                () => StageRewards.AccountProgress.Level, purchasesEnabled: () => !deployed && UI != null && UI.TechUnlocked);
            Unlocks = new PlayerUnlocks(StageRewards, startingLoadout, frontendCatalog, () => tankDefinition);
            Gacha = LocalGachaService.Create(frontendCatalog, Wallet, Progression, Unlocks, Crew, () => !deployed && UI != null && UI.SuppliesUnlocked);
            Crew.Availability = Unlocks.IsUnlocked;
            Progression.IsAvailable = item => item is CrewDefinition member ? Crew.IsAvailable(member) : Unlocks.IsUnlocked(item);
            if (frontendCatalog?.tanks != null)
                foreach (var starter in frontendCatalog.tanks)
                    if (starter != null && Unlocks.IsUnlocked(starter)) { tankDefinition = starter; break; }
            string savedTank=PlayerPrefs.GetString(SelectedTankSaveKey,"");
            if(frontendCatalog!=null&&frontendCatalog.tanks!=null)
                foreach(var tank in frontendCatalog.tanks)
                    if(tank!=null&&tank.id==savedTank&&Unlocks.IsUnlocked(tank)){tankDefinition=tank;break;}
            BuildScene();
            Equipment = new PlayerEquipment(startingLoadout, frontendCatalog, Unlocks.IsUnlocked, Unlocks.IsSlotOpen);
            Equipment.ConfigureTank(tankDefinition);
            RefreshEquipmentArtwork();

            Crew.Changed+=RefreshTankLoadoutStats;
            Tech.Changed+=RefreshTankLoadoutStats;
            Commando = CreateCrewUnit(CrewRole.Commando);
            CreateCrewUnit(CrewRole.Gunner);
            CreateCrewUnit(CrewRole.SubGunner);
            CreateCrewUnit(CrewRole.WeaponSpecialist);
            CreateCrewUnit(CrewRole.Driver);
            RefreshTankLoadoutStats();
            UI = CanvasGameUI.Create(this);
            ShowPendingHomeUpgrade();
        }

        CommandoUnit CreateCrewUnit(CrewRole role)
        {
            var unit = new GameObject("Crew " + role).AddComponent<CommandoUnit>();
            unit.transform.SetParent(transform, false);
            unit.Configure(this, role);
            alliedCrew.Add(unit);
            return unit;
        }

        internal CrewDefinition CommandoStatsSource()
        {
            var equipped = ActiveCrew(CrewRole.Commando);
            if (equipped != null && equipped.UsesLegacySkills) return equipped;
            var members = Frontend?.crew?.members;
            return members == null ? null : System.Array.Find(members, member => member != null && member.role == CrewRole.Commando && member.UsesLegacySkills);
        }

        internal bool CanDeployCrew(CrewRole role)
        {
            if (!IsWeaponSlotOpen(role)) return false;
            switch (role)
            {
                case CrewRole.Gunner: return MainGun.Ammo <= 0;
                case CrewRole.SubGunner: return MachineGun.Ammo <= 0;
                case CrewRole.WeaponSpecialist: return Mortar.Ammo <= 0;
                case CrewRole.Driver: return StoppedInBossWeaponRange();
                default: return true;
            }
        }

        bool StoppedInBossWeaponRange()
        {
            if (Stage.Current?.type != StageNodeType.Boss || TankVelocity.sqrMagnitude > .0001f) return false;
            foreach (var enemy in enemies)
            {
                if (enemy == null || !enemy.Alive || enemy.Boss == null || !enemy.gameObject.activeInHierarchy) continue;
                Vector2 target = enemy.transform.position;
                return InWeaponRange(target, MainGun.transform.position, MainGun.MaxRange)
                    && InWeaponRange(target, MachineGun.transform.position, MachineGun.MaxRange)
                    && InWeaponRange(target, Artwork.Mortar.Muzzle.position, Mortar.Stats.range);
            }
            return false;
        }

        static bool InWeaponRange(Vector2 target, Vector2 origin, float range)
            => range > 0 && (target - origin).sqrMagnitude <= range * range;

        public TankStats CalculateTankStats(ArmorDefinition armor,ArmorDefinition secondArmor=null)
        {
            var result = tankDefinition.stats.Copy();
            if (armor != null) armor.ApplyTo(result, Progression != null ? Progression.ArmorHP(armor) : armor.hp);
            if(secondArmor!=null&&tankDefinition.ArmorSlots>1&&secondArmor!=armor)
                secondArmor.ApplyTo(result,Progression!=null?Progression.ArmorHP(secondArmor):secondArmor.hp);
            var driver=ActiveCrew(CrewRole.Driver);
            if(driver!=null)driver.ApplyHull(result,Progression!=null?Progression.Get(driver).Level:1,Progression!=null?Progression.Get(driver).Stars:0);
            ApplyArmorSkillStats(result,armor,tankDefinition.ArmorSlots>1&&secondArmor!=armor?secondArmor:null);
            Tech?.ApplyTank(result);
            return result;
        }
        TankStats EquippedTankStats()
        {
            var result=CalculateTankStats(Equipment?.Armor,Equipment!=null&&Equipment.ArmorSlotCount>1?Equipment.SecondArmor:null);
            result.evasion+=EvasionBonus;return result;
        }
        public void RefreshTankLoadoutStats()
        {
            if (deployed) return;
            tankStats = EquippedTankStats();
            Hull = MaxHull = BaseHull;
            if(Equipment!=null&&MachineGun!=null&&MainGun!=null&&Mortar!=null)ConfigurePlayerWeapons();
        }
        public void RefreshEquipmentArtwork()
        {
            RefreshTankLoadoutStats();
            UpdateWeaponSlotArtwork();
        }

        void BuildScene()
        {
            if (tankDefinition == null || startingLoadout == null) throw new System.InvalidOperationException("Player profiles are missing. Run MegaTanks > Migrate Player Stats To Profiles.");
            startingLoadout.Validate();
            tankStats = EquippedTankStats();
            Hull = MaxHull = BaseHull;
            battleCamera = new GameObject("2D Battle Camera").AddComponent<Camera>();
            battleCamera.tag = "MainCamera";
            battleCamera.orthographic = true;
            battleCamera.transform.position = new Vector3(0, 0, -10);
            battleCamera.clearFlags = CameraClearFlags.SolidColor;
            battleCamera.backgroundColor = navy;
            Vfx=new GameObject("Battle VFX").AddComponent<BattleVfx>();
            Vfx.transform.SetParent(transform,false);
            Vfx.Configure(this,battleVfxCatalog!=null?battleVfxCatalog:Resources.Load<BattleVfxCatalog>("BattleVfx"));
            scenery = new GameObject("2D Tank and Battlefield").transform;
            BuildPlayerTank();
            CameraPan=battleCamera.gameObject.AddComponent<BattleCameraPan>();
            CameraPan.Configure(this,tankStartPosition.x,tankStartPosition.x+EnemySpawnDirection*enemySpawnDistance);
            Rewards = gameObject.AddComponent<CardRewardSystem>();
            Rewards.Configure(cardCatalog);
            if (stageDefinition == null) throw new System.InvalidOperationException("Stage definition is missing.");
            Stage = gameObject.AddComponent<StageProgression>();
            Stage.Configure(this, stageDefinition, cardCatalog);
            FitCamera();
            Backgrounds = gameObject.AddComponent<BattleBackgroundController>();
            Backgrounds.Configure(backgroundCatalog, battleCamera);
            Backgrounds.SelectStagePreset(stageDefinition);
            Backgrounds.SelectRandom();
        }

        void BuildPlayerTank()
        {
            var prefab=tankDefinition.artworkPrefab!=null?tankDefinition.artworkPrefab:tankArtworkPrefab;
            if(prefab==null)throw new System.InvalidOperationException("Selected tank artwork is missing.");
            Artwork=Instantiate(prefab,scenery);
            Artwork.transform.localScale=Vector3.one*tankScale;
            Artwork.transform.localPosition=tankSpawnPosition;
            tankStartPosition=Artwork.transform.position;
            HullHitbox=null;
            foreach (var renderer in Artwork.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!renderer.name.EndsWith("_front_hull_frame")) continue;
                var hull = new GameObject("Tank Hull Hitbox");
                hull.transform.SetParent(renderer.transform.parent, false);
                hull.transform.position = renderer.bounds.center;
                Vector3 scale = hull.transform.lossyScale;
                HullHitbox = hull.AddComponent<TankHitbox>();
                HullHitbox.Configure(new Vector2(renderer.bounds.size.x / scale.x, renderer.bounds.size.y / scale.y));
                break;
            }
            if (HullHitbox == null || enemyDataManager == null) throw new System.InvalidOperationException("Tank hitbox or enemy data manager is missing.");
            var footprint = HullHitbox.GetComponent<Collider2D>();
            GroundUnitShadow.Attach(Artwork.gameObject, footprint, footprint.bounds.size.x);
            MachineGun = CreateTurret(startingLoadout.machineGun, Artwork.MachineGun);
            MainGun = CreateTurret(startingLoadout.cannon, Artwork.MainGun);
            if (Artwork.Mortar == null) throw new System.InvalidOperationException("Mortar artwork is missing. Run MegaTanks > Import Mortar Artwork.");
            Mortar = Artwork.Mortar.gameObject.AddComponent<MortarWeapon>();
            Mortar.Configure(Artwork.Mortar, Equipment != null ? Equipment.Mortar : startingLoadout.mortar, Progression, crewMember:Crew?.Get(CrewRole.WeaponSpecialist));
        }

        public bool SelectTank(TankDefinition tank)
        {
            if(deployed||tank==null||!Unlocks.IsUnlocked(tank)||frontendCatalog?.tanks==null||System.Array.IndexOf(frontendCatalog.tanks,tank)<0)return false;
            if(tank==tankDefinition)return true;
            Vfx.Clear();
            Artwork.gameObject.SetActive(false);Destroy(Artwork.gameObject);
            tankDefinition=tank;Equipment.ConfigureTank(tank);RefreshTankLoadoutStats();
            BuildPlayerTank();RefreshEquipmentArtwork();
            tankVelocity=Vector2.zero;
            CameraPan.ResetToSpawn(tankStartPosition.x,tankStartPosition.x+EnemySpawnDirection*enemySpawnDistance);FitCamera();
            PlayerPrefs.SetString(SelectedTankSaveKey,tank.id);PlayerPrefs.Save();return true;
        }

        AutoTurret CreateTurret(GunDefinition definition, GunArtwork visual)
        {
            var turret = visual.gameObject.AddComponent<AutoTurret>();
            turret.Configure(definition);
            turret.BindArtwork(visual);
            return turret;
        }
        int temporaryLevels;
        readonly Dictionary<CrewRole, CrewDefinition> rescuedCrew = new Dictionary<CrewRole, CrewDefinition>();
        CommandoUnit rescueActor;
        bool rescueBoards;
        CrewRole? weaponSlotAwaitingCrew;

        int StartingTankLevel => OnboardingActive ? (int)Stage.Definition.onboardingLesson + 1 : Mathf.Max(Mathf.Max(1, tankDefinition.startingLevel), StageRewards?.AccountProgress.Level ?? 1);
        public int TankLevel => StartingTankLevel + temporaryLevels;
        public bool IsWeaponSlotOpen(CrewRole role) => tankDefinition.IsWeaponSlotOpen(role, TankLevel)
            && (role != CrewRole.Commando || !OnboardingActive || Stage.Definition.onboardingLesson != OnboardingLesson.Frontline || TankLevel >= 4);
        bool StartsLocked(CrewRole role) => !tankDefinition.IsWeaponSlotOpen(role, StartingTankLevel);
        internal CrewDefinition ActiveCrew(CrewRole role) =>
            rescuedCrew.TryGetValue(role, out var member) ? member : OnboardingActive ? null : Crew?.Get(role);

        public bool IsWeaponManned(CrewRole role)
        {
            if (!IsWeaponSlotOpen(role) || ActiveCrew(role) == null) return false;
            foreach (var unit in alliedCrew)
                if (unit.Role == role) return unit.CanManStation;
            return false;
        }

        internal bool IsOliveRescueMission =>
            (Stage.Definition.playerOnboarding && Stage.Definition.onboardingLesson == OnboardingLesson.Frontline)
            || Stage.Definition.completeAfterRescuing?.id == "olive";

        internal CrewDefinition ResolveRescueCrew(StageEvent rescueEvent, System.Random random)
        {
            if (Stage.Definition.playerOnboarding) return OnboardingRecruit;
            // An Olive rescue mission promises Olive even outside the introduction flow.
            if (IsOliveRescueMission)
                return System.Array.Find(Frontend.crew.members, member => member != null
                    && member.id == "olive" && member.role == CrewRole.Commando)
                    ?? throw new System.InvalidOperationException("Olive's rescue mission requires Olive in the crew catalog.");
            return rescueEvent?.crew ?? PickRescueCrew(random);
        }

        internal CrewDefinition PickRescueCrew(System.Random random)
        {
            var options = System.Array.FindAll(Frontend?.crew?.members ?? System.Array.Empty<CrewDefinition>(),
                member => Crew.IsCatalogMember(member) && member.UsesLegacySkills);
            var vacantWeapons = System.Array.FindAll(options, member =>
                (member.role == CrewRole.Gunner || member.role == CrewRole.SubGunner || member.role == CrewRole.WeaponSpecialist)
                && IsWeaponSlotOpen(member.role) && ActiveCrew(member.role) == null);
            var newlyUnlocked = System.Array.FindAll(vacantWeapons, member => member.role == weaponSlotAwaitingCrew);
            if (newlyUnlocked.Length > 0) return newlyUnlocked[random.Next(newlyUnlocked.Length)];
            if (vacantWeapons.Length > 0) return vacantWeapons[random.Next(vacantWeapons.Length)];
            return options.Length == 0 ? null : options[random.Next(options.Length)];
        }

        internal string BeginCrewRescue(CrewDefinition member)
        {
            if (!Crew.IsCatalogMember(member)) return "NO CREW FOUND AT CAMP";

            var role = member.role;
            rescueBoards = IsWeaponSlotOpen(role) && ActiveCrew(role) == null;
            StageRewards.RecordRescue(member, !rescueBoards,
                Stage.Definition.stageNumber <= 3 ? Unlocks.RequiredLevel(member) : 1);
            if (rescueBoards)
            {
                rescuedCrew[role] = member;
                if (weaponSlotAwaitingCrew == role) weaponSlotAwaitingCrew = null;
                rescueActor = alliedCrew.Find(unit => unit.Role == role);
            }
            else
            {
                rescueActor = new GameObject("Rescued " + member.displayName).AddComponent<CommandoUnit>();
                rescueActor.transform.SetParent(transform, false);
                rescueActor.Configure(this, role);
            }
            rescueActor.BeginRescue(member, ReleaseCagePrisoner());
            return member.displayName.ToUpperInvariant() + (rescueBoards ? " IS BOARDING" : " WILL JOIN STAGE REWARDS");
        }

        internal bool AdvanceCrewRescue(float deltaTime)
        {
            AdvanceCageRelease(deltaTime);
            if (rescueActor == null) return true;
            if (!rescueActor.AdvanceRescue(deltaTime, rescueBoards)) return false;
            var memberRole = rescueActor.Role;
            if (rescueBoards)
            {
                var member = ActiveCrew(rescueActor.Role);
                var state = Progression.Get(member);
                switch (rescueActor.Role)
                {
                    case CrewRole.Gunner: MainGun.AddCrewBonuses(member, state); break;
                    case CrewRole.SubGunner: MachineGun.AddCrewBonuses(member, state); break;
                    case CrewRole.WeaponSpecialist: Mortar.AddCrewBonuses(member, state); break;
                    case CrewRole.Driver:
                        float previous = BaseHull;
                        tankStats = EquippedTankStats();
                        MaxHull += BaseHull - previous;
                        Hull += BaseHull - previous;
                        break;
                }
            }
            else Destroy(rescueActor.gameObject);
            rescueActor = null;
            if (rescueBoards) ShowWeaponReady(memberRole);
            return true;
        }

        internal void ApplyTemporaryTankLevel()
        {
            if (TankLevel == int.MaxValue) return;
            int previousLevel = TankLevel;
            temporaryLevels++;
            foreach (var role in new[] { CrewRole.Gunner, CrewRole.SubGunner, CrewRole.WeaponSpecialist })
                if (!tankDefinition.IsWeaponSlotOpen(role, previousLevel) && IsWeaponSlotOpen(role) && ActiveCrew(role) == null)
                    weaponSlotAwaitingCrew = role;
            UpdateWeaponSlotArtwork();
            CrewAbilityEffect.TankUpgrade(this);
        }

        void EndRunLoadout()
        {
            if (rescueActor != null && !rescueBoards) Destroy(rescueActor.gameObject);
            rescueActor = null;
            temporaryLevels = 0;
            weaponSlotAwaitingCrew = null;
            ResetUpgradeReveal();
            OnboardingActive = false;
            DismissOnboardingDialogue();
            rescuedCrew.Clear();
            foreach (var unit in alliedCrew) unit.ResetForRun();
        }

        public CrewDefinition WeaponCrew(EquipmentType type)=>Crew?.Get(type==EquipmentType.Cannon?CrewRole.Gunner:type==EquipmentType.MachineGun?CrewRole.SubGunner:CrewRole.WeaponSpecialist);
        public WeaponCombatStats PreviewWeaponStats(WeaponDefinition weapon)
        {
            WeaponCombatStats result=weapon is GunDefinition gun?gun.stats.Copy():(WeaponCombatStats)((MortarDefinition)weapon).stats.Copy();
            var member=WeaponCrew(weapon.Type);if(member!=null)member.ApplyWeapon(result,Progression.Get(member).Level,Progression.Get(member).Stars);
            WeaponSkills.Apply(weapon,result,Progression.Get(weapon).Stars);
            ApplyAccessoryWeaponSkills(result);
            if(weapon.Type==EquipmentType.Cannon&&member!=null&&member.UsesLegacySkills&&Progression.Get(member).Stars>=5)
                result.damageBonus=(100+result.damageBonus)*1.10f-100;
            Tech?.ApplyWeapon(result);
            return result;
        }
        void ConfigurePlayerWeapons()
        {
            ConfigureMainGun(deployed && (OnboardingActive || StartsLocked(CrewRole.Gunner)) ? startingLoadout.cannon : Equipment.Cannon);
            ConfigureSubGun(deployed && (OnboardingActive || StartsLocked(CrewRole.SubGunner)) ? startingLoadout.machineGun : Equipment.MachineGun);
            bool defaultSpecial = deployed && (OnboardingActive || StartsLocked(CrewRole.WeaponSpecialist));
            ConfigureSpecialWeapon(defaultSpecial ? startingLoadout.mortar : Equipment.Mortar, defaultSpecial ? null : Equipment.MissilePack);
            UpdateWeaponSlotArtwork();
        }

        void ConfigureMainGun(GunDefinition gun)
        {
            Artwork.EquipMainGunVisual(gun);
            MainGun.BindArtwork(Artwork.MainGun);
            MainGun.Configure(gun, Progression, 0, ReloadSpeedBonus, AccuracyBonus, ActiveCrew(CrewRole.Gunner), Tech);
        }

        void ConfigureSubGun(GunDefinition gun)
        {
            Artwork.EquipMachineGunVisual(gun);
            MachineGun.BindArtwork(Artwork.MachineGun);
            MachineGun.Configure(gun, Progression, 0, ReloadSpeedBonus, AccuracyBonus, ActiveCrew(CrewRole.SubGunner), Tech);
        }

        void ConfigureSpecialWeapon(MortarDefinition mortar, GunDefinition missile)
        {
            var member = ActiveCrew(CrewRole.WeaponSpecialist);
            Artwork.EquipMortarVisual(missile);
            Mortar.Configure(Artwork.Mortar, mortar, Progression, 0, ReloadSpeedBonus, AccuracyBonus, member, Tech);
            if (missile != null)
                Mortar.ConfigureMissile(Artwork.MissilePack, missile, Progression, ReloadSpeedBonus, AccuracyBonus, member, Tech);
        }

        bool ShowWeaponSlot(CrewRole role, EquipmentDefinition weapon) =>
            !(UpgradeStep == UpgradeRevealStep.Opening && !PermanentUpgradeReveal && UpgradeRevealProgress < .5f && role == UpgradeRole)
            && (deployed ? IsWeaponSlotOpen(role) : IsWeaponSlotOpen(role) && (Unlocks == null || Unlocks.IsUnlocked(weapon)));

        void UpdateWeaponSlotArtwork() => Artwork.ShowWeaponSlots(
            ShowWeaponSlot(CrewRole.Gunner, Equipment?.Cannon ?? startingLoadout.cannon),
            ShowWeaponSlot(CrewRole.SubGunner, Equipment?.MachineGun ?? startingLoadout.machineGun),
            ShowWeaponSlot(CrewRole.WeaponSpecialist, Equipment?.MortarSlot ?? startingLoadout.mortar));

        void FitCamera()
        {
            // Home and combat share the same view; Canvas controls overlay the live scene.
            Rect safe = Screen.safeArea;
            float height=Screen.height-safe.yMin;
            battleCamera.rect = new Rect(safe.xMin / Screen.width, safe.yMin / Screen.height, safe.width / Screen.width, height / Screen.height);
            float aspect = safe.width / Mathf.Max(1, height);
            battleCamera.orthographicSize = Mathf.Max(5.8f, 4.6f / aspect);
            CameraPan.UpdateFraming(2*battleCamera.orthographicSize*aspect);
            battleCamera.transform.position = new Vector3(CameraPan.X, SceneryCameraY - (deployed ? BattleCameraDrop : 0), -10);
            FocusUpgradeCamera(aspect);
        }

        public void StartBattle()
        {
            Projectile2D.ClearActive();
            Vfx.Clear();
            RunId++;
            deployed = false;
            EndRunLoadout();
            PrepareOnboarding();
            Time.timeScale = 1;
            foreach (EnemyEntity enemy in enemies) if (enemy != null) Destroy(enemy.gameObject);
            enemies.Clear();
            foreach (FlashEffect effect in effects) if (effect != null) Destroy(effect.gameObject);
            effects.Clear();
            damageNumbers.Clear();
            startingLoadout.Validate();
            tankStats = EquippedTankStats();
            Artwork.transform.localScale = Vector3.one * tankScale;
            tankStartPosition = tankSpawnPosition;
            deployed = true;
            ConfigurePlayerWeapons();
            Artwork.ResetVisual();
            Artwork.transform.position = tankStartPosition;
            Stance = TankStance.Aggressive;
            tankVelocity = Vector2.zero;
            CameraPan.ResetToSpawn(tankStartPosition.x,tankStartPosition.x+EnemySpawnDirection*enemySpawnDistance);
            FitCamera();
            MaxHull = BaseHull;
            Hull = MaxHull;
            Rewards.ResetRun();
            Score = Wave = 0;
            EnemiesDefeated = 0;
            paused = false;
            Stage.BeginRun();
            BeginCrewAbilityTutorial();
        }

        public EnemyEntity SpawnEnemy(EnemyKind kind, Vector2 position)
        {
            return SpawnEnemy(enemyDataManager.Get(kind).id, position);
        }

        public EnemyEntity SpawnEnemy(string definitionId, Vector2 position)
        {
            if(!battleEnemyStats.TryGetValue(definitionId,out var stats))stats=enemyDataManager.Get(definitionId).AtDifficulty(BattleDifficulty);
            return SpawnEnemy(stats, position, BattleDifficulty);
        }

        internal EnemyEntity SpawnEnemy(EnemyDefinition stats, Vector2 position, int difficulty, CommandoArtwork existingCommando = null)
        {
            var entity = new GameObject(stats.id).AddComponent<EnemyEntity>();
            entity.transform.position = position;
            entity.Initialize(stats, Wave, difficulty, existingCommando);
            if(entity.Alive)enemies.Add(entity);else Destroy(entity.gameObject);
            return entity;
        }

        public EnemyEntity SpawnBossCommando(BossTank owner,EnemyDefinition definition,Vector2 position)
        {
            var entity=new GameObject(definition.id).AddComponent<EnemyEntity>();entity.CommandoOwner=owner;
            entity.transform.position=position;entity.Initialize(definition,Wave);
            if(entity.Alive)enemies.Add(entity);else Destroy(entity.gameObject);
            return entity;
        }
        public void SetBossCommandoDeployed(EnemyEntity entity,bool active)
        {
            if(entity==null)return;
            if(active){if(entity.Alive&&!enemies.Contains(entity))enemies.Add(entity);entity.gameObject.SetActive(true);}
            else {RemoveEnemy(entity,false);entity.gameObject.SetActive(false);}
        }
        void SpawnWave()
        {
            Wave++;
            if (OnboardingActive) { SpawnOnboardingWave(); return; }
            if (IsOliveRescueMission)
            {
                SpawnTrojanCatIntroductionWave();
                return;
            }
            if (Stage.Current != null && Stage.Current.type == StageNodeType.Boss)
            {
                SpawnBoss();
                return;
            }
            int growth = Wave / 3;
            int ground = groundWaveEnemies.Count > 0 || waveCarrier != null ? Mathf.Min(3 + growth, 5) : 0;
            int flyers = flyingWaveEnemies.Count > 0 ? Mathf.Min(2 + growth, 5) : 0;
            var nextEvent = Stage.FixedCampAt(Stage.Current.round);
            ground = Mathf.Max(0, ground - Mathf.Max(0, nextEvent?.groundEnemyReduction ?? 0));
            flyers = Mathf.Max(0, flyers - Mathf.Max(0, nextEvent?.flyingEnemyReduction ?? 0));
            float spawnX = Artwork.transform.position.x + EnemySpawnDirection * enemySpawnDistance;
            CameraPan.SetEnemySpawn(spawnX);

            int carrierSlot = -1;
            if (waveCarrier != null && groundWaveEnemies.Count > 0 && ground > 0)
                carrierSlot = ground == 1 ? 0 : Random.Range(1, ground - 1);
            float groundOffset = 0;
            float previousWidth = 0;
            for (int i = 0; i < ground; i++)
            {
                var unit = i == carrierSlot || groundWaveEnemies.Count == 0 ? waveCarrier : PickWaveEnemy(groundWaveEnemies);
                float width = unit.ScaledArtworkWidth;
                if (i > 0)
                    groundOffset += Mathf.Max(1.7f, (previousWidth + width) * .5f + .3f);
                SpawnEnemy(unit, new Vector2(spawnX + EnemySpawnDirection * groundOffset, -4.25f + i % 2 * .25f), BattleDifficulty);
                previousWidth = width;
            }

            float flyerOffset = 0;
            previousWidth = 0;
            for (int i = 0; i < flyers; i++)
            {
                var unit = PickWaveEnemy(flyingWaveEnemies);
                float width = unit.ScaledArtworkWidth;
                if (i > 0)
                    flyerOffset += Mathf.Max(2, (previousWidth + width) * .5f + .4f);
                SpawnEnemy(unit, new Vector2(spawnX + EnemySpawnDirection * flyerOffset,
                    FlyingEnemyHeight + i % 2 * flyingEnemyLaneSpacing), BattleDifficulty);
                previousWidth = width;
            }
            if (enemies.Count == 0) Stage.OnWaveCleared();
        }

        static EnemyDefinition PickWaveEnemy(List<EnemyDefinition> roster) =>
            roster[roster.Count == 1 ? 0 : Random.Range(0, roster.Count)];

        void PrepareWaveRoster()
        {
            groundWaveEnemies.Clear();
            flyingWaveEnemies.Clear();
            waveCarrier = null;
            foreach (var profile in Stage.Definition.spawnableEnemies ?? System.Array.Empty<EnemyStatsProfile>())
            {
                if (profile == null || string.IsNullOrEmpty(profile.stats?.id)) continue;
                string id = profile.stats.id;
                if (!battleEnemyStats.TryGetValue(id, out var stats))
                {
                    stats = profile.stats.AtDifficulty(BattleDifficulty);
                    battleEnemyStats.Add(id, stats);
                }
                if (stats.kind == EnemyKind.Flyer)
                {
                    if (!flyingWaveEnemies.Contains(stats)) flyingWaveEnemies.Add(stats);
                }
                else if (id == TrojanScrapCat.EnemyId)
                    waveCarrier = stats;
                else if (!groundWaveEnemies.Contains(stats))
                    groundWaveEnemies.Add(stats);
            }
        }

        public EnemyEntity SpawnBoss()
        {
            // Only the authored Boss map node can own this encounter, including direct API calls.
            if (!Running || Stage == null || Stage.Mode != StageMode.Combat || Stage.Current == null
                || Stage.Current.type != StageNodeType.Boss || !Stage.Current.entered || Stage.Current.completed) return null;
            foreach (var enemy in enemies)
                if (enemy != null && enemy.Alive && enemy.Boss != null) return enemy;
            var settings = BossSettings?.Copy();
            if (settings == null) throw new System.InvalidOperationException("Configure the boss on the Stage Definition.");
            settings.Validate();
            float spawnX = Artwork.transform.position.x + enemySpawnDistance;
            CameraPan.SetEnemySpawn(spawnX);
            var entity = new GameObject(settings.template.id).AddComponent<EnemyEntity>();
            entity.transform.position = new Vector3(spawnX, GroundHeight, 0);
            entity.gameObject.AddComponent<BossTank>().Configure(settings);
            entity.Initialize(settings.CreateEnemy(), Wave);
            enemies.Add(entity);
            return entity;
        }

        public void ContinueAfterRewards()
        {
            if (Hull <= 0 || enemies.Count > 0) return;
            Stage.OnRewardChosen();
        }

        readonly HashSet<GameObject> encounterTransients=new HashSet<GameObject>();

        internal T CreateEncounterTransient<T>(string name) where T:MonoBehaviour
        {
            var instance=new GameObject(name).AddComponent<T>();
            encounterTransients.Add(instance.gameObject);
            return instance;
        }

        internal void ForgetEncounterTransient(GameObject instance)=>encounterTransients.Remove(instance);
        internal void TrackEncounterTransient(GameObject instance)=>encounterTransients.Add(instance);

        bool finishingWave;
        internal void ClearWaveEffects()
        {
            finishingWave = true;
            ClearEncounterTransient();
        }

        void LateUpdate()
        {
            // The final hit can spawn a blast, echo or muzzle flash after RemoveEnemy returns.
            if (!finishingWave) return;
            finishingWave = false;
            if (Stage.Mode != StageMode.Combat)
            {
                ClearEncounterTransient();
                Artwork.StopCombatEffects();
            }
        }

        public void ClearEncounterTransient()
        {
            RankSkillCue.Clear();
            Projectile2D.ClearActive();
            Vfx.Clear();
            foreach(var pending in encounterTransients)
            {
                if(pending==null)continue;
                pending.SetActive(false);
                Destroy(pending);
            }
            encounterTransients.Clear();
            foreach (var effect in effects) if (effect != null) Destroy(effect.gameObject);
            effects.Clear();
            damageNumbers.Clear();
        }

        public void ReturnHome()
        {
            ResetCrewAbilityTutorial();
            var completedStage = Stage.Mode == StageMode.Victory
                ? Stage.Definition : null;
            deployed = false; paused = false; Time.timeScale = 1;
            ResetRankSkills(true);
            EndRunLoadout();
            ClearEncounterTransient(); Rewards.ResetRun(); Stage.EndRun();
            RefreshTankLoadoutStats();
            foreach(var enemy in enemies) if(enemy!=null) Destroy(enemy.gameObject);
            enemies.Clear();
            tankVelocity = Vector2.zero;
            Artwork.transform.position=tankStartPosition;Artwork.ResetVisual();
            CameraPan.ResetToSpawn(tankStartPosition.x,tankStartPosition.x+EnemySpawnDirection*enemySpawnDistance);FitCamera();
            if (completedStage != null) UI.SelectStageAfterVictory(completedStage);
            ShowPendingHomeUpgrade();
        }
        public void SelectStage(StageDefinition definition)
        {
            if (deployed || definition == null) return;
            stageDefinition = definition; Stage.Configure(this, definition, cardCatalog);
            Backgrounds.SelectStagePreset(definition);
        }

        public void BeginStageWave()
        {
            ClearEncounterTransient();
            if(Stage.EncounterWave==1)
            {
                MainGun.ResetBattleSkills(); MachineGun.ResetBattleSkills();
                Mortar.ResetBattleSkills();
                ResetRankSkills(Stage.CurrentRoundNumber==1);
                Rewards.BeginBattle();
                BattleDifficulty=Stage.Difficulty;
                battleEnemyStats.Clear();
                foreach(var definition in enemyDataManager.Definitions)battleEnemyStats.Add(definition.id,definition.AtDifficulty(BattleDifficulty));
                PrepareWaveRoster();
            }
            SpawnWave();
        }

        public void ApplyCardEffect(CardDefinition card)
        {
            switch (card.effect)
            {
                case CardEffect.WeaponBehavior: ApplyBehaviorCard(card); break;
                case CardEffect.Scraps: Rewards.AddScraps(card.scraps); break;
                case CardEffect.CannonDamage: MainGun.IncreaseDamage(card.fraction); break;
                case CardEffect.MachineGunDamage: MachineGun.IncreaseDamage(card.fraction); break;
                case CardEffect.Resupply: MachineGun.Resupply(card.fraction); MainGun.Resupply(card.fraction); Mortar.Resupply(card.fraction); break;
                case CardEffect.Repair:
                    float beforeRepair = Hull;
                    Hull = Mathf.Min(MaxHull, Hull + Mathf.Ceil(MaxHull * card.fraction));
                    if (Hull > beforeRepair) CrewAbilityEffect.TankRepair(this);
                    break;
                case CardEffect.MaxHull:
                    float previous = MaxHull;
                    MaxHull += BaseHull * Mathf.Max(0, card.fraction);
                    Hull += MaxHull - previous;
                    break;
            }
        }

        public EnemyEntity FindTarget(Vector2 position, EnemyKind priority, float range, bool strictKind = false,float flyerRangeMultiplier=1f,float minimumForwardRange=0)
        {
            EnemyEntity preferred = null, fallback = null;
            float flyerRange = range * flyerRangeMultiplier;
            float preferredDistance = float.PositiveInfinity, fallbackDistance = float.PositiveInfinity;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || !enemy.Alive || !enemy.gameObject.activeInHierarchy || (strictKind && enemy.Kind != priority)) continue;
                if (minimumForwardRange > 0 && (enemy.transform.position.x-position.x)*EnemySpawnDirection < minimumForwardRange) continue;
                float distance = ((Vector2)enemy.transform.position - position).sqrMagnitude;
                float limit = enemy.Kind==EnemyKind.Flyer ? flyerRange : range;
                if(distance>limit*limit)continue;
                if (enemy.Kind == priority && distance <= preferredDistance) { preferred = enemy; preferredDistance = distance; }
                if (distance <= fallbackDistance) { fallback = enemy; fallbackDistance = distance; }
            }
            return preferred != null ? preferred : fallback;
        }

        internal bool HasGroundThreat(Vector2 position, float range)
        {
            if (range <= 0) return false;
            foreach (var enemy in enemies)
                if (enemy != null && enemy.Alive && enemy.Kind == EnemyKind.Ground && enemy.gameObject.activeInHierarchy
                    && ((Vector2)enemy.transform.position - position).sqrMagnitude <= range * range)
                    return true;
            return false;
        }

        public EnemyEntity FindMeleeTarget(Collider2D attacker,Vector2 activationOrigin,float activationRange)
        {
            if(!CommandoMelee.Valid(attacker)||activationRange<0)return null;
            Physics2D.SyncTransforms();
            var bounds=attacker.bounds;
            float rangeSquared=activationRange*activationRange;
            EnemyEntity target=null;float distance=float.PositiveInfinity;
            foreach(var enemy in enemies)
            {
                if(enemy==null||!enemy.Alive||!enemy.gameObject.activeInHierarchy||(activationOrigin-(Vector2)enemy.transform.position).sqrMagnitude>rangeSquared)continue;
                if(CommandoMelee.TryReachableDistance(bounds,enemy.GetComponent<Collider2D>(),out var gap)&&gap<distance)
                {distance=gap;target=enemy;}
            }
            return target;
        }
        public void RemoveEnemy(EnemyEntity enemy, bool killed)
        {
            if (!enemies.Remove(enemy)) return;
            if (killed)
            {
                EnemiesDefeated++;
                Score += enemy.Data.score;
                Rewards.AddBattleScraps(enemy.ScrapsReward);
            }
            if (enemies.Count == 0)
            {
                if (killed && deployed && Hull > 0) Stage.OnWaveCleared();
            }
        }

        bool HasMortarTarget(Vector2 origin,float range,float fullDamageRadius)
        {
            float rangeSquared=range*range;
            foreach(var enemy in enemies)
                if(IsMortarTarget(enemy,origin,rangeSquared,fullDamageRadius))return true;
            return false;
        }

        static bool IsMortarTarget(EnemyEntity enemy,Vector2 origin,float rangeSquared,float fullDamageRadius)
        {
            if(enemy==null||!enemy.Alive)return false;
            Vector2 position=enemy.transform.position;
            return Mathf.Abs(position.y-GroundHeight)<=fullDamageRadius&&(position-origin).sqrMagnitude<=rangeSquared;
        }

        public EnemyEntity FindMortarTarget(Vector2 origin, float range, float blastRadius, float fullDamageRadius = float.PositiveInfinity)
        {
            EnemyEntity best = null;
            int bestCount = -1;
            float nearest = float.PositiveInfinity;
            float rangeSquared=range*range,blastRadiusSquared=blastRadius*blastRadius;
            foreach (var candidate in enemies)
            {
                if (!IsMortarTarget(candidate,origin,rangeSquared,fullDamageRadius)) continue;
                Vector2 position=candidate.transform.position;
                float distance = (position-origin).sqrMagnitude;
                bool groundPriority = candidate.Kind == EnemyKind.Ground;
                if (best != null && best.Kind == EnemyKind.Ground && !groundPriority) continue;
                int count = 0;
                foreach (var other in enemies)
                    if (other != null && other.Alive && ((Vector2)other.transform.position-position).sqrMagnitude <= blastRadiusSquared) count++;
                bool preferGround = best != null && best.Kind != EnemyKind.Ground && groundPriority;
                if (best == null || preferGround || count > bestCount || (count == bestCount && distance < nearest))
                { best = candidate; bestCount = count; nearest = distance; }
            }
            return best;
        }

        public static float MortarDamageAtDistance(float distance, float damage, float fullRadius, float halfRadius)
        {
            if (distance <= Mathf.Max(0, fullRadius)) return damage;
            return distance <= Mathf.Max(fullRadius, halfRadius) ? damage * .5f : 0;
        }

        public void DetonateMortar(Vector2 position, float damage, float fullRadius, float halfRadius)
            => DetonateMortar(position,new DamageAttack(damage,Mortar.Stats),fullRadius,halfRadius);

        public void DetonateMortar(Vector2 position, DamageAttack attack, float fullRadius, float halfRadius,TankShotContext shot=null)
        {
            // Snapshot before applying damage: kills can remove enemies and open the wave reward screen.
            foreach (var enemy in enemies.ToArray())
            {
                if (enemy == null || !enemy.Alive) continue;
                float multiplier = MortarDamageAtDistance(Vector2.Distance(position, enemy.transform.position), 1, fullRadius, halfRadius);
                if (multiplier <= 0) continue;
                var areaAttack=shot!=null&&shot.normal?PrepareSpecialCrewHit(enemy,attack,shot):attack;
                var result=enemy.ReceiveAttack(areaAttack,multiplier);
                if(result.Hit&&shot!=null&&shot.normal)RecordSpecialCrewHit(enemy,shot);
            }
            if(Vfx.Catalog!=null)Vfx.Blast(position,true,position.y<=GroundHeight+.3f);
            else
            {
                Flash(position, new Color(1, .55f, .15f, .12f), Mathf.Max(fullRadius, halfRadius) * 2);
                Flash(position, new Color(1, .8f, .25f, .35f), fullRadius * 2);
            }
        }

        public EnemyEntity[] NearbyAirTargets(Vector2 position, EnemyEntity primary, float radius, int count)
        {
            var candidates = enemies.FindAll(e => e != null && e != primary && e.Alive && e.gameObject.activeInHierarchy
                && e.Kind == EnemyKind.Flyer && ((Vector2)e.transform.position-position).sqrMagnitude <= radius*radius);
            candidates.Sort((a,b) => ((Vector2)a.transform.position-position).sqrMagnitude.CompareTo(((Vector2)b.transform.position-position).sqrMagnitude));
            if(candidates.Count > count) candidates.RemoveRange(count,candidates.Count-count);
            return candidates.ToArray();
        }

        public DamageResult ReceiveAttack(DamageAttack attack, float areaMultiplier = 1, IncomingProjectile incoming = IncomingProjectile.Other)
        {
            if(!Running)return new DamageResult(false,false,0,attack.DamageType);
            var result=ResolveTankSkillAttack(attack,areaMultiplier,incoming);
            if(!result.Hit)ShowDamageNumber(TankAimPoint + Vector2.up * 1.2f,0,true,true);
            DamageHull(result.Damage,attack.Source);return result;
        }

        // Direct HP loss remains available for scripted effects and debug helpers.
        public void DamageHull(float damage,EnemyEntity source=null)
        {
            if (!Running || damage <= 0) return;
            ShowDamageNumber(TankAimPoint + Vector2.up * 1.2f, Mathf.Min(Hull, damage), true);
            float before=Hull;
            Hull = Mathf.Max(0, Hull - damage);
            if(Hull>0&&source!=null)Commando?.RecordCrewHullAttacker(source);
            AfterSkillHullDamage(before-Hull);
            if(Application.platform==RuntimePlatform.Android && GameAudioSettings.Vibration && Time.unscaledTime-lastVibration>.25f)
            { Handheld.Vibrate();lastVibration=Time.unscaledTime; }
            if (Hull > 0) return;
            Vfx.Blast(new Vector2(Artwork.transform.position.x,GroundHeight),false,true,1.5f);
            best = Mathf.Max(best, Score);
            PlayerPrefs.SetInt("MegaTanks.Best2D", best);
            PlayerPrefs.Save();
        }

        public void SetPaused(bool value)
        {
            if (!deployed || Hull <= 0 || Rewards.IsOpen || (Stage.Mode != StageMode.Combat && Stage.Mode != StageMode.WaveBreak && Stage.Mode != StageMode.ApproachingEvent && Stage.Mode != StageMode.ResolvingEvent && Stage.Mode != StageMode.Advancing)) return;
            paused = value;
            Time.timeScale = value ? 0 : 1;
        }

        public void SetStance(TankStance stance)
        {
            Stance = stance;
            if (stance == TankStance.Defensive) tankVelocity = Vector2.zero;
        }

        float AdvanceNeededForWeapon(Vector2 origin, float range)
        {
            float minimum = float.PositiveInfinity;
            float reach = Mathf.Max(0, range - .05f);
            foreach (var enemy in enemies)
            {
                if (enemy == null || !enemy.Alive) continue;
                Vector2 offset = (Vector2)enemy.transform.position - origin;
                offset.x *= EnemySpawnDirection;
                if (Mathf.Abs(offset.y) > reach) continue;
                float horizontalReach = Mathf.Sqrt(Mathf.Max(0, reach * reach - offset.y * offset.y));
                if (offset.x < -horizontalReach) continue;
                minimum = Mathf.Min(minimum, Mathf.Max(0, offset.x - horizontalReach));
            }
            return minimum;
        }

        void AdvanceTank()
        {
            tankVelocity = Vector2.zero;
            if (!Running || Stance != TankStance.Aggressive || enemies.Count == 0 || AllWeaponsInRange) return;
            float distance = Mathf.Max(AdvanceNeededForWeapon(MachineGun.transform.position, MachineGun.MaxRange),
                AdvanceNeededForWeapon(MainGun.transform.position, MainGun.MaxRange),
                AdvanceNeededForWeapon(Artwork.Mortar.Muzzle.position, Mortar.Stats.range));
            if (float.IsInfinity(distance) || Time.deltaTime <= 0) return;
            float step = Mathf.Min(distance, Mathf.Max(0, AdvanceSpeed(true)) * Time.deltaTime);
            MoveTankForward(step, Time.deltaTime);
        }

        const float CampViewportClearance = .25f;
        const float CampStopClearance = .35f;
        SpriteRenderer campTent;
        GameObject campMedicalEmblem;
        float campApproachStartX, campStopX, campDepartureDistance;
        float CampTravelSpeed => TankAdvanceSpeed > 0 ? 4f * TankAdvanceSpeed : 1f;
        float CampDistanceToClear => campTent == null || !campTent.gameObject.activeSelf ? 0 : Mathf.Max(0, campTent.bounds.max.x - battleCamera.ViewportToWorldPoint(new Vector3(0, .5f, 0)).x + CampViewportClearance);
        public float CampDepartureProgress => campDepartureDistance > 0 ? Mathf.Clamp01(1 - CampDistanceToClear / campDepartureDistance) : 1;
        public float CampApproachProgress => campTent != null && campTent.gameObject.activeSelf
            ? Mathf.InverseLerp(campApproachStartX, campStopX, Artwork.transform.position.x) : 0f;

        void ShowCamp()
        {
            if (campTent == null)
            {
                campTent = CreateCampSprite("Field Camp Tent", scenery, Resources.Load<Sprite>("Events/CampTent"), -10);
                campTent.transform.localScale = Vector3.one * .7f;
            }

            ConfigureRescueCage();

            campApproachStartX = Artwork.transform.position.x;
            float tankFront = campApproachStartX;
            foreach (var renderer in Artwork.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled && renderer.sprite != null && renderer.color.a > 0)
                    tankFront = Mathf.Max(tankFront, renderer.bounds.max.x);
            float viewportRight = battleCamera.ViewportToWorldPoint(new Vector3(1, .5f, 0)).x;
            float tentLeft = Mathf.Max(viewportRight + CampViewportClearance, tankFront + CampStopClearance);
            campStopX = campApproachStartX + tentLeft - tankFront - CampStopClearance;
            Vector3 tentSize = campTent.sprite.bounds.size * campTent.transform.lossyScale.x;
            float tentX = tentLeft + tentSize.x * .5f;
            campTent.transform.position = new Vector3(tentX, cageEvent ? GroundHeight : GroundHeight + tentSize.y * .46f, 0);
            ConfigureCampMedicalEmblem();
            FadeCamp(1);
            campTent.gameObject.SetActive(true);
        }

        static SpriteRenderer CreateCampSprite(string name, Transform parent, Sprite sprite, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        void ConfigureCampMedicalEmblem()
        {
            if(campMedicalEmblem==null)
            {
                campMedicalEmblem=new GameObject("Medical Emblem");campMedicalEmblem.transform.SetParent(campTent.transform,false);
                ShapeFactory.Create("Border",campMedicalEmblem.transform,Vector2.zero,Vector2.one*.68f,new Color(.169f,.161f,.2f),order:-9);
                ShapeFactory.Create("Plate",campMedicalEmblem.transform,Vector2.zero,Vector2.one*.64f,new Color(1,.965f,.867f),order:-8);
                var red=new Color(.914f,.388f,.322f);
                ShapeFactory.Create("Cross Vertical",campMedicalEmblem.transform,Vector2.zero,new Vector2(.16f,.44f),red,order:-7);
                ShapeFactory.Create("Cross Horizontal",campMedicalEmblem.transform,Vector2.zero,new Vector2(.44f,.16f),red,order:-7);
            }
            campMedicalEmblem.SetActive(Stage.CampType==TentType.Repair);
            float scale=campTent.transform.lossyScale.x;
            campMedicalEmblem.transform.localScale=Vector3.one/scale;
            campMedicalEmblem.transform.position=new Vector3(campTent.transform.position.x,GroundHeight+3.0875f,0);
        }

        internal bool ApproachCamp(float seconds)
        {
            if (campTent == null || !campTent.gameObject.activeSelf) ShowCamp();
            // A tank configured with zero combat speed must still reach the event.
            float speed = CampTravelSpeed;
            float distance = Mathf.Max(0, campStopX - Artwork.transform.position.x);
            float timeToStop = distance / speed;
            bool arrived = seconds >= timeToStop;
            MoveTankForward(arrived ? distance : speed * seconds, Mathf.Min(seconds, timeToStop));
            FadeCamp(1);
            return arrived;
        }

        internal void FadeCamp(float opacity)
        {
            if (campTent == null) return;
            campTent.color = new Color(1, 1, 1, opacity * (cageEvent ? cageOpacity : 1));
            if (cagePrisoner != null) cagePrisoner.color = new Color(1, 1, 1, opacity);
        }

        internal void HideCamp()
        {
            if (campTent != null) campTent.gameObject.SetActive(false);
        }

        internal void BeginCampDeparture()
        {
            campDepartureDistance = CampDistanceToClear;
        }
        internal bool AdvanceBetweenBattles(float seconds)
        {
            float remaining = CampDistanceToClear;
            MoveTankForward(Mathf.Min(remaining, CampTravelSpeed * seconds), seconds);
            return CampDistanceToClear <= .001f;
        }

        void MoveTankForward(float distance, float seconds)
        {
            if(distance>0)EndSkillCover();
            float step = EnemySpawnDirection * distance;
            Artwork.transform.position += Vector3.right * step;
            TankTravelThisFrame += step;
            CameraPan.FollowTank(step);
            tankVelocity = seconds > 0 ? Vector2.right * (step / seconds) : Vector2.zero;
        }

        void Update()
        {
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.C))
                Wallet.TryAdd(CurrencyType.Gems, 10000);
            if (Input.GetKeyDown(KeyCode.U))
                Gacha.UnlockAllForEditor(Frontend.tanks);
#endif
            TickRankSkills(Time.deltaTime);
            TickUpgradeReveal(Time.unscaledDeltaTime);
            TickOnboarding(Time.deltaTime);
            TankTravelThisFrame = 0;
            if (Stage.Mode == StageMode.ApproachingEvent || Stage.Mode == StageMode.Advancing || Stage.Mode == StageMode.ResolvingEvent) Stage.Advance(Time.deltaTime);
            else AdvanceTank();
            FitCamera();
            if (!paused && !Rewards.IsOpen)
                for (int i = damageNumbers.Count - 1; i >= 0; i--)
                {
                    var number = damageNumbers[i];
                    number.Age += Time.deltaTime;
                    number.Position += Vector2.up * (1.4f * Time.deltaTime);
                    if (number.Age >= DamageNumberLifetime) damageNumbers.RemoveAt(i);
                }
        }

        public void Flash(Vector2 position, Color color, float size)
        {
            var effect = ShapeFactory.Create("Impact", scenery, position, Vector2.one * size, color, true, 85).gameObject.AddComponent<FlashEffect>();
            effects.Add(effect);
        }

        public void ForgetEffect(FlashEffect effect) { effects.Remove(effect); }
        public void ShowDamageNumber(Vector2 position, float amount, bool isTank = false, bool isMiss = false)
        {
            if (amount <= 0 && !isMiss) return;
            if (damageNumbers.Count >= 128) damageNumbers.RemoveAt(0);
            damageNumbers.Add(new DamageNumber { Position = position, Amount = amount, IsTank = isTank, IsMiss = isMiss });
        }

        void OnApplicationPause(bool value) { if (value && Running) SetPaused(true); }
        void OnDestroy() { StageRewards?.Dispose(); Time.timeScale = 1; if (Instance == this) Instance = null; ShapeFactory.Release(); }

    }

    public sealed class FlashEffect : MonoBehaviour
    {
        float lifetime = .16f;
        float initialAlpha;
        void Awake() { initialAlpha = GetComponent<SpriteRenderer>().color.a; }
        void Update()
        {
            if (BattleGame.Instance == null || !BattleGame.Instance.Running) return;
            lifetime -= Time.deltaTime;
            transform.localScale *= 1 + Time.deltaTime * 5;
            var sprite = GetComponent<SpriteRenderer>();
            Color color = sprite.color;
            color.a = initialAlpha * Mathf.Clamp01(lifetime / .16f);
            sprite.color = color;
            if (lifetime <= 0)
            {
                BattleGame.Instance.ForgetEffect(this);
                Destroy(gameObject);
            }
        }
    }
}
