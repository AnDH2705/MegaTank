using System;
using System.IO;
using System.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class HelicopterEnemyAudit
    {
        static StageRewardSaveScope saves;
        static EnemyEntity helicopter,propeller;
        static HelicopterArtwork art;
        static Quaternion rotorBefore,tailBefore,bodyBefore;
        static float pilotTime;
        static string helicopterBefore,propellerBefore,captures;
        static bool errors;
        static int phase;
        static double since;
        static UnityEngine.Random.State random;
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        static void Near(float value,float expected,string message)=>Require(Mathf.Abs(value-expected)<.005f,message+": "+value+" expected "+expected);
        public static void Preview()
        {
            string folder="Checks/HelicopterPreview/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(folder);
            var scene=EditorSceneManager.NewPreviewScene();var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(HelicopterEnemySetup.HelicopterPath);
            var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);root.transform.localScale=new Vector3(-1,1,1);
            var pilot=root.GetComponent<HelicopterArtwork>().Pilot;pilot.Initialize(false);pilot.AnimationState.SetAnimation(0,"sit_drive",true);pilot.Update(.25f);pilot.LateUpdate();
            var cameraObject=new GameObject("Helicopter preview camera");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,scene);
            var camera=cameraObject.AddComponent<Camera>();camera.scene=scene;camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.15f,.19f);
            var renderers=root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            camera.orthographicSize=Mathf.Max(bounds.extents.y,bounds.extents.x/1.6f)*1.12f;camera.transform.position=bounds.center+Vector3.back*10;
            var target=RenderTexture.GetTemporary(1280,800,24);var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1280,800,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1280,800),0,0);image.Apply();
                File.WriteAllBytes(folder+"/Assembly.png",image.EncodeToPNG());Object.DestroyImmediate(image);Debug.Log("HELICOPTER_PREVIEW_OK: "+Path.GetFullPath(folder+"/Assembly.png"));
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);EditorSceneManager.ClosePreviewScene(scene);}
        }
        public static void Run()
        {
            saves=new StageRewardSaveScope();random=UnityEngine.Random.state;
            captures="Checks/Helicopter/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(captures);
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            var window=EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));window.position=new Rect(20,20,1000,600);MegaTanksSetup.SetLandscapeGameView(window);window.Show();
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;Application.logMessageReceived+=Log;EditorApplication.isPlaying=true;
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;phase=0;since=EditorApplication.timeSinceStartup;EditorApplication.update+=Check;}
        static void Clear(BattleGame game)
        {foreach(var enemy in Object.FindObjectsOfType<EnemyEntity>()){game.RemoveEnemy(enemy,false);enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);}}
        static void Check()
        {
            try
            {
                if(phase>0&&EditorApplication.timeSinceStartup-since<.3)return;
                var game=BattleGame.Instance;if(game==null)return;
                switch(phase++)
                {
                    case 0:
                        Require(AssetDatabase.GUIDToAssetPath("bcd6c8d21d2f1bb4b8f954ae00edf34a")==HelicopterEnemySetup.PropellerPath,"Propeller rename must preserve the existing prefab GUID.");
                        var old=game.EnemyDatabase.Get(HelicopterEnemySetup.PropellerId);var definition=game.EnemyDatabase.Get(HelicopterEnemySetup.HelicopterId);
                        propellerBefore=JsonUtility.ToJson(old);helicopterBefore=JsonUtility.ToJson(definition);
                        Require(game.EnemyDatabase.Get(EnemyKind.Flyer).id==HelicopterEnemySetup.PropellerId,"Default flyer lookup must remain the renamed propeller plane.");
                        Require(game.EnemyDatabase.Definitions.Count(d=>d.id==HelicopterEnemySetup.PropellerId)==1&&game.EnemyDatabase.Definitions.Count(d=>d.id==HelicopterEnemySetup.HelicopterId)==1,"Flyer IDs must be unique.");
                        Require(definition.kind==EnemyKind.Flyer&&definition.weapon.type==EnemyWeaponType.MachineGun,"Helicopter must be a flying MG enemy.");
                        Require(JsonUtility.ToJson(definition.weapon)==JsonUtility.ToJson(old.weapon),"Helicopter must reuse the existing flyer weapon tuning.");
                        foreach(var stage in game.Frontend.stages)
                        {
                            Require(stage.spawnableEnemies.All(p=>p!=null&&p.stats.artworkPrefab!=null),"Stage enemy references must not break during rename.");
                            if(!stage.spawnableEnemies.Any(p=>p.stats.id==HelicopterEnemySetup.PropellerId))continue;
                            Require(stage.spawnableEnemies.Count(p=>p.stats.id==HelicopterEnemySetup.HelicopterId)==1,"Propeller stage pools must contain helicopter exactly once.");
                            Require(stage.spawnableEnemies.Where(p=>p.stats.id==HelicopterEnemySetup.PropellerId).All(p=>AssetDatabase.GetAssetPath(p)==HelicopterEnemySetup.PropellerPath),"Stage references must resolve to the renamed prefab.");
                        }
                        game.SelectStage(game.Frontend.stages.First(s=>s.stageNumber==1));UnityEngine.Random.InitState(11030);bool seenPlane=false,seenHeli=false;
                        for(int i=0;i<16&&(!seenPlane||!seenHeli);i++)
                        {
                            game.StartBattle();StageProgressionAudit.DisableWeapons(game);
                            var spawned=Object.FindObjectsOfType<EnemyEntity>().Where(e=>e.Alive&&e.gameObject.activeInHierarchy).ToArray();
                            seenPlane|=spawned.Any(e=>e.Data.id==HelicopterEnemySetup.PropellerId);seenHeli|=spawned.Any(e=>e.Data.id==HelicopterEnemySetup.HelicopterId);
                            foreach(var enemy in spawned)enemy.gameObject.SetActive(false);
                        }
                        Require(seenPlane&&seenHeli,"Regular waves must naturally spawn both flyer variants.");Clear(game);game.SetStance(TankStance.Defensive);
                        helicopter=game.SpawnEnemy(HelicopterEnemySetup.HelicopterId,game.TankAimPoint+new Vector2(18,3));
                        propeller=game.SpawnEnemy(HelicopterEnemySetup.PropellerId,game.TankAimPoint+new Vector2(22,3));
                        helicopter.enabled=helicopter.Weapon.enabled=propeller.enabled=propeller.Weapon.enabled=false;art=helicopter.Artwork.GetComponent<HelicopterArtwork>();
                        Require(art!=null&&art.GetComponentsInChildren<SkeletonAnimation>().Length==1&&art.GetComponentsInChildren<SpriteRenderer>().Length==9,"Helicopter must use nine supplied mechanical layers and exactly one animated pilot.");
                        Require(art.PilotAnimation=="sit_drive","Pilot must start in the flying pose.");
                        Near(art.RotorPlane.localScale.y,.165f,"Rotor must retain its elliptical projection");
                        Near(helicopter.GetComponent<Collider2D>().bounds.size.x,definition.ScaledArtworkWidth,"Helicopter hitbox must fit its configured width");
                        Require(helicopter.Artwork.transform.localScale.x<0&&helicopter.Artwork.Muzzle.position.x<helicopter.transform.position.x,"Helicopter and muzzle must face the player after root mirroring.");
                        float start=helicopter.transform.position.x;helicopter.Tick(.25f);Require(helicopter.transform.position.x<start,"Helicopter must approach in the flying lane.");
                        rotorBefore=art.RotorSpin.localRotation;tailBefore=art.TailRotor.localRotation;pilotTime=art.Pilot.AnimationState.GetCurrent(0).TrackTime;break;
                    case 1:
                        rotorBefore=art.RotorSpin.localRotation;tailBefore=art.TailRotor.localRotation;art.Tick(.037f);
                        Require(Quaternion.Angle(rotorBefore,art.RotorSpin.localRotation)>.1f&&Quaternion.Angle(tailBefore,art.TailRotor.localRotation)>.1f,"Both rotors must animate while flying.");
                        Require(art.Pilot.AnimationState.GetCurrent(0).TrackTime>pilotTime,"Original pilot rig must animate.");Near(art.RotorPlane.localScale.y,.165f,"Spinning texture must not alter projected ellipse ratio");
                        var blur=art.RotorSpin.GetComponentInChildren<SpriteRenderer>();Near(blur.color.a,.42f,"Rotor blur opacity");
                        helicopter.Artwork.SetHitFlash(true);Near(blur.color.a,.42f,"Damage flash must retain rotor transparency");helicopter.Artwork.SetHitFlash(false);Near(blur.color.a,.42f,"Reset flash must retain rotor transparency");
                        game.SetPaused(true);rotorBefore=art.RotorSpin.localRotation;tailBefore=art.TailRotor.localRotation;bodyBefore=art.Gun.parent.localRotation;pilotTime=art.Pilot.AnimationState.GetCurrent(0).TrackTime;break;
                    case 2:
                        Require(Quaternion.Angle(rotorBefore,art.RotorSpin.localRotation)<.01f&&Quaternion.Angle(tailBefore,art.TailRotor.localRotation)<.01f&&Quaternion.Angle(bodyBefore,art.Gun.parent.localRotation)<.01f,"Pause must freeze rotors and banking.");Near(art.Pilot.AnimationState.GetCurrent(0).TrackTime,pilotTime,"Pause must freeze the pilot");game.SetPaused(false);
                        helicopter.transform.position=game.TankAimPoint+new Vector2(5.5f,3);propeller.transform.position=game.TankAimPoint+new Vector2(9,3.5f);
                        int ammo=helicopter.Weapon.Ammo;helicopter.Weapon.Tick(0);
                        Require(helicopter.Weapon.ShotsFired==1&&helicopter.Weapon.Ammo==ammo-1,"Helicopter MG must fire and consume one round.");Require(art.PilotAnimation=="sit_fire","Pilot must respond to the actual gun shot.");
                        var shot=Object.FindObjectsOfType<Projectile2D>().FirstOrDefault(p=>p.Team==ProjectileTeam.Enemy&&Vector2.Distance(p.transform.position,helicopter.Artwork.Muzzle.position)<.01f);
                        Require(shot!=null&&Vector2.Dot(shot.Velocity.normalized,art.FireDirection)>.999f,"Shot and flash socket must follow the aimed, banked and mirrored MG.");Require(shot.Velocity.x<0&&shot.Velocity.y<0,"MG must shoot forwards and down towards the player.");
                        var position=shot.transform.position;helicopter.transform.position+=Vector3.right*.2f;Require(shot.transform.position==position,"Fired rounds must not follow the moving helicopter.");
                        var left=game.SpawnEnemy(HelicopterEnemySetup.HelicopterId,game.TankAimPoint+new Vector2(-5.5f,3));left.enabled=left.Weapon.enabled=false;left.Weapon.Tick(0);
                        Require(left.Artwork.transform.localScale.x>0&&left.Artwork.GetComponent<HelicopterArtwork>().FireDirection.x>0,"Mirrored spawn direction must aim right correctly.");left.gameObject.SetActive(false);game.RemoveEnemy(left,false);Object.Destroy(left.gameObject);
                        Require(game.FindTarget(helicopter.transform.position,EnemyKind.Flyer,1,true)==helicopter&&game.FindTarget(helicopter.transform.position,EnemyKind.Ground,1,true)==null,"Helicopter must remain an air-only lock target.");
                        helicopter.Data.evasion=0;float hp=helicopter.Health;helicopter.ReceiveAttack(new DamageAttack(1,new WeaponCombatStats{accuracy=100,armorPenetration=100}));Near(helicopter.Health,hp-1,"Helicopter must receive normal projectile damage");break;
                    case 3:
                        Require(art.PilotAnimation=="sit_drive","Pilot must return to flying between bursts.");ScreenCapture.CaptureScreenshot(Path.GetFullPath(captures+"/HelicopterAndPropeller.png"));break;
                    case 4:
                        int kills=game.EnemiesDefeated,score=game.Score,scraps=game.Rewards.Scraps,count=game.EnemyCount;int reward=helicopter.ScrapsReward,points=helicopter.Data.score;
                        helicopter.Damage(99999);helicopter.Damage(99999);
                        Require(!helicopter.Alive&&!helicopter.GetComponent<Collider2D>().enabled&&game.EnemiesDefeated==kills+1&&game.Score==score+points&&game.Rewards.Scraps==scraps+reward&&game.EnemyCount==count-1,"Defeat, rewards and removal must occur exactly once, without extra dog spawns.");
                        Require(JsonUtility.ToJson(game.EnemyDatabase.Get(HelicopterEnemySetup.PropellerId))==propellerBefore&&JsonUtility.ToJson(game.EnemyDatabase.Get(HelicopterEnemySetup.HelicopterId))==helicopterBefore,"Runtime must preserve source flyer profiles.");Require(!errors&&File.Exists(captures+"/HelicopterAndPropeller.png"),"Helicopter audit requires a screenshot and no runtime errors.");
                        Debug.Log("HELICOPTER_AUDIT_OK: propeller GUID/reference rename, unique IDs, mixed flyer waves, supplied layers/original pilot, correct rotor projection, rotor/pilot animation and pause, mirrored aimed MG/muzzle/ammo, air targeting, damage and exactly-once defeat/rewards. Captures: "+Path.GetFullPath(captures));Finish(0);break;
                }
                since=EditorApplication.timeSinceStartup;
            }
            catch(Exception e){Debug.LogException(e);Finish(1);}
        }
        static void Finish(int code)
        {
            UnityEngine.Random.state=random;saves?.Dispose();EditorApplication.update-=Check;EditorApplication.playModeStateChanged-=Entered;Application.logMessageReceived-=Log;
            EditorSettings.enterPlayModeOptionsEnabled=false;EditorApplication.Exit(code);
        }
    }
}
