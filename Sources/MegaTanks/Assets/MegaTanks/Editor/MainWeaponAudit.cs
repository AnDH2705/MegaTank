using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class MainWeaponAudit
    {
        static StageRewardSaveScope saves;
        static bool previousEnabled, errors;
        static EnterPlayModeOptions previousOptions;
        static UnityEngine.Random.State random;
        static GunDefinition twin, tesla;
        static string twinBefore, teslaBefore;
        static readonly List<string> results = new List<string>();
        const string Output = "Checks/MainWeapons/";
        static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
        static void Near(float value, float expected, string message) => Require(Mathf.Abs(value - expected) < .02f, message + ": " + value + " expected " + expected);
        static void Set(object owner, string field, object value) => owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
        static void ForceFire(AutoTurret gun) { Set(gun, "cooldown", 0f); gun.TickWeapon(); }
        [MenuItem("MegaTanks/Validate Epic And Legendary Main Weapons")]
        public static void Run()
        {
            results.Clear(); errors = false; random = UnityEngine.Random.state;
            saves = new StageRewardSaveScope(PlayerUnlocks.SaveKey, "MegaTanks.Equipment.Cannon", BattleGame.SelectedTankSaveKey, LocalGachaService.SaveKey, LocalGachaTransaction.JournalKey);
            previousEnabled = EditorSettings.enterPlayModeOptionsEnabled; previousOptions = EditorSettings.enterPlayModeOptions;
            try
            {
                twin = AssetDatabase.LoadAssetAtPath<GunDefinition>(MainWeaponSetup.TwinPath);
                tesla = AssetDatabase.LoadAssetAtPath<GunDefinition>(MainWeaponSetup.TeslaPath);
                Require(twin != null && tesla != null, "Both definitions must exist");
                twinBefore = JsonUtility.ToJson(twin); teslaBefore = JsonUtility.ToJson(tesla);
                MainWeaponSetup.Install();
                Require(twinBefore == JsonUtility.ToJson(twin) && teslaBefore == JsonUtility.ToJson(tesla), "Setup must preserve authored tuning");
                Require(twin.rarity == UnitRarity.Epic && tesla.rarity == UnitRarity.Legendary && twin.Type == EquipmentType.Cannon && tesla.Type == EquipmentType.Cannon, "Correct rarities and main slot");
                Require(twin.id != tesla.id && twin.icon != null && tesla.icon != null && twin.artworkPrefab != null && tesla.artworkPrefab != null, "Independent identities and visuals");
                foreach (var weapon in new[] { twin, tesla })
                {
                    var stats = weapon.stats.Copy(); WeaponSkills.Apply(weapon, stats, 15);
                    Require(Enumerable.Range(0, 3).All(i => !WeaponSkills.Description(weapon.skillFamily, i).Contains("No weapon")), "Rank skill descriptions");
                    if (weapon == twin) Require(stats.salvoSize == weapon.stats.salvoSize + 2, "Twin rank-15 burst");
                    else Require(stats.chainTargets == weapon.stats.chainTargets + 1 && stats.overloadHits == weapon.stats.overloadHits - 1, "Tesla rank upgrades");
                }
                results.Add("PASS: rarities, distinct IDs/art/icons, rank upgrades and idempotent setup.");
                PlayerPrefs.SetString(PlayerProgression.DefaultSaveKey, "{}");
                PlayerPrefs.SetString(PlayerCrew.DefaultSaveKey, "{}");
                PlayerPrefs.DeleteKey(PlayerCrew.DefaultSaveKey);
                PlayerPrefs.SetString(PlayerUnlocks.SaveKey, "{}");
                PlayerPrefs.SetString(BattleGame.SelectedTankSaveKey, "tank.medium");
                PlayerPrefs.DeleteKey("MegaTanks.Equipment.Cannon");
                EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
                EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
                Application.logMessageReceived += Log; EditorApplication.playModeStateChanged += Entered; EditorApplication.isPlaying = true;
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Log(string message, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception) errors = true; }
        static void Entered(PlayModeStateChange state)
        { if (state == PlayModeStateChange.EnteredPlayMode) { EditorApplication.playModeStateChanged -= Entered; EditorApplication.delayCall += Live; } }
        static void Clear(BattleGame game)
        {
            game.ClearEncounterTransient();
            foreach (var enemy in Object.FindObjectsOfType<EnemyEntity>()) { enemy.gameObject.SetActive(false); Object.Destroy(enemy.gameObject); }
            ((List<EnemyEntity>)typeof(BattleGame).GetField("enemies", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game)).Clear();
        }
        static EnemyEntity Dummy(BattleGame game, Vector2 position, EnemyKind kind = EnemyKind.Ground)
        {
            var enemy = game.SpawnEnemy(kind, position); enemy.transform.position = position; enemy.enabled = false;
            if (enemy.Weapon != null) enemy.Weapon.enabled = false;
            enemy.Data.armor = enemy.Data.evasion = enemy.Data.criticalChanceReduction = enemy.Data.criticalDamageReduction = 0;
            typeof(EnemyEntity).GetProperty("Health").SetValue(enemy, 10000f);
            var collider = enemy.GetComponent<BoxCollider2D>(); collider.offset = Vector2.zero; collider.size = Vector2.one * .4f;
            return enemy;
        }
        static AutoTurret Probe(BattleGame game, GunDefinition definition)
        {
            var gun = new GameObject("Main weapon audit probe").AddComponent<AutoTurret>(); gun.enabled = false;
            gun.transform.position = game.MainGun.transform.position;
            gun.BindArtwork(game.Artwork.MainGun); gun.Configure(definition);
            gun.Stats.accuracy = 100; gun.Stats.criticalChance = 0; gun.Stats.gravity = 0;
            return gun;
        }
        static void Equip(BattleGame game, GunDefinition weapon)
        {
            Require(game.Unlocks.TryUnlock(weapon), "Playtest acquisition");
            game.UI.OpenEquipment();
            var native = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
            if (native != null)
            {
                native.SelectPart(1);
                int index = Array.IndexOf(game.Frontend.inventory.Where(e => e != null && e.Type == EquipmentType.Cannon && game.Unlocks.IsUnlocked(e)).ToArray(), weapon);
                native.SelectCandidate(index); Require(native.EquipButton.interactable, "Garage equip enabled"); native.Equip();
            }
            else { Require(game.Equipment.Equip(weapon, EquipmentType.Cannon), "Equip main slot"); game.UI.RefreshEquipmentArtwork(); }
            Require(game.Equipment.Cannon == weapon && game.MainGun.Definition == weapon, "Garage must configure the actual main turret");
            var expected = game.Artwork.GetMainGunVisual(weapon);
            bool heavy = game.TankProfile.id == "tank.heavy";
            Require((expected != weapon.artworkPrefab) == heavy, "Heavy tank uses its own weapon assembly");
            Require(game.MainGun.Artwork == game.Artwork.MainGun && game.Artwork.MainGun.name == expected.name + "(Clone)", "Selected mount must be bound");
            if (heavy)
            {
                var frame = (SpriteRenderer)new SerializedObject(game.Artwork).FindProperty("bakedMainGunMantletFrame").objectReferenceValue;
                Require(frame != null && !frame.enabled, "Integrated heavy mount hides the baked stock mantlet");
            }
            var defaults = AssetDatabase.LoadAssetAtPath<WeaponLoadout>("Assets/MegaTanks/Data/Weapons/StartingLoadout.asset");
            Require(new PlayerEquipment(defaults, game.Frontend).Cannon == weapon, "Stable-ID saved selection");
            Require(game.Progression.Supports(weapon), "Progression registered");
            var image = game.UI.CaptureEquipmentTank(game.TankProfile);
            Directory.CreateDirectory(Output); File.WriteAllBytes(Output + weapon.name + "-" + game.TankProfile.id + ".png", image.EncodeToPNG()); Object.Destroy(image);
            game.UI.ClosePopup();
            if (weapon == twin) TwinAutocannonArtSetup.CaptureEquippedTank(game.Artwork,Output + "TwinRoot-" + game.TankProfile.id);
        }
        static void Live()
        {
            try
            {
                var game = BattleGame.Instance; Require(game != null, "Game boots");
                foreach (var tank in game.Frontend.tanks)
                {
                    game.Unlocks.TryUnlock(tank); Require(game.SelectTank(tank) || game.TankProfile == tank, "Tank selection");
                    Equip(game, twin); Equip(game, tesla);
                    var cannon = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/Cannon.asset");
                    Require(game.Equipment.Equip(cannon, EquipmentType.Cannon), "Original cannon re-equips"); game.RefreshEquipmentArtwork();
                    Require(game.MainGun.Definition == cannon && new SerializedObject(game.Artwork).FindProperty("mainGun").objectReferenceValue == game.Artwork.MainGun, "Original cannon visuals restore");
                    var frame = (SpriteRenderer)new SerializedObject(game.Artwork).FindProperty("bakedMainGunMantletFrame").objectReferenceValue;
                    Require(frame == null || frame.enabled, "Heavy tank restores the original hull frame with the stock cannon");
                }
                Equip(game, twin);
                var stage = Object.Instantiate(game.Stage.Definition); stage.playerOnboarding = false; game.SelectStage(stage);
                game.StartBattle(); game.SetStance(TankStance.Defensive); game.enabled = false; game.Stage.enabled = false; StageProgressionAudit.DisableWeapons(game);
                Require(game.Running, "Combat starts"); Clear(game);
                Vector2 origin = game.Artwork.MainGun.Muzzle.position;
                var primary = Dummy(game, origin + Vector2.right * 4);
                // Use the actual player weapon: burst timing, alternating sockets and ammo.
                var gun = game.MainGun; gun.Stats.accuracy = 100; gun.Stats.gravity = 0;
                gun.TickWeapon(); Require(gun.ShotsFired == 1 && gun.Ammo == twin.stats.reserveCapacity - 1, "Actual main gun fires");
                var firstSocket = gun.Artwork.Muzzle;
                gun.TickWeapon(); Require(gun.ShotsFired == 1, "Burst delay prevents immediate second shot");
                ForceFire(gun); Require(gun.Artwork.Muzzle != firstSocket, "Second shell uses other barrel");
                ForceFire(gun); Require(gun.Artwork.Muzzle == firstSocket, "Third shell alternates back");
                ForceFire(gun); Require(gun.BattleSalvosFired == 1 && gun.Ammo == twin.stats.reserveCapacity - 4, "One four-shot paid burst");
                Near((float)typeof(AutoTurret).GetField("cooldown", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gun), gun.ReloadTime, "Reload starts after final shell");
                var round = Object.FindObjectsOfType<Projectile2D>().Last(); round.enabled = false;
                Physics2D.SyncTransforms();
                typeof(Projectile2D).GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(round, new object[] { .5f });
                Require(primary.Health < 10000, "Twin shell actually deals collision damage");
                int ammo = gun.Ammo, shots = gun.ShotsFired; game.SetPaused(true); ForceFire(gun);
                Require(gun.Ammo == ammo && gun.ShotsFired == shots, "Pause blocks firing"); game.SetPaused(false);
                results.Add("PASS: both tank mounts, native Garage equip, cannon restoration, progression/save reload; actual twin alternating burst, collision damage, shot delay, reload and pause.");
                Clear(game);
                // Independent turret isolates chain math from crew/accessory buffs.
                gun = Probe(game, tesla); origin = gun.Artwork.Muzzle.position;
                primary = Dummy(game, origin + Vector2.right * 3);
                var second = Dummy(game, origin + Vector2.right * 5);
                var third = Dummy(game, origin + Vector2.right * 7, EnemyKind.Flyer);
                var fourth = Dummy(game, origin + Vector2.right * 9);
                var fifth = Dummy(game, origin + Vector2.right * 11);
                ForceFire(gun);
                Near(primary.Health, 10000 - 36, "Tesla primary"); Near(second.Health, 10000 - 36 * .65f, "First chain");
                Near(third.Health, 10000 - 36 * .65f * .65f, "Second chain including flyer");
                Near(fourth.Health, 10000 - 36 * Mathf.Pow(.65f, 3), "Third chain"); Near(fifth.Health, 10000, "Target count cap");
                Require(gun.LastChainHits == 4 && gun.Ammo == 59 && Object.FindObjectsOfType<Projectile2D>().Length == 0, "One discharge costs one ammo, no ballistic shell");
                Clear(game); Object.Destroy(gun.gameObject);
                gun = Probe(game, tesla); origin = gun.Artwork.Muzzle.position; primary = Dummy(game, origin + Vector2.right * 4);
                for (int i = 0; i < 4; i++) ForceFire(gun);
                Near(primary.Health, 10000 - 36 * 5.5f, "Four primary strikes plus one 150% overload"); Require(gun.TeslaOverloads == 1 && gun.TeslaCharge == 0, "Overload resets charge");
                ForceFire(gun); Require(gun.TeslaCharge == 1, "New charge cycle");
                primary.gameObject.SetActive(false); var replacement = Dummy(game, origin + Vector2.right * 3); ForceFire(gun); Require(gun.TeslaCharge == 1, "Switching target resets charge");
                gun.Stats.accuracy = 0; ForceFire(gun); Require(gun.TeslaCharge == 0, "Miss resets charge"); gun.Stats.accuracy = 100;
                gun.ConfigureAmmunition(1); ForceFire(gun); float health = replacement.Health; ForceFire(gun); Near(replacement.Health, health, "Empty Tesla cannot damage");
                gun.Resupply(1); ForceFire(gun); Require(replacement.Health < health, "Resupply resumes Tesla");
                gun.ResetBattleSkills(); Require(gun.TeslaCharge == 0 && gun.TeslaOverloads == 0, "Battle reset clears overload");
                Clear(game); Require(!Object.FindObjectsOfType<TeslaArc>().Any(a => a.gameObject.activeSelf), "Cleanup cancels lightning visuals"); Object.Destroy(gun.gameObject);
                results.Add("PASS: Tesla primary/chaining damage, falloff, unique targets, airborne bounce, count cap, overload, target switch, miss, empty ammo, resupply and battle cleanup.");
                game.ReturnHome(); Equip(game, tesla); game.StartBattle(); game.SetStance(TankStance.Defensive);
                game.enabled = false; game.Stage.enabled = false; StageProgressionAudit.DisableWeapons(game); Clear(game);
                gun = game.MainGun; origin = gun.Artwork.Muzzle.position;
                primary = Dummy(game, origin + Vector2.right * 4); second = Dummy(game, origin + Vector2.right * 6);
                ForceFire(gun);
                Require(gun.LastChainHits == 2 && primary.Health < 10000 && second.Health < 10000 && gun.Ammo == tesla.stats.reserveCapacity - 1, "Actual Tesla main mount fires with shared crew/ammo integration");
                ammo = gun.Ammo; int charge = gun.TeslaCharge; health = primary.Health;
                game.SetPaused(true); ForceFire(gun); Near(primary.Health, health, "Paused Tesla deals no damage");
                Require(gun.Ammo == ammo && gun.TeslaCharge == charge, "Paused Tesla preserves ammo and charge"); game.SetPaused(false);
                second.transform.position = origin + Vector2.right * 8; health = second.Health; ForceFire(gun); Near(second.Health, health, "Tesla cannot jump across a gap larger than its chain range");
                results.Add("PASS: actual Tesla main-slot firing, crew integration, pause preserves charge, and chain distance limit.");
                Require(game.Gacha.Banner("equipment").units.Any(u => u.id == "weapon:" + twin.id && u.rarity == UnitRarity.Epic) && game.Gacha.Banner("equipment").units.Any(u => u.id == "weapon:" + tesla.id && u.rarity == UnitRarity.Legendary), "Both weapons in their rarity pools");
                results.Add("PASS: new equipment pools contain Epic Twin Autocannon and Legendary Tesla Cannon.");
                BalanceReport();
                Require(twinBefore == JsonUtility.ToJson(twin) && teslaBefore == JsonUtility.ToJson(tesla), "Source tuning stays immutable during combat");
                Require(!errors, "No Unity runtime errors"); Finish(0);
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void BalanceReport()
        {
            string text = "# Main weapon starting balance\n\nLevel 1, zero stars, 100% Reload Speed; stationary targets, no crew/accessory/tech bonuses. Nominal sustained damage before accuracy, armor, travel and overkill.\n\n| Weapon | Damage | Cycle | Single-target DPS | Reserve |\n|---|---|---|---|---|\n";
            foreach (string path in new[] { "Assets/MegaTanks/Data/Weapons/Cannon.asset", MainWeaponSetup.TwinPath, MainWeaponSetup.TeslaPath })
            {
                var item = AssetDatabase.LoadAssetAtPath<GunDefinition>(path); var s = item.stats;
                float cycle = (s.salvoSize - 1) * s.shotDelay + s.EffectiveReloadTime;
                float damage = s.damage * s.salvoSize;
                if (s.fireMode == GunFireMode.Tesla) damage += s.damage * s.overloadDamageMultiplier / s.overloadHits;
                text += "| " + item.displayName + " | " + s.damage + " x " + s.salvoSize + " | " + cycle.ToString("0.##") + "s | " + (damage / cycle).ToString("0.##") + " | " + s.reserveCapacity + " |\n";
            }
            text += "\nTesla at 4 clustered targets: 42.25 nominal aggregate DPS before overload; jumps retain 65%, 42.25%, and 27.46% of primary damage. Overload adds 150% primary damage every fourth consecutive successful primary hit.\n\nPlaytest next: equal-level comparisons against a lone armored boss, spaced vehicles, and mixed ground/air clusters. Watch ammo use, overkill, target switching and whether the burst/chain effects remain readable. These are starting values, not a balance verdict.\n";
            Directory.CreateDirectory(Output); File.WriteAllText(Output + "Balance.md", text);
        }
        static void Finish(int code)
        {
            EditorApplication.playModeStateChanged -= Entered; Application.logMessageReceived -= Log;
            saves?.Dispose(); UnityEngine.Random.state = random;
            EditorSettings.enterPlayModeOptionsEnabled = previousEnabled; EditorSettings.enterPlayModeOptions = previousOptions;
            Directory.CreateDirectory(Output); File.WriteAllText(Output + "Result.txt", (code == 0 ? "PASS" : "FAIL") + "\n" + string.Join("\n", results));
            Debug.Log("MAIN_WEAPONS_AUDIT_" + (code == 0 ? "PASS" : "FAIL") + ": " + string.Join(" | ", results));
            if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.isPlaying = false;
        }
    }
}
