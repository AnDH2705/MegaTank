using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class CrewRescueRestrictionAudit
    {
        static StageRewardSaveScope saves;
        static bool oldOptions;
        static EnterPlayModeOptions options;
        static readonly MethodInfo SelectCamp = typeof(StageProgression).GetMethod("SelectCampEvent", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo RandomField = typeof(StageProgression).GetField("eventRandom", BindingFlags.Instance | BindingFlags.NonPublic);
        static void Require(bool value, string message) { if (!value) throw new Exception(message); }

        public static void Run()
        {
            saves = new StageRewardSaveScope(BattleGame.PendingMachineGunRevealKey);
            oldOptions = EditorSettings.enterPlayModeOptionsEnabled; options = EditorSettings.enterPlayModeOptions;
            try
            {
                PlayerPrefs.DeleteKey(StageCompletionRewards.DefaultSaveKey);
                PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);
                PlayerPrefs.DeleteKey(BattleGame.PendingMortarRevealKey);
                EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
                EditorSettings.enterPlayModeOptionsEnabled = true;
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
                EditorApplication.playModeStateChanged += Entered;
                EditorApplication.isPlaying = true;
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }
        static StageEvent Pick(BattleGame game, int seed, int round = 0)
        {
            RandomField.SetValue(game.Stage, new System.Random(seed));
            return (StageEvent)SelectCamp.Invoke(game.Stage, new object[] { round });
        }
        static void Entered(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            StageDefinition fixture = null;
            try
            {
                var game = BattleGame.Instance;
                game.ReturnHome();
                game.SelectStage(game.Frontend.stages.Single(stage => stage.stageNumber == 4));
                game.StartBattle();
                game.ReturnHome();
                int laterStages = 0;
                foreach (var stage in game.Frontend.stages.Where(stage => stage.stageNumber >= 4))
                {
                    Require(!stage.AllowsCrewRescue && stage.randomEvents.All(camp => camp == null || camp.type != TentType.RescueCrew)
                        && stage.fixedEvents.All(camp => camp == null || camp.type != TentType.RescueCrew),
                        "Later-stage assets do not contain rescue events: " + stage.stageNumber);
                    game.SelectStage(stage);
                    for (int seed = 0; seed < 200; seed++)
                        Require(Pick(game, seed).type != TentType.RescueCrew, "A later stage cannot roll a crew rescue.");
                    laterStages++;
                }

                fixture = ScriptableObject.CreateInstance<StageDefinition>();
                fixture.InitializeStage(4);
                fixture.rounds = 5;
                fixture.randomizeSeed = false;
                fixture.eventMode = StageEventMode.Random;
                Require(fixture.randomEvents.All(camp => camp.type != TentType.RescueCrew),
                    "New stage definitions exclude rescues from their default pool.");
                fixture.randomEvents = new[] {
                    new StageEvent { type = TentType.RescueCrew },
                    new StageEvent { type = TentType.TemporaryLevelUp },
                    new StageEvent { type = TentType.Repair }
                };
                game.SelectStage(fixture);
                for (int seed = 0; seed < 500; seed++)
                    Require(Pick(game, seed).type != TentType.RescueCrew, "Serialized rescue entries are filtered from mixed random pools.");
                fixture.randomEvents = new[] { new StageEvent { type = TentType.RescueCrew } };
                for (int seed = 0; seed < 200; seed++)
                    Require(Pick(game, seed).type != TentType.RescueCrew, "A rescue-only pool falls back to a valid regular event.");
                fixture.eventMode = StageEventMode.Fixed;
                fixture.fixedEvents = Enumerable.Range(0, 4).Select(_ => new StageEvent { type = TentType.RescueCrew }).ToArray();
                for (int seed = 0; seed < 200; seed++)
                    Require(Pick(game, seed).type != TentType.RescueCrew, "Fixed rescue entries cannot bypass the stage restriction.");
                Require(Pick(game, 7, 3).type == TentType.Vendor, "Filtering a fixed rescue preserves the pre-boss vendor.");
                fixture.playerOnboarding = true;
                fixture.onboardingLesson = OnboardingLesson.Frontline;
                fixture.completeAfterRescuing = game.Frontend.crew.members.Single(member => member.id == "olive");
                game.StartBattle();
                Require(!game.OnboardingActive, "A later stage cannot enable onboarding rescues through its lesson flag.");
                StageProgressionAudit.ClearWave(game, false);
                Require(game.Stage.CampType != TentType.RescueCrew, "The actual later-stage wave clear cannot schedule a rescue.");
                game.ReturnHome();
                foreach (var stage in game.Frontend.stages.Where(stage => stage.stageNumber <= 3))
                    Require(stage.AllowsCrewRescue && stage.completeAfterRescuing != null,
                        "Each crew introduction retains its scripted rescue.");
                Debug.Log("CREW_RESCUE_RESTRICTION_PASS stages=" + laterStages + " random fixed fallback vendor misconfiguration");
                Finish(0);
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
            finally { if (fixture != null) Object.DestroyImmediate(fixture); }
        }
        static void Finish(int code)
        {
            EditorApplication.playModeStateChanged -= Entered;
            saves?.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled = oldOptions;
            EditorSettings.enterPlayModeOptions = options;
            EditorApplication.Exit(code);
        }
    }
}
