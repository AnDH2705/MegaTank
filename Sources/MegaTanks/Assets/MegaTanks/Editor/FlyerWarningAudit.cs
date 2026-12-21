using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class FlyerWarningAudit
    {
        static StageRewardSaveScope saves;
        static bool oldOptions;
        static EnterPlayModeOptions options;
        static int shots,ammo,checks,phase,fired;
        static double deadline;
        static Projectile2D firstShell;
        static DamageAttack firstAttack,secondAttack;
        static EnemyEntity[] flyers;
        static float flyerHealth;
        static string shotError;
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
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
                var game=BattleGame.Instance;game.ReturnHome();
                game.SelectStage(game.Frontend.stages.Single(stage=>stage.stageNumber==1));game.StartBattle();
                Require(game.AbilityLesson==CrewAbilityLesson.Briefing,"The first battle opens with crew skill instruction.");
                game.DismissOnboardingDialogue();
                var hud=game.UI.GetComponentInChildren<CombatHudPresentation>(true);hud.Refresh(game);
                hud.transform.Find("Crew abilities/Gunner").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Require(!game.OnboardingDialogueOpen,"The skill demonstration releases the initial battle.");
                StageProgressionAudit.ClearWave(game);
                shots=game.MainGun.ShotsFired;ammo=game.MainGun.Ammo;
                StageProgressionAudit.EnterNextBattle(game);
                Require(game.Stage.CurrentRoundNumber==2&&game.EnemyCount==2,"The first two flyers are spawned.");
                Require(game.OnboardingDialogueOpen&&game.DialogueSpeaker.role==CrewRole.Gunner&&game.DialogueText.Contains("These flyers"),"Milo warns immediately when the flyer battle begins.");
                game.MainGun.enabled=true;
                flyers=UnityEngine.Object.FindObjectsOfType<EnemyEntity>().Where(enemy=>enemy.Alive).ToArray();
                flyerHealth=flyers.Sum(enemy=>enemy.Health);
                deadline=EditorApplication.timeSinceStartup+40;
                game.MainGun.ShotFired+=Fired;
                EditorApplication.update+=Check;
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Fired(float time)
        {
            var game=BattleGame.Instance;
            var shell=UnityEngine.Object.FindObjectsOfType<Projectile2D>().FirstOrDefault(item=>item.Team==ProjectileTeam.Player&&item.Attack.TankWeapon);
            if(shell==null){shotError="A cannon shot must create a player projectile.";return;}
            if(fired++==0){firstShell=shell;firstAttack=shell.Attack;}
            else secondAttack=shell.Attack;
            game.MainGun.enabled=false;
        }
        static void Check()
        {
            try
            {
                var game=BattleGame.Instance;
                Require(EditorApplication.timeSinceStartup<deadline,"Flyer miss check timed out in phase "+phase);
                Require(shotError==null,shotError);
                if(phase==0)
                {
                    Require(!game.Running&&game.OnboardingDialogueOpen,"Combat stays paused until Continue.");
                    game.MainGun.TickWeapon();
                    Require(game.MainGun.ShotsFired==shots&&game.MainGun.Ammo==ammo,"The cannon cannot fire or spend ammo before the warning is dismissed.");
                    if(++checks<5)return;
                    game.DismissOnboardingDialogue();Require(game.Running,"Continue resumes combat.");
                    phase=1;Time.timeScale=4;return;
                }
                if(phase==1)
                {
                    if(fired==0)return;
                    Require(firstAttack.ForcedMiss,"The first real cannon projectile is forced to miss.");
                    var buffed=firstAttack.WithBonuses(accuracy:1000,criticalChance:1000).Scaled(10);
                    Require(!CombatDamage.Calculate(buffed,flyers[0].Data,0,0).Hit,"Accuracy, crit and damage buffs cannot override the demonstration miss.");
                    if(firstShell!=null&&firstShell.gameObject.activeInHierarchy)return;
                    Require(flyers.All(enemy=>enemy.Alive)&&flyers.Sum(enemy=>enemy.Health)==flyerHealth,"The actual first shot leaves both flyers unharmed.");
                    game.MainGun.enabled=true;phase=2;return;
                }
                if(fired<2)return;
                Require(!secondAttack.ForcedMiss,"The second cannon shot is resolved normally.");
                Require(CombatDamage.Calculate(secondAttack.WithBonuses(accuracy:1000),flyers[0].Data,0,0).Hit,"Later shots can hit normally.");
                Debug.Log("FLYER_WARNING_PASS immediate_dialogue no_cannon_fire paused_until_continue");
                Debug.Log("FLYER_FIRST_SHOT_MISS_PASS actual_projectile no_flyer_damage buff_proof once_only");Finish(0);
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {
            Time.timeScale=1;
            if(BattleGame.Instance!=null&&BattleGame.Instance.MainGun!=null)BattleGame.Instance.MainGun.ShotFired-=Fired;
            EditorApplication.update-=Check;EditorApplication.playModeStateChanged-=Entered;saves?.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled=oldOptions;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);
        }
    }
}
