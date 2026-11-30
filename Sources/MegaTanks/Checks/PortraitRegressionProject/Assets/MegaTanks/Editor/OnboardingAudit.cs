using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class OnboardingAudit
    {
        static StageRewardSaveScope saves;
        static double deadline;
        static int round;
        static bool milo, pip, upgrade;
        static bool previousEnabled;
        static EnterPlayModeOptions previousOptions;

        public static void Run()
        {
            saves = new StageRewardSaveScope();
            PlayerPrefs.DeleteKey(StageCompletionRewards.DefaultSaveKey);
            PlayerPrefs.DeleteKey(PlayerCrew.DefaultSaveKey);
            PlayerPrefs.DeleteKey(PlayerProgression.DefaultSaveKey);
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            previousEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            previousOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged += Entered;
            EditorApplication.isPlaying = true;
        }

        static void Entered(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= Entered;
            try
            {
                var game = BattleGame.Instance;
                var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/MegaTanks/Data/Stages/Stage1.asset");
                game.SelectStage(stage);
                game.StartBattle();
                Time.timeScale = 8;
                deadline = EditorApplication.timeSinceStartup + 100;
                EditorApplication.update += Check;
            }
            catch (Exception exception) { Debug.LogException(exception); Finish(1); }
        }

        static void Check()
        {
            try
            {
                var game = BattleGame.Instance;
                Require(EditorApplication.timeSinceStartup < deadline, "Onboarding timed out in " + game.Stage.Mode + " round " + game.Stage.CurrentRoundNumber + " enemies " + game.EnemyCount);
                Require(game.Hull > 0, "Tutorial must be survivable.");
                if (game.Stage.CurrentRoundNumber != round)
                {
                    round = game.Stage.CurrentRoundNumber;
                    var enemies = UnityEngine.Object.FindObjectsOfType<EnemyEntity>().Where(enemy => enemy.Alive).ToArray();
                    Require(enemies.Length == (round == 4 ? 4 : 2), "Authored enemy count for round " + round);
                    Require(enemies.Count(enemy => enemy.Kind == EnemyKind.Flyer) == (round == 2 || round == 4 ? 2 : 0), "Authored enemy kinds.");
                    Require(game.Stage.Current.type == StageNodeType.Battle, "Onboarding has no boss.");
                    if (round == 1)
                        Require(CrewAt(game, CrewRole.Driver) != null && CrewAt(game, CrewRole.Gunner) != null
                            && CrewAt(game, CrewRole.SubGunner) == null && CrewAt(game, CrewRole.WeaponSpecialist) == null
                            && CrewAt(game, CrewRole.Commando) == null && game.MainGun.Definition == game.StartingLoadout.cannon, "Only Pip and Milo start aboard.");
                    if (round == 3)
                        Require(game.IsWeaponSlotOpen(CrewRole.SubGunner) && !game.IsWeaponManned(CrewRole.SubGunner), "MG opens before crew rescue.");
                    if (round == 4)
                        Require(game.IsWeaponManned(CrewRole.SubGunner), "Ember mans the MG in the mixed encounter.");
                    Debug.Log("ONBOARDING_ROUND " + round);
                }

                if (game.OnboardingDialogueOpen)
                {
                    if (game.DialogueSpeaker.role == CrewRole.Gunner) milo = true;
                    ItemProgressionAudit.Capture(game, "Onboarding-" + game.DialogueSpeaker.displayName);
                    if (game.DialogueSpeaker.role == CrewRole.Driver) pip = true;
                    Require(!game.Running, "Dialogue pauses combat.");
                    var button = game.UI.GetComponentInChildren<CombatHudPresentation>(true).transform
                        .Find("Crew dialogue/Continue").GetComponent<Button>();
                    Require(button.gameObject.activeInHierarchy, "Dialogue is visible.");
                    button.onClick.Invoke();
                }
                if (game.Rewards.IsOpen)
                {
                    Require(game.Rewards.Offers.Length == 1 && game.Rewards.Offers[0].card.effect == CardEffect.CannonDamage, "Only cannon damage is offered.");
                    var view = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Rewards);
                    if (!view.gameObject.activeInHierarchy) return;
                    Require(!view.Get<RectTransform>("Card 0").gameObject.activeSelf
                        && view.Get<RectTransform>("Card 1").gameObject.activeSelf
                        && !view.Get<RectTransform>("Card 2").gameObject.activeSelf, "One centered upgrade card.");
                    ItemProgressionAudit.Capture(game, "Onboarding-CannonUpgrade");
                    upgrade = true;
                    view.Get<Button>("Card 1/Action").onClick.Invoke();
                }
                if (game.Stage.Mode != StageMode.Victory) return;
                var victory = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Victory);
                if (!victory.gameObject.activeInHierarchy) return;
                ItemProgressionAudit.Capture(game, "Onboarding-Victory");
                Require(milo && pip && upgrade && round == 4, "Every onboarding lesson ran.");
                Require(game.MachineGun.ShotsFired > 0, "The rescued MG contributes to combat.");
                Require(game.StageRewards.AccountProgress.Level == 2, "Stage completion grants account level 2.");
                var ember = game.Frontend.crew.members.Single(member => member.role == CrewRole.SubGunner);
                Require(new PlayerCrew(game.Frontend.crew).Get(CrewRole.SubGunner) == ember, "Ember persists in the crew loadout.");
                game.ReturnHome();
                game.StartBattle();
                Require(!game.OnboardingActive && game.TankLevel == 2 && game.IsWeaponManned(CrewRole.SubGunner), "The next attempt has the permanent MG and crew.");
                Debug.Log("MEGATANKS_ONBOARDING_OK");
                Finish(0);
            }
            catch (Exception exception) { Debug.LogException(exception); Finish(1); }
        }

        static CrewDefinition CrewAt(BattleGame game, CrewRole role) =>
            (CrewDefinition)typeof(BattleGame).GetMethod("ActiveCrew", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(game, new object[] { role });

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static void Finish(int result)
        {
            EditorApplication.update -= Check;
            Time.timeScale = 1;
            saves?.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled = previousEnabled;
            EditorSettings.enterPlayModeOptions = previousOptions;
            EditorApplication.Exit(result);
        }
    }
}
