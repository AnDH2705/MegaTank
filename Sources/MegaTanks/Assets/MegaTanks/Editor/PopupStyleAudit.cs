using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks.Editor
{
    public static class PopupStyleAudit
    {
        static StageRewardSaveScope saves;static double next;static int phase;static bool previous;static EnterPlayModeOptions options;
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        static void Invoke(BattleGame game,string method)=>typeof(BattleGame).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
        public static void Run()
        {
            saves=new StageRewardSaveScope(BattleGame.PendingMachineGunRevealKey);PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);
            previous=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;next=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.65;
            try
            {
                var game=BattleGame.Instance;var layout=game.UI.GetComponent<UICanvasLayout>();
                var hud=layout.View(UIScreen.BattleHUD).GetComponent<CombatHudPresentation>();
                switch(phase++)
                {
                    case 0:
                        var stage=UnityEngine.Object.Instantiate(game.Stage.Definition);stage.playerOnboarding=false;stage.completeAfterRescuing=null;
                        game.SelectStage(stage);game.StartBattle();StageProgressionAudit.DisableWeapons(game);game.SetStance(TankStance.Defensive);
                        Invoke(game,"BeginTemporaryUpgradeReveal");break;
                    case 1:
                        var panel=hud.UpgradeRevealRoot.Find("Upgrade panel");
                        Require(panel.Find("Metal frame")!=null,"Upgrade uses shared metal frame.");
                        Require(panel.Find("Duration badge/Duration").GetComponent<Text>().text=="THIS STAGE ONLY","Temporary duration remains explicit.");
                        ItemProgressionAudit.Capture(game,"Styled-Upgrade-Offer");
                        ItemProgressionAudit.Press(panel.Find("Continue").GetComponent<Button>());
                        Require(game.UpgradeStep==UpgradeRevealStep.Opening,"Original apply button starts unlock.");break;
                    case 2:
                        Require(!hud.UpgradeRevealRoot.Find("Upgrade panel/Continue").GetComponent<Button>().interactable,"Unlock animation disables button.");
                        next=EditorApplication.timeSinceStartup+1;break;
                    case 3:
                        Require(game.UpgradeStep==UpgradeRevealStep.Result,"Unlock completes normally.");
                        ItemProgressionAudit.Capture(game,"Styled-Upgrade-Result");game.ContinueUpgradeReveal();Invoke(game,"BeginTemporaryUpgradeReveal");break;
                    case 4:
                        ItemProgressionAudit.Capture(game,"Styled-Mortar-Offer");
                        game.ContinueUpgradeReveal();next=EditorApplication.timeSinceStartup+1.5;break;
                    case 5:
                        game.ContinueUpgradeReveal();game.SetPaused(true);break;
                    case 6:
                        var pause=layout.View(UIScreen.Pause);Require(pause.gameObject.activeInHierarchy,"Pause opens.");
                        Require(pause.Get<Image>("Pause Panel").transform.Find("Metal frame")!=null,"Pause shares frame.");
                        ItemProgressionAudit.Capture(game,"Styled-Pause");ItemProgressionAudit.Press(pause.Get<Button>("Resume"));Require(!game.Paused,"Styled resume retains real pointer behavior.");
                        game.UI.OpenPopup("Settings");break;
                    case 7:
                        ItemProgressionAudit.Capture(game,"Styled-Settings");game.UI.ClosePopup();game.SetPaused(true);break;
                    case 8:
                        ItemProgressionAudit.Press(layout.View(UIScreen.Pause).Get<Button>("Return Home"));break;
                    case 9:
                        ItemProgressionAudit.Capture(game,"Styled-Confirmation");
                        ItemProgressionAudit.Press(layout.View(UIScreen.LeaveRun).Get<Button>("Cancel Leave"));game.SetPaused(false);
                        game.Rewards.OpenBattleReward(game.Wave);break;
                    case 10:
                        ItemProgressionAudit.Capture(game,"Styled-Rewards");game.Rewards.ChooseReward(0);
                        game.StageRewards.CompleteRun();typeof(StageProgression).GetProperty("Mode").SetValue(game.Stage,StageMode.Victory);break;
                    case 11:
                        ItemProgressionAudit.Capture(game,"Styled-Victory");
                        ItemProgressionAudit.Press(layout.View(UIScreen.Victory).Get<Button>("Result Home"));
                        typeof(BattleGame).GetMethod("ShowPermanentUpgradeReveal",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{CrewRole.SubGunner,2});
                        next=EditorApplication.timeSinceStartup+1.5;break;
                    case 12:
                        Require(game.PermanentUpgradeReveal,"Permanent unlock remains distinct.");
                        ItemProgressionAudit.Capture(game,"Styled-Permanent-Unlock");game.ContinueUpgradeReveal();
                        Debug.Log("POPUP_STYLE_PASS: temporary/permanent unlock flow, duration badge, pause/resume raycast, settings, confirmation cancel, rewards and victory/Home.");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {EditorApplication.update-=Tick;saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previous;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);}
    }
}
