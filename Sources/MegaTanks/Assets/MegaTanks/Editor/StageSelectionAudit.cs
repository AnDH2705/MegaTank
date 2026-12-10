using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class StageSelectionAudit
    {
        static StageRewardSaveScope saves;
        static UnityEngine.Random.State random;
        static bool previousEnabled,bestExisted;
        static int previousBest;
        static EnterPlayModeOptions previousOptions;
        static readonly BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        public static void Run()
        {
            saves=new StageRewardSaveScope();random=UnityEngine.Random.state;
            bestExisted=PlayerPrefs.HasKey("MegaTanks.Best2D");previousBest=PlayerPrefs.GetInt("MegaTanks.Best2D",0);
            previousEnabled=EditorSettings.enterPlayModeOptionsEnabled;previousOptions=EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;EditorApplication.delayCall+=Check;
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static void Play(BattleGame game,int number)
        {
            int index=Array.FindIndex(game.Frontend.stages,s=>s!=null&&s.stageNumber==number);
            Require(index>=0,"Missing stage "+number);
            game.UI.ChangeStage(index-game.UI.StageIndex);game.UI.Play();StageProgressionAudit.DisableWeapons(game);
            foreach(var enemy in UnityEngine.Object.FindObjectsOfType<EnemyEntity>())
            {enemy.enabled=false;if(enemy.Weapon!=null)enemy.Weapon.enabled=false;}
        }
        static void Victory(BattleGame game)
        {
            typeof(StageProgression).GetMethod("CompleteStage",Hidden).Invoke(game.Stage,null);
            typeof(CanvasGameUI).GetMethod("Refresh",Hidden).Invoke(game.UI,null);
            Require(game.Stage.Mode==StageMode.Victory&&game.StageRewards.LastReceipt!=null,"Victory must produce its normal completion receipt");
        }
        static void Selected(BattleGame game,int number)
        {
            Require(game.Frontend.stages[game.UI.StageIndex].stageNumber==number&&game.Stage.Definition.stageNumber==number,"Home and battle selection must both be Stage "+number);
            Require(PlayerPrefs.GetString(CanvasGameUI.SelectedStageSaveKey)==number.ToString(),"Stage selection must persist Stage "+number);
        }
        static void Check()
        {
            int code=0;
            try
            {
                var game=BattleGame.Instance;
                Play(game,4);Victory(game);
                game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Victory).Get<Button>("Result Home").onClick.Invoke();
                Require(!game.Deployed,"Victory Home button must return home");Selected(game,5);
                game.ReturnHome();Selected(game,5);
                game.UI.Play();Require(game.Stage.Definition.stageNumber==5,"Next Play must start Stage 5");
                game.ReturnHome();Selected(game,5);
                Play(game,5);game.DamageHull(game.Hull+1);Require(game.Hull<=0,"Defeat fixture must actually lose all HP");game.ReturnHome();Selected(game,5);
                Play(game,4);Victory(game);
                game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Victory).Get<Button>("Play Again").onClick.Invoke();
                Require(game.Deployed&&game.Stage.Mode==StageMode.Combat&&game.Stage.Definition.stageNumber==4,"Play Again must replay Stage 4");
                game.ReturnHome();Selected(game,4);
                Play(game,4);Victory(game);game.ReturnHome();Selected(game,5);
                int final=game.Frontend.stages.Last(s=>s!=null).stageNumber;
                Play(game,final);Victory(game);game.ReturnHome();Selected(game,final);
                Debug.Log("STAGE_SELECTION_OK: real Stage 4 victory/Home selects and saves Stage 5; next Play, repeated Home, defeat/abandon, replay, repeat victory and final-stage clamp.");
            }
            catch(Exception exception){Debug.LogException(exception);code=1;}
            finally
            {
                UnityEngine.Random.state=random;saves.Dispose();
                if(bestExisted)PlayerPrefs.SetInt("MegaTanks.Best2D",previousBest);else PlayerPrefs.DeleteKey("MegaTanks.Best2D");PlayerPrefs.Save();
                EditorSettings.enterPlayModeOptionsEnabled=previousEnabled;EditorSettings.enterPlayModeOptions=previousOptions;EditorApplication.Exit(code);
            }
        }
    }
}
