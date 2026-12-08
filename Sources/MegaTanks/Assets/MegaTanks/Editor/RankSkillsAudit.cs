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
    public static class RankSkillsAudit
    {
        const string Key="MegaTanks.RankSkillsAudit";
        static BattleGame game;
        static StageRewardSaveScope saves;
        static bool errors,oldOptions;
        static EnterPlayModeOptions options;
        static UnityEngine.Random.State random;
        static readonly List<string> passed=new List<string>();
        static readonly Dictionary<Object,string> originals=new Dictionary<Object,string>();
        static Vector2 origin;
        static bool capture;
        static int capturePhase;
        static double captureAt;
        public static void RunVisual(){capture=true;Run();}
        static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
        static void Near(float actual,float expected,string label)=>Require(Mathf.Abs(actual-expected)<.02f,label+": "+actual+" expected "+expected);
        static void Set(object owner,string name,object value)=>owner.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(owner,value);
        static object Call(object owner,string name,params object[] args)=>owner.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(owner,args);
        static void Property(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
        static ArmorDefinition Armor(ArmorSkillFamily family)=>game.Frontend.inventory.OfType<ArmorDefinition>().Single(a=>a.skillFamily==family);
        static AccessoryDefinition Accessory(AccessoryBonusType type)=>game.Frontend.inventory.OfType<AccessoryDefinition>().Single(a=>a.skillFamily==AccessorySkillFamily.Legacy&&a.bonusType==type);
        static AccessoryDefinition Accessory(AccessorySkillFamily family)=>game.Frontend.inventory.OfType<AccessoryDefinition>().Single(a=>a.skillFamily==family);
        [MenuItem("MegaTanks/Validate Armor Accessory And Crew Skills")]
        public static void Run()
        {
            saves=new StageRewardSaveScope(Key,Key+".Crew",Key+".Wallet",PlayerUnlocks.SaveKey,BattleGame.SelectedTankSaveKey);
            oldOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;random=UnityEngine.Random.state;
            passed.Clear();originals.Clear();errors=false;Application.logMessageReceived+=Log;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Entered(PlayModeStateChange state)
        {if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;EditorApplication.delayCall+=Live;}
        static PlayerProgression Ranks(int rank,int level=1)
        {
            var entries=game.Frontend.inventory.Select(i=>new {item=(Object)i,id=i is WeaponDefinition w?"weapon:"+w.id:i is ArmorDefinition a?"armor:"+a.id:"accessory:"+((AccessoryDefinition)i).id})
                .Concat(game.Frontend.crew.members.Select(c=>new {item=(Object)c,id="crew:"+c.id}));
            PlayerPrefs.SetString(Key,"{\"entries\":["+string.Join(",",entries.Select(e=>"{\"id\":\""+e.id+"\",\"level\":"+level+",\"stars\":"+rank+",\"fragments\":10000}"))+"]}");
            var result=new PlayerProgression(game.Frontend,new PlayerWallet(Key+".Wallet"),Key);Set(game,"<Progression>k__BackingField",result);return result;
        }
        static void AssignCrew(bool all,UnitRarity rarity=UnitRarity.Rare)
        {
            string[] ids=Enumerable.Range(0,5).Select(i=>all?game.Frontend.crew.members.Single(c=>(int)c.role==i&&c.rarity==rarity).id:"").ToArray();
            string json="{\"memberIds\":["+string.Join(",",ids.Select(s=>"\""+s+"\""))+"],\"rescuedIds\":["+string.Join(",",game.Frontend.crew.members.Select(c=>"\""+c.id+"\""))+"]}";
            PlayerPrefs.SetString(Key+".Crew",json);Set(game,"<Crew>k__BackingField",new PlayerCrew(game.Frontend.crew,Key+".Crew"));
            foreach(var unit in game.AlliedCrew){unit.ResetForRun();unit.enabled=false;if(all)unit.Tick(0);}
        }
        static void Clear()
        {
            game.ClearEncounterTransient();foreach(var enemy in Object.FindObjectsOfType<EnemyEntity>()){enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);}
            ((List<EnemyEntity>)game.GetType().GetField("enemies",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game)).Clear();
        }
        static void Setup(int rank,ArmorSkillFamily armor=ArmorSkillFamily.None,AccessoryBonusType? a=null,AccessoryBonusType? b=null,bool crew=false,
            UnitRarity crewRarity=UnitRarity.Rare)
        {
            Clear();Ranks(rank);game.TankProfile.armorSlots=1;game.Equipment.ConfigureTank(game.TankProfile);
            Set(game.Equipment,"<Armor>k__BackingField",armor==ArmorSkillFamily.None?null:Armor(armor));Set(game.Equipment,"<SecondArmor>k__BackingField",null);
            game.Equipment.Accessories[0]=a.HasValue?Accessory(a.Value):null;game.Equipment.Accessories[1]=b.HasValue?Accessory(b.Value):null;
            AssignCrew(crew,crewRarity);game.ResetRankSkills(true);Property(game,"MaxHull",1000f);Property(game,"Hull",1000f);Set(game,"tankStats",new TankStats{armor=0,maxHull=1000,evasion=0});
        }
        static EnemyEntity Dummy(EnemyKind kind,Vector2 pos,float armor=0)
        {
            var e=game.SpawnEnemy(kind,pos);e.transform.position=pos;e.enabled=false;if(e.Weapon!=null)e.Weapon.enabled=false;
            e.Data.armor=armor;e.Data.evasion=e.Data.criticalChanceReduction=e.Data.criticalDamageReduction=0;Property(e,"Health",10000f);
            var collider=e.GetComponent<BoxCollider2D>();collider.offset=Vector2.zero;collider.size=Vector2.one*.4f;return e;
        }
        static DamageAttack Attack(float damage=100,float crit=0)=>new DamageAttack(damage,new WeaponCombatStats{accuracy=1000,criticalChance=crit>0?100:0,criticalDamage=crit});
        static DamageResult Direct(EnemyEntity target,CrewRole role,int salvo,bool normal=true,bool leading=true,float damage=100)
        {
            var shot=game.TankShot(role,salvo,normal,leading,target);var attack=Attack(damage).AsTankWeapon().Scaled(shot.damageMultiplier);
            if(role==CrewRole.Gunner&&game.CrewSkillTier(role)>=1)attack=attack.Scaled(1.10f);
            var result=target.ReceiveAttack(game.PrepareTankDirectHit(target,attack,shot));game.OnTankDirectHit(target,attack,shot,result);return result;
        }
        static void ArmorChecks()
        {
            foreach(int rank in new[]{0,4,5,9,10,14,15,20})
            {
                Setup(rank);var basic=Armor(ArmorSkillFamily.Basic);var light=Armor(ArmorSkillFamily.Light);var heavy=Armor(ArmorSkillFamily.Heavy);
                var baseHP=game.TankProfile.stats.maxHull+game.Progression.ArmorHP(basic);
                Near(game.CalculateTankStats(basic).maxHull,baseHP*(rank>=5?1.10f:1),"Basic HP rank "+rank);
                var ls=game.CalculateTankStats(light);Near(ls.advanceSpeed,(game.TankProfile.stats.advanceSpeed+light.speed)*(rank>=5?1.10f:1),"Light speed");Near(ls.evasion,game.TankProfile.stats.evasion+light.evasion+(rank>=10?5:0),"Light evasion");
                var hs=game.CalculateTankStats(heavy);Near(hs.armor,(game.TankProfile.stats.armor+heavy.armor)*(rank>=5?1.2f:1),"Heavy armor");Near(hs.criticalBonusMultiplier,rank>=10?.7f:1,"Heavy critical bonus reduction");
            }
            Setup(15,ArmorSkillFamily.Basic);game.ReceiveAttack(Attack());Near(game.Hull,900,"Basic first hit unmodified");game.ReceiveAttack(Attack());Near(game.Hull,815,"Basic reduction after armor");
            game.TickRankSkills(3.01f);game.ReceiveAttack(Attack());Near(game.Hull,715,"Reduction expires");
            Setup(15,ArmorSkillFamily.Basic);Property(game,"Hull",400f);game.ReceiveAttack(Attack(150));Near(game.Hull,250,"Low HP trigger");Near(game.SkillShieldHP,150,"15% shield");game.ReceiveAttack(Attack());Near(game.Hull,249,"Shield absorbs after reduction with one minimum hull damage");Near(game.SkillShieldHP,65,"Shield remainder");
            game.TickRankSkills(5.01f);Near(game.SkillShieldHP,0,"Shield expires");game.ReceiveAttack(Attack());Near(game.Hull,149,"Shield once per battle");
            Setup(15,ArmorSkillFamily.Light);game.BaseTankStats.evasion=1000;Require(!game.ReceiveAttack(Attack()).Hit,"Guaranteed evade");
            var target=Dummy(EnemyKind.Ground,origin+Vector2.right);var shot=game.TankShot(CrewRole.Gunner,1,true,true,target);Near(shot.damageMultiplier,1.25f,"Dodge empowers next salvo");Near(game.TankShot(CrewRole.Gunner,1,false,false,target).damageMultiplier,1.25f,"Bonus inherits salvo empowerment");Near(game.TankShot(CrewRole.SubGunner,1,true,true,target).damageMultiplier,1,"One shared charge");
            game.ReceiveAttack(Attack());Near(game.TankShot(CrewRole.Gunner,2,true,true,target).damageMultiplier,1,"Six second dodge cooldown");game.TickRankSkills(6.01f);game.ReceiveAttack(Attack());game.TickRankSkills(3.01f);Near(game.TankShot(CrewRole.Gunner,3,true,true,target).damageMultiplier,1,"Stored dodge charge expires");
            Setup(15,ArmorSkillFamily.Heavy);game.BaseTankStats.armor=20;game.BaseTankStats.criticalBonusMultiplier=.7f;
            Near(game.ResolveTankSkillAttack(Attack(100,100),1).Damage,150,"Heavy only reduces critical bonus before armor");Near(game.ResolveTankSkillAttack(Attack(),1).Damage,80,"Heavy normal hit unchanged");
            var ground=Dummy(EnemyKind.Ground,game.TankAimPoint+Vector2.right,5);var air=Dummy(EnemyKind.Flyer,game.TankAimPoint+Vector2.up);
            game.DamageHull(200);Near(ground.Health,9955,"Heavy shockwave capped at 5% max HP then enemy armor");Near(air.Health,10000,"Heavy shockwave ground-only");game.DamageHull(100);Near(ground.Health,9955,"Heavy shockwave cooldown");game.TickRankSkills(8.01f);game.DamageHull(100);Near(ground.Health,9920,"Heavy shockwave after cooldown");
            passed.Add("Armor: all rank boundaries, final HP/speed/armor multipliers, critical-only reduction, timed mitigation, one-use shield, shared dodge salvo charge, expiry/cooldown, capped ground shockwave.");
        }
        static void AccessoryChecks()
        {
            Setup(15,a:AccessoryBonusType.ReloadSpeed);Near(game.SkillReloadDuration(CrewRole.Gunner,1,2),1.8f,"Auto Loader duration");Near(game.SkillReloadDuration(CrewRole.Gunner,5,2),.9f,"Independent fifth salvo overdrive");Near(game.SkillReloadDuration(CrewRole.SubGunner,1,2),1.8f,"Other weapon counter independent");
            UnityEngine.Random.InitState(19);int saved=0;for(int i=0;i<1000;i++)if(game.PreserveNormalAmmo())saved++;Require(saved>90&&saved<210,"Ammo conservation probability");
            Setup(4,a:AccessoryBonusType.ReloadSpeed);Near(game.SkillReloadDuration(CrewRole.Gunner,5,2),2,"Locked loader");Require(!game.PreserveNormalAmmo(),"Locked ammo save");
            Setup(15,a:AccessoryBonusType.Accuracy);var stats=new WeaponCombatStats();game.ApplyAccessoryWeaponSkills(stats);Near(stats.criticalChance,5,"Targeting crit chance");Near(stats.criticalDamage,50,"Targeting crit damage");
            var target=Dummy(EnemyKind.Ground,origin+Vector2.right,10);
            Near(Direct(target,CrewRole.Gunner,1).Damage,90,"Mark trigger not amplified");Near(Direct(target,CrewRole.Gunner,2).Damage,100,"Mark amplifies before armor");Near(Direct(target,CrewRole.Gunner,3).Damage,100,"Third hit builds lock");Near(Direct(target,CrewRole.Gunner,4,false).Damage,100,"Bonus neither consumes nor gains lock");Near(Direct(target,CrewRole.Gunner,4).Damage,155,"Next normal hit consumes lock");Near(Direct(target,CrewRole.Gunner,5).Damage,100,"No recursive lock");game.TickRankSkills(3.01f);Near(game.MarkDamageMultiplier(target),1,"Mark expires");
            Setup(15,a:AccessoryBonusType.Evasion);game.TickRankSkills(4.01f);Near(game.ResolveTankSkillAttack(Attack(),1).Damage,85,"Camo first reduction");Near(game.ResolveTankSkillAttack(Attack(),1).Damage,100,"Camo consumed");game.DamageHull(50);Near(game.ResolveTankSkillAttack(Attack(),1).Damage,100,"Smoke does not make untargetable");
            Setup(15,a:AccessoryBonusType.Repair);Property(game,"Hull",500f);game.RepairAfterCompletedRound();Near(game.Hull,570,"Between-round repair base plus two points");game.RepairAfterCompletedRound();Near(game.Hull,570,"Round repair once");game.TickRankSkills(6.01f);Near(game.Hull,580,"Idle combat repair begins after five seconds");game.DamageHull(1);float hp=game.Hull;game.TickRankSkills(4);Near(game.Hull,hp,"Hull loss resets repair");
            Setup(15,a:AccessoryBonusType.Repair);Property(game,"Hull",300f);game.DamageHull(100);game.TickRankSkills(5);Near(game.Hull,350,"Drones heal exactly 15% over five seconds");game.DamageHull(150);game.TickRankSkills(1);Near(game.Hull,200,"Drones once per battle");
            Setup(15,a:AccessoryBonusType.CrewRegeneration,crew:true);Near(game.CrewRegenerationMultiplier,1.3f,"Medikit 20 plus ten points");var unit=game.AlliedCrew.First(c=>c.Role==CrewRole.Gunner);Property(unit,"Health",unit.MaxHealth*.25f);float before=unit.Health;unit.Tick(1);Require(unit.Health>before+unit.MaxHealth*.02f,"Aboard crew gets normal and low-HP healing");
            Property(unit,"Health",unit.MaxHealth*.95f);Property(unit,"IsUnconscious",true);game.TickRankSkills(10);Near(unit.Health,unit.MaxHealth,"Medical pulse caps to own max HP");Require(!unit.IsUnconscious,"Unconscious crew only recover at full HP");Near(game.Hull,1000,"Medikit never heals tank");
            passed.Add("Accessories: reload multiplication/overdrive, ammo conservation, crit stats, mark and lock ordering with bonus exclusion, camo consumption, once-per-round repair, idle repair reset, one-use drones, aboard/unconscious crew healing and medical pulse.");
        }
        static void CrewChecks()
        {
            Setup(15,crew:true);Require(Enum.GetValues(typeof(CrewRole)).Cast<CrewRole>().All(r=>game.CrewSkillTier(r)==3),"Crew must be conscious and at stations");
            var target=Dummy(EnemyKind.Ground,origin+Vector2.right);var other=Dummy(EnemyKind.Ground,origin+new Vector2(1,1));
            Near(Direct(target,CrewRole.Gunner,1).Damage,110,"Milo damage");Direct(target,CrewRole.Gunner,2);Direct(target,CrewRole.Gunner,3);Near(Direct(target,CrewRole.Gunner,4).Damage,143,"Milo same target bonus after three salvos");Near(other.Health,9956,"Milo fourth leading projectile shockwave at normal 40%");
            game.TickRankSkills(4.01f);Near(Direct(target,CrewRole.Gunner,5).Damage,110,"Milo streak timeout");var gunner=game.AlliedCrew.First(c=>c.Role==CrewRole.Gunner);Property(gunner,"IsUnconscious",true);Near(Direct(target,CrewRole.Gunner,6).Damage,100,"Unconscious gunner loses skills");
            Setup(15,crew:true);target=Dummy(EnemyKind.Flyer,origin+Vector2.right);
            for(int i=0;i<7;i++)Near(Direct(target,CrewRole.SubGunner,i+1).Damage,100+Mathf.Min(i,5)*5,"Ember stacking");var newTarget=Dummy(EnemyKind.Flyer,origin+Vector2.right*2);Near(Direct(newTarget,CrewRole.SubGunner,8).Damage,100,"Ember target switch reset");game.TickRankSkills(3.01f);Near(Direct(newTarget,CrewRole.SubGunner,9).Damage,100,"Ember timeout");
            var ember=game.Frontend.crew.members.Single(c=>c.UsesLegacySkills&&c.role==CrewRole.SubGunner);var gs=new GunStats{range=10};ember.ApplyWeapon(gs,1,5);Near(gs.range,11.5f,"Ember range");
            var mochi=game.Frontend.crew.members.Single(c=>c.UsesLegacySkills&&c.role==CrewRole.WeaponSpecialist);var ms=new MortarStats{armorPenetration=25};mochi.ApplyWeapon(ms,1,10);Near(ms.armorPenetration,35,"Mochi penetration");Near(game.TankSkillReloadMultiplier(CrewRole.WeaponSpecialist),.9f,"Mochi duration");
            Setup(15,crew:true);float speed=game.BaseTankStats.advanceSpeed;Near(game.TankAdvanceSpeed,speed*1.1f,"Pip speed");game.TickRankSkills(1.01f);Near(game.ResolveTankSkillAttack(Attack(),1).Damage,80,"Pip stationary cover");Call(game,"MoveTankForward",.1f,.1f);Near(game.ResolveTankSkillAttack(Attack(),1).Damage,100,"Pip cover ends on movement");game.DamageHull(1);Require((float)game.GetType().GetField("pipEvasionUntil",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game)>0,"Pip damage evasion");
            Setup(15,crew:true);var olive=game.Frontend.crew.members.Single(c=>c.UsesLegacySkills&&c.role==CrewRole.Commando);Near(olive.CommandoHull(1,15).maxHull,olive.stats.hp.AtLevel(1,15)*1.15f,"Olive HP");Near(olive.CommandoWeapon(1,15).EffectiveReloadTime,WeaponCombatStats.CalculateReloadTime(olive.stats.baseReloadTime.AtLevel(1)*.85f,olive.stats.reloadSpeed.AtLevel(1,15)),"Olive attack interval");
            target=Dummy(EnemyKind.Ground,origin+Vector2.right);other=Dummy(EnemyKind.Ground,origin+new Vector2(1,.5f));var another=Dummy(EnemyKind.Ground,origin+new Vector2(1,1));var third=Dummy(EnemyKind.Ground,origin+new Vector2(1,1.4f));var air=Dummy(EnemyKind.Flyer,origin+new Vector2(1,.3f));var commando=game.AlliedCrew.Single(c=>c.Role==CrewRole.Commando);
            for(int i=1;i<=4;i++)Require((bool)Call(commando,"NextIntegratedSkillAttack")== (i==4),"Olive fourth normal attack counter");commando.OnIntegratedSkillHit(target,Attack(),true,new DamageResult(true,false,100,DamageType.Normal));Near(other.Health,9950,"Olive burst 50%");Near(another.Health,9950,"Olive burst second");Near(third.Health,10000,"Olive burst two only");Near(air.Health,10000,"Olive ground-only");
            passed.Add("Crew: station/consciousness gating, Milo three-salvo streak and fourth-shot burst, Pip speed/cover/movement/evasion, Ember range and stacking/reset, Mochi reload/penetration, Olive HP/interval/fourth-attack ground burst.");
        }

        static void AdvancedCrewChecks()
        {
            var roster=game.Frontend.crew.members;
            foreach(CrewRole role in Enum.GetValues(typeof(CrewRole)))
                foreach(UnitRarity rarity in Enum.GetValues(typeof(UnitRarity)))
                    Require(roster.Single(member=>member.role==role&&member.rarity==rarity).portrait!=null,role+" "+rarity+" sprite");

            var gunner=CrewRole.Gunner;
            var sub=CrewRole.SubGunner;
            var special=CrewRole.WeaponSpecialist;
            DamageAttack ShotStats(TankShotContext shot)=>(DamageAttack)Call(game,"ApplyCrewShotStats",Attack().AsTankWeapon().Scaled(shot.damageMultiplier),shot);
            DamageResult Hit(TankShotContext shot,EnemyEntity target)
            {
                var attack=ShotStats(shot);
                var result=target.ReceiveAttack(game.PrepareTankDirectHit(target,attack,shot));
                game.OnTankDirectHit(target,attack,shot,result);
                return result;
            }
            float Cooldown(object weapon)=>(float)weapon.GetType().GetField("cooldown",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(weapon);
            Setup(15,crew:true,crewRarity:UnitRarity.Epic);
            game.SetStance(TankStance.Defensive);
            Require(game.Crew.Get(gunner).id=="flint"&&new PlayerCrew(game.Frontend.crew,Key+".Crew").Get(gunner).id=="flint","Selected variant persists by ID");
            Require(Enum.GetValues(typeof(CrewRole)).Cast<CrewRole>().All(role=>game.LegacyCrewTier(role)==0),"Epic crew do not share Rare rank effects");
            var target=Dummy(EnemyKind.Ground,origin);
            var next=Dummy(EnemyKind.Ground,origin+Vector2.right);
            var extra=Dummy(EnemyKind.Ground,origin+Vector2.left);
            var air=Dummy(EnemyKind.Flyer,origin+Vector2.up);
            Property(target,"Health",50f);Set(game.MainGun,"cooldown",4f);
            Hit(game.TankShot(gunner,1,true,true,target),target);
            Near(Cooldown(game.MainGun),3.2f,"Flint reduces remaining reload");
            var shot=game.TankShot(gunner,2,true,true,next);
            Near(ShotStats(shot).Accuracy,1010,"Flint follow-up accuracy");
            Near(Hit(shot,next).Damage,125,"Flint follow-up damage");
            Near(Hit(game.TankShot(gunner,3,true,true,next),next).Damage,100,"Flint grants one follow-up");

            game.TickRankSkills(2.01f);
            shot=game.TankShot(gunner,4,true,true,next);
            Near(ShotStats(shot).Accuracy,1008,"Tess settled accuracy");
            Near(ShotStats(shot).CriticalChance,15,"Tess first settled salvo critical chance");
            Near(game.SkillReloadDuration(sub,1,2),1.8f,"Tess settled sub reload");
            Near(game.SkillReloadDuration(special,1,2),2,"Tess does not boost special reload");
            Call(game,"MoveTankForward",.1f,.1f);game.TickRankSkills(.1f);
            Near(ShotStats(game.TankShot(gunner,5,true,true,next)).Accuracy,1000,"Moving ends Tess accuracy");

            float baseSpeed=next.Speed,neighborSpeed=extra.Speed;
            for(int i=1;i<=6;i++)Near(Hit(game.TankShot(sub,i,true,true,next),next).Damage,112,"Bram ground damage");
            Near(next.Speed,baseSpeed*.75f,"Bram slows target on sixth hit");
            Near(extra.Speed,neighborSpeed*.75f,"Bram shares slow with nearby ground target");
            Near(Hit(game.TankShot(sub,7,true,true,air),air).Damage,100,"Bram does not boost flyer damage");
            game.TickRankSkills(2.01f);Near(next.Speed,baseSpeed,"Bram slow expires");

            int oldAmmo=game.Mortar.Ammo;
            Property(game.Mortar,"Ammo",1);
            shot=game.TankShot(special,1,true,true,next,origin,2,10,true);
            Near(ShotStats(shot).Accuracy,1010,"Wrench low-ammo accuracy");
            Near(ShotStats(shot).BaseDamage,125,"Wrench low-ammo salvo damage");
            Call(game,"CompleteCrewProjectile",shot);Near(game.Mortar.Ammo,2,"Wrench refunds a spent miss");
            Call(game,"CompleteCrewProjectile",game.TankShot(special,2,true,true,next,origin,2,10,true));
            Near(game.Mortar.Ammo,2,"Wrench refund once per round");
            Near(ShotStats(game.TankShot(special,3,true,true,next,origin,2,10,true)).BaseDamage,100,"Wrench boosts one salvo");
            Property(game.Mortar,"Ammo",oldAmmo);

            var commando=game.Commando;
            var close=Dummy(EnemyKind.Ground,(Vector2)game.TankAimPoint+Vector2.right);
            Call(commando,"ShowVisual");Call(commando,"SetTargetable",true);
            DamageAttack Integrated(EnemyEntity enemy)=>(DamageAttack)Call(game.Commando,"PrepareIntegratedCrewHit",enemy,Attack());
            Near(Integrated(close).BaseDamage,115,"Moss rewards fighting near tank");
            game.DamageHull(20,close);Near(Integrated(close).BaseDamage,161,"Moss counters the attacker");
            commando.OnIntegratedSkillHit(close,Attack(),false,new DamageResult(true,false,161,DamageType.Normal));
            Near(Integrated(close).BaseDamage,115,"Moss bonus consumed by a hit");
            commando.transform.position=game.TankAimPoint+Vector2.right*3;
            Vector3 before=commando.transform.position;
            Call(commando,"ReturnMossToTank",.1f);
            float mossSpeed=game.Crew.Get(CrewRole.Commando).CommandoHull(1,15).advanceSpeed;
            Near(Vector3.Distance(before,commando.transform.position),mossSpeed*.12f,"Moss returns 20 percent faster");

            Setup(15,crew:true,crewRarity:UnitRarity.Legendary);
            game.SetStance(TankStance.Defensive);
            var armor=Dummy(EnemyKind.Ground,origin,20);
            Vector2 farShotOrigin=origin-Vector2.right*game.MainGun.MaxRange;
            var farShot=game.TankShot(gunner,1,true,true,armor,farShotOrigin);
            Near(Hit(farShot,armor).Damage,118,"Sable boosts qualifying hit and removes 15 percentage points of armor");
            Near(Hit(game.TankShot(gunner,2,true,true,armor,farShotOrigin),armor).Damage,83,"Sable boosts one hit per target");
            var gunStats=new GunStats{range=10};
            game.Crew.Get(gunner).ApplyWeapon(gunStats,1,15);Near(gunStats.range,11,"Sable range");
            game.BaseTankStats.advanceSpeed=2;Near((float)Call(game,"AdvanceSpeed",true),2.3f,"Jun advancing speed");
            game.SetStance(TankStance.Aggressive);Set(game,"tankVelocity",Vector2.right);game.TickRankSkills(2.01f);
            shot=game.TankShot(sub,1,true,true,armor);
            Near(ShotStats(shot).Accuracy,1010,"Jun advancing accuracy");
            Near(shot.damageMultiplier,1.2f,"Jun first sub salvo");
            Near(game.TankShot(sub,2,true,true,armor).damageMultiplier,1,"Jun charge consumed per slot");
            Near(game.TankShot(gunner,3,true,true,armor).damageMultiplier,1.2f,"Jun main slot has separate charge");
            Near(game.TankShot(special,1,true,true,armor).damageMultiplier,1.2f,"Jun special slot has separate charge");
            game.SetStance(TankStance.Defensive);
            var flyer=Dummy(EnemyKind.Flyer,origin+Vector2.up);
            Near((float)Call(game,"FlyerRangeMultiplier",sub),1.15f,"Kestrel flyer range");
            for(int i=3;i<=6;i++)Near(Hit(game.TankShot(sub,i,true,true,flyer),flyer).Damage,120,"Kestrel normal flyer hits");
            Near(Hit(game.TankShot(sub,7,true,true,flyer),flyer).Damage,175,"Kestrel fifth flyer hit");
            Near(Hit(game.TankShot(sub,8,true,true,flyer),flyer).Damage,120,"Kestrel one finishing hit");

            var mortarStats=new MortarStats{range=10};
            game.Crew.Get(special).ApplyWeapon(mortarStats,1,15);Near(mortarStats.range,11.2f,"Rivet mortar range");
            gunStats=new GunStats{range=10};
            game.Crew.Get(special).ApplyWeapon(gunStats,1,15);Near(gunStats.range,11.2f,"Rivet missile range");
            Near(Hit(game.TankShot(special,3,true,true,armor),armor).Damage,100,"Rivet first armored hit");
            Near(Hit(game.TankShot(special,3,true,false,armor),armor).Damage,80,"Rivet first-hit damage only once per salvo");
            Set(game.Mortar,"cooldown",4f);Property(armor,"Health",60f);
            Hit(game.TankShot(special,4,true,true,armor),armor);
            Near(Cooldown(game.Mortar),2.6f,"Rivet armored kill shortens reload");

            commando=game.Commando;Call(commando,"ShowVisual");Call(commando,"SetTargetable",true);
            Near(Integrated(flyer).BaseDamage,135,"Fern first integrated hit");
            commando.OnIntegratedSkillHit(flyer,Attack(),false,new DamageResult(true,false,135,DamageType.Normal));
            Near(Integrated(flyer).BaseDamage,100,"Fern bonus is one hit per enemy");
            Property(commando,"Health",20f);
            commando.OnIntegratedSkillHit(armor,Attack(),false,new DamageResult(true,false,100,DamageType.Normal));
            Near(commando.Health,80,"Fern self-heals for 60 on a kill");
            for(int i=0;i<3;i++)Near((float)Call(commando,"IntegratedAttackInterval"),commando.Weapon.EffectiveReloadTime*.75f,"Fern rush interval");
            Near((float)Call(commando,"IntegratedAttackInterval"),commando.Weapon.EffectiveReloadTime,"Fern rush lasts three attacks");
            Call(commando,"SetTargetable",false);Call(commando,"TickFernAboard",20f);Call(commando,"SetTargetable",true);
            commando.OnIntegratedSkillHit(armor,Attack(),false,new DamageResult(true,false,100,DamageType.Normal));
            Near((float)Call(commando,"IntegratedAttackInterval"),commando.Weapon.EffectiveReloadTime*.75f,"Fern rearms after time aboard");
            Set(game.MainGun,"cooldown",0f);Set(game.Mortar,"cooldown",0f);
            passed.Add("Epic and Legendary crew: all ten skill families, independent assignment and saves, and the legacy skills stay with the Rare crew.");
        }
        static void Fire(AutoTurret turret){Set(turret,"cooldown",0f);turret.TickWeapon();foreach(var p in Object.FindObjectsOfType<Projectile2D>())p.enabled=false;}
        static void EchoAndSideChecks()
        {
            Setup(15,crew:true);game.MainGun.Configure(game.Equipment.Cannon,game.Progression,crewMember:game.Crew.Get(CrewRole.Gunner));game.MachineGun.Configure(game.Equipment.MachineGun,game.Progression,crewMember:game.Crew.Get(CrewRole.SubGunner));
            var muzzle=game.Artwork.MachineGun.Muzzle.position;var target=Dummy(EnemyKind.Flyer,(Vector2)muzzle+Vector2.right*3);Dummy(EnemyKind.Ground,(Vector2)muzzle+new Vector2(4,.2f));Dummy(EnemyKind.Flyer,(Vector2)muzzle+new Vector2(4,.7f));
            game.MachineGun.Stats.gravity=0;for(int i=0;i<8;i++)Fire(game.MachineGun);
            Require(Object.FindObjectsOfType<Projectile2D>().Count(p=>p.name=="Ember side round")==2,"Eighth normal sub bullet creates two visible rounds");Require(game.MachineGun.NormalBulletsFired==8,"Side rounds never advance normal counter");
            Setup(15,crew:true);var definition=game.Frontend.inventory.OfType<GunDefinition>().Single(g=>g.skillFamily==WeaponSkillFamily.AntiAirMissile);game.Mortar.ConfigureMissile(game.Artwork.MachineGun,definition,game.Progression,0,0,game.Crew.Get(CrewRole.WeaponSpecialist));game.Mortar.MissileLauncher.enabled=false;
            var launcher=game.Mortar.MissileLauncher;target=Dummy(EnemyKind.Flyer,(Vector2)launcher.transform.position+new Vector2(4,3));
            for(int i=0;i<launcher.SalvoSize*2+1;i++)Fire(launcher);
            var delay=Object.FindObjectsOfType<RankSkillDelay>().Single();int shots=Object.FindObjectsOfType<Projectile2D>().Length;delay.enabled=false;delay.Tick(.199f);Require(Object.FindObjectsOfType<Projectile2D>().Length==shots,"Mochi echo waits 0.2s");delay.Tick(.002f);
            var echo=Object.FindObjectsOfType<Projectile2D>().Single(p=>p.name=="Mochi missile echo");Require(echo.IsMissile&&echo.LockedTarget==target,"Echo retains missile target/guidance");Near(echo.Attack.WeaponDamage,launcher.DamagePerShot*.5f,"Echo half damage");Require(launcher.ShotsFired==launcher.SalvoSize*2+1,"Echo does not advance normal counters");
            Clear();var mortar=game.Equipment.Mortar;game.Mortar.Configure(game.Artwork.Mortar,mortar,game.Progression,crewMember:game.Crew.Get(CrewRole.WeaponSpecialist));game.Mortar.enabled=false;
            game.Mortar.Stats.range=100;target=Dummy(EnemyKind.Ground,new Vector2(game.Artwork.Mortar.Muzzle.position.x+6,BattleGame.GroundHeight+.2f));
            for(int i=0;i<3;i++){Set(game.Mortar,"cooldown",0f);Call(game.Mortar,"Update");foreach(var p in Object.FindObjectsOfType<Projectile2D>())p.enabled=false;}
            Require(game.Mortar.BattleSalvosFired==3,"Mortar normal salvo counter");delay=Object.FindObjectsOfType<RankSkillDelay>().Single();delay.enabled=false;
            game.SetPaused(true);delay.Tick(1);Require(!Object.FindObjectsOfType<Projectile2D>().Any(p=>p.name=="Mochi mortar echo"),"Pause freezes mortar echo");game.SetPaused(false);delay.Tick(.201f);
            echo=Object.FindObjectsOfType<Projectile2D>().Single(p=>p.name=="Mochi mortar echo");Require(echo.IsMortar,"Echo retains mortar type");
            Near(echo.Attack.WeaponDamage,new DamageAttack(game.Mortar.Stats.damage,game.Mortar.Stats).WeaponDamage*.5f,"Mortar echo half normal damage");
            int remaining=game.Mortar.Ammo;game.Mortar.ResetBattleSkills();Require(game.Mortar.BattleSalvosFired==0&&game.Mortar.Ammo==remaining,"Mortar battle counter resets without ammo refill");
            Clear();Dummy(EnemyKind.Ground,new Vector2(game.Artwork.Mortar.Muzzle.position.x+6,BattleGame.GroundHeight+.2f));Set(game.Mortar,"cooldown",0f);Call(game.Mortar,"Update");
            Require(game.Mortar.BattleSalvosFired==1&&!Object.FindObjectsOfType<RankSkillDelay>().Any(),"New battle mortar does not inherit a third-salvo echo");
            passed.Add("Real projectile integration: Ember eighth bullet side rounds; Mochi delayed half-damage guided missile and mortar echoes, pause, no ammo/counter recursion, and mortar per-battle reset.");
        }
        static void UIChecks()
        {
            Clear();game.ReturnHome();Ranks(4);AssignCrew(true);game.UI.OpenEquipment();var view=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment);var screen=view.GetComponent<EquipmentHtmlScreen>();var wrapper=screen.transform.Find("Equipment Design 770x436");
            foreach(var item in game.Frontend.inventory)game.Unlocks.TryUnlock(item);
            int descriptions=0;
            foreach(int rank in new[]{4,5,9,10,14,15})
            {
                Ranks(rank);
                foreach(int part in new[]{0,1,2,4,6,7})
                {
                    screen.SelectPart(part);
                    for(int candidate=0;candidate<screen.VisibleCount;candidate++)
                    {
                        screen.SelectCandidate(candidate);if(!RankSkills.Has(screen.Selected))continue;
                        for(int skill=0;skill<3;skill++)
                        {
                            var icon=wrapper.Find("Skill "+skill+"/Icon").GetComponent<Image>();bool unlocked=WeaponSkills.Unlocked(rank,skill);
                            Require((icon.material==screen.template.lockedMaterial)==!unlocked,"Equipment greyscale matches rank");wrapper.Find("Skill "+skill).GetComponent<Button>().onClick.Invoke();
                            var popup=wrapper.Find("Skill Tooltip").GetComponent<SkillInfoPopup>();Require(popup!=null&&popup.Body.atlas==wrapper.Find("Crew Name").GetComponent<CrewBitmapText>().atlas,"Popup uses screen font");Require(popup.Body.Value.Length>0&&!wrapper.Find("Skill Tooltip/Text").GetComponent<Text>().enabled,"Styled popup replaces plain font");
                            var rect=(RectTransform)popup.transform;Require(rect.anchoredPosition.y-rect.rect.height>=-((RectTransform)wrapper).rect.height-.1f,"Popup fits screen");descriptions++;
                        }
                    }
                }
            }
            game.UI.ClosePopup();game.UI.OpenPopup("Crew");var crew=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Crew).GetComponent<CrewHtmlScreen>();
            foreach(int rank in new[]{4,5,9,10,14,15})
            {
                Ranks(rank);foreach(CrewRole role in Enum.GetValues(typeof(CrewRole)))
                {
                    crew.SelectStation(role);
                    Require(crew.VisibleCount==3,"Crew station shows all three rarities");
                    for(int candidate=0;candidate<crew.VisibleCount;candidate++)
                    {
                        crew.SelectCandidate(candidate);
                        for(int i=0;i<3;i++)
                        {
                            bool unlocked=WeaponSkills.Unlocked(rank,i);Require((crew.skillIcons[i].material==crew.lockedMaterial)==!unlocked,"Crew greyscale matches 5/10/15");crew.skillIcons[i].GetComponentInParent<Button>().onClick.Invoke();
                            var popup=crew.tooltip.GetComponent<SkillInfoPopup>();
                            Require(popup.Body.atlas==crew.nameLabel.atlas&&crew.tooltipText.text.Contains(RankSkills.Description(crew.Selected,i)),"Crew popup uses selected character's skill");
                        }
                    }
                }
            }
            var medikit=Accessory(AccessoryBonusType.CrewRegeneration);Ranks(4);Require(game.Progression.TryStarUp(medikit),"Accessory can Ascend");var reloaded=new PlayerProgression(game.Frontend,new PlayerWallet(Key+".Wallet"),Key);Require(reloaded.Get(medikit).Stars==5,"Accessory star save/reload");
            passed.Add("UI: equipment and all five crew roles greyed at each 5/10/15 boundary; bitmap popup fonts, content and screen bounds; accessory Ascend/save/reload. Checked "+descriptions+" equipment popups.");
        }
        static void AdvancedAccessoryChecks()
        {
            var resupply=Accessory(AccessorySkillFamily.FieldResupply);
            var protection=Accessory(AccessorySkillFamily.ActiveProtection);
            var drone=Accessory(AccessorySkillFamily.ReconDrone);
            Require(resupply.rarity==UnitRarity.Epic&&protection.rarity==UnitRarity.Legendary&&drone.rarity==UnitRarity.Legendary
                &&drone.displayName=="Recon Drone","Accessory rarity and player-facing name");
            Require(new[]{resupply.icon,protection.icon,drone.icon}.All(icon=>icon!=null)
                &&new[]{resupply.icon,protection.icon,drone.icon}.Distinct().Count()==3,"Distinct accessory artwork");
            Near(resupply.Bonus(2),6.25f,"Resupply level growth");
            Near(protection.Bonus(2),8.3f,"Protection level growth");
            Near(drone.Bonus(2),14.6f,"Recon accuracy level growth");

            Setup(15);game.Equipment.Accessories[0]=resupply;game.ResetRankSkills(true);
            Near(game.SkillReloadDuration(CrewRole.Gunner,1,4),3.2f,"First reload discount");
            Near(game.SkillReloadDuration(CrewRole.Gunner,2,4),4,"Later reload unchanged");
            Near(game.SkillReloadDuration(CrewRole.SubGunner,1,4),3.2f,"Separate first reload per slot");
            Require((bool)Call(game,"TryEmergencyResupply",CrewRole.Gunner)&&!(bool)Call(game,"TryEmergencyResupply",CrewRole.Gunner)
                &&(bool)Call(game,"TryEmergencyResupply",CrewRole.WeaponSpecialist),"Emergency reserve once per weapon");
            int oldMainAmmo=game.MainGun.Ammo, oldMachineAmmo=game.MachineGun.Ammo, oldMortarAmmo=game.Mortar.Ammo;
            int maxAmmo=game.MainGun.ReserveCapacity, startingAmmo=Mathf.CeilToInt(maxAmmo*.25f);
            Property(game.MainGun,"Ammo",startingAmmo);Property(game.MachineGun,"Ammo",0);Property(game.Mortar,"Ammo",0);
            game.RepairAfterCompletedRound();
            Near(game.MainGun.Ammo,Mathf.Min(maxAmmo,startingAmmo+Mathf.CeilToInt(maxAmmo*.06f)),"Normal round resupply");
            Near(game.MachineGun.Ammo,Mathf.CeilToInt(game.MachineGun.ReserveCapacity*.11f),"Low-ammo round bonus");
            Near(game.Mortar.Ammo,Mathf.CeilToInt(game.Mortar.ReserveCapacity*.11f),"Special weapon resupply");
            int refilled=game.MachineGun.Ammo;
            game.RepairAfterCompletedRound();Near(game.MachineGun.Ammo,refilled,"Round resupply only once");
            Property(game.MainGun,"Ammo",oldMainAmmo);Property(game.MachineGun,"Ammo",oldMachineAmmo);Property(game.Mortar,"Ammo",oldMortarAmmo);

            bool Intercept(IncomingProjectile kind)=>(bool)Call(game,"TryInterceptProjectile",kind,game.TankAimPoint);
            Setup(5);game.Equipment.Accessories[0]=protection;game.ResetRankSkills(true);
            Near(game.ResolveTankSkillAttack(Attack(),1,IncomingProjectile.Cannon).Damage,92,"Protection reduces heavy hits");
            Near(game.ResolveTankSkillAttack(Attack(),1).Damage,100,"Other hits unchanged");
            Require(!Intercept(IncomingProjectile.Cannon)&&Intercept(IncomingProjectile.Mortar)&&!Intercept(IncomingProjectile.Rocket),"5-star interception eligibility and charge");
            game.TickRankSkills(13.9f);Require(!Intercept(IncomingProjectile.Rocket),"5-star charge takes fourteen seconds");
            game.TickRankSkills(.2f);Require(Intercept(IncomingProjectile.Rocket),"5-star charge recharges");
            Setup(15);game.Equipment.Accessories[0]=protection;game.ResetRankSkills(true);
            Require(Intercept(IncomingProjectile.Cannon)&&Intercept(IncomingProjectile.Mortar)&&!Intercept(IncomingProjectile.Cannon),"Two charges at 15 stars");
            game.TickRankSkills(10f);Require(Intercept(IncomingProjectile.Cannon)&&!Intercept(IncomingProjectile.Cannon),"Recharge one charge per interval");

            Setup(15);game.Equipment.Accessories[0]=drone;game.ResetRankSkills(true);
            Near(game.AccuracyBonus,14,"Recon uses the accuracy stat");
            var stats=new WeaponCombatStats();game.ApplyAccessoryWeaponSkills(stats);Near(stats.criticalChance,0,"Recon does not unlock Targeting Computer skills");
            var targets=Enumerable.Range(0,7).Select(i=>Dummy(EnemyKind.Ground,origin+Vector2.right*i)).ToArray();
            Near(Direct(targets[0],CrewRole.Gunner,1).Damage,100,"Unscanned target has no bonus");
            game.TickRankSkills(12f);
            Near(Direct(targets[0],CrewRole.Gunner,2).Damage,100,"Scan prioritizes targets not yet hit");
            Near(Direct(targets[1],CrewRole.Gunner,3,false).Damage,100,"Bonus projectile does not spend the spot");
            Near(Direct(targets[1],CrewRole.Gunner,4).Damage,125,"First direct hit is amplified");
            Near(Direct(targets[1],CrewRole.Gunner,5).Damage,100,"Second hit consumes no bonus");
            Property(targets[1],"Health",95f);Direct(targets[1],CrewRole.Gunner,6);
            Near(Direct(targets[0],CrewRole.Gunner,7).Damage,125,"Consumed spot remains eligible to transfer on kill");
            Property(targets[2],"Health",120f);Near(Direct(targets[2],CrewRole.Gunner,8).Damage,125,"First boosted hit can kill and transfer");
            Property(targets[3],"Health",120f);Direct(targets[3],CrewRole.Gunner,9);
            Near(Direct(targets[4],CrewRole.Gunner,10).Damage,125,"Second transfer spots the next target");
            Near(Direct(targets[5],CrewRole.Gunner,11).Damage,100,"At most two transfers per scan");
            passed.Add("Epic and Legendary accessories: rarity, icons, stat scaling, round and emergency resupply, interception charges, and Recon scan damage and transfers.");
        }
        static void AdvancedArmorChecks()
        {
            var track=Armor(ArmorSkillFamily.TrackGuard);
            var field=Armor(ArmorSkillFamily.FieldService);
            var compartment=Armor(ArmorSkillFamily.Compartmented);
            var counterfire=Armor(ArmorSkillFamily.Counterfire);
            var pieces=new[]{track,field,compartment,counterfire};
            Require(track.rarity==UnitRarity.Epic&&field.rarity==UnitRarity.Epic
                &&compartment.rarity==UnitRarity.Legendary&&counterfire.rarity==UnitRarity.Legendary,"New armor rarities");
            Require(pieces.All(piece=>piece.icon!=null)&&pieces.Select(piece=>piece.icon).Distinct().Count()==4,"Distinct new armor sprites");

            int maxLevel=1;
            while(ProgressionRules.LevelCost(maxLevel)>0)maxLevel++;
            Setup(ProgressionRules.MaxStars);Ranks(ProgressionRules.MaxStars,maxLevel);
            var auditTank=game.TankProfile;
            var heavyTank=game.Frontend.tanks.Single(tank=>tank.ArmorSlots==2);
            Set(game,"tankDefinition",heavyTank);game.Equipment.ConfigureTank(heavyTank);
            var heavy=Armor(ArmorSkillFamily.Heavy);
            float existingLimit=game.CalculateTankStats(heavy,Armor(ArmorSkillFamily.Basic)).armor;
            foreach(var piece in pieces)
                foreach(var second in game.Frontend.inventory.OfType<ArmorDefinition>().Where(item=>item!=piece))
                    Require(game.CalculateTankStats(piece,second).armor<=existingLimit,piece.displayName+" plus "+second.displayName+" stays within the existing limit");
            Set(game,"tankDefinition",auditTank);game.Equipment.ConfigureTank(auditTank);

            void Equip(ArmorDefinition piece)
            {
                Setup(15);game.SetStance(TankStance.Defensive);
                Set(game.Equipment,"<Armor>k__BackingField",piece);
                Near(game.ResolveTankSkillAttack(Attack(),1).Damage,100,piece.displayName+" adds no direct damage reduction");
            }

            Equip(track);
            game.BaseTankStats.advanceSpeed=2f;
            Near(game.TankAdvanceSpeed,2f,"Track Guard stationary speed");
            Near((float)Call(game,"AdvanceSpeed",true),2.2f,"Track Guard advancing speed");
            game.SetStance(TankStance.Aggressive);Set(game,"tankVelocity",Vector2.right);
            game.TickRankSkills(1.9f);Near(game.SkillReloadDuration(CrewRole.Gunner,1,4),4,"Reload charge requires two seconds");
            game.TickRankSkills(.11f);Near(game.SkillReloadDuration(CrewRole.SubGunner,1,4),3.2f,"Track Guard shortens next reload");
            Near(game.SkillReloadDuration(CrewRole.Gunner,2,4),4,"Track Guard charge shared by all slots");
            game.DamageHull(100);
            float activeUntil=(float)game.GetType().GetField("trackGuardEvasionUntil",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game);
            Near(activeUntil,5.01f,"Track Guard evasion starts on advancing hull hit");
            game.TickRankSkills(1f);game.DamageHull(20);
            Near((float)game.GetType().GetField("trackGuardEvasionUntil",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game),activeUntil,"Evasion trigger cooldown");

            Equip(field);
            Property(game,"Hull",400f);game.RepairAfterCompletedRound();Near(game.Hull,440,"Field Service flat low-hull round repair");
            game.RepairAfterCompletedRound();Near(game.Hull,440,"One Field Service repair per round");
            game.DamageHull(200);Near(game.Hull,240,"Field Service leaves crossing hit intact");
            game.TickRankSkills(5f);Near(game.Hull,285,"Field Service restores 45 HP total");
            game.DamageHull(100);game.TickRankSkills(5f);Near(game.Hull,185,"No second emergency repair");

            Equip(compartment);
            game.DamageHull(810);Near(game.Hull,190,"Compartmented threshold hit retains full damage");
            Near(game.SkillReloadDuration(CrewRole.Gunner,1,4),3,"Compartmented main reload");
            Near(game.SkillReloadDuration(CrewRole.SubGunner,1,4),3,"Compartmented sub reload");
            Near(game.SkillReloadDuration(CrewRole.WeaponSpecialist,1,4),3,"Compartmented special reload");
            Near(game.SkillReloadDuration(CrewRole.WeaponSpecialist,2,4),4,"Compartmented only one reload per slot");
            game.TickRankSkills(4f);Near(game.Hull,230,"Compartmented repairs do not run in parallel");
            game.TickRankSkills(6f);Near(game.Hull,290,"Compartmented repairs restore 100 HP total");
            game.DamageHull(110);game.TickRankSkills(6f);Near(game.Hull,180,"No repeat deep repair");

            Equip(counterfire);
            Set(game.MainGun,"cooldown",4f);Set(game.MachineGun,"cooldown",3f);
            game.DamageHull(80);Near(game.Hull,920,"Counterfire activates on damage without mitigating it");
            float Cooldown(AutoTurret turret)=>(float)typeof(AutoTurret).GetField("cooldown",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(turret);
            Near(Cooldown(game.MainGun),3.2f,"Main gun active reload reduced");
            Near(Cooldown(game.MachineGun),2.4f,"Sub-weapon active reload reduced");
            Near(game.TankShot(CrewRole.Gunner,1,false,false,null).damageMultiplier,1,"Bonus shot cannot trigger Counterfire");
            Near(game.TankShot(CrewRole.Gunner,2,true,true,null).damageMultiplier,1.3f,"Counterfire next normal main salvo");
            Near(game.TankShot(CrewRole.Gunner,2,true,false,null).damageMultiplier,1.3f,"Counterfire retained across salvo");
            game.DamageHull(80);Near(Cooldown(game.MainGun),3.2f,"Counterfire cooldown prevents a second reload cut");
            Near(game.TankShot(CrewRole.Gunner,3,true,true,null).damageMultiplier,1,"Counterfire salvo spent");
            Set(game.MainGun,"cooldown",0f);Set(game.MachineGun,"cooldown",0f);
            passed.Add("New armor: all Heavy Tank pairings at max progression, reload charges, movement and evasion, fixed and queued repairs, and Counterfire.");
        }
        static void Live()
        {
            try
            {
                game=BattleGame.Instance;Require(game!=null,"Game boots");foreach(var item in game.Frontend.inventory.Cast<Object>().Concat(game.Frontend.crew.members))originals[item]=JsonUtility.ToJson(item);
                var tank=Object.Instantiate(game.TankProfile);tank.startingLevel=20;Set(game,"tankDefinition",tank);game.Equipment.ConfigureTank(tank);
                var stage=Object.Instantiate(game.Stage.Definition);stage.playerOnboarding=false;game.SelectStage(stage);game.StartBattle();game.SetStance(TankStance.Defensive);game.enabled=false;game.Stage.enabled=false;StageProgressionAudit.DisableWeapons(game);origin=new Vector2(game.TankAimPoint.x+6,BattleGame.GroundHeight+5);
                Require(game.Frontend.inventory.OfType<ArmorDefinition>().Count()==7&&game.Frontend.inventory.OfType<AccessoryDefinition>().Count()==8,"Armor and accessory catalog");
                foreach(var item in game.Frontend.inventory.Cast<Object>().Concat(game.Frontend.crew.members).Where(RankSkills.Has))
                    for(int i=0;i<3;i++)Require(RankSkills.Description(item,i).Length>0,"Missing skill description for "+item.name);
                AdvancedCrewChecks();AdvancedArmorChecks();AdvancedAccessoryChecks();ArmorChecks();AccessoryChecks();CrewChecks();EchoAndSideChecks();UIChecks();
                foreach(var pair in originals)Require(JsonUtility.ToJson(pair.Key)==pair.Value,"Runtime preserves source assets: "+pair.Key.name);
                Require(!errors,"No runtime errors");
                if(capture)
                {
                    var window=EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));MegaTanksSetup.SetLandscapeGameView(window);window.Show();
                    Directory.CreateDirectory("Checks/RankSkills");capturePhase=0;captureAt=EditorApplication.timeSinceStartup+.7;EditorApplication.update+=Capture;return;
                }
                Finish(0);
            }
            catch(Exception e){Debug.LogException(e);Finish(1);}
        }
        static void Finish(int code)
        {
            EditorApplication.update-=Capture;
            Application.logMessageReceived-=Log;EditorApplication.playModeStateChanged-=Entered;saves?.Dispose();UnityEngine.Random.state=random;
            EditorSettings.enterPlayModeOptionsEnabled=oldOptions;EditorSettings.enterPlayModeOptions=options;
            Directory.CreateDirectory("Checks/RankSkills");File.WriteAllText("Checks/RankSkills/Result.txt",(code==0?"PASS":"FAIL")+"\n"+string.Join("\n",passed));Debug.Log("RANK_SKILLS_AUDIT_"+(code==0?"PASS":"FAIL")+": "+string.Join(" | ",passed));
            if(Application.isBatchMode)EditorApplication.Exit(code);else EditorApplication.isPlaying=false;
        }
        static void Capture()
        {
            // Batch-mode safeArea can describe the physical desktop rather than the Game View.
            // Frame captures against the actual canvas viewport at the game's 1920x1080 design size.
            var canvas=(RectTransform)game.UI.transform;var safe=game.UI.GetComponent<UICanvasLayout>().safeArea;
            safe.localScale=Vector3.one*Mathf.Min(canvas.rect.width/1920,canvas.rect.height/1080);safe.anchoredPosition=Vector2.zero;
            if(EditorApplication.timeSinceStartup<captureAt)return;captureAt=EditorApplication.timeSinceStartup+.7;
            try
            {
                switch(capturePhase++)
                {
                    case 0:
                        Ranks(4);game.UI.ClosePopup();game.UI.OpenEquipment();
                        var screen=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();screen.SelectPart(4);
                        for(int i=0;i<screen.VisibleCount;i++){screen.SelectCandidate(i);if(screen.Selected==Armor(ArmorSkillFamily.Heavy))break;}
                        screen.transform.Find("Equipment Design 770x436/Skill 2").GetComponent<Button>().onClick.Invoke();break;
                    case 1:ScreenCapture.CaptureScreenshot(Path.GetFullPath("Checks/RankSkills/Equipment-Locked.png"));break;
                    case 2:
                        Ranks(15);game.UI.ClosePopup();game.UI.OpenPopup("Crew");
                        var crew=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Crew).GetComponent<CrewHtmlScreen>();crew.SelectStation(CrewRole.Gunner);crew.skillIcons[1].GetComponentInParent<Button>().onClick.Invoke();break;
                    case 3:ScreenCapture.CaptureScreenshot(Path.GetFullPath("Checks/RankSkills/Crew-Unlocked.png"));break;
                    case 4:
                        Require(File.Exists("Checks/RankSkills/Equipment-Locked.png")&&File.Exists("Checks/RankSkills/Crew-Unlocked.png"),"Screenshots rendered");
                        passed.Add("Rendered Garage locked-skill and Crew unlocked-skill popup screenshots.");Finish(0);break;
                }
            }
            catch(Exception e){Debug.LogException(e);Finish(1);}
        }
    }
}
