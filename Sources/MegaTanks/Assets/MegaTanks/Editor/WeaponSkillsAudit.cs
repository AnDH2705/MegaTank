using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class WeaponSkillsAudit
    {
        const string Key="MegaTanks.WeaponSkillsAudit";
        static readonly string[] Names={"Cannon","MachineGun","Mortar","GatlingGun","MissilePackAT","MissilePackAA"};
        static WeaponDefinition[] weapons;
        static string[] originals;
        static StageRewardSaveScope saves;
        static bool previousEnabled, errors;
        static EnterPlayModeOptions previousOptions;
        static readonly List<string> passed=new List<string>();
        static UnityEngine.Random.State random;
        static void Require(bool ok,string message) { if(!ok)throw new Exception(message); }
        static void Near(float actual,float expected,string message) => Require(Mathf.Abs(actual-expected)<.01f,message+": "+actual+" expected "+expected);
        static void Set(object target,string field,object value) => target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
        static T Get<T>(object target,string field) => (T)target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
        static void Call(object target,string method,params object[] args) => target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,args);
        static WeaponCombatStats Copy(WeaponDefinition w) => w is GunDefinition g ? g.stats.Copy() : (WeaponCombatStats)((MortarDefinition)w).stats.Copy();
        static PlayerProgression Progress(int rank,int level=1)
        {
            string entries=string.Join(",",weapons.Select(w=>"{\"id\":\"weapon:"+w.id+"\",\"level\":"+level+",\"stars\":"+rank+",\"fragments\":0}"));
            PlayerPrefs.SetString(Key,"{\"version\":1,\"entries\":["+entries+"]}");
            var catalog=ScriptableObject.CreateInstance<FrontendCatalog>();catalog.inventory=weapons.Cast<EquipmentDefinition>().ToArray();
            var result=new PlayerProgression(catalog,new PlayerWallet(Key+".Wallet"),Key);Object.DestroyImmediate(catalog);return result;
        }
        [MenuItem("MegaTanks/Validate Weapon Skills")]
        public static void Run()
        {
            saves=new StageRewardSaveScope(Key,Key+".Wallet",PlayerUnlocks.SaveKey,BattleGame.SelectedTankSaveKey);
            random=UnityEngine.Random.state;passed.Clear();errors=false;
            previousEnabled=EditorSettings.enterPlayModeOptionsEnabled;previousOptions=EditorSettings.enterPlayModeOptions;
            try
            {
                weapons=Names.Select(n=>AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/MegaTanks/Data/Weapons/"+n+".asset")).ToArray();
                Require(weapons.All(w=>w!=null),"All six weapon assets exist");originals=weapons.Select(JsonUtility.ToJson).ToArray();
                Pure();
                EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
                EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
                Application.logMessageReceived+=Log;EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
            }
            catch(Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Pure()
        {
            typeof(CombatFormulaAudit).GetMethod("PureCalculations",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
            passed.Add("Existing combat formula regression: accuracy/evasion, armor penetration, critical reductions, area multipliers, uncapped percentages and immutable attack snapshots.");
            foreach(int rank in new[]{0,4,5,9,10,14,15,20})
            {
                int tier=rank<5?0:rank<10?1:rank<15?2:3;
                Require(WeaponSkills.Tier(rank)==tier,"Tier boundary "+rank);
                for(int i=0;i<3;i++)Require(WeaponSkills.Unlocked(rank,i)==(rank>=(i+1)*5),"Unlock boundary");
                for(int i=0;i<weapons.Length;i++)
                {
                    var w=weapons[i];Require((int)w.skillFamily==i+1,"Explicit family mapping "+w.name);
                    var s=Copy(w);WeaponSkills.Apply(w,s,rank);var b=Copy(w);
                    switch(w.skillFamily)
                    {
                        case WeaponSkillFamily.Cannon:
                            Near(s.armorPenetration,b.armorPenetration+(tier>=1?10:0),"Cannon penetration");
                            Near(s.criticalChance,b.criticalChance+(tier>=2?25:0),"Cannon crit chance");Near(s.criticalDamage,b.criticalDamage+(tier>=2?100:0),"Cannon crit damage");break;
                        case WeaponSkillFamily.MachineGun:Near(s.accuracy,b.accuracy+(tier>=1?20:0),"MG accuracy");break;
                        case WeaponSkillFamily.Mortar:
                            var m=(MortarStats)s;var mb=(MortarStats)b;
                            Near(m.deviation.x,mb.deviation.x*(tier>=1?.75f:1),"Min scatter");Near(m.deviation.y,mb.deviation.y*(tier>=1?.75f:1),"Max scatter");
                            Near(m.fullDamageRadius,mb.fullDamageRadius*(tier>=3?1.25f:1),"Full radius");Near(m.halfDamageRadius,mb.halfDamageRadius*(tier>=3?1.25f:1),"Half radius");break;
                        case WeaponSkillFamily.Gatling:
                            var g=(GunStats)s;var gb=(GunStats)b;Require(g.salvoSize==gb.salvoSize+(tier>=1?1:0),"Gatling bullet count");
                            Near(g.shotDelay,gb.shotDelay*(tier>=2?.75f:1),"Gatling shot delay");Near(g.reloadTime,gb.reloadTime,"Unchanged reload");break;
                        case WeaponSkillFamily.AntiTankMissile:
                            Near(s.armorPenetration,b.armorPenetration+(tier>=1?10:0),"AT penetration");
                            Near(new DamageAttack(100,s).WeaponDamage,new DamageAttack(100,b).WeaponDamage*(tier>=2?1.25f:1),"AT damage");break;
                        case WeaponSkillFamily.AntiAirMissile:
                            var a=(GunStats)s;var ab=(GunStats)b;Near(a.projectileSpeed,ab.projectileSpeed*(tier>=1?1.25f:1),"AA speed");Near(a.missileTurnRate,ab.missileTurnRate*(tier>=1?1.25f:1),"AA turning");Near(a.missileLifetime,ab.missileLifetime,"AA lifetime");Require(a.salvoSize==ab.salvoSize+(tier>=2?1:0)&&a.preferredTarget==EnemyKind.Flyer,"AA salvo/target");break;
                    }
                    for(int skill=0;skill<3;skill++)Require(!string.IsNullOrWhiteSpace(WeaponSkills.Description(w.skillFamily,skill)),"Skill description");
                }
            }
            var progression=Progress(0,100);Require(weapons.All(w=>progression.Get(w).Stars==0),"Level does not unlock skills");
            var at=Copy(weapons[4]);at.armorPenetration=25;at.damageBonus=20;WeaponSkills.Apply(weapons[4],at,15);
            Near(at.armorPenetration,35,"AT percentage points");Near(new DamageAttack(100,at).WeaponDamage,150,"AT multiplies existing bonuses");
            var snap=new DamageAttack(100,at);var secondary=snap.Scaled(.3f);at.damageBonus=1000;Near(secondary.WeaponDamage,45,"Secondary damage snapshot");
            passed.Add("All six families: rank boundaries 0/4/5/9/10/14/15/20, 18 descriptions, stat modifiers, level independence, source immutability and pre-armor damage snapshots.");
        }
        static void Log(string message,string stack,LogType type) { if(type==LogType.Exception||type==LogType.Error)errors=true; }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;
            EditorApplication.delayCall+=Live;
        }
        static void Clear(BattleGame game)
        {
            game.ClearEncounterTransient();
            foreach(var e in Object.FindObjectsOfType<EnemyEntity>()) { e.gameObject.SetActive(false);Object.Destroy(e.gameObject); }
            Get<List<EnemyEntity>>(game,"enemies").Clear();
        }
        static EnemyEntity Dummy(BattleGame game,EnemyKind kind,Vector2 pos)
        {
            var e=game.SpawnEnemy(kind,pos);e.transform.position=pos;e.enabled=false;if(e.Weapon!=null)e.Weapon.enabled=false;
            e.Data.armor=e.Data.evasion=e.Data.criticalChanceReduction=e.Data.criticalDamageReduction=0;
            typeof(EnemyEntity).GetProperty("Health").SetValue(e,10000f);
            var collider=e.GetComponent<BoxCollider2D>();collider.offset=Vector2.zero;collider.size=Vector2.one*.4f;
            return e;
        }
        static AutoTurret Turret(BattleGame game,int index,int rank,int ammo=1000)
        {
            var t=new GameObject("Skill audit turret").AddComponent<AutoTurret>();t.enabled=false;
            t.BindArtwork(game.Artwork.MachineGun);t.Configure((GunDefinition)weapons[index],Progress(rank));t.ConfigureAmmunition(ammo);
            t.Stats.range=100;t.Stats.gravity=0;t.Stats.projectileSpeed=30;t.Stats.accuracy=100;t.Stats.criticalChance=0;return t;
        }
        static void Fire(AutoTurret turret) { Set(turret,"cooldown",0f);turret.TickWeapon();foreach(var p in Object.FindObjectsOfType<Projectile2D>())p.enabled=false; }
        static Projectile2D Probe(Vector2 pos,float damage=100)
        {
            var p=new GameObject("Skill audit projectile").AddComponent<Projectile2D>();p.enabled=false;
            p.Initialize(pos,Vector2.right,30,damage,Color.yellow,false,100,0,ProjectileTeam.Player,null,-1,false,new WeaponCombatStats{accuracy=100});return p;
        }
        static void Live()
        {
            try
            {
                var game=BattleGame.Instance;Require(game!=null,"Game booted");
                var stage=Object.Instantiate(game.Stage.Definition);stage.playerOnboarding=false;game.SelectStage(stage);
                game.StartBattle();game.SetStance(TankStance.Defensive);game.enabled=false;game.Stage.enabled=false;StageProgressionAudit.DisableWeapons(game);
                Require(game.Running,"Battle running");Clear(game);
                Vector2 origin=new Vector2(game.Artwork.MachineGun.Muzzle.position.x,BattleGame.GroundHeight+5);
                // Firing cadence and ammo are exercised through the real turret update.
                var target=Dummy(game,EnemyKind.Flyer,origin+Vector2.right*5);
                var mg=Turret(game,1,15);for(int i=0;i<4;i++)Fire(mg);
                Require(Object.FindObjectsOfType<Projectile2D>().All(p=>!p.IsTracer),"First four bullets ordinary");Fire(mg);
                var tracer=Object.FindObjectsOfType<Projectile2D>().Single(p=>p.IsTracer);
                Near(tracer.Attack.WeaponDamage,mg.DamagePerShot*2,"Fifth bullet double damage");Require(mg.Ammo==995&&mg.BattleSalvosFired==2,"Tracer count persists across reload");
                mg.ResetBattleSkills();Require(mg.BattleBulletsFired==0&&mg.Ammo==995,"Battle reset preserves ammo");
                Object.Destroy(mg.gameObject);Clear(game);
                target=Dummy(game,EnemyKind.Flyer,origin+Vector2.right*5);
                var gat=Turret(game,3,15,16);int size=gat.SalvoSize;Require(size==4,"Rank 5 Gatling bonus");
                for(int i=0;i<size*5;i++)Fire(gat);
                Require(gat.ShotsFired==20&&gat.Ammo==0&&gat.BattleSalvosFired==4,"Fourth Gatling salvo doubles with free rounds even when ammo hits zero");Fire(gat);Require(gat.ShotsFired==20,"Empty normal salvo silent");
                Near(Get<float>(gat,"cooldown"),0,"Empty weapon cooldown probe");gat.Resupply(.5f);Fire(gat);Require(gat.BattleSalvosFired==5&&gat.Ammo==7,"Resupply resumes normal cadence");
                gat.ResetBattleSkills();Require(gat.BattleSalvosFired==0,"Gatling battle reset");Object.Destroy(gat.gameObject);Clear(game);
                target=Dummy(game,EnemyKind.Ground,origin+Vector2.right*5);
                var cannon=Turret(game,0,15,200);UnityEngine.Random.InitState(11);for(int i=0;i<100;i++)Fire(cannon);
                Require(cannon.Ammo==100&&cannon.ShotsFired>100&&cannon.ShotsFired<=200,"Cannon bonus shots free and nonrecursive");Object.Destroy(cannon.gameObject);Clear(game);
                target=Dummy(game,EnemyKind.Flyer,origin+Vector2.right*5);
                var aa=Turret(game,5,15,3);for(int i=0;i<3;i++)Fire(aa);Require(aa.ShotsFired==3&&aa.Ammo==0,"AA extra missile consumes ammo");
                Require(Object.FindObjectsOfType<Projectile2D>().All(p=>p.IsMissile&&p.LockedTarget==target),"AA stays airborne-only");Object.Destroy(aa.gameObject);Clear(game);
                passed.Add("Real firing: fifth-bullet tracer across reload, rank-15 Gatling fourth salvo and empty-ammo bonus rounds, cannon free nonrecursive shot chance, AA added missile ammo and target restrictions.");
                // One tracer continues through exactly one additional collider.
                var first=Dummy(game,EnemyKind.Flyer,origin+Vector2.right*1);
                var second=Dummy(game,EnemyKind.Flyer,origin+Vector2.right*2);
                var third=Dummy(game,EnemyKind.Flyer,origin+Vector2.right*3);
                var p1=Probe(origin);p1.ConfigureWeaponSkills(WeaponSkillFamily.MachineGun,3,true);Call(p1,"Tick",.2f);
                Near(first.Health,9800,"Tracer primary 200%");Near(second.Health,9950,"Pierce 50% normal damage");Near(third.Health,10000,"No third hit");Clear(game);
                first=Dummy(game,EnemyKind.Flyer,origin+Vector2.right);second=Dummy(game,EnemyKind.Flyer,origin+Vector2.right*2);
                p1=Probe(origin);p1.ConfigureWeaponSkills(WeaponSkillFamily.MachineGun,2,true);Call(p1,"Tick",.2f);
                Near(first.Health,9800,"Rank 10 tracer damage");Near(second.Health,10000,"Rank 10 cannot pierce");Clear(game);
                // AT secondary delay uses the same target and penetration, with no AoE or recursion.
                first=Dummy(game,EnemyKind.Ground,origin+Vector2.right);first.Data.armor=40;
                second=Dummy(game,EnemyKind.Ground,origin+Vector2.right*1.3f);
                var missile=new GameObject("AT skill probe").AddComponent<Projectile2D>();missile.enabled=false;
                var missileStats=((GunDefinition)weapons[4]).stats.Copy();missileStats.damage=100;missileStats.accuracy=100;missileStats.armorPenetration=25;missileStats.criticalChance=0;missileStats.damageBonus=0;
                WeaponSkills.Apply(weapons[4],missileStats,15);missile.InitializeMissile(origin,Vector2.right,missileStats,first);missile.ConfigureWeaponSkills(WeaponSkillFamily.AntiTankMissile,3);Call(missile,"Tick",.15f);
                Near(first.Health,9901,"AT primary armor");var effect=Object.FindObjectsOfType<WeaponSkillEffect>().Single();effect.enabled=false;
                game.SetPaused(true);Call(effect,"Tick",1f);Near(first.Health,9901,"Pause freezes secondary");game.SetPaused(false);
                Call(effect,"Tick",.149f);Near(first.Health,9901,"Secondary not early");Call(effect,"Tick",.002f);Near(first.Health,9889.5f,"30% pre-armor with same 35% penetration");Near(second.Health,10000,"No AT area damage");Clear(game);
                // Mortar zones and one delayed aftershock.
                var center=origin;first=Dummy(game,EnemyKind.Ground,center+Vector2.right*.5f);second=Dummy(game,EnemyKind.Ground,center+Vector2.right*2);
                p1=new GameObject("Mortar skill probe").AddComponent<Projectile2D>();p1.enabled=false;
                p1.InitializeMortar(center,Vector2.up,100,10,1.25f,2.5f,.1f,((MortarDefinition)weapons[2]).projectileSprite,new WeaponCombatStats{accuracy=100});p1.ConfigureWeaponSkills(WeaponSkillFamily.Mortar,3);
                Call(p1,"Detonate",center);Near(first.Health,9900,"Mortar full zone");Near(second.Health,9950,"Mortar half zone");effect=Object.FindObjectsOfType<WeaponSkillEffect>().Single();effect.enabled=false;
                Call(effect,"Tick",.399f);Near(first.Health,9900,"Aftershock not early");Call(effect,"Tick",.002f);Near(first.Health,9875,"Aftershock full 25%");Near(second.Health,9937.5f,"Aftershock half zone");Clear(game);
                // Flak: nearest two airborne targets, excluding primary and ground targets.
                first=Dummy(game,EnemyKind.Flyer,origin+Vector2.right);
                second=Dummy(game,EnemyKind.Flyer,origin+new Vector2(1,.5f));third=Dummy(game,EnemyKind.Flyer,origin+new Vector2(1,1));
                var far=Dummy(game,EnemyKind.Flyer,origin+new Vector2(1,1.5f));var ground=Dummy(game,EnemyKind.Ground,origin+new Vector2(1,-.5f));
                missile=new GameObject("AA skill probe").AddComponent<Projectile2D>();missile.enabled=false;missileStats=((GunDefinition)weapons[5]).stats.Copy();missileStats.damage=100;missileStats.accuracy=100;missileStats.criticalChance=0;missileStats.damageBonus=0;
                missile.InitializeMissile(origin,Vector2.right,missileStats,first);missile.ConfigureWeaponSkills(WeaponSkillFamily.AntiAirMissile,3);Call(missile,"Tick",.15f);
                Near(first.Health,9900,"AA primary");Near(second.Health,9970,"Nearest flak 30%");Near(third.Health,9970,"Second nearest flak 30%");Near(far.Health,10000,"Two flak recipients only");Near(ground.Health,10000,"Ground excluded");
                WeaponSkillEffect.Aftershock(origin,new DamageAttack(100,new WeaponCombatStats{accuracy=100}),1,2);game.ClearEncounterTransient();Require(!Object.FindObjectsOfType<WeaponSkillEffect>().Any(),"Cleanup cancels delayed effects");
                passed.Add("Physical collisions: tracer 200%/50%/no third hit; AT 0.15s delay, armor, pause and same target; mortar 0.4s delay/full and half zones; nearest-two airborne flak, ground exclusion and encounter cleanup.");
                var mortarDefinition=(MortarDefinition)weapons[2];
                game.Mortar.Configure(game.Artwork.Mortar,mortarDefinition,Progress(15));
                Near(game.Mortar.Stats.deviation.x,mortarDefinition.stats.deviation.x*.75f,"Equipped mortar scatter");
                Near(game.Mortar.Stats.halfDamageRadius,mortarDefinition.stats.halfDamageRadius*1.25f,"Equipped mortar radius");
                Set(game.MachineGun,"<BattleBulletsFired>k__BackingField",4);Set(game.MainGun,"<BattleSalvosFired>k__BackingField",3);
                int retainedAmmo=game.MachineGun.Ammo;
                typeof(StageProgression).GetProperty("EncounterWave").SetValue(game.Stage,2);game.BeginStageWave();
                Require(game.MachineGun.BattleBulletsFired==4&&game.MainGun.BattleSalvosFired==3,"Counters persist into a hard battle's next wave");
                typeof(StageProgression).GetProperty("EncounterWave").SetValue(game.Stage,1);game.BeginStageWave();
                Require(game.MachineGun.BattleBulletsFired==0&&game.MainGun.BattleSalvosFired==0&&game.MachineGun.Ammo==retainedAmmo,"New battle resets counters without refilling ammo");
                passed.Add("Equipped mortar applies its rank; battle-start counter reset preserves ammo, while hard-battle waves retain counters.");
                Clear(game);game.ReturnHome();
                // Garage state and save persistence use real progression and UI bindings.
                game.UI.OpenEquipment();var screen=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();screen.SelectPart(1);
                var selected=(WeaponDefinition)screen.Selected;var progress=Progress(15);Set(game,"<Progression>k__BackingField",progress);screen.Refresh();
                var wrapper=screen.transform.Find("Equipment Design 770x436");Require(wrapper.Find("Skill Name 2").GetComponent<CrewBitmapText>().Value.Contains("Unlocked"),"Garage unlocked label");
                wrapper.Find("Skill 2").GetComponent<Button>().onClick.Invoke();Require(wrapper.Find("Skill Tooltip/Text").GetComponent<Text>().text.Contains("25% chance"),"Garage real description");
                progress=Progress(4);Set(game,"<Progression>k__BackingField",progress);screen.Refresh();Require(wrapper.Find("Skill Name 0").GetComponent<CrewBitmapText>().Value.Contains("Locked"),"Garage locked label");
                progress.TryGrantFragments(selected,100);Require(progress.TryStarUp(selected),"Ascend to rank 5");screen.Refresh();Require(WeaponSkills.Unlocked(progress.Get(selected).Stars,0),"Ascend unlock");
                var reloaded=new PlayerProgression(game.Frontend,new PlayerWallet(Key+".Wallet"),Key);Require(reloaded.Get(selected).Stars==5,"Rank unlock survives save reload");
                foreach(int part in new[]{0,1,2})
                {
                    screen.SelectPart(part);
                    for(int candidate=0;candidate<screen.VisibleCount;candidate++)
                    {
                        screen.SelectCandidate(candidate);
                        for(int skill=0;skill<3;skill++)
                        {
                            wrapper.Find("Skill "+skill).GetComponent<Button>().onClick.Invoke();
                            var text=wrapper.Find("Skill Tooltip/Text").GetComponent<Text>();
                            var popup=wrapper.Find("Skill Tooltip").GetComponent<SkillInfoPopup>();
                            Require(!text.enabled&&popup.Body.rectTransform.rect.height>=popup.Body.Value.Split('\n').Length*popup.Body.fontSize*1.2f-.1f,"Bitmap tooltip description fits");
                            var rect=(RectTransform)wrapper.Find("Skill Tooltip");
                            Require(rect.anchoredPosition.y-rect.rect.height>=-((RectTransform)wrapper).rect.height,"Tooltip stays inside screen");
                        }
                    }
                }
                passed.Add("Garage locked/unlocked labels and all 18 skill tooltips fit the screen; Ascend 4 to 5 and save/reload persistence.");
                for(int i=0;i<weapons.Length;i++)Require(JsonUtility.ToJson(weapons[i])==originals[i],"Source definition preserved: "+weapons[i].name);
                Require(!errors,"No runtime errors");Finish(0);
            }
            catch(Exception e) { Debug.LogException(e);Finish(1); }
        }
        static void Finish(int code)
        {
            EditorApplication.playModeStateChanged-=Entered;Application.logMessageReceived-=Log;
            saves?.Dispose();UnityEngine.Random.state=random;EditorSettings.enterPlayModeOptionsEnabled=previousEnabled;EditorSettings.enterPlayModeOptions=previousOptions;
            Directory.CreateDirectory("Checks/WeaponSkills");File.WriteAllText("Checks/WeaponSkills/Result.txt",(code==0?"PASS":"FAIL")+"\n"+string.Join("\n",passed));
            Debug.Log("WEAPON_SKILLS_AUDIT_"+(code==0?"PASS":"FAIL")+": "+string.Join(" | ",passed));
            if(Application.isBatchMode)EditorApplication.Exit(code);else EditorApplication.isPlaying=false;
        }
    }
}
