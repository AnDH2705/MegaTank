using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class TechTreeAudit
    {
        const string Output = "Checks/TechTree";
        static readonly List<string> passed = new List<string>();
        static StageRewardSaveScope saves;
        static bool oldOptions, errors, done;
        static EnterPlayModeOptions options;
        static int phase;
        static double next, deadline;
        static float baseHP, baseArmor, baseEvasion;
        static Dictionary<WeaponDefinition, WeaponCombatStats> previews;
        [Serializable] sealed class UnlockFixture { public List<string> items = new List<string>(); }
        // The legacy navigation audit expects every selectable item to be owned.
        // Supply that fixture without changing the acquisition rules or the player's save.
        public static void RunFrontendRegression()
        {
            var scope = new StageRewardSaveScope(PlayerUnlocks.SaveKey, PlayerTech.DefaultSaveKey);
            EditorApplication.quitting += scope.Dispose;
            var catalog = AssetDatabase.LoadAssetAtPath<FrontendCatalog>("Assets/MegaTanks/Data/UI/Frontend.asset");
            var fixture = new UnlockFixture();
            foreach (var tank in catalog.tanks) if (tank != null) fixture.items.Add("tank:" + tank.id);
            foreach (var item in catalog.inventory)
                if (item is WeaponDefinition weapon) fixture.items.Add("weapon:" + weapon.id);
                else if (item is ArmorDefinition armor) fixture.items.Add("armor:" + armor.id);
                else if (item is AccessoryDefinition accessory) fixture.items.Add("accessory:" + accessory.id);
            PlayerPrefs.SetString(PlayerUnlocks.SaveKey, JsonUtility.ToJson(fixture));
            PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey, "{\"version\":2,\"totalAccountExperience\":13050,\"clearedStages\":[1,2,3,4,5,6]}");
            PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey,"{\"step\":4}");
            PlayerPrefs.SetString(CanvasGameUI.HomeFeatureSaveKey,"{\"techUnlocked\":true,\"suppliesUnlocked\":true,\"tech\":4,\"supply\":7}");
            PlayerPrefs.Save();
            FrontendPortAudit.Run();
        }
        static void Require(bool value, string message) { if (!value) throw new Exception(message); }
        static void Near(float actual, float expected, string message) => Require(Mathf.Abs(actual - expected) < .002f, message + ": " + actual + " expected " + expected);
        static void Pass(string message) { passed.Add(message); Debug.Log("TECH_PASS: " + message); }
        static void ModelChecks()
        {
            var definition = ScriptableObject.CreateInstance<TechTreeDefinition>(); definition.SetTestDefaults();
            string key = "MegaTanks.TechAudit." + Guid.NewGuid().ToString("N"), walletKey = key + ".Wallet";
            int level = 1; bool home = true;
            try
            {
                var wallet = new PlayerWallet(walletKey);
                var tech = new PlayerTech(definition, wallet, () => level, key, () => home);
                Require(definition.nodes.Count == 100 && definition.nodes.All(n => n.Cost == 250 * (n.requiredLevel - 1)), "All default prices use 250 x (level - 1).");
                int regular = 0;
                foreach (var node in definition.nodes)
                {
                    if (node.requiredLevel % 10 == 0) Require(node.milestone && node.stat != TechStat.HitPoints && node.stat != TechStat.Damage && node.amount == 1, "Special-only milestones.");
                    else Require(!node.milestone && node.stat == (regular++ % 2 == 0 ? TechStat.HitPoints : TechStat.Damage) && node.amount == (node.stat == TechStat.HitPoints ? 10 : 1), "Alternation continues across milestones.");
                }
                Require(!tech.TryUnlock(-1) && !tech.TryUnlock(100), "Invalid nodes cannot purchase.");
                Require(tech.TryUnlock(0) && wallet.Parts == 0 && tech.Total(TechStat.HitPoints) == 10, "The first research is free.");
                level = 2;
                wallet.TryAdd(CurrencyType.Parts, 249); Require(!tech.TryUnlock(1) && wallet.Parts == 249, "One part short is rejected.");
                wallet.TryAdd(CurrencyType.Parts, 1);
                Require(tech.TryUnlock(1) && wallet.Parts == 0 && tech.Total(TechStat.Damage) == 1, "Exact-price purchase grants one reward.");
                wallet.TryAdd(CurrencyType.Parts, 2000000);
                Require(!tech.TryUnlock(0) && !tech.TryUnlock(1) && !tech.TryUnlock(2), "Duplicate, level and prerequisite checks.");
                home = false; level = 100; Require(!tech.TryUnlock(2), "Combat purchase blocked."); home = true;
                for (int i = 2; i < 100; i++) Require(tech.TryUnlock(i), "Sequential purchase " + i);
                Require(wallet.Parts == 762750, "Only parts are charged, once per node.");
                Near(tech.Total(TechStat.HitPoints), 450, "HP totals"); Near(tech.Total(TechStat.Damage), 45, "Damage totals");
                Near(tech.Total(TechStat.Armor), 4, "Armor rotation"); Near(tech.Total(TechStat.Accuracy), 3, "Accuracy rotation"); Near(tech.Total(TechStat.Evasion), 3, "Evasion rotation");
                var stats = new WeaponCombatStats { damageBonus = 20, accuracy = 90 }; tech.ApplyWeapon(stats);
                Near(stats.damageBonus, 65, "Damage adds percentage points"); Near(stats.accuracy, 93, "Accuracy adds percentage points");
                var loaded = new PlayerTech(definition, new PlayerWallet(walletKey), () => level, key);
                Require(loaded.UnlockedCount == 100 && !loaded.TryUnlock(99), "Reload cannot repurchase.");
                Near(loaded.Total(TechStat.Damage), 45, "Bonuses survive reload");
                var temporary = definition.nodes[0]; definition.nodes[0] = definition.nodes[1]; definition.nodes[1] = temporary;
                var reordered = new PlayerTech(definition, wallet, () => level, key); Require(reordered.UnlockedCount == 100, "Permanent IDs survive complete-path reordering.");
                definition.nodes[1] = definition.nodes[0]; definition.nodes[0] = temporary;
                PlayerPrefs.SetString(key, "{\"version\":1,\"unlocked\":[\"tech-002\",\"unknown\",\"tech-002\"]}");
                Require(new PlayerTech(definition, wallet, () => level, key).UnlockedCount == 0, "Disconnected and unknown save IDs grant nothing.");
                PlayerPrefs.SetString(key, "malformed json"); Require(new PlayerTech(definition, wallet, () => level, key).UnlockedCount == 0, "Malformed save recovery.");
                definition.nodes[0].amount = 23; definition.nodes[0].requiredLevel = 3; definition.nodes[0].partsCost = 777;
                PlayerPrefs.DeleteKey(key); var custom = new PlayerTech(definition, wallet, () => 3, key);
                int balance = wallet.Parts; Require(custom.TryUnlock(0) && wallet.Parts == balance - 777 && custom.Total(TechStat.HitPoints) == 23, "Per-node rewards, level and price are configurable.");
                Require(new TechNode { requiredLevel = int.MaxValue }.Cost == -1, "Price overflow cannot wrap.");
                // Branching must change choices, never the existing economy or earned bonuses.
                definition.SetTestDefaults(); wallet.TryAdd(CurrencyType.Parts, 1000000);
                PlayerPrefs.DeleteKey(key);
                var branches = new PlayerTech(definition, wallet, () => 100, key);
                Require(branches.CanUnlock(0) && branches.CanUnlock(1), "Both starting branches are independently available.");
                Require(!branches.CanUnlock(2) && !branches.CanUnlock(3), "Later branch tiers require their own earlier tiers.");
                foreach (int index in Enumerable.Range(0, 100).Where(i => definition.nodes[i].stat == TechStat.Damage))
                    Require(branches.TryUnlock(index), "Firepower can progress without buying HP: " + index);
                Near(branches.Total(TechStat.Damage), 45, "Independent Firepower total");
                Near(branches.Total(TechStat.HitPoints), 0, "Firepower never grants unpurchased HP");
                Require(branches.CanUnlock(19) && !branches.CanUnlock(9), "Accuracy attaches to Firepower; armor requires Survivability.");
                Require(branches.TryUnlock(29), "Evasion accepts Firepower route alone.");
                var sparse = new PlayerTech(definition, wallet, () => 100, key);
                Require(sparse.UnlockedCount == 46 && sparse.IsUnlocked(29) && !sparse.IsUnlocked(0), "Sparse branch purchases survive reload without filling other branches.");
                PlayerPrefs.DeleteKey(key);
                branches = new PlayerTech(definition, wallet, () => 100, key);
                foreach (int index in Enumerable.Range(0, 30).Where(i => definition.nodes[i].stat == TechStat.HitPoints))
                    Require(branches.TryUnlock(index), "Independent Survivability tier: " + index);
                Require(branches.CanUnlock(9) && !branches.CanUnlock(19) && branches.TryUnlock(29), "Armor and alternate Evasion route use Survivability alone.");
                PlayerPrefs.SetString(key, "{\"version\":2,\"unlocked\":[\"tech-004\",\"unknown\",\"tech-004\"]}");
                Require(new PlayerTech(definition, wallet, () => 100, key).UnlockedCount == 0, "Disconnected branch saves cannot bypass predecessors.");
                for (int count = 0; count <= 100; count++)
                {
                    PlayerPrefs.SetString(key, "{\"version\":1,\"unlocked\":[" + string.Join(",", definition.nodes.Take(count).Select(n => "\"" + n.id + "\"")) + "]}");
                    var migrated = new PlayerTech(definition, wallet, () => 100, key);
                    Require(migrated.UnlockedCount == count, "Legacy prefix preserved: " + count);
                    foreach (TechStat stat in Enum.GetValues(typeof(TechStat)))
                        Near(migrated.Total(stat), definition.nodes.Take(count).Where(n => n.stat == stat).Sum(n => n.amount), "Legacy bonus preserved");
                }
                var actual = AssetDatabase.LoadAssetAtPath<TechTreeDefinition>(TechTreeSetup.DefinitionPath);
                Require(actual.nodes.Count == definition.nodes.Count && actual.nodes.Select((n, i) => n.id == definition.nodes[i].id && n.amount == definition.nodes[i].amount && n.stat == definition.nodes[i].stat && n.Cost == definition.nodes[i].Cost && n.requiredLevel == definition.nodes[i].requiredLevel).All(v => v), "All original asset IDs, values, prices and level gates preserved.");
                Pass("Independent branches, both Evasion routes, specialist prerequisites, sparse saves, disconnected save rejection and all 101 legacy progress states.");
                definition.nodes[1].id = definition.nodes[0].id;
                bool rejected = false; try { definition.Validate(); } catch (InvalidOperationException) { rejected = true; }
                Require(rejected, "Duplicate IDs rejected.");
                Pass("100-node defaults, alternation, special-only milestones, costs, exact balance, all gates, additive totals, save/reload, malformed saves and configurable nodes.");
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.DeleteKey(walletKey); PlayerPrefs.Save(); Object.DestroyImmediate(definition); }
        }
        [MenuItem("MegaTanks/Validate Tech Tree")]
        public static void Run()
        {
            done = errors = false; phase = 0; passed.Clear();
            Directory.CreateDirectory(Output); File.WriteAllText(Output + "/Result.txt", "RUNNING");
            File.WriteAllText(Output + "/Errors.txt", "");
            oldOptions = EditorSettings.enterPlayModeOptionsEnabled; options = EditorSettings.enterPlayModeOptions;
            try
            {
                TechTreeSetup.Install(); ModelChecks();
                saves = new StageRewardSaveScope(PlayerTech.DefaultSaveKey, BattleGame.PendingMachineGunRevealKey);
                foreach (var key in new[] { PlayerTech.DefaultSaveKey, PlayerWallet.DefaultSaveKey, PlayerProgression.DefaultSaveKey, PlayerCrew.DefaultSaveKey, BattleGame.PendingMachineGunRevealKey }) PlayerPrefs.DeleteKey(key);
                // Sum account-level costs for levels 1 through 29 to reach level 30.
                long experience = 100L * 29 + 25L * 29 * 28 / 2;
                Require(new PlayerAccountProgress(experience).Level == 30, "Account fixture reaches exactly level 30.");
                PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey, "{\"version\":2,\"totalAccountExperience\":" + experience + ",\"clearedStages\":[1,2,3,4,5,6]}");
                PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey,"{\"step\":4}");
                PlayerPrefs.SetString(CanvasGameUI.HomeFeatureSaveKey,"{\"techUnlocked\":true,\"suppliesUnlocked\":true,\"tech\":4,\"supply\":7}");
                PlayerPrefs.Save();
                EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
                EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
                Application.logMessageReceived += Log; EditorApplication.playModeStateChanged += Entered;
                deadline = EditorApplication.timeSinceStartup + 120; EditorApplication.update += Tick;
                EditorApplication.isPlaying = true;
            }
            catch (Exception error) { Debug.LogException(error); Finish(false); }
        }
        static void Log(string message, string trace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception) return;
            errors = true; File.AppendAllText(Output + "/Errors.txt", message + "\n" + trace + "\n");
        }
        static void Entered(PlayModeStateChange state)
        { if (state == PlayModeStateChange.EnteredPlayMode) { EditorApplication.playModeStateChanged -= Entered; next = EditorApplication.timeSinceStartup + 1; } }
        static void Click(Button button)
        {
            Require(button.interactable, "Button must be enabled: " + button.name); Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)), button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0 && hits[0].gameObject == button.gameObject, "Pointer blocked: " + button.name + " by " + hits.FirstOrDefault().gameObject?.name);
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }
        static void Tick()
        {
            if (EditorApplication.timeSinceStartup > deadline) { Debug.LogError("Tech audit timed out."); Finish(false); return; }
            if (!EditorApplication.isPlaying || BattleGame.Instance?.UI == null || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .6;
            try
            {
                var game = BattleGame.Instance; var layout = game.UI.GetComponent<UICanvasLayout>();
                var screen = layout.View(UIScreen.Tech).GetComponent<TechTreeScreen>();
                switch (phase++)
                {
                    case 0:
                        baseHP = game.BaseTankStats.maxHull; baseArmor = game.BaseTankStats.armor; baseEvasion = game.BaseTankStats.evasion;
                        previews = game.Frontend.inventory.OfType<WeaponDefinition>().ToDictionary(w => w, game.PreviewWeaponStats);
                        Click(layout.View(UIScreen.Home).Get<Button>("Tech"));
                        Require(game.UI.Popup == "Tech" && screen.NodeViews.Count == 100 && screen.purchase.interactable, "Home opens complete tech path; the free first research is available.");
                        Require(screen.scroll.horizontal && !screen.scroll.vertical && screen.statIcons.Length == 5 && screen.statIcons.All(s => s != null && AssetDatabase.GetAssetPath(s).Contains("/UI/TechTree/")), "Horizontal branch layout uses all five dedicated illustrated tech icons.");
                        Require(screen.selectedIcon.sprite == screen.statIcons[0] && screen.NodeViews[1].icon.material == screen.NodeViews[1].lockedMaterial && !screen.NodeViews[1].padlock.gameObject.activeSelf, "Insufficient funds do not display an account-level padlock.");
                        for(int i=0;i<screen.NodeViews.Count;i++)
                        {
                            var node=screen.NodeViews[i];
                            Require(node.padlock.gameObject.activeSelf==(game.Tech.Nodes[i].requiredLevel>game.Tech.AccountLevel),"Only unmet account levels show a padlock: "+i);
                            Require(node.GetComponentsInChildren<Text>(true).Length==0,"Technology tiles have no redundant text labels: "+i);
                            var size=node.icon.rectTransform.sizeDelta;
                            bool specialist=game.Tech.Nodes[i].stat!=TechStat.HitPoints&&game.Tech.Nodes[i].stat!=TechStat.Damage;
                            Require(size.x==(specialist?190:140),"Specialists are larger than regular nodes: "+i);
                            Require(-screen.Position(i).y-size.y*.5f>=0&&-screen.Position(i).y+size.y*.5f<=screen.content.rect.height,"Node art stays inside the vertical viewport: "+i);
                            for(int j=0;j<i;j++)
                            {
                                var delta=screen.Position(i)-screen.Position(j);
                                float extent=(size.x+screen.NodeViews[j].icon.rectTransform.rect.width)*.5f;
                                Require(Mathf.Abs(delta.x)>=extent||Mathf.Abs(delta.y)>=extent,"Node artwork does not overlap: "+i+" / "+j);
                            }
                        }
                        screen.scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -6) });
                        Require(screen.scroll.horizontalNormalizedPosition > 0, "Mouse wheel traverses the horizontal tree.");
                        screen.scroll.horizontalNormalizedPosition = 0;
                        break;
                    case 1:
                        Capture(game, "Tech-Locked");
                        Click(screen.NodeViews[0].button); Click(screen.purchase);
                        Require(game.Tech.UnlockedCount == 1 && game.Wallet.Parts == 0, "Real node and purchase clicks spend parts once.");
                        Require(screen.NodeViews[0].check.gameObject.activeSelf && !screen.NodeViews[0].padlock.gameObject.activeSelf, "Purchased nodes show the green check instead of a padlock.");
                        Near(game.BaseTankStats.maxHull, baseHP + 10, "Home HP refreshes immediately");
                        Require(!screen.purchase.interactable, "Purchased node cannot be bought twice.");
                        break;
                    case 2:
                        game.Wallet.TryAdd(CurrencyType.Parts, 108750);
                        Click(screen.NodeViews[1].button);Click(screen.purchase);
                        Require(game.Tech.IsUnlocked(1) && !game.Tech.IsUnlocked(2), "Real Firepower clicks leave the next Survivability tier unpurchased.");
                        for (int i = 2; i < 30; i++) Require(game.Tech.TryUnlock(i), "Integration unlock " + i);
                        Require(game.Wallet.Parts == 0 && game.Tech.AccountLevel == 30, "Thirty nodes charge 108,750 parts at account level 30.");
                        game.Wallet.TryAdd(CurrencyType.Parts, 10000);
                        Require(!game.Tech.TryUnlock(30), "Actual account level gates node 31.");
                        Near(game.BaseTankStats.maxHull, baseHP + 140, "HP integration"); Near(game.BaseTankStats.armor, baseArmor + 1, "Armor integration"); Near(game.BaseTankStats.evasion, baseEvasion + 1, "Evasion integration");
                        foreach (var pair in previews)
                        {
                            var current = game.PreviewWeaponStats(pair.Key);
                            Near(current.damageBonus, pair.Value.damageBonus + 13, "Every weapon preview gains damage: " + pair.Key.name);
                            Near(current.accuracy, pair.Value.accuracy + 1, "Every weapon preview gains accuracy: " + pair.Key.name);
                        }
                        screen.Open(); screen.Select(29); screen.RevealSelected(); break;
                    case 3:
                        Capture(game, "Tech-Milestones");screen.Select(9);screen.RevealSelected();break;
                    case 4:
                        Click(screen.NodeViews[9].button);Capture(game,"Tech-Armor");screen.Select(19);screen.RevealSelected();break;
                    case 5:
                        Click(screen.NodeViews[19].button);Capture(game,"Tech-Accuracy");screen.Select(30);
                        Require(!screen.purchase.interactable && screen.requirements.text.Contains("LEVEL 31"), "Locked selection explains the level requirement.");
                        Click(layout.View(UIScreen.Tech).Get<Button>("Close Popup"));
                        Require(game.UI.Popup == "", "Tech close returns Home.");
                        game.UI.OpenEquipment(); break;
                    case 6:
                        Capture(game, "Tech-Garage"); game.UI.ClosePopup();
                        var stage = Object.Instantiate(game.Stage.Definition); stage.playerOnboarding = false; stage.completeAfterRescuing = null;
                        game.SelectStage(stage); game.StartBattle();
                        Near(game.MaxHull, baseHP + 140, "Battle starts with permanent HP");
                        Near(game.MainGun.Stats.damageBonus, game.PreviewWeaponStats(game.MainGun.Definition).damageBonus, "Cannon live/preview damage parity");
                        Near(game.MachineGun.Stats.damageBonus, game.PreviewWeaponStats(game.MachineGun.Definition).damageBonus, "MG live/preview damage parity");
                        Near(game.Mortar.Stats.damageBonus, game.PreviewWeaponStats(game.Mortar.IsMissile ? (WeaponDefinition)game.Mortar.MissileDefinition : game.Mortar.Definition).damageBonus, "Special live/preview damage parity");
                        Require(!game.Tech.TryUnlock(30), "Purchase blocked during battle.");
                        game.ReturnHome(); game.StartBattle();
                        Near(game.MaxHull, baseHP + 140, "Restart never compounds HP");
                        Near(game.MainGun.Stats.damageBonus, game.PreviewWeaponStats(game.MainGun.Definition).damageBonus, "Restart never compounds damage");
                        game.ReturnHome();
                        foreach (var gun in game.Frontend.inventory.OfType<GunDefinition>())
                        {
                            var holder = new GameObject("Tech audit " + gun.name); var turret = holder.AddComponent<AutoTurret>();
                            turret.Configure(gun, game.Progression, tech: game.Tech);
                            var expected = gun.stats.Copy(); WeaponSkills.Apply(gun, expected, game.Progression.Get(gun).Stars);
                            Near(turret.Stats.damageBonus, expected.damageBonus + 13, "All gun and missile variants get tech once: " + gun.name);
                            Near(turret.Stats.accuracy, expected.accuracy + 1, "All gun and missile variants get accuracy: " + gun.name);
                            turret.ResetWeapon(); Near(turret.Stats.damageBonus, expected.damageBonus + 13, "Reset preserves tech: " + gun.name); Object.Destroy(holder);
                        }
                        Require(!errors, "No runtime errors.");
                        Pass("Real Home/node/purchase/close raycasts; locked reasons; all weapon previews and gun/missile configurations; HP/armor/evasion in battle; restart without compounding; screenshots captured. Player saves restored.");
                        Finish(true); break;
                }
            }
            catch (Exception error) { Debug.LogException(error); Finish(false); }
        }
        static void Capture(BattleGame game, string name)
        {
            var canvas = game.UI.GetComponent<Canvas>(); var camera = game.TankCamera; var target = RenderTexture.GetTemporary(1920, 1080, 24);
            var previous = camera.targetTexture; var active = RenderTexture.active; var mode = canvas.renderMode; var world = canvas.worldCamera; float plane = canvas.planeDistance;
            var safe = game.UI.GetComponent<UICanvasLayout>().safeArea; var scale = safe.localScale; var position = safe.anchoredPosition;
            try
            {
                camera.targetTexture = target; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
                safe.localScale = Vector3.one; safe.anchoredPosition = Vector2.zero; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                File.WriteAllBytes(Output + "/" + name + ".png", image.EncodeToPNG()); Object.DestroyImmediate(image);
            }
            finally { camera.targetTexture = previous; RenderTexture.active = active; canvas.renderMode = mode; canvas.worldCamera = world; canvas.planeDistance = plane; safe.localScale = scale; safe.anchoredPosition = position; RenderTexture.ReleaseTemporary(target); }
        }
        static void Finish(bool success)
        {
            if (done) return; done = true;
            EditorApplication.update -= Tick; Application.logMessageReceived -= Log; EditorApplication.playModeStateChanged -= Entered;
            saves?.Dispose(); Time.timeScale = 1;
            EditorSettings.enterPlayModeOptionsEnabled = oldOptions; EditorSettings.enterPlayModeOptions = options;
            File.WriteAllText(Output + "/Result.txt", (success ? "PASS\n" : "FAIL\n") + string.Join("\n", passed));
            if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1); else EditorApplication.isPlaying = false;
        }
    }
}
