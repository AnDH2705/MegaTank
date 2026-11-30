using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class StageEventsAudit
    {
        static readonly MethodInfo Advance = typeof(StageProgression).GetMethod("Advance", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo TickMortar = typeof(MortarWeapon).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);

        public static void Run()
        {
            var saves = new StageRewardSaveScope();
            var previousOptions = EditorSettings.enterPlayModeOptions;
            bool previousEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            PlayerPrefs.DeleteKey(PlayerCrew.DefaultSaveKey);
            PlayerPrefs.DeleteKey(StageCompletionRewards.DefaultSaveKey);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged += Check;
            EditorApplication.isPlaying = true;

            void Check(PlayModeStateChange state)
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                EditorApplication.playModeStateChanged -= Check;
                int result = 0;
                try
                {
                    CheckEvents(BattleGame.Instance);
                    Debug.Log("MEGATANKS_STAGE_EVENTS_OK");
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    result = 1;
                }
                finally
                {
                    saves.Dispose();
                    EditorSettings.enterPlayModeOptions = previousOptions;
                    EditorSettings.enterPlayModeOptionsEnabled = previousEnabled;
                    EditorApplication.Exit(result);
                }
            }
        }

        static void CheckEvents(BattleGame game)
        {
            var stage = UnityEngine.Object.Instantiate(game.Stage.Definition);
            stage.hardBattleWeight = 0;
            stage.playerOnboarding = false;
            var roster = game.Frontend.crew;
            var ember = roster.members.Single(member => member.role == CrewRole.SubGunner);
            var mochi = roster.members.Single(member => member.role == CrewRole.WeaponSpecialist);
            var milo = roster.members.Single(member => member.role == CrewRole.Gunner);
            game.Crew.Unequip((int)CrewRole.Gunner);
            game.Crew.Unequip((int)CrewRole.WeaponSpecialist);
            Require(game.Crew.Equip(ember, (int)ember.role), "Equip a sub gunner to exercise the occupied-slot rescue.");
            ember.requiresRescue = false;
            int fragments = game.Progression.Get(ember).Fragments;
            mochi.requiresRescue = true;
            Require(!game.Crew.IsAvailable(mochi), "Recruit-only crew are unavailable before rescue.");
            game.SelectStage(stage);
            game.StartBattle();
            Require(game.TankLevel == 1 && game.IsWeaponSlotOpen(CrewRole.Gunner)
                && !game.IsWeaponSlotOpen(CrewRole.SubGunner) && !game.IsWeaponSlotOpen(CrewRole.WeaponSpecialist), "Opening weapon unlocks.");
            var threat = game.SpawnEnemy(EnemyKind.Ground, game.TankAimPoint + Vector2.right * 5f);
            Require(game.FindTarget(game.MainGun.transform.position, EnemyKind.Ground, game.MainGun.MaxRange) == threat,
                "The unmanned firing check requires a target in range.");
            int cannonAmmo = game.MainGun.Ammo;
            game.MainGun.TickWeapon();
            Require(!game.IsWeaponManned(CrewRole.Gunner) && game.MainGun.Target == null
                && game.MainGun.Ammo == cannonAmmo, "A vacant cannon stays idle.");

            Camp(game, TentType.TemporaryLevelUp);
            Require(game.TankLevel == 2 && game.IsWeaponManned(CrewRole.SubGunner)
                && game.MachineGun.Definition == game.StartingLoadout.machineGun && game.MainGun.Ammo == cannonAmmo,
                "Level 2 opens the default MG and preserves the cannon's ammo.");
            Depart(game);
            Camp(game, TentType.RescueCrew);
            var runner = GameObject.Find("Rescued " + ember.displayName);
            Require(runner != null && game.StageRewards.LastReceipt == null && game.Progression.Get(ember).Fragments == fragments,
                "An occupied seat sends a crew member to rewards after victory.");
            float departure = runner.transform.position.x;
            Step(game, .5f);
            Require(runner.transform.position.x < departure, "Overflow crew runs left.");
            Depart(game);

            Camp(game, TentType.TemporaryLevelUp);
            Require(game.TankLevel == 3 && game.IsWeaponSlotOpen(CrewRole.WeaponSpecialist)
                && !game.IsWeaponManned(CrewRole.WeaponSpecialist) && game.Mortar.Definition == game.StartingLoadout.mortar
                && !game.Mortar.IsMissile, "Level 3 opens the default mortar and waits for a specialist.");
            Depart(game);
            game.SpawnEnemy(EnemyKind.Ground, game.TankAimPoint + Vector2.right * 8f);
            TickMortar.Invoke(game.Mortar, null);
            Require(game.Mortar.ShotsFired == 0, "An unlocked but unmanned mortar cannot shoot.");

            Camp(game, TentType.RescueCrew);
            var boarding = game.AlliedCrew.Single(unit => unit.Role == CrewRole.WeaponSpecialist);
            Vector3 jumpStart = boarding.transform.position;
            Step(game, .15f);
            Require(boarding.transform.position != jumpStart && !game.IsWeaponManned(CrewRole.WeaponSpecialist),
                "An empty station receives a boarding crew member before the weapon can fire.");
            Depart(game);
            Require(game.IsWeaponManned(CrewRole.WeaponSpecialist) && game.Crew.Get(CrewRole.WeaponSpecialist) == null,
                "The rescued specialist mans the mortar for this stage.");
            game.SpawnEnemy(EnemyKind.Ground, game.TankAimPoint + Vector2.right * 8f);
            TickMortar.Invoke(game.Mortar, null);
            Require(game.Mortar.ShotsFired == 1, "The newly manned mortar can shoot.");
            StageProgressionAudit.ClearWave(game, false);
            var receipt = game.StageRewards.LastReceipt;
            Require(game.Stage.Mode == StageMode.Victory && receipt.crew.Single(reward => reward.memberId == ember.id).fragments == 1
                && game.Progression.Get(ember).Fragments == fragments + 1, "Victory pays the overflow crew reward.");
            Require(receipt.crew.Single(reward => reward.memberId == mochi.id).recruited && new PlayerCrew(roster).IsAvailable(mochi),
                "A newly recruited crew member is unlocked in the saved garage roster.");
            Require(game.StageRewards.CompleteRun() == receipt && game.Progression.Get(ember).Fragments == fragments + 1,
                "Repeated completion cannot award crew twice.");

            game.ReturnHome();
            Require(game.TankLevel == 1 && !game.IsWeaponManned(CrewRole.WeaponSpecialist),
                "Returning home clears temporary levels and in-stage assignments.");

            stage.eventMode = StageEventMode.Random;
            stage.randomizeSeed = false;
            stage.randomEvents = new[] { new StageEvent { type = TentType.RescueCrew, crew = milo } };
            game.StartBattle();
            Camp(game, TentType.RescueCrew);
            Depart(game);
            Require(game.IsWeaponManned(CrewRole.Gunner), "Random mode uses its camp pool and rescued gunners take vacant seats.");
            game.ReturnHome();
            Require(new PlayerCrew(roster).Get(CrewRole.Gunner) == null && !game.IsWeaponManned(CrewRole.Gunner),
                "An abandoned stage never writes the in-stage assignment to the garage.");
        }

        static void Camp(BattleGame game, TentType type)
        {
            StageProgressionAudit.ClearWave(game, false);
            Require(game.Stage.Mode == StageMode.ApproachingEvent && game.Stage.CampType == type, "Expected camp " + type);
            Step(game, float.MaxValue);
            Require(game.Stage.Mode == StageMode.ResolvingEvent, "The event resolves upon arrival.");
        }

        static void Depart(BattleGame game)
        {
            Step(game, 2f);
            Require(game.Stage.Mode == StageMode.Advancing, "The completed event starts travel.");
            Step(game, 1f);
            Require(game.Stage.Mode == StageMode.Combat, "Travel leads to the next battle.");
        }

        static void Step(BattleGame game, float seconds) => Advance.Invoke(game.Stage, new object[] { seconds });
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
