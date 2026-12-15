using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class MeleeEnemyCleanupAudit
    {
        static StageRewardSaveScope saves;
        static StageDefinition stage;
        static EnemyDefinition dog;
        static EnemyEntity corpse, survivor;
        static bool previousEnabled, errors;
        static EnterPlayModeOptions previousOptions;
        static UnityEngine.Random.State random;
        static int phase, nextFrame;
        static double deadline;
        static readonly FieldInfo Timer = typeof(EnemyEntity).GetField("corpseTime",BindingFlags.Instance|BindingFlags.NonPublic);

        public static void Run()
        {
            saves=new StageRewardSaveScope();random=UnityEngine.Random.state;
            previousEnabled=EditorSettings.enterPlayModeOptionsEnabled;previousOptions=EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            Application.logMessageReceived+=Log;EditorApplication.playModeStateChanged+=Entered;
            deadline=EditorApplication.timeSinceStartup+120;EditorApplication.isPlaying=true;
        }
        static void Log(string message,string trace,LogType type)
        {if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Entered(PlayModeStateChange state)
        {if(state==PlayModeStateChange.EnteredPlayMode){EditorApplication.playModeStateChanged-=Entered;EditorApplication.update+=Check;}}
        static EnemyEntity Spawn(BattleGame game)
        {
            var spawn=typeof(BattleGame).GetMethod("SpawnEnemy",BindingFlags.Instance|BindingFlags.NonPublic,
                null,new[]{typeof(EnemyDefinition),typeof(Vector2),typeof(int),typeof(CommandoArtwork)},null);
            var unit=(EnemyEntity)spawn.Invoke(game,new object[]{dog,new Vector2(game.TankAimPoint.x+15,BattleGame.GroundHeight+.55f),0,null});
            unit.enabled=false;unit.Weapon.enabled=false;return unit;
        }
        static void Start(BattleGame game)
        {
            game.SelectStage(stage);game.StartBattle();StageProgressionAudit.DisableWeapons(game);
            foreach(var unit in Object.FindObjectsOfType<EnemyEntity>())
            {game.RemoveEnemy(unit,false);unit.gameObject.SetActive(false);Object.Destroy(unit.gameObject);}
            Require(game.Running,"Fixture must start in live combat");
        }
        static void Kill(BattleGame game,EnemyEntity unit)
        {
            int kills=game.EnemiesDefeated;
            unit.Damage(unit.Health+1);
            Require(!unit.Alive&&!unit.GetComponent<Collider2D>().enabled&&!unit.HealthBar.gameObject.activeSelf,"Defeated melee must be untargetable with no HP bar");
            unit.Damage(1);Require(game.EnemiesDefeated==kills+1,"Death cleanup must award exactly one kill");
        }
        static void Next(){phase++;nextFrame=Time.frameCount+1;}
        static void Check()
        {
            if(Time.frameCount<nextFrame)return;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Cleanup audit timed out");
                var game=BattleGame.Instance;
                switch(phase)
                {
                    case 0:
                        stage=Object.Instantiate(game.Frontend.stages.Last(s=>s!=null));stage.playerOnboarding=false;stage.rounds=Mathf.Max(5,stage.rounds);
                        var carrier=AssetDatabase.LoadAssetAtPath<EnemyVehicleArtwork>("Assets/MegaTanks/Prefabs/Enemies/GroundEnemyTrojanCat.prefab").GetComponent<TrojanScrapCat>();
                        dog=((EnemyDefinition)typeof(TrojanScrapCat).GetField("dog",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(carrier)).Copy();
                        Start(game);survivor=Spawn(game);corpse=Spawn(game);Kill(game,corpse);
                        Require(game.Running,"Other live enemies should keep combat running");
                        corpse.Tick(60);Next();break;
                    case 1:
                        Require(corpse==null,"Melee corpse must disappear during combat");
                        corpse=survivor;Kill(game,corpse);
                        Require(game.EnemyCount==0&&!game.Running,"Last kill must leave active combat");
                        float before=(float)Timer.GetValue(corpse);corpse.Tick(.01f);
                        Require((float)Timer.GetValue(corpse)<before,"Last enemy's death timer must advance outside combat");
                        game.SetPaused(true);Require(game.Paused,"Fixture must pause between encounters");
                        float paused=(float)Timer.GetValue(corpse);corpse.Tick(60);
                        Require((float)Timer.GetValue(corpse)==paused,"Pause must freeze the death timer");
                        game.SetPaused(false);corpse.Tick(60);Next();break;
                    case 2:
                        Require(corpse==null,"The final melee corpse must disappear after leaving combat");
                        game.ReturnHome();Start(game);survivor=Spawn(game);corpse=Spawn(game);Kill(game,corpse);
                        game.ClearEncounterTransient();Require(!corpse.gameObject.activeSelf&&survivor.Alive,"Encounter cleanup removes bodies but retains living enemies");Next();break;
                    case 3:
                        Require(corpse==null,"Encounter cleanup must destroy the corpse");
                        corpse=Spawn(game);Kill(game,corpse);game.ReturnHome();
                        Require(!corpse.gameObject.activeSelf,"Returning home must immediately hide dead melee enemies");Next();break;
                    case 4:
                        Require(corpse==null,"Returning home must destroy dead enemies already removed from the enemy list");
                        Require(!errors,"No runtime errors during corpse cleanup");
                        Debug.Log("MELEE_ENEMY_CLEANUP_OK: live combat, last kill outside combat, pause/resume, one reward per kill, encounter cleanup and Return Home.");Finish(0);break;
                }
            }
            catch(Exception exception){Debug.LogException(exception);Finish(1);}
        }
        static void Require(bool value,string message)
        {if(!value)throw new InvalidOperationException(message);}
        static void Finish(int code)
        {
            EditorApplication.update-=Check;Application.logMessageReceived-=Log;
            BattleGame.Instance?.ReturnHome();saves?.Dispose();UnityEngine.Random.state=random;
            EditorSettings.enterPlayModeOptionsEnabled=previousEnabled;EditorSettings.enterPlayModeOptions=previousOptions;
            if(stage!=null)Object.Destroy(stage);EditorApplication.Exit(code);
        }
    }
}
