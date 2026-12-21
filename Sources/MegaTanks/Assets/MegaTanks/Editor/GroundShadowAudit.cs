using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class GroundShadowAudit
    {
        static StageRewardSaveScope saves;
        static bool oldEnabled;
        static EnterPlayModeOptions oldOptions;
        public static void Run()
        {
            saves = new StageRewardSaveScope();
            PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey, "{\"step\":4}");
            oldEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            oldOptions = EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged += Entered;
            EditorApplication.isPlaying = true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= Entered;
            EditorApplication.delayCall += Check;
        }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
        static SpriteRenderer Shadow(GameObject owner)
        {
            var effect = owner.GetComponent<GroundUnitShadow>();
            Require(effect != null, owner.name + " has no shadow");
            effect.SendMessage("LateUpdate");
            return effect.transform.Find("Ground shadow").GetComponent<SpriteRenderer>();
        }
        static void Check()
        {
            int code = 0;
            try
            {
                var game = BattleGame.Instance;
                var stage = UnityEngine.Object.Instantiate(game.Frontend.stages.Last(s => s != null));
                stage.playerOnboarding = false; game.SelectStage(stage); game.StartBattle();
                Require(game.Deployed, "Battle fixture did not start");
                game.UI.SendMessage("LateUpdate");
                StageProgressionAudit.DisableWeapons(game);
                foreach (var enemy in UnityEngine.Object.FindObjectsOfType<EnemyEntity>()) enemy.gameObject.SetActive(false);
                var player = Shadow(game.Artwork.gameObject);
                Require(player.enabled && player.bounds.size.x > 2, "Player tank shadow size");
                Require(!Shadow(game.Commando.gameObject).enabled, "Seated crew must not cast a road shadow");
                float x = game.TankAimPoint.x + 5;
                int count = 0;
                foreach (var data in game.EnemyDatabase.Definitions)
                {
                    var enemy = game.SpawnEnemy(data.id, new Vector2(x, BattleGame.GroundHeight + .55f));
                    enemy.enabled = false;
                    if (enemy.Weapon != null) enemy.Weapon.enabled = false;
                    if (enemy.Kind == EnemyKind.Flyer)
                    {
                        Require(enemy.GetComponent<GroundUnitShadow>() == null, "Flyer has a ground shadow");
                        enemy.gameObject.SetActive(false);
                        continue;
                    }
                    var shadow = Shadow(enemy.gameObject);
                    Require(shadow.enabled && shadow.sortingOrder < 0, "Ground enemy shadow visibility");
                    Require(Mathf.Abs(shadow.transform.position.y - BattleGame.GroundHeight - .015f) < .001f, "Shadow left road");
                    enemy.transform.position += Vector3.right;
                    Physics2D.SyncTransforms(); Shadow(enemy.gameObject);
                    Require(Mathf.Abs(shadow.transform.position.x - enemy.GetComponent<Collider2D>().bounds.center.x) < .001f, "Shadow does not follow unit");
                    enemy.gameObject.SetActive(false);
                    Require(!shadow.gameObject.activeInHierarchy, "Despawn leaves an orphan shadow");
                    enemy.gameObject.SetActive(true);
                    count++;
                    ItemProgressionAudit.Capture(game, "Ground-Shadow-" + data.id);
                    enemy.gameObject.SetActive(false);
                }
                Require(count > 0, "No ground enemies tested");
                var infantryData = game.EnemyDatabase.Definitions.First(d => d.kind == EnemyKind.Ground).Copy();
                infantryData.commandoPrefab = game.Frontend.crew.members.First(m => m.commandoPrefab != null).commandoPrefab;
                infantryData.melee = true;
                var infantry = new GameObject("Foot soldier shadow fixture").AddComponent<EnemyEntity>();
                infantry.transform.position = new Vector3(x, BattleGame.GroundHeight + .55f, 0);
                infantry.Initialize(infantryData, 1);
                Require(Shadow(infantry.gameObject).enabled, "Foot soldier shadow missing");
                ItemProgressionAudit.Capture(game, "Ground-Shadow-Infantry");
                infantry.gameObject.SetActive(false);
                game.Stage.Current.type = StageNodeType.Boss;
                var boss = game.SpawnBoss();
                Require(boss != null && Shadow(boss.gameObject).enabled, "Boss tank shadow missing");
                Debug.Log("GROUND_SHADOWS_OK: player, " + count + " ground enemy types, boss, seated crew, flying exclusions, movement and despawn.");
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            finally
            {
                saves.Dispose();
                EditorSettings.enterPlayModeOptionsEnabled = oldEnabled;
                EditorSettings.enterPlayModeOptions = oldOptions;
                EditorApplication.Exit(code);
            }
        }
    }
}
