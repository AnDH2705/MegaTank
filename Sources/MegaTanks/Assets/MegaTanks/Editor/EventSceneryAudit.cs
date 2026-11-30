using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace MegaTanks.Editor
{
    public static class EventSceneryAudit
    {
        static readonly MethodInfo Advance=typeof(StageProgression).GetMethod("Advance",BindingFlags.NonPublic|BindingFlags.Instance);
        static StageRewardSaveScope saves;
        static bool optionsEnabled;static EnterPlayModeOptions options;static string output;static bool errors;
        public static void Run()
        {
            output=Environment.GetCommandLineArgs().SkipWhile(a=>a!="-eventSceneryOutput").Skip(1).FirstOrDefault()??"Checks/EventScenery";Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"errors.txt"),"");File.WriteAllText(Path.Combine(output,"validation.txt"),"RUNNING");
            saves=new StageRewardSaveScope();optionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;Application.logMessageReceived+=Log;EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception){errors=true;File.AppendAllText(Path.Combine(output,"errors.txt"),text+"\n"+trace+"\n");}}
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;int result=0;
            try{Check(BattleGame.Instance);Require(!errors,"No runtime errors");File.WriteAllText(Path.Combine(output,"validation.txt"),"PASS: Thai-edit tent/workshop sprites, repair emblem, no roadside boards, real reward choices, matching approach/departure speed, opaque departure, offscreen-before-hide, camera tracking, pause, zero combat speed, wide and resized camera, all six event types. Saves restored.");}
            catch(Exception e){File.AppendAllText(Path.Combine(output,"errors.txt"),e+"\n");File.WriteAllText(Path.Combine(output,"validation.txt"),"FAIL: see errors.txt");Debug.LogException(e);result=1;}
            finally{Application.logMessageReceived-=Log;saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=optionsEnabled;EditorSettings.enterPlayModeOptions=options;Time.timeScale=1;if(Application.isBatchMode)EditorApplication.Exit(result);else EditorApplication.isPlaying=false;}
        }
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        static void Step(BattleGame game,float dt)=>Advance.Invoke(game.Stage,new object[]{dt});
        static void Check(BattleGame game)
        {
            Require(game!=null&&game.UI!=null,"Game initializes");
            var stage=UnityEngine.Object.Instantiate(game.Stage.Definition);stage.playerOnboarding=false;stage.rounds=7;stage.hardBattleWeight=0;stage.eventMode=StageEventMode.Fixed;
            TentType[] types={TentType.Upgrade,TentType.Repair,TentType.Resupply,TentType.Vendor,TentType.TemporaryLevelUp,TentType.RescueCrew};
            stage.fixedEvents=types.Select(t=>new StageEvent{type=t,crew=t==TentType.RescueCrew?game.Frontend.crew.members.First(m=>m!=null&&m.role==CrewRole.Commando):null}).ToArray();
            game.SelectStage(stage);game.StartBattle();game.SetStance(TankStance.Defensive);
            for(int i=0;i<types.Length;i++)
            {
                if(types[i]==TentType.Resupply)game.BaseTankStats.advanceSpeed=0;
                if(types[i]==TentType.Vendor)game.TankCamera.aspect=2.6f;
                StageProgressionAudit.ClearWave(game,false);Require(game.Stage.Mode==StageMode.ApproachingEvent,"Battle clears to approach");Step(game,float.MaxValue);
                var tent=GameObject.Find("Field Camp Tent").GetComponent<SpriteRenderer>();bool workshop=types[i]==TentType.Upgrade||types[i]==TentType.TemporaryLevelUp;
                var expected=Resources.Load<Sprite>(types[i]==TentType.RescueCrew?"Events/PrisonerCage":workshop?"Events/UpgradeStation":"Events/CampTent");Require(tent.sprite==expected,"Correct art for "+types[i]);Require(tent.transform.Find("Camp Road Sign")==null,"No old road sign");
                if(types[i]==TentType.Repair)Require(tent.transform.Find("Medical Emblem").gameObject.activeSelf,"Repair emblem visible");
                if(types[i]==TentType.Upgrade||types[i]==TentType.Repair||types[i]==TentType.Resupply)Shot(game,types[i]+"-Arrival");
                if(game.Rewards.IsOpen){if(types[i]==TentType.Vendor)game.Rewards.LeaveShop();else Require(game.Rewards.ChooseReward(0),"Reward applies");}
                else for(int n=0;n<300&&game.Stage.Mode==StageMode.ResolvingEvent;n++)Step(game,.05f);
                Require(game.Stage.Mode==StageMode.Advancing,"Completed event begins departure: "+types[i]);
                float x=game.Artwork.transform.position.x,offset=game.TankCamera.transform.position.x-x;var tentPosition=tent.transform.position;
                game.SetPaused(true);Step(game,.5f);Require(game.Artwork.transform.position.x==x&&tent.gameObject.activeSelf,"Pause freezes departure");game.SetPaused(false);
                float expectedSpeed=game.TankAdvanceSpeed>0?4f*game.TankAdvanceSpeed:1f;
                Step(game,.35f);Require(game.Artwork.transform.position.x>x,"Tank advances even with zero combat speed");Require(tent.transform.position==tentPosition,"Landmark stays fixed in the world");Require(Mathf.Abs(game.TankCamera.transform.position.x-game.Artwork.transform.position.x-offset)<.001f,"Camera follows tank");
                if(types[i]!=TentType.RescueCrew){Require(tent.gameObject.activeSelf&&tent.color.a==1,"Visible tent stays fully opaque during departure");Require(Mathf.Abs(game.Artwork.transform.position.x-x-expectedSpeed*.35f)<.001f,"Departure matches approach speed");}
                if(types[i]==TentType.Repair)Shot(game,"Repair-Departure");
                if(types[i]==TentType.Resupply)game.TankCamera.aspect=2.8f;
                int frames=0;while(game.Stage.Mode==StageMode.Advancing&&frames++<5000)Step(game,.02f);
                Require(game.Stage.Mode==StageMode.Combat&&game.Stage.CurrentRoundNumber==i+2,"Next battle begins after departure");
                Require(!tent.gameObject.activeSelf&&tent.bounds.max.x<game.TankCamera.ViewportToWorldPoint(new Vector3(0,.5f,0)).x,"Tent is hidden only after clearing the left viewport");
                Require(game.Stage.HudPosition==(i+1)*2f,"Timeline reaches the next battle");
                if(types[i]==TentType.Repair)Shot(game,"Repair-Cleared");
            }
        }
        static void Shot(BattleGame game,string name)
        {
            foreach(var enemy in UnityEngine.Object.FindObjectsOfType<EnemyEntity>())if(!enemy.Alive)enemy.gameObject.SetActive(false);
            foreach(var effect in UnityEngine.Object.FindObjectsOfType<ParticleSystem>())effect.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            game.Backgrounds.RefreshViews();var camera=game.TankCamera;var target=RenderTexture.GetTemporary(1920,1080,24);var previous=camera.targetTexture;var active=RenderTexture.active;
            try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);}
        }
    }
}
