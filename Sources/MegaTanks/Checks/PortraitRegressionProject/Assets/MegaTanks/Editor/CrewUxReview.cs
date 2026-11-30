using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    [InitializeOnLoad] public static class CrewUxReview
    {
        const string Output="Checks/CrewUx";
        static readonly string[] States={"unlock-visible","unlock-expired","empty-ammo-seated","missing-weapons-seated","melee-combat","returned-to-seats","boss-contact"};
        static StageRewardSaveScope scope;static HtmlBattleScreen screen;static int index,wait,lastFrame;static bool errors,oldEnabled;static EnterPlayModeOptions oldOptions;
        static CrewUxReview(){EditorApplication.update+=Pending;}
        static void Pending()
        {
            const string flag="Checks/crew-ux-review.pending";
            if(!File.Exists(flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!OriginalPortSetup.AssembliesCurrent())return;
            File.Delete(flag);Run();
        }
        [MenuItem("MegaTanks/Rescue/Check transient unlock and seated crew")]
        public static void Run()
        {
            scope=new StageRewardSaveScope();Directory.CreateDirectory(Output);File.WriteAllText(Output+"/validation.txt","");File.WriteAllText(Output+"/runtime-errors.txt","");
            screen=null;index=0;wait=25;lastFrame=-1;errors=false;oldEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            var view=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));MegaTanksSetup.SetLandscapeGameView(view);view.Show();
            Application.logMessageReceived+=Log;EditorApplication.playModeStateChanged+=State;EditorApplication.isPlaying=true;
        }
        static void State(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.update+=Tick;
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=State;Application.logMessageReceived-=Log;scope.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled=oldEnabled;EditorSettings.enterPlayModeOptions=oldOptions;
            File.AppendAllText(Output+"/validation.txt",errors?"FAIL: inspect runtime-errors.txt\n":"PASS: 7 UX states; no Error, Exception or Assert. Player save restored.\n");
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){errors=true;File.AppendAllText(Output+"/runtime-errors.txt",message+"\n"+stack+"\n");}}
        static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static void Pass(string message)=>File.AppendAllText(Output+"/validation.txt","PASS: "+message+"\n");
        static void Call(string name,params object[] args)=>typeof(HtmlBattleScreen).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(screen,args);
        static void Freeze()=>typeof(HtmlBattleScreen).GetField("reviewFreeze",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(screen,true);
        static GameObject Notice=>screen.transform.Find("Battle HUD/Unstaffed Weapon Notice").gameObject;
        static void NewStage(int stage){Call("StartStage",stage);Freeze();}
        static void PrimeUnlock(int slot)
        {
            NewStage(slot==0?0:slot==4?1:2);var s=screen.Simulation;int level=s.config.unlockLevels[slot];
            s.ConfigureProfile(level-1);s.phase="upgrade";Call("UpdateCrewNotice");
            s.temporaryTankLevel=level;Call("UpdateCrewNotice");Require(!Notice.activeSelf,"Unlock text must wait for the upgrade overlay.");
            s.phase="wave";Call("UpdateCrewNotice");Require(Notice.activeSelf,"New unlock must show a brief message.");
        }
        static void CheckNotices()
        {
            foreach(int slot in new[]{0,4,2})
            {
                PrimeUnlock(slot);var s=screen.Simulation;float duration=s.config.rescue.unlockNoticeSeconds;
                Require(Notice.GetComponent<CrewBitmapText>().Value.Contains(slot==4?"MELEE":s.config.weapons[slot].id.ToUpperInvariant()),"Notice must describe the newly opened slot.");
                s.time+=duration*.5f;Call("UpdateCrewNotice");Require(Notice.activeSelf,"Notice should remain during its configured lifetime.");
                screen.transform.Find("Battle HUD/Pause").GetComponent<Button>().onClick.Invoke();Call("UpdateModal");float time=s.time;Call("Update");Require(s.time==time,"Pause must stop notice/simulation time.");
                screen.transform.Find("Choice and Pause/Primary").GetComponent<Button>().onClick.Invoke();Call("UpdateCrewNotice");Require(Notice.activeSelf,"Resume must preserve the remaining lifetime.");
                s.time+=duration;Call("UpdateCrewNotice");Require(!Notice.activeSelf,"Notice must disappear after its lifetime even if crew is still missing.");
                s.phase="choice";Call("UpdateCrewNotice");s.phase="depart";s.time+=10;Call("UpdateCrewNotice");Require(!Notice.activeSelf,"Choice/departure may not restart expired unlock text.");
                NewStage(s.stageIndex);screen.Simulation.ConfigureProfile(s.config.unlockLevels[slot]);screen.Simulation.phase="wave";Call("UpdateCrewNotice");Require(!Notice.activeSelf,"An already unlocked permanent slot must not announce on replay.");
            }
            Pass("MG/Melee/Mortar: show once after upgrade, expire at 2.5s, pause preserves lifetime, empty seat/choice/replay cannot rearm.");
        }
        static void StepCrew(int steps)
        {
            var s=screen.Simulation;var tick=typeof(HtmlBattleSimulation).GetMethod("UpdateFighters",BindingFlags.Instance|BindingFlags.NonPublic);
            for(int i=0;i<steps;i++){s.time+=.05f;tick.Invoke(s,new object[]{.05f});}
        }
        static void Tick()
        {
            try
            {
                if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;if(--wait>0)return;var game=BattleGame.Instance;if(game==null){wait=5;return;}
                if(index>=States.Length*2){screen.Exit();EditorApplication.isPlaying=false;return;}
                if(index%2==0){Build(States[index/2],game);wait=35;}else{ScreenCapture.CaptureScreenshot(Output+"/"+States[index/2]+".png");wait=8;}index++;
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.isPlaying=false;}
        }
        static void Build(string state,BattleGame game)
        {
            if(state=="unlock-visible")
            {screen=HtmlBattleScreen.Begin(game,0);Freeze();CheckNotices();PrimeUnlock(4);}
            else if(state=="unlock-expired")
            {screen.Simulation.time+=screen.Simulation.config.rescue.unlockNoticeSeconds+.01f;Call("UpdateCrewNotice");Require(!Notice.activeSelf,"Expired notice must be hidden in the real HUD.");}
            else if(state=="empty-ammo-seated")
            {
                screen.ReviewState("gameplay");var s=screen.Simulation;s.enemies.Clear();s.fighters.Clear();s.fighters.AddRange(new HtmlBattleSimulation(s.config,0).fighters);s.ConfigureProfile(20);s.phase="wave";
                for(int i=0;i<3;i++)s.ammo[i]=0;
                var far=s.Spawn("car");far.x=s.player.x+1100;var air=s.Spawn("plane");air.x=s.player.x+400;
                StepCrew(120);Require(s.fighters.All(f=>f.aboard&&f.jump<=0),"Empty ammo must not deploy any crew for distant ground or air-only targets.");
                Pass("all three dry guns keep operators seated; nearby air target/distant ground enemy cannot cause walking.");
            }
            else if(state=="missing-weapons-seated")
            {var s=screen.Simulation;s.player.weapons=new[]{false,false,false};StepCrew(120);Require(s.fighters.All(f=>f.aboard),"Missing weapons must not deploy idle crew.");Pass("missing/nonfunctional mounted guns keep crew aboard until melee is needed.");}
            else if(state=="melee-combat")
            {
                var s=screen.Simulation;s.enemies.Clear();var target=s.Spawn("car");target.x=s.player.x+500;target.hp=target.maxHP=99999;StepCrew(120);
                Require(s.fighters.Where(f=>f.role!="driver").All(f=>!f.aboard)&&s.fighters.First(f=>f.role=="driver").aboard&&target.hp<target.maxHP,"Unavailable gun operators and melee cat must leave their seats and actually damage a nearby ground target.");
                Pass("nearby ground combat deploys unavailable gunners/melee cat and deals melee damage; driver retains normal role.");
            }
            else if(state=="returned-to-seats")
            {var s=screen.Simulation;s.enemies.Clear();StepCrew(160);Require(s.fighters.All(f=>f.aboard&&f.motion=="aboard"),"Crew must board after combat even when weapons remain missing and ammo remains zero.");Pass("after the target is gone, all crew board again without needing ammo or a functional gun.");}
            else if(state=="boss-contact")
            {
                var s=screen.Simulation;var boss=s.Spawn("boss");boss.hp=boss.maxHP=99999;boss.x=s.player.x+1500;StepCrew(40);Require(s.fighters.All(f=>f.aboard),"Distant boss entry must keep unavailable gunners seated.");
                s.player.x=s.config.bossDuelCenter-s.config.bossContactFactor*s.player.width;boss.x=s.config.bossDuelCenter+s.config.bossContactFactor*boss.width;s.bossPhase="approach";StepCrew(120);
                Require(s.BossContact&&s.fighters.All(f=>!f.aboard),"Boss contact must still deploy crew for melee combat.");Pass("boss entry stays seated; close boss contact still deploys gunners, melee cat and driver.");
            }
        }
    }
}
