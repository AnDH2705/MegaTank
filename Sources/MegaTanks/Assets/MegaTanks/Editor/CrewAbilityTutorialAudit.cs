using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class CrewAbilityTutorialAudit
    {
        static StageRewardSaveScope saves;
        static bool oldOptions;
        static EnterPlayModeOptions options;
        static int step;
        static double deadline,readyAt;
        static CombatHudPresentation hud;
        static readonly MethodInfo Remaining=typeof(BattleGame).GetMethod("AbilityRemaining",BindingFlags.Instance|BindingFlags.NonPublic);
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        static Button Continue=>hud.transform.Find("Crew dialogue/Continue").GetComponent<Button>();
        static Button Gunner=>hud.transform.Find("Crew abilities/Gunner").GetComponent<Button>();
        static Toggle Auto=>hud.transform.Find("Crew abilities/Auto Cast").GetComponent<Toggle>();
        static void StartStage(BattleGame game,int number)
        {game.ReturnHome();game.SelectStage(game.Frontend.stages.Single(stage=>stage.stageNumber==number));game.StartBattle();hud.Refresh(game);}
        public static void Run()
        {
            saves=new StageRewardSaveScope(BattleGame.PendingMachineGunRevealKey);
            oldOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);PlayerPrefs.DeleteKey(BattleGame.PendingMortarRevealKey);
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;
            try
            {
                var game=BattleGame.Instance;hud=game.UI.GetComponentInChildren<CombatHudPresentation>(true);
                StartStage(game,1);deadline=EditorApplication.timeSinceStartup+45;readyAt=EditorApplication.timeSinceStartup+.4;
                EditorApplication.update+=Check;
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Check()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Crew skill tutorial timed out at step "+step);
                if(EditorApplication.timeSinceStartup<readyAt)return;
                var game=BattleGame.Instance;hud.Refresh(game);
                switch(step)
                {
                    case 0:
                        Require(game.AbilityLesson==CrewAbilityLesson.Briefing&&game.OnboardingDialogueOpen&&!game.Running,"Stage 1 begins paused with the crew skill briefing.");
                        Require(!Auto.gameObject.activeSelf&&!game.AutoCast&&!game.AutoCastAvailable,"Auto Cast is hidden and disabled in stage 1.");
                        game.SetAutoCast(true);Require(!game.AutoCast,"A hidden toggle cannot enable Stage 1 auto casting.");
                        Require(game.MainGun.ShotsFired==0,"No cannon shots precede the opening lesson.");
                        ItemProgressionAudit.Capture(game,"Crew-Skills-Briefing");Continue.onClick.Invoke();
                        readyAt=EditorApplication.timeSinceStartup+.4;step++;break;
                    case 1:
                        Require(game.AwaitingTutorialSkill&&!Continue.gameObject.activeSelf&&!game.Running,"The second page waits for the actual skill icon.");
                        Require(Gunner.GetComponent<Outline>().enabled,"Milo's skill is highlighted.");
                        Require((float)Remaining.Invoke(game,new object[]{game.Frontend.crew.members.First(member=>member.role==CrewRole.Gunner)})==0,"The demonstrated skill starts ready.");
                        game.DismissOnboardingDialogue();Require(game.AwaitingTutorialSkill,"Continue cannot skip the skill tap.");
                        hud.transform.Find("Crew abilities/Driver").GetComponent<Button>().onClick.Invoke();
                        Require(game.AwaitingTutorialSkill,"An unrelated skill cannot complete the demonstration.");
                        ItemProgressionAudit.Capture(game,"Crew-Skills-Manual-Tap");Gunner.onClick.Invoke();
                        Require(!game.OnboardingDialogueOpen&&game.Running&&!game.AwaitingTutorialSkill,"The real manual skill action resumes the battle.");
                        var enemy=UnityEngine.Object.FindObjectsOfType<EnemyEntity>().First(item=>item.Alive);
                        enemy.transform.position=game.Artwork.transform.position+new Vector3(6,1,0);
                        Time.timeScale=2;step++;break;
                    case 2:
                        if(game.MainGun.ShotsFired==0)return;
                        Require((float)Remaining.Invoke(game,new object[]{game.Frontend.crew.members.First(member=>member.role==CrewRole.Gunner)})>0,"The queued manual skill fires and starts its cooldown.");
                        Require(!game.AutoCast&&!Auto.gameObject.activeSelf,"Stage 1 stays manual after the first cast.");
                        StageProgressionAudit.ClearWave(game);StageProgressionAudit.EnterNextBattle(game);hud.Refresh(game);
                        Require(game.DialogueText.Contains("These flyers")&&!game.AutoCast&&!Auto.gameObject.activeSelf,"The early flyer warning and manual controls survive the next encounter.");
                        Time.timeScale=1;StartStage(game,2);readyAt=EditorApplication.timeSinceStartup+.4;step++;break;
                    case 3:
                        Require(game.AbilityLesson==CrewAbilityLesson.AutoCast&&game.DialogueSpeaker.role==CrewRole.Driver&&!game.Running,"Pip introduces Auto Cast before Stage 2 combat.");
                        Require(Auto.gameObject.activeInHierarchy&&game.AutoCastAvailable&&!game.AutoCast,"The checkbox is visible and begins in manual mode for the introduction.");
                        ItemProgressionAudit.Capture(game,"Crew-Skills-Auto-Cast");
                        Auto.isOn=true;Require(game.AutoCast,"The revealed checkbox enables automatic skills.");
                        Continue.onClick.Invoke();Require(game.Running&&game.AbilityLesson==CrewAbilityLesson.None,"Continue resumes Stage 2.");
                        Auto.isOn=false;Require(!game.AutoCast,"Players can return to manual casting.");
                        StartStage(game,3);Require(Auto.gameObject.activeSelf&&game.AbilityLesson==CrewAbilityLesson.None,"Later stages retain Auto Cast without the opening lesson.");
                        StartStage(game,1);Continue.onClick.Invoke();Require(game.AwaitingTutorialSkill,"Replaying Stage 1 retains its manual introduction.");
                        game.ReturnHome();Require(!game.OnboardingDialogueOpen&&!game.AwaitingTutorialSkill,"Leaving during the lesson clears its pending action.");
                        Debug.Log("CREW_ABILITY_TUTORIAL_PASS opening_dialogue real_manual_cast cooldown stage1_gate stage2_toggle later_stages abort_cleanup");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {
            Time.timeScale=1;EditorApplication.update-=Check;EditorApplication.playModeStateChanged-=Entered;saves?.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled=oldOptions;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);
        }
    }
}
