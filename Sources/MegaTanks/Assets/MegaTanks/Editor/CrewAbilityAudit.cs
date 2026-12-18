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
                collection.SendMessage("Update");
                g.UI.SendMessage("LateUpdate");
                ItemProgressionAudit.Capture(g,"Scrap-Collection");
                g.ClearEncounterTransient();
                Require(!collection.gameObject.activeSelf,"Scrap collection cleanup");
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
                foreach(bool automatic in new[]{true,false})
                foreach(var c in g.Frontend.crew.members)
                {
                    g.Vfx.Clear();
                    Require(c.abilityIcon!=null && c.abilityIcon.name==c.name,"Icon "+c.name);
                    Require(c.abilityCooldown>0&&!string.IsNullOrWhiteSpace(c.abilityName)&&!string.IsNullOrWhiteSpace(c.abilityDescription),c.name);
                    crew.Clear();crew[c.role]=c;g.ResetRankSkills(true);
                    var unit=g.AlliedCrew.First(u=>u.Role==c.role);
                    unit.ResetForRun();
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
                    if(weapon) Require(g.TankShot(c.role,1,true,true,target).damageMultiplier<1.3f,"Early "+c.name);
                    g.ResetRankSkills(false);
                    g.TickRankSkills(.2f);
                    if(!automatic)
                    {
                        hud.Refresh(g);
                        Require(timer.text=="READY" && ring.fillAmount==1,"Ready stays full "+c.name);
                        if(weapon)Require(g.TankShot(c.role,5,true,true,target).damageMultiplier<1.3f,"Auto fired "+c.name);
                        var click=tile.GetComponent<UnityEngine.UI.Button>().onClick;
                        click.Invoke();hud.Refresh(g);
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
                    foreach(var fx in g.Vfx.GetComponentsInChildren<CrewAbilityEffect>())
                    {
                        fx.SendMessage("LateUpdate");
                        Require(fx.GetComponent<MeshFilter>().sharedMesh.vertexCount>0,"Empty effect "+fx.name);
                    }
                    hud.Refresh(g);
                    Require(timer.text==Mathf.CeilToInt(c.abilityCooldown)+"s","Recharge "+c.name);
                    Debug.Log("ABILITY_PASS "+c.name);
                    if(!ground.Alive)ground=g.SpawnEnemy(EnemyKind.Ground,g.TankAimPoint+Vector2.right);
                    count++;
                }
                Require(count==30,"Roster count");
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
