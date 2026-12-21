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
        static bool returnedHome, mortarReturnedHome;
        static int round;
        static int introduction = 1;
        static bool heavyFirepower, mortarUnlock, mochi, frontline, olive, oliveRescueSeen, meleeEnemies, blockedMelee;
        static bool milo, pip, upgrade;
        static bool previousEnabled;
        static EnterPlayModeOptions previousOptions;

        public static void Run()
        {
            saves = new StageRewardSaveScope(BattleGame.PendingMachineGunRevealKey, PlayerUnlocks.SaveKey, BattleGame.SelectedTankSaveKey,
                "MegaTanks.Equipment.Cannon", "MegaTanks.Equipment.MachineGun", "MegaTanks.Equipment.Mortar",
                "MegaTanks.Equipment.Armor", "MegaTanks.Equipment.Armor.1", "MegaTanks.Accessory.1", "MegaTanks.Accessory.2");
            PlayerPrefs.DeleteKey(StageCompletionRewards.DefaultSaveKey);
            PlayerPrefs.DeleteKey(CanvasGameUI.SelectedStageSaveKey);
            PlayerPrefs.DeleteKey(PlayerUnlocks.SaveKey);
            PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);
            PlayerPrefs.DeleteKey(BattleGame.PendingMortarRevealKey);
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
                Require(!game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.UsesLegacySkills && member.role == CrewRole.WeaponSpecialist))
                    && !game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.UsesLegacySkills && member.role == CrewRole.Commando)),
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
                if (mortarReturnedHome)
                {
                    Require(!game.Deployed && !PlayerPrefs.HasKey(BattleGame.PendingMortarRevealKey),
                        "Acknowledging the home mortar reveal consumes its saved notice.");
                    game.ReturnHome();
                    Require(!game.UpgradeRevealOpen, "The acknowledged mortar notice does not repeat.");
                    mortarReturnedHome = false;
                    Debug.Log("MEGATANKS_MORTAR_HOME_REVEAL_OK");
                    StartIntroduction(game, 3);
                    return;
                }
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
                    if (game.AwaitingTutorialSkill)
                    {
                        var skillHud=game.UI.GetComponentInChildren<CombatHudPresentation>(true);skillHud.Refresh(game);
                        skillHud.transform.Find("Crew abilities/Gunner").GetComponent<Button>().onClick.Invoke();
                        return;
                    }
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
                var ember = game.Frontend.crew.members.Single(member => member.UsesLegacySkills && member.role == CrewRole.SubGunner);
                Require(new PlayerCrew(game.Frontend.crew).Get(CrewRole.SubGunner) == ember, "Ember persists in the crew loadout.");
                Require(!game.UpgradeRevealOpen && PlayerPrefs.HasKey(BattleGame.PendingMachineGunRevealKey),
                    "Victory queues the MG notice for home.");
                Require(!victory.Get<Text>("Result Detail").text.Contains("PERMANENTLY UNLOCKED"),
                    "Victory keeps the stage reward summary.");
                CompleteIntroductionReturnHome(game, 1);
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
            Require(!game.UpgradeRevealOpen && game.UI.StageIndex == 1 && game.Stage.Definition.stageNumber == 2,
                "Home retains Stage 2 as the default after the MG reveal.");
            Require(!game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.id == "mochi"))
                && !game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.id == "olive")),
                "Stage 1 recruits only Ember; Mochi and Olive belong to their own stages.");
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
            if (game.UpgradeRole == CrewRole.Commando)
                Require(overlay.Find("Upgrade panel/Title").GetComponent<Text>().text.Contains("COMMANDO'S SLOT"),
                    "Olive's temporary and permanent unlock popups name the commando's slot.");
            if (revealCaptures.Add(key))
                ItemProgressionAudit.Capture(game, "Upgrade-Reveal-" + key);
            if (game.PermanentUpgradeReveal && (game.UpgradeRole == CrewRole.SubGunner || game.UpgradeRole == CrewRole.WeaponSpecialist))
                Require(!game.Deployed && overlay.parent == game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Home).transform,
                    "Permanent weapon unlock reveals are visible over the home screen.");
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
                Require(overlay.Find("Upgrade panel/Duration badge/Duration").GetComponent<Text>().text.Contains("THIS STAGE"),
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
            Require(game.UI.Popup == "" && !game.UI.GarageAndCrewUnlocked,
                "The Garage stays unavailable before its Stage 4 introduction.");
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
            if (number == 3)
                Require(stage.spawnableEnemies.Any(profile => profile != null && profile.stats.id == TrojanScrapCat.EnemyId),
                    "Olive's introduction stage includes the Trojan Cat enemy profile.");
            Require(game.UI.StageIndex == number - 1 && game.Stage.Definition == stage,
                "Home defaults to the next dedicated introduction stage.");
            game.UI.Play();
            if (number == 3) CheckOliveRescueSelection(game);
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
                if (!mortarLesson && round == 2)
                    Require(game.Stage.IsRescueFinalBattle && game.Stage.Route.rounds.Count == 2
                        && game.Stage.Current.next.Count == 0 && game.StageRewards.LastReceipt == null,
                        "Olive joins exactly one final Trojan Cat wave before stage rewards are granted.");
                Debug.Log("ONBOARDING_STAGE " + introduction + " ROUND " + round);
            }

            if (mortarLesson && game.TankLevel == 3 && CrewAt(game, CrewRole.WeaponSpecialist) == null)
            {
                if (!mortarUnlock)
                {
                    var picker = typeof(BattleGame).GetMethod("PickRescueCrew", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    for (int seed = 0; seed < 32; seed++)
                    {
                        var rescued = (CrewDefinition)picker.Invoke(game, new object[] { new System.Random(seed) });
                        Require(rescued != null && rescued.id == "mochi" && rescued.role == CrewRole.WeaponSpecialist,
                            "An automatic rescue after the mortar unlock must select the vacant specialist station.");
                    }
                    Debug.Log("MEGATANKS_MORTAR_RESCUE_SELECTION_OK");
                }
                mortarUnlock = true;
                Require(!game.Crew.IsAvailable(game.Frontend.crew.members.Single(member => member.UsesLegacySkills && member.role == CrewRole.WeaponSpecialist)),
                    "Mochi is recruited exclusively through Stage 2, after victory.");
            }
            if (mortarLesson && game.Stage.CampType == TentType.RescueCrew && game.Stage.Mode == StageMode.ApproachingEvent)
            {
                var member = (CrewDefinition)typeof(StageProgression).GetProperty("RescueMember",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(game.Stage);
                Require(member != null && member.id == "mochi" && member.role == CrewRole.WeaponSpecialist,
                    "The authored mortar rescue must show Mochi in the cage.");
            }
            if (!mortarLesson && game.Stage.CampType == TentType.RescueCrew && game.Stage.Mode == StageMode.ApproachingEvent)
            {
                var member = (CrewDefinition)typeof(StageProgression).GetProperty("RescueMember",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(game.Stage);
                Require(member != null && member.id == "olive" && CrewAt(game, CrewRole.Commando) == null && game.TankLevel == 4,
                    "Olive has a separate rescue stop after unlocking the frontline in the following stage.");
                oliveRescueSeen = true;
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
                if (game.DialogueSpeaker.role == CrewRole.Commando)
                {
                    var flags=System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    var prisoner=(SpriteRenderer)typeof(BattleGame).GetField("cagePrisoner",flags).GetValue(game);
                    var released=typeof(BattleGame).GetField("cageReleased",flags);
                    var advance=typeof(StageProgression).GetMethod("Advance",flags);
                    Require(prisoner.gameObject.activeInHierarchy && !(bool)released.GetValue(game)
                        && CrewAt(game,CrewRole.Commando)==null,"Olive stays captive while introducing herself.");
                    advance.Invoke(game.Stage,new object[]{5f});
                    Require(prisoner.gameObject.activeInHierarchy && !(bool)released.GetValue(game),
                        "The cage cannot open while Olive's message is displayed.");
                }
                ItemProgressionAudit.Capture(game, "Onboarding-Stage" + introduction + "-" + game.DialogueSpeaker.displayName);
                button.onClick.Invoke();
                if (olive && game.Stage.Mode==StageMode.ResolvingEvent && game.Stage.CampType==TentType.RescueCrew)
                {
                    var flags=System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    typeof(StageProgression).GetMethod("Advance",flags).Invoke(game.Stage,new object[]{.01f});
                    Require((bool)typeof(BattleGame).GetField("cageReleased",flags).GetValue(game),
                        "Olive leaves the cage after Continue.");
                    Debug.Log("OLIVE_CAGE_DIALOGUE_ORDER_PASS");
                }
            }
            if (game.Stage.Mode != StageMode.Victory) return;
            var victory = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Victory);
            if (!victory.gameObject.activeInHierarchy) return;
            ItemProgressionAudit.Capture(game, "Onboarding-Stage" + introduction + "-Victory");
            Require(game.StageRewards.AccountProgress.Level == introduction + 1, "The introduction permanently advances account unlocks.");
            CrewRole role = mortarLesson ? CrewRole.WeaponSpecialist : CrewRole.Commando;
            Require(new PlayerCrew(game.Frontend.crew).Get(role) == CrewAt(game, role), "The new crew member persists.");
            Require(mortarLesson
                ? !victory.Get<Text>("Result Detail").text.Contains("PERMANENTLY UNLOCKED")
                : victory.Get<Text>("Result Detail").text.Contains("COMMANDO'S SLOT"),
                "Mortar victory keeps its reward summary; the permanent unlock message waits for Home.");
            if (mortarLesson)
            {
                Require(game.Unlocks.IsUnlocked(game.StartingLoadout.mortar), "The mortar weapon unlocks on the stage 2 clear.");
                Require(heavyFirepower && mortarUnlock && mochi && game.IsWeaponManned(CrewRole.WeaponSpecialist)
                    && game.Mortar.ShotsFired > 0 && round == 2 && game.Wave == 2 && CrewAt(game, CrewRole.Commando) == null,
                    "Mochi fires the mortar in exactly one post-rescue battle before the stage ends.");
                Require(!game.UpgradeRevealOpen && PlayerPrefs.HasKey(BattleGame.PendingMortarRevealKey),
                    "Mortar victory saves a pending notice without showing the permanent unlock popup.");
                CompleteIntroductionReturnHome(game, 2);
                Require(game.UpgradeRevealOpen && game.PermanentUpgradeReveal
                    && game.UpgradeRole == CrewRole.WeaponSpecialist && !game.Deployed,
                    "The permanent mortar reveal opens after returning Home.");
                var savedMochi = new PlayerCrew(game.Frontend.crew) { Availability = game.Unlocks.IsUnlocked };
                Require(savedMochi.Get(CrewRole.WeaponSpecialist)?.id == "mochi"
                    && game.Unlocks.IsUnlocked(game.StartingLoadout.mortar), "Mochi and her mortar stay unlocked at home.");
                Debug.Log("MEGATANKS_MOCHI_HOME_OWNERSHIP_OK");
                Debug.Log("MEGATANKS_MORTAR_ONBOARDING_OK");
                mortarReturnedHome = true;
            }
            else
            {
                Require(frontline && olive && oliveRescueSeen && meleeEnemies && blockedMelee && game.Commando.MeleeAttacks > 0,
                    "Frontline lesson includes both dialogue moments, real melee attackers and Olive fighting them.");
                Require(game.Wave == 2 && game.Stage.IsRescueFinalBattle,
                    "The stage ends immediately after Olive fights the post-rescue Trojan Cat wave.");
                CompleteIntroductionReturnHome(game, 3);
                game.UI.Play();
                Require(!game.OnboardingActive && game.Stage.Definition.stageNumber == 4
                    && game.TankLevel == 4 && game.Crew.Get(CrewRole.Commando) != null,
                    "Stage 4 starts with all three permanent crew and slot unlocks.");
                game.ReturnHome();
                Require(game.UI.StageIndex == 3, "Leaving an unfinished stage does not advance selection.");
                CheckDedicatedMissionReplays(game);
                CheckLaterUnlocks(game);
                Debug.Log("MEGATANKS_ONBOARDING_OK");
                Finish(0);
            }
        }

        static void CheckOliveRescueSelection(BattleGame game)
        {
            var resolve = typeof(BattleGame).GetMethod("ResolveRescueCrew",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var oliveMember = game.Frontend.crew.members.Single(member => member.id == "olive");
            foreach (var configured in game.Frontend.crew.members.Concat(new CrewDefinition[] { null }))
            for (int seed = 0; seed < 64; seed++)
            {
                var rescueEvent = new StageEvent { type = TentType.RescueCrew, crew = configured };
                Require(resolve.Invoke(game, new object[] { rescueEvent, new System.Random(seed) }) == (object)oliveMember,
                    "Olive's mission always selects Olive, including missing or incorrect event crew and every random seed.");
            }
        }

        static void CompleteIntroductionReturnHome(BattleGame game, int completedNumber)
        {
            var victory = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Victory);
            Require(!victory.Get<Button>("Play Again").gameObject.activeSelf
                && !victory.Get<Button>("Play Again").interactable
                && victory.Get<Button>("Result Home").gameObject.activeInHierarchy,
                "Introduction victories only allow continuing through Home.");
            victory.Get<Button>("Play Again").onClick.Invoke();
            Require(game.Stage.Mode == StageMode.Victory, "The hidden retry action cannot bypass Home.");
            victory.Get<Button>("Result Home").onClick.Invoke();
            Require(!game.Deployed && game.UI.StageIndex == completedNumber
                && game.Stage.Definition.stageNumber == completedNumber + 1
                && PlayerPrefs.GetString(CanvasGameUI.SelectedStageSaveKey) == (completedNumber + 1).ToString(),
                "Returning Home selects and saves the next stage.");
        }

        static void CheckDedicatedMissionReplays(BattleGame game)
        {
            var advance = typeof(StageProgression).GetMethod("Advance",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var tickReveal = typeof(BattleGame).GetMethod("TickUpgradeReveal",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var refresh = typeof(CanvasGameUI).GetMethod("Refresh",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            game.UI.ChangeStage(-game.UI.StageIndex);
            long experienceBefore = game.StageRewards.TotalAccountExperience;
            foreach (int stageNumber in new[] { 1, 2, 3 })
            {
                game.UI.Play();
                Require(game.OnboardingActive && game.Stage.Definition.stageNumber == stageNumber,
                    "Replaying an introduction retains its dedicated lesson.");
                string expectedMember = stageNumber == 1 ? "ember" : stageNumber == 2 ? "mochi" : "olive";
                bool rescueSeen = false;
                for (int step = 0; step < 128 && game.Stage.Mode != StageMode.Victory; step++)
                {
                    if (game.AwaitingTutorialSkill)
                    {
                        var skillHud=game.UI.GetComponentInChildren<CombatHudPresentation>(true);skillHud.Refresh(game);
                        skillHud.transform.Find("Crew abilities/Gunner").GetComponent<Button>().onClick.Invoke();
                    }
                    else if (game.OnboardingDialogueOpen) game.DismissOnboardingDialogue();
                    else if (game.UpgradeRevealOpen)
                    {
                        if (game.UpgradeStep == UpgradeRevealStep.Offer) game.ContinueUpgradeReveal();
                        if (game.UpgradeStep == UpgradeRevealStep.Opening) tickReveal.Invoke(game, new object[] { 2f });
                        game.ContinueUpgradeReveal();
                    }
                    else if (game.Rewards.IsOpen) game.Rewards.ChooseReward(0);
                    else if (game.Stage.Mode == StageMode.Combat)
                    {
                        if (stageNumber == 1)
                            Require(CrewAt(game, CrewRole.WeaponSpecialist) == null && CrewAt(game, CrewRole.Commando) == null,
                                "The Ember mission never introduces Mochi or Olive.");
                        if (stageNumber == 2)
                            Require(CrewAt(game, CrewRole.Commando) == null, "The Mochi mission never introduces Olive.");
                        if (stageNumber == 3)
                        {
                            var enemies = UnityEngine.Object.FindObjectsOfType<EnemyEntity>().Where(enemy => enemy.Alive).ToArray();
                            Require(enemies.Length == 2 && enemies.All(enemy => enemy.Data.id == TrojanScrapCat.EnemyId),
                                "Both Olive mission battles use two Trojan Cats.");
                        }
                        StageProgressionAudit.ClearWave(game, false);
                    }
                    else
                    {
                        if (game.Stage.Mode == StageMode.ApproachingEvent && game.Stage.CampType == TentType.RescueCrew)
                        {
                            var member = (CrewDefinition)typeof(StageProgression).GetProperty("RescueMember",
                                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(game.Stage);
                            Require(member?.id == expectedMember, "Each stage rescues only its dedicated crew member.");
                            rescueSeen = true;
                        }
                        advance.Invoke(game.Stage, new object[] { 10f });
                    }
                }
                Require(rescueSeen && game.Stage.Mode == StageMode.Victory
                    && game.Wave == (stageNumber == 1 ? 4 : 2)
                    && game.StageRewards.TotalAccountExperience == experienceBefore,
                    "Dedicated replays finish after their own final wave without awarding duplicate account XP.");
                if (game.UpgradeRevealOpen)
                {
                    tickReveal.Invoke(game, new object[] { 2f });
                    game.ContinueUpgradeReveal();
                }
                refresh.Invoke(game.UI, null);
                CompleteIntroductionReturnHome(game, stageNumber);
                if (game.UpgradeRevealOpen)
                {
                    tickReveal.Invoke(game, new object[] { 2f });
                    game.ContinueUpgradeReveal();
                }
            }
            Require(PlayerPrefs.GetString(CanvasGameUI.SelectedStageSaveKey) == "4",
                "The next stage remains saved after all three introductions.");
            Debug.Log("MEGATANKS_SEPARATE_MISSIONS_AND_HOME_OK");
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
