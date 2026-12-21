using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class GarageTutorialAudit
    {
        static StageRewardSaveScope saves;
        static bool oldOptions;
        static EnterPlayModeOptions options;
        static int tick;
        static double deadline,readyAt;
        static int parts,level,cost;
        static EquipmentDefinition cannon;
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        public static void Run()
        {
            saves=new StageRewardSaveScope(CanvasGameUI.GarageTutorialSaveKey,BattleGame.PendingMachineGunRevealKey);
            oldOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            foreach(var key in new[]{CanvasGameUI.GarageTutorialSaveKey,StageCompletionRewards.DefaultSaveKey,PlayerProgression.DefaultSaveKey,
                PlayerWallet.DefaultSaveKey,BattleGame.PendingMachineGunRevealKey,BattleGame.PendingMortarRevealKey})PlayerPrefs.DeleteKey(key);
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;
            deadline=EditorApplication.timeSinceStartup+60;
            EditorApplication.update+=Check;
        }
        static Button GuideButton(CanvasGameUI ui,string name)=>ui.GetComponentsInChildren<Button>(true).Single(button=>button.name==name&&button.transform.IsChildOf(ui.transform)&&button.transform.parent!=null&&
            (name=="Tutorial Action"?button.transform.parent.name=="Highlighted Control":button.transform.parent.name=="Crew Instruction"));
        static void Check()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Garage tutorial audit timed out.");
                var game=BattleGame.Instance;var ui=game.UI;var layout=ui.GetComponent<UICanvasLayout>();
                var home=layout.View(UIScreen.Home);
                ui.RefreshGarageTutorial();
                switch(tick++)
                {
                    case 0:
                        game.ReturnHome();ui.RefreshGarageTutorial();
                        Require(!home.Get<Button>("Equipment").gameObject.activeSelf&&!home.Get<Button>("Crew").gameObject.activeSelf,"Garage and Crew start hidden.");
                        ui.OpenEquipment();Require(ui.Popup=="","Garage cannot be opened before stage 4.");
                        ui.OpenPopup("Crew");Require(ui.Popup=="","Crew cannot be opened before stage 4.");
                        // Clearing a later stage is insufficient: the requirement is stage 4 specifically.
                        game.StageRewards.BeginRun(game.Frontend.stages.Single(stage=>stage.stageNumber==5));game.StageRewards.CompleteRun();
                        Require(!ui.GarageTutorialRequired&&!ui.GarageAndCrewUnlocked,"Stage 5 alone does not unlock the controls.");
                        game.SelectStage(game.Frontend.stages.Single(stage=>stage.stageNumber==4));game.StartBattle();
                        typeof(StageProgression).GetMethod("CompleteStage",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game.Stage,null);
                        break;
                    case 1:
                        Require(game.Deployed&&game.StageRewards.LastReceipt.paid,"Stage 4 rewards are credited on the victory screen.");
                        Require(!layout.View(UIScreen.Victory).Get<Button>("Play Again").gameObject.activeSelf,"Stage 4 completion returns the player home.");
                        Require(ui.GarageTutorialTarget==null&&!home.Get<Button>("Equipment").gameObject.activeSelf,"The home introduction waits until the player leaves rewards.");
                        layout.View(UIScreen.Victory).Get<Button>("Result Home").onClick.Invoke();readyAt=EditorApplication.timeSinceStartup+.3;break;
                    case 2:
                        if(EditorApplication.timeSinceStartup<readyAt){tick--;return;}
                        Require(ui.GarageStep==GarageTutorialStep.Remark&&!ui.GarageAndCrewUnlocked,"Milo speaks before the new controls are revealed.");
                        ItemProgressionAudit.Capture(game,"Garage-Tutorial-Milo");
                        GuideButton(ui,"Continue").onClick.Invoke();break;
                    case 3:
                        Require(ui.GarageAndCrewUnlocked&&home.Get<Button>("Equipment").gameObject.activeSelf&&home.Get<Button>("Crew").gameObject.activeSelf,"Both controls unlock together.");
                        Require(ui.GarageTutorialTarget==home.Get<Button>("Equipment"),"The tutorial points to Garage.");
                        ui.Play();Require(!game.Deployed,"The next stage waits for the upgrade lesson.");
                        ItemProgressionAudit.Capture(game,"Garage-Tutorial-Open");
                        GuideButton(ui,"Tutorial Action").onClick.Invoke();break;
                    case 4:
                        var equipment=layout.View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
                        cannon=game.Equipment.Cannon;level=game.Progression.Get(cannon).Level;cost=ProgressionRules.LevelCost(level);parts=game.Wallet.Parts;
                        Require(equipment.ActivePart==1&&equipment.Selected==cannon&&ui.GarageTutorialTarget==equipment.UpgradeButton,"The actual equipped main cannon and its upgrade button are selected.");
                        ui.ClosePopup();ui.RefreshGarageTutorial();Require(ui.Popup=="Equipment","Closing the screen resumes the guided step.");
                        typeof(CanvasGameUI).GetField("garageLesson",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(ui,null);
                        ui.RefreshGarageTutorial();Require(ui.GarageStep==GarageTutorialStep.UpgradeCannon&&ui.GarageTutorialTarget==equipment.UpgradeButton,"Reloading saved progress resumes the same cannon upgrade.");
                        readyAt=EditorApplication.timeSinceStartup+1;break;
                    case 5:
                        if(EditorApplication.timeSinceStartup<readyAt){tick--;return;}
                        ItemProgressionAudit.Capture(game,"Garage-Tutorial-LevelUp");
                        GuideButton(ui,"Tutorial Action").onClick.Invoke();
                        // A stale second click cannot buy a second upgrade.
                        GuideButton(ui,"Tutorial Action").onClick.Invoke();break;
                    case 6:
                        Require(game.Progression.Get(cannon).Level==level+1&&game.Wallet.Parts==parts-cost,"Exactly one real cannon upgrade spends the correct Parts.");
                        Require(ui.GarageStep==GarageTutorialStep.Complete,"Only the successful upgrade completes the lesson.");
                        Require(new PlayerProgression(game.Frontend,new PlayerWallet()).Get(cannon).Level==level+1,"Cannon upgrade survives a reload.");
                        ItemProgressionAudit.Capture(game,"Garage-Tutorial-Complete");
                        GuideButton(ui,"Continue").onClick.Invoke();
                        Require(!ui.GarageTutorialRequired&&PlayerPrefs.GetString(CanvasGameUI.GarageTutorialSaveKey).Contains("\"step\":4"),"Completion is saved.");
                        game.ReturnHome();ui.RefreshGarageTutorial();Require(ui.GarageStep==GarageTutorialStep.Finished&&!ui.GarageTutorialRequired,"Returning home does not repeat the lesson.");
                        ui.OpenPopup("Crew");Require(ui.Popup=="Crew","Crew is usable after the lesson.");
                        Debug.Log("GARAGE_TUTORIAL_PASS gates reward_order crew_remark garage_target paid_upgrade exactly_once persistence");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {
            EditorApplication.update-=Check;EditorApplication.playModeStateChanged-=Entered;saves?.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled=oldOptions;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);
        }
    }
}
