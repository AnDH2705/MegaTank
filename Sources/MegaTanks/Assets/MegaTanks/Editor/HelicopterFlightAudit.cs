using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class HelicopterFlightAudit
    {
        static StageRewardSaveScope saves;
        static UnityEngine.Random.State random;
        static bool previousEnabled;
        static EnterPlayModeOptions previousOptions;
        public static void Run()
        {
            saves=new StageRewardSaveScope();random=UnityEngine.Random.state;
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
        static void Near(float actual,float expected,string message)=>Require(Mathf.Abs(actual-expected)<.005f,message+": "+actual+" expected "+expected);
        static EnemyEntity Spawn(BattleGame game,EnemyDefinition definition,Vector2 position)
        {
            var enemy=(EnemyEntity)typeof(BattleGame).GetMethod("SpawnEnemy",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(game,new object[]{definition,position,1,null});enemy.enabled=false;enemy.Weapon.enabled=false;return enemy;
        }
        static void Clear(BattleGame game)
        {
            foreach(var enemy in Object.FindObjectsOfType<EnemyEntity>())
            {game.RemoveEnemy(enemy,false);enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);}
        }
        static void Check()
        {
            int exitCode=0;
            try
            {
                var game=BattleGame.Instance;
                var stage=Object.Instantiate(game.Stage.Definition);stage.playerOnboarding=false;stage.hardBattleWeight=0;
                game.SelectStage(stage);game.StartBattle();StageProgressionAudit.DisableWeapons(game);Clear(game);
                var source=game.EnemyDatabase.Get("FlyingEnemyHelicopter1");string sourceBefore=JsonUtility.ToJson(source);
                Near(source.advanceInsideRange.x,0,"Helicopter default minimum drift");Near(source.advanceInsideRange.y,1,"Helicopter default maximum drift");
                var definition=source.Copy();definition.baseSpeed=4;definition.weapon.range=6;definition.weapon.gravity=0;
                definition.weapon.damage=0;definition.weapon.reserveCapacity=2;definition.weapon.salvoSize=1;definition.weapon.reloadTime=0;
                var sentinel=game.SpawnEnemy(EnemyKind.Ground,game.TankAimPoint+Vector2.right*40);sentinel.enabled=sentinel.Weapon.enabled=false;
                foreach(float direction in new[]{-1f,1f})
                foreach(float drift in new[]{0f,1f})
                {
                    var tuning=definition.Copy();tuning.advanceInsideRange=new Vector2(drift,drift);
                    var enemy=Spawn(game,tuning,game.TankAimPoint+new Vector2(-direction*10,1));
                    float entry=game.TankAimPoint.x-direction*Mathf.Sqrt(35);
                    enemy.Tick(20);Near(enemy.transform.position.x,entry+direction*drift,"Exact stopping distance after crossing range, either approach side");
                    float stopped=enemy.transform.position.x;enemy.Tick(20);Near(enemy.transform.position.x,stopped,"Drift destination must stay stable");
                    game.RemoveEnemy(enemy,false);enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);
                }
                // The range edge must track tank travel before the helicopter reaches it.
                var moving=Spawn(game,definition,game.TankAimPoint+new Vector2(12,1));
                typeof(BattleGame).GetMethod("AdvanceBetweenBattles",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{1f});
                float movedEntry=game.TankAimPoint.x+Mathf.Sqrt(35);
                moving.Tick(20);Near(moving.transform.position.x,movedEntry-moving.AdvanceInsideRange,"Approach uses the tank's current range edge");
                game.RemoveEnemy(moving,false);moving.gameObject.SetActive(false);Object.Destroy(moving.gameObject);
                foreach(float direction in new[]{-1f,1f})
                {
                    var enemy=Spawn(game,definition,game.TankAimPoint+new Vector2(-direction*3,1));
                    enemy.Weapon.Tick(0);enemy.Weapon.Tick(1);
                    Require(enemy.Weapon.Ammo==0&&enemy.Weapon.ShotsFired==2,"Escape must follow actual magazine exhaustion");
                    float altitude=enemy.transform.position.y;enemy.Tick(.1f);Near(enemy.transform.position.y,altitude,"Helicopter must fly horizontally, without diving");
                    Near(enemy.Velocity.x,direction*enemy.Speed,"Escaping helicopter reports forward velocity");
                    var body=enemy.GetComponent<Collider2D>();Physics2D.SyncTransforms();
                    float edge=game.TankCamera.ViewportToWorldPoint(new Vector3(direction<0?0:1,.5f,0)).x;
                    float trailing=direction<0?body.bounds.max.x:body.bounds.min.x;
                    enemy.transform.position+=Vector3.right*(edge-direction*.05f-trailing);Physics2D.SyncTransforms();
                    int count=game.EnemyCount,kills=game.EnemiesDefeated,score=game.Score,scraps=game.Rewards.Scraps;float hp=game.Hull;
                    enemy.Tick(0);Require(enemy.Alive&&game.EnemyCount==count,"Keep helicopter while its trailing edge is visible");
                    Vector3 paused=enemy.transform.position;game.SetPaused(true);enemy.Tick(10);enemy.Weapon.Tick(10);
                    Require(enemy.transform.position==paused&&enemy.Weapon.ShotsFired==2,"Pause freezes escape and prevents firing");game.SetPaused(false);
                    enemy.Tick(.1f);
                    Require(!enemy.Alive&&!body.enabled&&game.EnemyCount==count-1,"Fully offscreen helicopter must despawn");
                    Require(game.EnemiesDefeated==kills&&game.Score==score&&game.Rewards.Scraps==scraps,"Escape awards no kill, score or scraps");Near(game.Hull,hp,"Escape must not crash into the player");
                    enemy.Tick(1);Require(game.EnemyCount==count-1,"Escape removal must happen once");
                }
                var killable=Spawn(game,definition,game.TankAimPoint+new Vector2(3,1));killable.Weapon.Tick(0);killable.Weapon.Tick(1);killable.Tick(.01f);
                int priorKills=game.EnemiesDefeated,priorScore=game.Score,priorScraps=game.Rewards.Scraps;
                killable.Damage(killable.Health+1);
                Require(game.EnemiesDefeated==priorKills+1&&game.Score==priorScore+killable.Data.score&&game.Rewards.Scraps==priorScraps+killable.ScrapsReward,"Destroying a departing helicopter still awards normal rewards");
                var plane=game.EnemyDatabase.Get("FlyingEnemyPropeller1").Copy();plane.weapon=definition.weapon.Copy();plane.weapon.reserveCapacity=1;
                var propeller=Spawn(game,plane,game.TankAimPoint+new Vector2(5,3));propeller.Weapon.Tick(0);
                Require(propeller.Weapon.ShotsFired==1&&propeller.Weapon.Ammo==0,"Plane dive fixture must exhaust its ammo outside the player hull");
                float planeY=propeller.transform.position.y;propeller.Tick(.1f);
                Require(propeller.transform.position.y<planeY&&propeller.Velocity.y<0,"Propeller plane retains its original ammo-empty dive");
                Clear(game);
                // An empty loadout must also leave, and an escape as the last enemy must unblock the wave.
                var empty=definition.Copy();empty.weapon.reserveCapacity=0;
                var last=Spawn(game,empty,game.TankAimPoint+new Vector2(3,1));
                int lastKills=game.EnemiesDefeated,lastScore=game.Score,lastScraps=game.Rewards.Scraps;
                last.Tick(100);
                Require(!last.Alive&&game.EnemyCount==0&&game.Stage.Mode!=StageMode.Combat,"Last escaping helicopter must complete its wave");
                Require(game.EnemiesDefeated==lastKills&&game.Score==lastScore&&game.Rewards.Scraps==lastScraps,"Wave clearance must not turn an escape into a rewarded kill");
                Require(JsonUtility.ToJson(source)==sourceBefore,"Flight tests must not mutate source stats");
                game.ReturnHome();
                Debug.Log("HELICOPTER_FLIGHT_OK: 0/1-unit drift, stable stopping, moving tank, both approach/exit sides, real ammo exhaustion, full-body viewport exit, pause, no crash/rewards on escape, rewarded kills during exit, unchanged plane dive, empty loadout and last-enemy wave completion.");
            }
            catch(Exception exception){Debug.LogException(exception);exitCode=1;}
            finally
            {
                UnityEngine.Random.state=random;saves.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previousEnabled;EditorSettings.enterPlayModeOptions=previousOptions;
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
