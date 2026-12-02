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
        static readonly System.Collections.Generic.HashSet<string> revealCaptures = new System.Collections.Generic.HashSet<string>();
        static string revealKey;
        static float revealSince;
        static bool returnedHome;
        static int round;
        static int introduction = 1;
        static bool heavyFirepower, mortarUnlock, mochi, frontline, olive, meleeEnemies, blockedMelee;
        static bool milo, pip, upgrade;
        static bool previousEnabled;
        static EnterPlayModeOptions previousOptions;

        public static void Run()
        {
            saves = new StageRewardSaveScope(BattleGame.PendingMachineGunRevealKey, PlayerUnlocks.SaveKey, BattleGame.SelectedTankSaveKey,
                "MegaTanks.Equipment.Cannon", "MegaTanks.Equipment.MachineGun", "MegaTanks.Equipment.Mortar",
                "MegaTanks.Equipment.Armor", "MegaTanks.Equipment.Armor.1", "MegaTanks.Accessory.1", "MegaTanks.Accessory.2");
            PlayerPrefs.DeleteKey(StageCompletionRewards.DefaultSaveKey);
            PlayerPrefs.DeleteKey(PlayerUnlocks.SaveKey);
            PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);
            PlayerPrefs.DeleteKey(PlayerCrew.DefaultSaveKey);
            PlayerPrefs.DeleteKey(PlayerProgression.DefaultSaveKey);
            PlayerPrefs.SetString(BattleGame.SelectedTankSaveKey, AssetDatabase.LoadAssetAtPath<TankDefinition>("Assets/MegaTanks/Data/Tanks/HeavyTank.asset").id);
            PlayerPrefs.SetString("MegaTanks.Equipment.Armor", AssetDatabase.LoadAssetAtPath<ArmorDefinition>("Assets/MegaTanks/Data/Armor/BasicArmor.asset").id);
            PlayerPrefs.SetString("MegaTanks.Accessory.1", AssetDatabase.LoadAssetAtPath<AccessoryDefinition>("Assets/MegaTanks/Data/Accessories/AutoLoader.asset").id);
            PlayerPrefs.SetString("MegaTanks.Equipment.Mortar", AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/MissilePackAA.asset").id);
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
                CheckInitialLocks(game);
                Require(!game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.role == CrewRole.WeaponSpecialist))
                    && !game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.role == CrewRole.Commando)),
                    "Mochi and Olive must be recruited through their introductions.");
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
                if (game.UpgradeRevealOpen) { CheckUpgradeReveal(game); return; }
                if (returnedHome) { CheckMachineGunHome(game); return; }
                Require(EditorApplication.timeSinceStartup < deadline, "Onboarding timed out in " + game.Stage.Mode + " round " + game.Stage.CurrentRoundNumber + " enemies " + game.EnemyCount);
                Require(game.Hull > 0, "Tutorial must be survivable.");
                if (introduction > 1) { CheckAdvanced(game); return; }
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
                    if (!button.gameObject.activeInHierarchy) return;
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
                Require(game.Unlocks.IsUnlocked(game.StartingLoadout.machineGun) && !game.Unlocks.IsUnlocked(game.StartingLoadout.mortar), "Stage 1 permanently unlocks only the MG weapon.");
                Require(game.StageRewards.AccountProgress.Level == 2, "Stage completion grants account level 2.");
                var ember = game.Frontend.crew.members.Single(member => member.role == CrewRole.SubGunner);
                Require(new PlayerCrew(game.Frontend.crew).Get(CrewRole.SubGunner) == ember, "Ember persists in the crew loadout.");
                Require(!game.UpgradeRevealOpen && PlayerPrefs.HasKey(BattleGame.PendingMachineGunRevealKey),
                    "Victory queues the MG notice for home.");
                Require(!victory.Get<Text>("Result Detail").text.Contains("PERMANENTLY UNLOCKED"),
                    "Victory keeps the stage reward summary.");
                game.ReturnHome();
                Require(!game.Deployed && game.PermanentUpgradeReveal && game.UpgradeRevealOpen,
                    "The permanent MG unlock appears on returning home.");
                returnedHome = true;
            }
            catch (Exception exception) { Debug.LogException(exception); Finish(1); }
        }

        static void CheckMachineGunHome(BattleGame game)
        {
            Require(!game.Deployed && !PlayerPrefs.HasKey(BattleGame.PendingMachineGunRevealKey),
                "Acknowledging the home reveal consumes the pending notice.");
            game.ReturnHome();
            Require(!game.UpgradeRevealOpen, "The acknowledged MG notice is not repeated.");
            game.StartBattle();
            Require(!game.OnboardingActive && game.TankLevel == 2 && game.IsWeaponManned(CrewRole.SubGunner),
                "The next attempt has the permanent MG and crew.");
            returnedHome = false;
            Debug.Log("MEGATANKS_MG_ONBOARDING_OK");
            StartIntroduction(game, 2);
        }

        static void CheckUpgradeReveal(BattleGame game)
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Upgrade reveal timed out.");
            Require(!game.Running, "Upgrade reveals pause combat.");
            string key = introduction + "-" + game.UpgradeRole + "-" + game.UpgradeStep + "-" + game.PermanentUpgradeReveal;
            if (revealKey != key) { revealKey = key; revealSince = Time.unscaledTime; }
            var hud = game.UI.GetComponentInChildren<CombatHudPresentation>(true);
            var overlay = hud.UpgradeRevealRoot;
            if (!overlay.gameObject.activeInHierarchy || Time.unscaledTime - revealSince < .35f) return;
            var button = overlay.Find("Upgrade panel/Continue").GetComponent<Button>();
            var description = overlay.Find("Upgrade panel/Description").GetComponent<Text>();
            if (revealCaptures.Add(key))
                ItemProgressionAudit.Capture(game, "Upgrade-Reveal-" + key);
            if (game.PermanentUpgradeReveal && game.UpgradeRole == CrewRole.SubGunner)
                Require(!game.Deployed && overlay.parent == game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Home).transform,
                    "The permanent MG reveal is visible over the home screen.");
            if (!game.PermanentUpgradeReveal)
            {
                var position = game.TankCamera.WorldToViewportPoint(game.UpgradeFocusPoint);
                var border = overlay.Find("Slot highlight 0").GetComponent<RectTransform>();
                Require(Mathf.Abs(border.anchoredPosition.x + border.sizeDelta.x * .5f - position.x * 1920) < 3,
                    "The spotlight is centered on the actual weapon slot.");
            }
            if (game.UpgradeStep == UpgradeRevealStep.Opening)
            {
                Require(!button.interactable, "Opening animation cannot be skipped or applied twice.");
                int before = game.TankLevel;
                game.ContinueUpgradeReveal();
                Require(game.TankLevel == before, "Opening rejects repeated apply attempts.");
                return;
            }
            if (game.UpgradeStep == UpgradeRevealStep.Offer)
            {
                Require(game.TankLevel == game.UpgradeFromLevel, "An offer waits for Apply Upgrade.");
                Require(overlay.Find("Upgrade panel/Duration").GetComponent<Text>().text.Contains("THIS STAGE"),
                    "The temporary duration is explicit before applying.");
                int before = game.TankLevel;
                button.onClick.Invoke();
                Require(game.TankLevel == before + 1 && game.UpgradeStep == UpgradeRevealStep.Opening,
                    "Applying adds exactly one temporary level and opens the slot.");
                return;
            }
            if (game.UpgradeStep == UpgradeRevealStep.Ready)
                Require(description.text.Contains("manning") && game.IsWeaponManned(game.UpgradeRole),
                    "Ready confirms that boarding crew can operate the weapon.");
            else if (game.PermanentUpgradeReveal)
                Require(description.text.Contains("future stages"), "Permanent unlocks explain future availability.");
            else if (game.UpgradeRole == CrewRole.SubGunner || game.UpgradeRole == CrewRole.WeaponSpecialist)
                Require(description.text.Contains("Crew needed"), "An empty new weapon explains why it cannot fire.");
            button.onClick.Invoke();
            Require(!game.UpgradeRevealOpen, "Continue closes the reveal.");
        }

        static void CheckInitialLocks(BattleGame game)
        {
            Require(game.Frontend.inventory.Count(game.Unlocks.IsUnlocked) == 1
                && game.Unlocks.IsUnlocked(game.StartingLoadout.cannon), "Only the starting cannon is owned.");
            Require(game.Frontend.tanks.Count(game.Unlocks.IsUnlocked) == 1, "Only the starting tank is owned.");
            Require(game.Equipment.Armor == null && game.Equipment.Accessories.All(item => item == null), "Locked saved armor and accessories are inactive.");
            foreach (var item in game.Frontend.inventory.Where(item => !game.Unlocks.IsUnlocked(item)))
            {
                Require(!game.Equipment.Equip(item, item.Type) && !game.Progression.TryLevelUp(item)
                    && !game.Progression.TryStarUp(item), "Locked items reject equip and upgrades through the model.");
            }
            foreach (var tank in game.Frontend.tanks.Where(tank => !game.Unlocks.IsUnlocked(tank)))
                Require(!game.SelectTank(tank), "Locked tanks cannot be selected.");
            Require(game.Equipment.GetEquipped(EquipmentType.MachineGun) == null
                && game.Equipment.GetEquipped(EquipmentType.Mortar) == null, "Locked default weapons are hidden from garage assignments.");
            game.UI.OpenEquipment();
            var screen = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
            if (screen != null)
            {
                screen.SelectPart(0);
                Require(!screen.EquipButton.interactable && !screen.UpgradeButton.interactable && !screen.StarButton.interactable,
                    "Locked equipment actions are disabled in the live inventory.");
                typeof(CanvasGameUI).GetMethod("ResetFrontendMotion", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(game.UI, null);
                ItemProgressionAudit.Capture(game, "Equipment-LockedMG");
            }
            game.UI.ClosePopup();
            var gatling = game.Frontend.inventory.OfType<GunDefinition>().Single(item => item.name == "GatlingGun");
            Require(game.Unlocks.TryUnlock(gatling) && game.Unlocks.IsUnlocked(gatling)
                && !game.Equipment.Equip(gatling, EquipmentType.MachineGun),
                "An acquired optional weapon cannot bypass a locked slot.");
            string key = "MegaTanks.UnlockLevelAudit." + Guid.NewGuid();
            PlayerPrefs.SetString(key, "{\"totalAccountExperience\":100,\"clearedStages\":[]}");
            try
            {
                using (var account = new StageCompletionRewards(game.Wallet, key))
                {
                    var locks = new PlayerUnlocks(account, game.StartingLoadout, game.Frontend, () => game.TankProfile);
                    Require(!account.HasCleared(1) && locks.IsUnlocked(game.StartingLoadout.machineGun)
                        && !locks.IsUnlocked(game.StartingLoadout.mortar),
                        "Account level unlocks defaults without requiring a particular stage clear.");
                }
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }

        static void CheckLaterUnlocks(BattleGame game)
        {
            game.ReturnHome();
            var optional = game.Frontend.inventory.Where(item => item != game.StartingLoadout.cannon
                && item != game.StartingLoadout.machineGun && item != game.StartingLoadout.mortar).ToArray();
            var pending = optional.Where(item => !game.Unlocks.IsUnlocked(item)).ToArray();
            foreach (var stage in game.Frontend.stages.Where(stage => stage.stageNumber >= 4))
            {
                game.StageRewards.BeginRun(stage);
                game.StageRewards.CompleteRun();
                Require(pending.All(item => !game.Unlocks.IsUnlocked(item)),
                    "Neither stage clears nor account levels grant optional gear.");
            }
            foreach (var item in optional)
            {
                Require(game.Unlocks.TryUnlock(item) && game.Unlocks.IsUnlocked(item), "Optional gear is granted independently.");
                Require(game.Equipment.Equip(item, item.Type), "Acquired optional equipment fits open slots.");
            }
            var heavy = game.Frontend.tanks.Last();
            Require(!game.Unlocks.IsUnlocked(heavy) && game.Unlocks.TryUnlock(heavy) && game.SelectTank(heavy),
                "Optional tanks use acquisition ownership.");
            var reloaded = new PlayerUnlocks(game.StageRewards, game.StartingLoadout, game.Frontend, () => game.TankProfile);
            Require(optional.All(reloaded.IsUnlocked) && reloaded.IsUnlocked(heavy),
                "Acquisition ownership persists independently of account levels.");
            Debug.Log("MEGATANKS_EQUIPMENT_UNLOCKS_OK");
        }

        static void StartIntroduction(BattleGame game, int number)
        {
            game.ReturnHome();
            introduction = number;
            round = 0;
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/MegaTanks/Data/Stages/Stage" + number + ".asset");
            game.SelectStage(stage);
            game.StartBattle();
            Time.timeScale = 8;
            deadline = EditorApplication.timeSinceStartup + 110;
        }

        static void CheckAdvanced(BattleGame game)
        {
            bool mortarLesson = introduction == 2;
            if (game.Stage.CurrentRoundNumber != round)
            {
                round = game.Stage.CurrentRoundNumber;
                var enemies = UnityEngine.Object.FindObjectsOfType<EnemyEntity>().Where(enemy => enemy.Alive).ToArray();
                Require(enemies.Length == (mortarLesson ? round == 1 ? 6 : 10 : 2), "Advanced introduction enemy count.");
                Require(enemies.All(enemy => enemy.Kind == EnemyKind.Ground), "Ground-only introduction waves.");
                if (!mortarLesson)
                    Require(enemies.All(enemy => enemy.Data.id == TrojanScrapCat.EnemyId), "Exactly two Trojan Cats in each frontline wave.");
                if (round == 1)
                    Require(mortarLesson ? !game.IsWeaponSlotOpen(CrewRole.WeaponSpecialist) : CrewAt(game, CrewRole.Commando) == null,
                        "The lesson starts before its new role is unlocked.");
                if (round == 2)
                    Require(mortarLesson ? game.IsWeaponManned(CrewRole.WeaponSpecialist) : CrewAt(game, CrewRole.Commando) != null,
                        "The final wave uses the newly introduced crew member.");
                Debug.Log("ONBOARDING_STAGE " + introduction + " ROUND " + round);
            }

            if (mortarLesson && game.TankLevel == 3 && CrewAt(game, CrewRole.WeaponSpecialist) == null)
            {
                mortarUnlock = true;
                Require(!game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.role == CrewRole.WeaponSpecialist)),
                    "The temporary unlock does not recruit Mochi before victory.");
            }
            foreach (var enemy in UnityEngine.Object.FindObjectsOfType<EnemyEntity>())
            {
                if (!mortarLesson && enemy.Alive && enemy.Data.melee) meleeEnemies = true;
                if (!mortarLesson && round == 2 && enemy.Weapon != null && enemy.Weapon.MeleeAttacks > 0
                    && game.Commando.Active) blockedMelee = true;
            }
            if (game.OnboardingDialogueOpen)
            {
                heavyFirepower |= game.DialogueText.Contains("heavy firepower");
                mochi |= game.DialogueText.Contains("Mochi");
                frontline |= game.DialogueText.Contains("frontline fighter");
                olive |= game.DialogueSpeaker.role == CrewRole.Commando;
                var button = game.UI.GetComponentInChildren<CombatHudPresentation>(true).transform
                    .Find("Crew dialogue/Continue").GetComponent<Button>();
                if (!button.gameObject.activeInHierarchy) return;
                ItemProgressionAudit.Capture(game, "Onboarding-Stage" + introduction + "-" + game.DialogueSpeaker.displayName);
                button.onClick.Invoke();
            }
            if (game.Stage.Mode != StageMode.Victory) return;
            var victory = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Victory);
            if (!victory.gameObject.activeInHierarchy) return;
            ItemProgressionAudit.Capture(game, "Onboarding-Stage" + introduction + "-Victory");
            Require(game.StageRewards.AccountProgress.Level == introduction + 1, "The introduction permanently advances account unlocks.");
            CrewRole role = mortarLesson ? CrewRole.WeaponSpecialist : CrewRole.Commando;
            Require(new PlayerCrew(game.Frontend.crew).Get(role) == CrewAt(game, role), "The new crew member persists.");
            Require(victory.Get<Text>("Result Detail").text.Contains(mortarLesson ? "MORTAR SLOT" : "FRONTLINE"), "Victory explains the permanent unlock.");
            if (mortarLesson)
            {
                Require(game.Unlocks.IsUnlocked(game.StartingLoadout.mortar), "The mortar weapon unlocks on the stage 2 clear.");
                Require(heavyFirepower && mortarUnlock && mochi && game.Mortar.ShotsFired > 0,
                    "Mortar lesson includes heavy-firepower dialogue, an unmanned unlock, rescue and live mortar fire.");
                Debug.Log("MEGATANKS_MORTAR_ONBOARDING_OK");
                StartIntroduction(game, 3);
            }
            else
            {
                Require(frontline && olive && meleeEnemies && blockedMelee && game.Commando.MeleeAttacks > 0,
                    "Frontline lesson includes both dialogue moments, real melee attackers and Olive fighting them.");
                game.ReturnHome();
                game.StartBattle();
                Require(!game.OnboardingActive && game.TankLevel == 4 && game.Crew.Get(CrewRole.Commando) != null,
                    "Frontline unlock and crew survive another attempt.");
                CheckLaterUnlocks(game);
                Debug.Log("MEGATANKS_ONBOARDING_OK");
                Finish(0);
            }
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
