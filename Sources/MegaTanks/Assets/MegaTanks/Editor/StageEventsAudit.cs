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
            stage.completeAfterRescuing = null;
            var roster = game.Frontend.crew;
            var ember = roster.members.Single(member => member.UsesLegacySkills && member.role == CrewRole.SubGunner);
            var mochi = roster.members.Single(member => member.UsesLegacySkills && member.role == CrewRole.WeaponSpecialist);
            var milo = roster.members.Single(member => member.UsesLegacySkills && member.role == CrewRole.Gunner);
            stage.rounds = 5;
            stage.eventMode = StageEventMode.Fixed;
            stage.fixedEvents = new[] {
                new StageEvent { type = TentType.TemporaryLevelUp },
                new StageEvent { type = TentType.RescueCrew, crew = ember },
                new StageEvent { type = TentType.TemporaryLevelUp },
                new StageEvent { type = TentType.RescueCrew, crew = mochi }
            };
            game.Crew.Unequip((int)CrewRole.Gunner);
            game.Crew.Unequip((int)CrewRole.WeaponSpecialist);
            ember.requiresRescue = false;
            Require(game.Crew.Equip(ember, (int)ember.role), "Equip a sub gunner to exercise the occupied-slot rescue.");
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
            Require(game.TankLevel == Mathf.Max(game.TankProfile.startingLevel,game.StageRewards.AccountProgress.Level) && !game.IsWeaponManned(CrewRole.WeaponSpecialist),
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
            if (type == TentType.RescueCrew)
            {
                for(int i=0;i<10000&&game.CampApproachProgress<.98f;i++)Step(game,.01f);
                Require(game.Stage.Mode==StageMode.ApproachingEvent,"Cage preview must precede rescue rewards.");
                var captive=GameObject.Find("Captive cat crew").GetComponent<SpriteRenderer>();
                var cage=captive.transform.parent.GetComponent<SpriteRenderer>();
                Require(cage.sprite==Resources.Load<Sprite>("Events/PrisonerCage")&&captive.sprite!=null,"Rescue uses supplied cage and selected cat artwork.");
                Require(cage.sortingOrder>captive.sortingOrder&&cage.transform.Find("Camp Road Sign")==null,"Cat must be behind the cage bars, without a camp sign.");
                Require(Mathf.Abs(captive.bounds.size.y-1.15f)<.01f,"Captive matches seated player crew size.");
                var position=game.Artwork.transform.position;game.SetPaused(true);Step(game,1);game.SetPaused(false);
                Require(game.Artwork.transform.position==position&&captive.gameObject.activeSelf,"Pause freezes the approach without releasing the captive.");
                CaptureCage(game,captive.sprite.name);
            }
            Step(game, float.MaxValue);
            Require(game.Stage.Mode == StageMode.ResolvingEvent, "The event resolves upon arrival.");
            if(type==TentType.RescueCrew)
                Require(!GameObject.Find("Field Camp Tent").transform.Find("Captive cat crew").gameObject.activeSelf,"Rescued cat must leave the cage preview.");
        }

        static void CaptureCage(BattleGame game,string member)
        {
            foreach(var enemy in UnityEngine.Object.FindObjectsOfType<EnemyEntity>())enemy.gameObject.SetActive(false);
            foreach(var effect in UnityEngine.Object.FindObjectsOfType<ParticleSystem>())effect.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var background in UnityEngine.Object.FindObjectsOfType<BattleBackgroundController>())background.SendMessage("LateUpdate");
            var camera=game.TankCamera;var target=RenderTexture.GetTemporary(1920,1080,24);
            var previous=RenderTexture.active;var previousTarget=camera.targetTexture;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1920,1080,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
                System.IO.Directory.CreateDirectory("Checks/RescueCage");System.IO.File.WriteAllBytes("Checks/RescueCage/"+member+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
            }
            finally{camera.targetTexture=previousTarget;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
        }

        static void Depart(BattleGame game)
        {
            Step(game, 2f);
            Require(game.Stage.Mode == StageMode.Advancing, "The completed event starts travel.");
            for(int i=0;i<400&&game.Stage.Mode==StageMode.Advancing;i++)Step(game,.25f);
            Require(game.Stage.Mode == StageMode.Combat, "Travel leads to the next battle after the scenery clears.");
        }

        static void Step(BattleGame game, float seconds) => Advance.Invoke(game.Stage, new object[] { seconds });
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
