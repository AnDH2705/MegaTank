using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class CrewAbilityAudit
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        static StageRewardSaveScope saves;
        static bool enabled;
        static EnterPlayModeOptions options;
        public static void Run()
        {
            saves = new StageRewardSaveScope();
            PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey, "{\"step\":4}");
            enabled = EditorSettings.enterPlayModeOptionsEnabled;
            options = EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged += Entered;
            EditorApplication.isPlaying = true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= Entered;
            EditorApplication.delayCall += Check;
        }
        static void Require(bool value,string message) { if (!value) throw new Exception(message); }
        static void TickFlight(ScrapCollectionEffect flight,float delta=0)=>
            typeof(ScrapCollectionEffect).GetMethod("Tick",Private).Invoke(flight,new object[]{delta});
        static void CheckCounterCountUp(BattleGame g,ScrapCollectionEffect flight,string key,int previous,int actual)
        {
            var hud=UnityEngine.Object.FindObjectOfType<CombatHudPresentation>(true);
            int Shown(int total)=>(int)typeof(CombatHudPresentation).GetMethod("PresentedResource",Private)
                .Invoke(hud,new object[]{g,key,total});
            void Tick(float delta)=>typeof(CombatHudPresentation).GetMethod("TickResourceGains",Private)
                .Invoke(hud,new object[]{g,delta});
            Require(Shown(actual)==previous,"Counter changed before icon arrival: "+key);
            Tick(5);
            Require(Shown(actual)==previous,"Waiting counter timed out before arrival: "+key);
            typeof(ScrapCollectionEffect).GetField("age",Private).SetValue(flight,1.06f);
            TickFlight(flight);
            Require(Shown(actual)==previous,"Arrival should start count up from old total: "+key);
            g.SetPaused(true);Tick(1);g.SetPaused(false);
            Require(Shown(actual)==previous,"Pause must freeze counter animation: "+key);
            Tick(.25f);
            Require(Shown(actual)>previous && Shown(actual)<actual,"Missing count-up midpoint: "+key);
            Require(Shown(actual-1)==Mathf.Max(0,Shown(actual)-1),"Spending/firing must remain visible: "+key);
            Tick(.25f);
            Require(Shown(actual)==actual,"Counter did not reach actual total: "+key);
        }
        static void CheckCardFeedback(BattleGame g,UIView battleHud)
        {
            int level=g.TemporaryTankLevels;
            typeof(BattleGame).GetMethod("ApplyTemporaryTankLevel",Private).Invoke(g,null);
            var upgrade=GameObject.Find("Tank level up")?.GetComponent<CrewAbilityEffect>();
            Require(g.TemporaryTankLevels==level+1 && upgrade!=null,"Temporary level must show tank upgrade");
            Require(upgrade.GetComponent<MeshFilter>().sharedMesh.vertexCount>0,"Empty tank upgrade effect");
            typeof(CrewAbilityEffect).GetField("elapsed",Private).SetValue(upgrade,.65f);
            upgrade.SendMessage("LateUpdate");
            g.UI.SendMessage("LateUpdate");
            ItemProgressionAudit.Capture(g,"Temporary-Level-Up");
            g.Vfx.Clear();
            Require(!upgrade.gameObject.activeSelf,"Upgrade effect cleanup");

            var supply=new CardDefinition{effect=CardEffect.Resupply,fraction=.25f,title="Resupply",art=g.UI.Skin.panel};
            var hud=UnityEngine.Object.FindObjectOfType<CombatHudPresentation>(true);
            var art=new[]{hud.cannonAmmo,hud.mgAmmo,hud.mortarAmmo};
            var keys=new[]{"cannon","mg","mortar"};
            var labels=new[]{"Main gun ammo collection","Anti Air ammo collection","Special weapon ammo collection"};
            for(int scenario=0;scenario<3;scenario++)
            {
                typeof(AutoTurret).GetProperty("Ammo").SetValue(g.MainGun,scenario==0?0:g.MainGun.ReserveCapacity);
                typeof(AutoTurret).GetProperty("Ammo").SetValue(g.MachineGun,scenario==2?g.MachineGun.ReserveCapacity:0);
                typeof(MortarWeapon).GetProperty("Ammo").SetValue(g.Mortar,scenario==0?0:g.Mortar.ReserveCapacity);
                typeof(CardRewardSystem).GetMethod("OpenReward",Private).Invoke(g.Rewards,new object[]{1,new[]{supply}});
                g.UI.SendMessage("LateUpdate");
                g.UI.GetComponent<UICanvasLayout>().View(UIScreen.Rewards).Get<UnityEngine.UI.Button>("Card 1/Action").onClick.Invoke();
                var effects=UnityEngine.Object.FindObjectsOfType<ScrapCollectionEffect>();
                Require(effects.Length==(scenario==0?3:scenario==1?1:0),"Only restored ammo types should animate");
                Require(g.MainGun.Ammo>0 && g.MachineGun.Ammo>0 && g.Mortar.Ammo>0,"Resupply must still restore ammunition");
                foreach(var effect in effects)
                {
                    var images=effect.GetComponentsInChildren<UnityEngine.UI.Image>();
                    Require(images.Length==7 && images.All(i=>!i.raycastTarget),"Seven nonblocking ammo icons");
                    int index=Array.IndexOf(labels,effect.name);
                    Require(index>=0 && images.All(i=>i.sprite==art[index]),"Wrong ammo artwork");
                    var destination=(RectTransform)typeof(ScrapCollectionEffect).GetField("destination",Private).GetValue(effect);
                    Require(destination==battleHud.transform.Find(keys[index]+" Bar"),"Ammo flies to wrong counter");
                    g.SetPaused(true);TickFlight(effect,1);g.SetPaused(false);
                    Require((float)typeof(ScrapCollectionEffect).GetField("age",Private).GetValue(effect)==0,"Pause must freeze ammo icons");
                    typeof(ScrapCollectionEffect).GetField("age",Private).SetValue(effect,.52f);
                    TickFlight(effect);
                }
                g.UI.SendMessage("LateUpdate");
                if(scenario==0)ItemProgressionAudit.Capture(g,"Resupply-Collection");
                if(scenario==0)
                    foreach(var effect in effects)
                    {
                        int index=Array.IndexOf(labels,effect.name);
                        int actual=index==0?g.MainGun.Ammo:index==1?g.MachineGun.Ammo:g.Mortar.Ammo;
                        Require(battleHud.Get<UnityEngine.UI.Text>(keys[index]+" Value").text.StartsWith("0 /"),"Ammo label changed before arrival");
                        Require(battleHud.Get<UnityEngine.UI.Image>(keys[index]+" Bar").fillAmount==0,"Ammo bar filled before arrival");
                        CheckCounterCountUp(g,effect,keys[index],0,actual);
                    }
                g.ClearEncounterTransient();
                Require(effects.All(e=>!e.gameObject.activeSelf),"Resupply cleanup");
                g.UI.SendMessage("LateUpdate");
                Require(battleHud.Get<UnityEngine.UI.Text>("mg Value").text==$"{g.MachineGun.Ammo} / {g.MachineGun.ReserveCapacity}","Cancelled flight left stale ammo count");
            }
            CheckOverlappingCollections(g,hud);
        }
        static void CheckOverlappingCollections(BattleGame g,CombatHudPresentation hud)
        {
            var target=(RectTransform)hud.transform.Find("Battle resources/Scraps icon");
            var hold=typeof(CombatHudPresentation).GetMethod("AnimateResourceGain",Private);
            var tick=typeof(CombatHudPresentation).GetMethod("TickResourceGains",Private);
            int Shown()=>(int)typeof(CombatHudPresentation).GetMethod("PresentedResource",Private)
                .Invoke(hud,new object[]{g,"scraps",g.Rewards.Scraps});
            var first=ScrapCollectionEffect.Show(g,g.UI.transform,target.position,target,hud.partsIcon);
            var second=ScrapCollectionEffect.Show(g,g.UI.transform,target.position,target,hud.partsIcon);
            int before=g.Rewards.Scraps;
            g.Rewards.AddScraps(30);
            hold.Invoke(hud,new object[]{g,"scraps",10,first});
            hold.Invoke(hud,new object[]{g,"scraps",20,second});
            Require(Shown()==before,"Overlapping rewards must both wait");
            TickFlight(first,1.06f);tick.Invoke(hud,new object[]{g,.5f});
            Require(Shown()==before+10,"First arrival must leave second reward hidden");
            TickFlight(second,1.06f);tick.Invoke(hud,new object[]{g,.25f});
            Require(Shown()>before+10 && Shown()<before+30,"Second arrival must count up independently");
            tick.Invoke(hud,new object[]{g,.25f});
            Require(Shown()==g.Rewards.Scraps,"Overlapping rewards must finish at actual total");
            g.ClearEncounterTransient();
        }
        static void CheckMinimumRange(BattleGame g,EnemyEntity ground,EnemyEntity air)
        {
            var enemies=(List<EnemyEntity>)typeof(BattleGame).GetField("enemies",Private).GetValue(g);
            var positions=enemies.ToDictionary(e=>e,e=>e.transform.position);
            int mainAmmo=g.MainGun.Ammo,aaAmmo=g.MachineGun.Ammo;
            try
            {
                foreach(var enemy in enemies)enemy.transform.position+=Vector3.right*10000;
                foreach(var gun in new[]{g.MainGun,g.MachineGun})
                {
                    gun.Stats.accuracy=200;
                    ground.transform.position=gun.transform.position+Vector3.right*(gun.MinimumRange+3);
                    air.transform.position=gun.transform.position+Vector3.right*(gun.MinimumRange+3)+Vector3.up;
                    gun.TickWeapon();
                    Require(gun.Target!=null,"No eligible target "+gun.DisplayName);
                    ground.transform.position=gun.transform.position+Vector3.right*.1f+Vector3.down*4;
                    air.transform.position=gun.transform.position+Vector3.left*.1f+Vector3.up*2;
                    int shots=gun.ShotsFired,ammo=gun.Ammo;
                    gun.TickWeapon();
                    Require(gun.Target==null && gun.ShotsFired==shots && gun.Ammo==ammo,"Fired into minimum range "+gun.DisplayName);
                    Require(Quaternion.Angle(gun.Artwork.transform.localRotation,Quaternion.identity)<.01f,"Did not rest "+gun.DisplayName);
                    ground.transform.position+=Vector3.right*(gun.MinimumRange+3);
                    gun.TickWeapon();
                    Require(gun.Target==ground,"Did not reacquire fallback target "+gun.DisplayName);
                }
                Debug.Log("MINIMUM_RANGE_PASS");
            }
            finally
            {
                foreach(var entry in positions)entry.Key.transform.position=entry.Value;
                typeof(AutoTurret).GetProperty("Ammo").SetValue(g.MainGun,mainAmmo);
                typeof(AutoTurret).GetProperty("Ammo").SetValue(g.MachineGun,aaAmmo);
                g.ClearEncounterTransient();
            }
        }
        static void CheckWeaponEffect(BattleGame g,TankShotContext shot,CrewDefinition member)
        {
            Require(GameObject.Find(member.abilityName)==null,"Unexpected floating icon");
            var shell=new GameObject("Double Charge test").AddComponent<Projectile2D>();
            Vector2 origin=g.Artwork.Mortar.Muzzle.position;
            shell.InitializeMortar(origin,new Vector2(4,10),1,10,.1f,.2f,g.Mortar.Stats.shellWidth,g.Mortar.Definition.projectileSprite);
            var visual=shell.transform.Find("Shell").GetComponent<SpriteRenderer>();
            var original=visual.sprite;
            shell.ConfigureTankShot(shot);
            var trail=shell.GetComponentInChildren<CrewAbilityEffect>();
            Require(trail!=null && trail.GetComponent<MeshFilter>().sharedMesh.vertexCount>0,"Missing charged trail");
            Require(visual.enabled && original!=null && visual.sprite==original &&
                visual.sortingOrder>trail.GetComponent<MeshRenderer>().sortingOrder,"Charged projectile artwork hidden");
            Require(GameObject.Find(member.abilityName+" launch")!=null,"Missing launch "+member.name);
            var tick=typeof(Projectile2D).GetMethod("Tick",Private);
            for(int i=0;i<12;i++)
            {
                tick.Invoke(shell,new object[]{.016f});
                trail.SendMessage("LateUpdate");
            }
            if(g.AutoCast && member.name=="Mochi") CaptureCharge(g,origin+Vector2.up*.6f,"launch");
            Vector2 impact=new Vector2(origin.x+8,BattleGame.GroundHeight);
            typeof(Projectile2D).GetMethod("Detonate",Private).Invoke(shell,new object[]{impact});
            Require(GameObject.Find(member.abilityName+" impact")!=null && !trail.gameObject.activeInHierarchy,"Impact or cleanup "+member.name);
            if(g.AutoCast && member.name=="Mochi") CaptureCharge(g,impact+Vector2.up*.7f,"impact");
        }
        static void CaptureCharge(BattleGame g,Vector2 center,string phase)
        {
            var burst=GameObject.Find("Double Charge "+phase).GetComponent<CrewAbilityEffect>();
            typeof(CrewAbilityEffect).GetField("elapsed",Private).SetValue(burst,phase=="launch"?.14f:.22f);
            burst.SendMessage("Draw");
            var camera=g.TankCamera;
            var position=camera.transform.position;
            var size=camera.orthographicSize;
            var previous=RenderTexture.active;
            var target=camera.targetTexture;
            var rt=RenderTexture.GetTemporary(800,600,24);
            var frame=new Texture2D(800,600,TextureFormat.RGB24,false);
            try
            {
                camera.transform.position=new Vector3(center.x,center.y,position.z);
                camera.orthographicSize=3;
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                frame.ReadPixels(new Rect(0,0,800,600),0,0);
                System.IO.Directory.CreateDirectory("Temp");
                System.IO.File.WriteAllBytes("Temp/Mochi-"+phase+".png",frame.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=target;
                camera.orthographicSize=size;
                camera.transform.position=position;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(frame);
            }
        }
        static void Check()
        {
            int code=0;
            try
            {
                var g=BattleGame.Instance;
                var repairCard=new CardDefinition{effect=CardEffect.Repair,fraction=.25f};
                typeof(BattleGame).GetProperty("Hull").SetValue(g,g.MaxHull*.5f);
                g.ApplyCardEffect(repairCard);
                var repair=GameObject.Find("Tank repair")?.GetComponent<CrewAbilityEffect>();
                Require(repair!=null && repair.GetComponent<MeshFilter>().sharedMesh.vertexCount>0,"Repair card healing artwork");
                Require(g.Hull>g.MaxHull*.5f,"Repair card HP");
                typeof(BattleGame).GetProperty("Hull").SetValue(g,g.MaxHull);
                g.Vfx.Clear();
                g.ApplyCardEffect(repairCard);
                Require(GameObject.Find("Tank repair")==null,"Full HP must not show healing");
                var stage=UnityEngine.Object.Instantiate(g.Frontend.stages.Last(s=>s!=null));
                stage.playerOnboarding=false;
                g.SelectStage(stage);g.StartBattle();
                typeof(BattleGame).GetField("temporaryLevels",Private).SetValue(g,100);
                var crew=(Dictionary<CrewRole,CrewDefinition>)typeof(BattleGame).GetField("rescuedCrew",Private).GetValue(g);
                foreach(var member in g.Frontend.crew.members.Where(m=>m.UsesLegacySkills)) crew[member.role]=member;
                foreach(var unit in g.AlliedCrew)unit.ResetForRun();
                g.TickRankSkills(.01f);
                g.UI.SendMessage("LateUpdate");
                var battleHud=g.UI.GetComponent<UICanvasLayout>().View(UIScreen.BattleHUD);
                CombatHudAudit.VerifyHealthBar(battleHud);
                var strip=(RectTransform)battleHud.transform.Find("Crew abilities");
                var icons=g.AlliedCrew.Select(u=>(RectTransform)strip.Find(u.Role.ToString())).ToArray();
                Require(icons.Length==5 && icons.All(r=>r.gameObject.activeSelf) &&
                    Mathf.Abs(icons[0].anchoredPosition.x+icons[4].anchoredPosition.x+icons[4].rect.width)<.01f,
                    "Equipped skills should be centered independently of Auto Cast");
                int ammoBefore=g.MainGun.Ammo;
                typeof(AutoTurret).GetProperty("Ammo").SetValue(g.MainGun,g.MainGun.ReserveCapacity/2);
                g.UI.SendMessage("LateUpdate");
                var ammoFill=battleHud.Get<UnityEngine.UI.Image>("cannon Bar");
                Require(ammoFill.gameObject.activeInHierarchy && Mathf.Abs(ammoFill.fillAmount-g.MainGun.Ammo/(float)g.MainGun.ReserveCapacity)<.001f,"Ammo bar must reflect remaining reserve");
                var ground=g.SpawnEnemy(EnemyKind.Ground,new Vector2(g.TankCamera.transform.position.x,-4.25f));
                var air=g.SpawnEnemy(EnemyKind.Flyer,new Vector2(g.TankCamera.transform.position.x+5,2.3f));
                var scrapCard=new CardDefinition{effect=CardEffect.Scraps,scraps=100,title="Scraps",art=g.UI.Skin.panel};
                typeof(CardRewardSystem).GetMethod("OpenReward",Private).Invoke(g.Rewards,new object[]{1,new[]{scrapCard}});
                g.UI.SendMessage("LateUpdate");
                int scrapsBefore=g.Rewards.Scraps;
                g.UI.GetComponent<UICanvasLayout>().View(UIScreen.Rewards).Get<UnityEngine.UI.Button>("Card 1/Action").onClick.Invoke();
                Require(g.Rewards.Scraps==scrapsBefore+100,"Scrap reward amount");
                var collection=UnityEngine.Object.FindObjectOfType<ScrapCollectionEffect>();
                Require(collection!=null && collection.GetComponentsInChildren<UnityEngine.UI.Image>().Length==7,"Scrap card collection");
                typeof(ScrapCollectionEffect).GetField("age",Private).SetValue(collection,.52f);
                TickFlight(collection);
                g.UI.SendMessage("LateUpdate");
                ItemProgressionAudit.Capture(g,"Scrap-Collection");
                var scrapText=(UnityEngine.UI.Text)typeof(CombatHudPresentation).GetField("scraps",Private)
                    .GetValue(UnityEngine.Object.FindObjectOfType<CombatHudPresentation>(true));
                Require(scrapText.text==scrapsBefore.ToString("N0"),"Scrap label changed before arrival: "+scrapText.text+" expected "+scrapsBefore);
                CheckCounterCountUp(g,collection,"scraps",scrapsBefore,g.Rewards.Scraps);
                g.UI.SendMessage("LateUpdate");
                Require(scrapText.text==g.Rewards.Scraps.ToString("N0"),"Scrap label did not reach awarded total");
                g.ClearEncounterTransient();
                Require(!collection.gameObject.activeSelf,"Scrap collection cleanup");
                CheckCardFeedback(g,battleHud);
                ItemProgressionAudit.Capture(g,"Crew-HUD");
                var preset=g.Backgrounds.CurrentIndex;
                g.Backgrounds.ApplyPreset(0);
                ItemProgressionAudit.Capture(g,"Crew-HUD-Wide",2592);
                g.Backgrounds.ApplyPreset(preset);
                CheckMinimumRange(g,ground,air);
                typeof(AutoTurret).GetProperty("Ammo").SetValue(g.MainGun,ammoBefore);
                crew.Clear();
                foreach(var unit in g.AlliedCrew)unit.ResetForRun();
                ground.transform.position=g.TankAimPoint+Vector2.right;
                air.transform.position=g.TankAimPoint+Vector2.up*4;
                int count=0;
                var hud=UnityEngine.Object.FindObjectOfType<CombatHudPresentation>(true);
                Require(hud!=null,"Missing battle HUD");
                foreach(var castMode in new[]{"Automatic","Manual","Manual with Auto Cast"})
                foreach(var c in g.Frontend.crew.members)
                {
                    bool automatic=castMode=="Automatic";
                    bool manualWithAuto=castMode=="Manual with Auto Cast";
                    g.Vfx.Clear();
                    Require(c.abilityIcon!=null && c.abilityIcon.name==c.name,"Icon "+c.name);
                    Require(c.abilityCooldown>0&&!string.IsNullOrWhiteSpace(c.abilityName)&&!string.IsNullOrWhiteSpace(c.abilityDescription),c.name);
                    crew.Clear();crew[c.role]=c;g.ResetRankSkills(true);
                    var unit=g.AlliedCrew.First(u=>u.Role==c.role);
                    unit.ResetForRun();
                    unit.Tick(.01f);
                    if(c.role==CrewRole.Commando)
                    {
                        unit.Tick(.01f);
                        Require(unit.Active,"Deployment "+c.name);
                        ground.transform.position=unit.transform.position+Vector3.right;
                        unit.Weapon.accuracy=200;
                        typeof(CommandoUnit).GetProperty("Health").SetValue(unit,unit.MaxHealth*.5f);
                    }
                    if(c.name=="Tess")typeof(BattleGame).GetProperty("Hull").SetValue(g,g.MaxHull*.5f);
                    if(c.name=="Jun")typeof(AutoTurret).GetProperty("Ammo").SetValue(g.MainGun,0);
                    float before=ground.Health;
                    g.SetPaused(true);g.TickRankSkills(100);g.SetPaused(false);
                    g.TickRankSkills(c.abilityCooldown-.1f);
                    hud.Refresh(g);
                    var tile=hud.transform.Find("Crew abilities/"+c.role);
                    Require(tile.gameObject.activeSelf && tile.Find("Round mask").GetComponent<UnityEngine.UI.Mask>()!=null && tile.Find("Round mask/Icon").GetComponent<UnityEngine.UI.Image>().sprite==c.abilityIcon,"HUD icon "+c.name);
                    var toggle=hud.transform.Find("Crew abilities/Auto Cast").GetComponent<UnityEngine.UI.Toggle>();
                    if(count==0)Require(toggle.isOn && g.AutoCast,"Default auto cast");
                    toggle.isOn=automatic;
                    Require(g.AutoCast==automatic,"Toggle");
                    var timer=tile.Find("Cooldown").GetComponent<UnityEngine.UI.Text>();
                    Require(timer.text=="1s","Countdown "+c.name+" "+timer.text);
                    var ring=tile.Find("Charge").GetComponent<UnityEngine.UI.Image>();
                    Require(ring.fillAmount>0 && ring.fillAmount<1,"Cooldown ring must fill gradually "+c.name);
                    tile.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    hud.Refresh(g);
                    var detail=hud.transform.Find("Crew abilities/Ability details/Description");
                    Require(detail.parent.gameObject.activeSelf && detail.GetComponent<UnityEngine.UI.Text>().text.Contains(c.abilityName),"Details "+c.name);
                    var target=c.name=="Kestrel"?air:ground;
                    bool weapon=c.role!=CrewRole.Driver&&c.role!=CrewRole.Commando;
                    var states=(Array)typeof(BattleGame).GetField("abilities",Private).GetValue(g);
                    var state=states.GetValue((int)c.role);
                    var requested=state.GetType().GetField("manualCastRequested");
                    Require(!(bool)requested.GetValue(state),"Cooldown tap requested a cast "+c.name);
                    if(weapon) Require(g.TankShot(c.role,1,true,true,target).damageMultiplier<1.3f,"Early "+c.name);
                    g.ResetRankSkills(false);
                    g.TickRankSkills(.2f);
                    if(!automatic)
                    {
                        if(manualWithAuto)
                        {
                            toggle.isOn=true;
                            Require(g.AutoCast,"Auto Cast did not enable for manual tap "+c.name);
                        }
                        hud.Refresh(g);
                        Require(timer.text=="READY" && ring.fillAmount==1,"Ready stays full "+c.name);
                        if(weapon&&!manualWithAuto)Require(g.TankShot(c.role,5,true,true,target).damageMultiplier<1.3f,"Auto fired "+c.name);
                        var click=tile.GetComponent<UnityEngine.UI.Button>().onClick;
                        click.Invoke();hud.Refresh(g);
                        Require((bool)requested.GetValue(state),"Ready manual tap rejected in "+castMode+": "+c.name);
                        Require(timer.text=="READY","Ready until activated "+c.name);
                        click.Invoke();hud.Refresh(g);
                        Require(timer.text=="READY","Repeated tap preserves readiness "+c.name);
                        click.Invoke();g.TickRankSkills(.01f);
                    }
                    if(weapon)
                    {
                        hud.Refresh(g);
                        Require(timer.text=="READY","Ready "+c.name);
                        if(c.name=="Kestrel")Require(g.TankShot(c.role,2,true,true,ground).damageMultiplier<1.3f,"Kestrel ground");
                        var activeShot=g.TankShot(c.role,3,true,true,target);
                        Require(activeShot.damageMultiplier>=1.3f,"Missing "+c.name);
                        CheckWeaponEffect(g,activeShot,c);
                        Require(g.TankShot(c.role,4,true,true,target).damageMultiplier<1.3f,"Repeated "+c.name);
                    }
                    if(c.name=="Tess")Require(g.Hull>g.MaxHull*.6f,"Repair");
                    if(!weapon)Require(GameObject.Find(c.abilityName)?.GetComponent<CrewAbilityEffect>()!=null,"Missing support effect "+c.name);
                    if(c.name=="Jun")Require(g.MainGun.Ammo>0 && c.supplyDropArt!=null && GameObject.Find("Supply crate")!=null,"Resupply");
                    if(c.name=="Pip")Require((float)typeof(BattleGame).GetField("evasiveTime",Private).GetValue(g)>0,"Evasion");
                    if(c.name=="Olive")Require(unit.Health>unit.MaxHealth*.75f,"Heal");
                    if(c.name=="Moss")Require(ground.Stunned,"Stun");
                    if(c.name=="Fern")Require(ground.Health<before,"Strike");
                    var castFlash=GameObject.Find(c.name+" cast flash")?.GetComponent<CrewAbilityEffect>();
                    Require(castFlash!=null,"Missing crew cast highlight "+c.name);
                    var caster=(Renderer)typeof(CrewAbilityEffect).GetField("highlightedCrew",Private).GetValue(castFlash);
                    Require(caster!=null && caster.transform.IsChildOf(unit.transform),"Flash highlights wrong crew "+c.name);
                    castFlash.SendMessage("LateUpdate");
                    Require(Vector3.Distance(castFlash.transform.position,caster.bounds.center)<.001f,"Flash does not follow caster "+c.name);
                    float flashTime=(float)typeof(CrewAbilityEffect).GetField("elapsed",Private).GetValue(castFlash);
                    g.SetPaused(true);castFlash.SendMessage("LateUpdate");g.SetPaused(false);
                    Require((float)typeof(CrewAbilityEffect).GetField("elapsed",Private).GetValue(castFlash)==flashTime,"Cast flash advances during pause");
                    if(automatic && c.name=="Mochi")ItemProgressionAudit.Capture(g,"Crew-Cast-Flash");
                    foreach(var fx in g.Vfx.GetComponentsInChildren<CrewAbilityEffect>())
                    {
                        fx.SendMessage("LateUpdate");
                        Require(fx.GetComponent<MeshFilter>().sharedMesh.vertexCount>0,"Empty effect "+fx.name);
                    }
                    hud.Refresh(g);
                    Require(timer.text==Mathf.CeilToInt(c.abilityCooldown)+"s","Recharge "+c.name);
                    tile.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    Require(!(bool)requested.GetValue(state),"Cooldown tap allowed a second cast "+c.name);
                    Require(g.AutoCast==(automatic||manualWithAuto),"Manual tap changed Auto Cast "+c.name);
                    Debug.Log("ABILITY_PASS "+castMode+" "+c.name);
                    if(!ground.Alive)ground=g.SpawnEnemy(EnemyKind.Ground,g.TankAimPoint+Vector2.right);
                    count++;
                }
                Require(count==45,"Roster count");
                RankSkillCue.Show("Wave cleanup",g.TankAimPoint,Color.white,1,10);
                var enemies=(List<EnemyEntity>)typeof(BattleGame).GetField("enemies",Private).GetValue(g);
                foreach(var enemy in enemies.ToArray())g.RemoveEnemy(enemy,true);
                Require(g.Stage.Mode==StageMode.Combat && GameObject.Find("Wave cleanup")!=null,"Wave ended immediately");
                g.SetPaused(true);g.Stage.TickWaveEnd(1);g.SetPaused(false);
                Require(g.Stage.Mode==StageMode.Combat,"Pause must freeze wave end");
                g.Stage.TickWaveEnd(.20f);
                g.Stage.OnWaveCleared();
                Require(g.Stage.Mode==StageMode.Combat && GameObject.Find("Wave cleanup")!=null,"Wave ended before quarter second");
                g.Stage.TickWaveEnd(.05f);
                Require(g.Stage.Mode!=StageMode.Combat,"Wave did not end");
                Require(UnityEngine.Object.FindObjectOfType<CrewAbilityEffect>()==null && UnityEngine.Object.FindObjectOfType<RankSkillCue>()==null,"Wave effects survived");
                RankSkillCue.Show("Late effect",g.TankAimPoint,Color.white,1,10);
                g.Artwork.MainGun.Fire(true);
                g.Vfx.Impact(g.TankAimPoint,true);
                g.SendMessage("LateUpdate");
                Require(g.Vfx.ActiveCount==0 && !g.Artwork.MainGun.EffectPlaying && GameObject.Find("Late effect")==null,"Final hit leaked effects");
                g.ReturnHome();
                Debug.Log("CREW_ABILITIES_OK");
            }
            catch(Exception e){Debug.LogException(e);code=1;}
            finally
            {
                saves.Dispose();EditorSettings.enterPlayModeOptionsEnabled=enabled;EditorSettings.enterPlayModeOptions=options;
                EditorApplication.Exit(code);
            }
        }
    }
}
