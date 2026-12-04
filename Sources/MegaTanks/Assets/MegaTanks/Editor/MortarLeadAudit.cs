using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class MortarLeadAudit
    {
        static StageRewardSaveScope saves;
        static bool previousEnabled;
        static EnterPlayModeOptions previousOptions;
        static readonly MethodInfo Spawn=typeof(BattleGame).GetMethod("SpawnEnemy",BindingFlags.Instance|BindingFlags.NonPublic);
        static readonly MethodInfo ShellTick=typeof(Projectile2D).GetMethod("Tick",BindingFlags.Instance|BindingFlags.NonPublic);
        static UnityEngine.Random.State random;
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
        static EnemyEntity Target(BattleGame game,EnemyDefinition definition,Vector2 position)
        {
            var enemy=(EnemyEntity)Spawn.Invoke(game,new object[]{definition,position,1,null});enemy.enabled=enemy.Weapon.enabled=false;return enemy;
        }
        static void Remove(BattleGame game,EnemyEntity enemy)
        {game.RemoveEnemy(enemy,false);enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);}
        static void Check()
        {
            int code=0;
            try
            {
                var game=BattleGame.Instance;
                var stage=Object.Instantiate(game.Stage.Definition);stage.playerOnboarding=false;stage.hardBattleWeight=0;
                game.SelectStage(stage);game.StartBattle();StageProgressionAudit.DisableWeapons(game);
                foreach(var enemy in Object.FindObjectsOfType<EnemyEntity>())Remove(game,enemy);
                var source=game.EnemyDatabase.Get(EnemyKind.Ground);string before=JsonUtility.ToJson(source);
                var tuning=new MortarStats{damage=20,accuracy=100,criticalChance=0,armorPenetration=100,launchAngle=70,gravity=12,halfDamageRadius=5};
                int cases=0;
                foreach(float radius in new[]{1.5f,2.5f})
                foreach(float distance in new[]{-12f,12f,35f})
                foreach(float speed in new[]{0f,3f,8f})
                foreach(float scatter in new[]{-3f,3f})
                {
                    var definition=source.Copy();definition.baseHealth=1000;definition.armor=definition.evasion=0;definition.baseSpeed=speed;
                    definition.weapon.range=4;definition.advanceInsideRange=Vector2.zero;tuning.fullDamageRadius=radius;
                    var enemy=Target(game,definition,new Vector2(game.TankAimPoint.x+distance,BattleGame.GroundHeight));
                    Vector2 origin=game.Artwork.Mortar.Muzzle.position;
                    Require(MortarWeapon.TryTargetedShot(origin,enemy,tuning,scatter,out _,out Vector2 aim,out Vector2 launch,out float time),"Expected solvable shot: "+distance+" speed="+speed+" radius="+radius);
                    Require(Vector2.Distance(aim,enemy.PredictPosition(time))<=radius,"Predicted primary must be inside full damage circle");
                    var shell=new GameObject("Mortar lead regression shell").AddComponent<Projectile2D>();shell.enabled=false;
                    shell.InitializeMortar(origin,launch,tuning.damage,tuning.gravity,radius,tuning.halfDamageRadius,tuning.shellWidth,combatStats:tuning);
                    float hp=enemy.Health;
                    const float step=1f/240;
                    for(int i=0;i<Mathf.CeilToInt((time+1)/step)&&enemy.Health==hp;i++)
                    {enemy.Tick(step);Physics2D.SyncTransforms();ShellTick.Invoke(shell,new object[]{step});}
                    Require(Mathf.Abs(hp-enemy.Health-tuning.damage)<.01f,"Primary must receive actual full blast damage: distance="+distance+" speed="+speed+" radius="+radius+" scatter="+scatter+" damage="+(hp-enemy.Health));
                    Remove(game,enemy);shell.gameObject.SetActive(false);Object.Destroy(shell.gameObject);cases++;
                }
                var airDefinition=game.EnemyDatabase.Get("FlyingEnemyHelicopter1").Copy();airDefinition.baseSpeed=0;
                var air=Target(game,airDefinition,new Vector2(game.TankAimPoint.x+12,BattleGame.GroundHeight+6));
                Require(game.FindMortarTarget(game.Artwork.Mortar.Muzzle.position,80,5,1.5f)==null,"Do not choose a primary too high for the ground blast's full-damage radius");
                Require(!MortarWeapon.TryTargetedShot(game.Artwork.Mortar.Muzzle.position,air,tuning,0,out _,out _,out _,out _),"Reject impossible full-damage shots");
                Require(JsonUtility.ToJson(source)==before,"Mortar leading must preserve authored enemy tuning");
                game.ReturnHome();
                Debug.Log("MORTAR_LEAD_OK: "+cases+" actual ground impacts; full damage against stationary, moving and stopping primaries, both firing directions, +/-3 scatter, 1.5/2.5 radii, shell contact height, high-air rejection and immutable source stats.");
            }
            catch(Exception exception){Debug.LogException(exception);code=1;}
            finally
            {
                UnityEngine.Random.state=random;saves.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previousEnabled;EditorSettings.enterPlayModeOptions=previousOptions;EditorApplication.Exit(code);
            }
        }
    }
}
