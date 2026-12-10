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
    public static class AAWeaponAudit
    {
        const string Output = "Checks/AAWeapons/";
        static StageRewardSaveScope saves;
        static bool oldEnabled, errors;
        static EnterPlayModeOptions oldOptions;
        static UnityEngine.Random.State random;
        static GunDefinition quad, flak;
        static string quadBefore, flakBefore;
        static readonly List<string> passed = new List<string>();
        static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
        static void Near(float value, float expected, string message) => Require(Mathf.Abs(value - expected) < .02f, message + ": " + value + " expected " + expected);
        static void ForceFire(AutoTurret gun) { typeof(AutoTurret).GetField("cooldown", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gun, 0f); gun.TickWeapon(); }
        static void Step(Projectile2D shell, float seconds) => typeof(Projectile2D).GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(shell, new object[] { seconds });
        [MenuItem("MegaTanks/Validate Quad AA Gun And Flak 88")]
        public static void Run()
        {
            if (Application.productName != "MegaTanks-AAValidation")
                throw new InvalidOperationException("Run this audit in an isolated copy with Player Settings > Product Name = MegaTanks-AAValidation, so production PlayerPrefs are never touched.");
            passed.Clear(); errors = false; random = UnityEngine.Random.state;
            oldEnabled = EditorSettings.enterPlayModeOptionsEnabled; oldOptions = EditorSettings.enterPlayModeOptions;
            saves = new StageRewardSaveScope(PlayerUnlocks.SaveKey, LocalGachaService.SaveKey, LocalGachaTransaction.JournalKey,
                "MegaTanks.Equipment.MachineGun", BattleGame.SelectedTankSaveKey);
            try
            {
                quad = AssetDatabase.LoadAssetAtPath<GunDefinition>(AAWeaponSetup.QuadPath); flak = AssetDatabase.LoadAssetAtPath<GunDefinition>(AAWeaponSetup.FlakPath);
                Require(quad != null && flak != null, "Both AA definitions exist");
                quadBefore = JsonUtility.ToJson(quad); flakBefore = JsonUtility.ToJson(flak); AAWeaponSetup.Install();
                Require(quadBefore == JsonUtility.ToJson(quad) && flakBefore == JsonUtility.ToJson(flak), "Setup preserves tuning");
                var mg = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/MachineGun.asset");
                var cannon = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/Cannon.asset");
                Require(quad.Type == EquipmentType.MachineGun && flak.Type == EquipmentType.MachineGun && flak.stats.heavyProjectile, "Heavy Flak shell still uses MG slot");
                Require(quad.rarity == UnitRarity.Epic && flak.rarity == UnitRarity.Legendary, "AA rarities");
                Require(quad.stats.salvoSize == mg.stats.salvoSize * 4, "Quad has four times MG burst count");
                Near(quad.stats.damage, mg.stats.damage, "MG round damage retained"); Near(quad.stats.shotDelay, mg.stats.shotDelay, "MG shot spacing retained");
                Near(quad.stats.reloadTime, mg.stats.reloadTime, "MG reload retained"); Near(flak.stats.reloadTime, cannon.stats.reloadTime, "Flak uses cannon cadence");
                var q = quad.stats.Copy(); WeaponSkills.Apply(quad, q, 15); Require(q.salvoSize == quad.stats.salvoSize + 4, "Quad rank upgrade");
                Near(q.reloadSpeed, quad.stats.reloadSpeed + 20, "Quad rank reload speed remains visible in Garage previews");
                var f = flak.stats.Copy(); WeaponSkills.Apply(flak, f, 15); Near(f.flakGroundPenetration, 85, "Flak rank penetration"); Near(f.flakFullDamageRadius, 3.125f, "Flak rank radius"); Near(f.flakAirDamageMultiplier, 1.25f, "Flak rank air damage");
                passed.Add("PASS: MG slot, Epic/Legendary rarities, MG x4 burst with preserved round stats, cannon reload cadence, ranks and setup idempotence.");
                PlayerPrefs.SetString(PlayerProgression.DefaultSaveKey, "{}");
                PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey, "{\"version\":2,\"totalAccountExperience\":13050}");
                PlayerPrefs.SetString(BattleGame.SelectedTankSaveKey, "tank.medium"); PlayerPrefs.DeleteKey("MegaTanks.Equipment.MachineGun");
                var catalog = AssetDatabase.LoadAssetAtPath<FrontendCatalog>(CanvasUISetup.CatalogPath);
                var crew = Enumerable.Range(0, 5).Select(i => catalog.crew.members.FirstOrDefault(c => c != null && c.UsesLegacySkills && (int)c.role == i)?.id ?? "").ToArray();
                PlayerPrefs.SetString(PlayerCrew.DefaultSaveKey, "{\"memberIds\":[" + string.Join(",", crew.Select(id => "\"" + id + "\"")) + "],\"rescuedIds\":[" + string.Join(",", crew.Select(id => "\"" + id + "\"")) + "]}");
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
        static EnemyEntity Dummy(BattleGame game, EnemyKind kind, Vector2 position, float armor = 0)
        {
            var enemy = game.SpawnEnemy(kind, position); enemy.transform.position = position; enemy.enabled = false;
            if (enemy.Weapon != null) enemy.Weapon.enabled = false;
            enemy.Data.armor = armor; enemy.Data.evasion = enemy.Data.criticalChanceReduction = enemy.Data.criticalDamageReduction = 0;
            typeof(EnemyEntity).GetProperty("Health").SetValue(enemy, 10000f); typeof(EnemyEntity).GetProperty("Speed").SetValue(enemy, 0f);
            var collider = enemy.GetComponent<BoxCollider2D>(); collider.offset = Vector2.zero; collider.size = Vector2.one * .4f;
            return enemy;
        }
        static Projectile2D Shell(Vector2 origin, float range = 20)
        {
            var stats = flak.stats.Copy(); stats.damage = 50; stats.accuracy = 100; stats.criticalChance = stats.damageBonus = stats.armorPenetration = 0;
            var shell = new GameObject("Flak audit shell").AddComponent<Projectile2D>(); shell.enabled = false;
            shell.Initialize(origin, Vector2.right, 20, stats.damage, Color.yellow, true, range, 0, ProjectileTeam.Player, stats.projectileSprite, .8f, false, stats);
            shell.ConfigureFlak88(stats); return shell;
        }
        static void Equip(BattleGame game, GunDefinition weapon)
        {
            game.Unlocks.TryUnlock(weapon); var main = game.Equipment.Cannon;
            game.UI.OpenEquipment();
            var screen = game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
            Require(screen != null, "Native Garage exists"); screen.SelectPart(0);
            screen.SelectCandidate(Array.IndexOf(game.Frontend.inventory.Where(i => i != null && i.Type == EquipmentType.MachineGun && game.Unlocks.IsUnlocked(i)).ToArray(), weapon));
            Require(screen.Selected == weapon, "Garage selects the acquired AA weapon");
            Require(screen.EquipButton.interactable || game.Equipment.MachineGun == weapon, "MG equip enabled"); screen.Equip();
            Require(game.Equipment.MachineGun == weapon && game.MachineGun.Definition == weapon && game.Equipment.Cannon == main, "Garage replaces only MG slot");
            Require(game.Artwork.MachineGun == game.MachineGun.Artwork, "Selected MG mount bound");
            var defaults = AssetDatabase.LoadAssetAtPath<WeaponLoadout>("Assets/MegaTanks/Data/Weapons/StartingLoadout.asset");
            Require(new PlayerEquipment(defaults, game.Frontend).MachineGun == weapon && game.Progression.Supports(weapon), "Saved ID and progression");
            var image = game.UI.CaptureEquipmentTank(game.TankProfile); Directory.CreateDirectory(Output);
            File.WriteAllBytes(Output + weapon.name + "-" + game.TankProfile.id + ".png", image.EncodeToPNG()); Object.Destroy(image); game.UI.ClosePopup();
        }
        static void Live()
        {
            try
            {
                var game = BattleGame.Instance; Require(game != null, "Game boots");
                foreach (var tank in game.Frontend.tanks)
                { game.Unlocks.TryUnlock(tank); Require(game.SelectTank(tank) || game.TankProfile == tank, "Tank selection"); Equip(game, quad); Equip(game, flak); }
                Equip(game, quad);
                var stage = Object.Instantiate(game.Stage.Definition); stage.playerOnboarding = false; game.SelectStage(stage);
                game.StartBattle(); game.SetStance(TankStance.Defensive); game.enabled = false; game.Stage.enabled = false; StageProgressionAudit.DisableWeapons(game); Clear(game);
                Require(game.Running && game.IsWeaponManned(CrewRole.SubGunner), "MG station can fire");
                var gun = game.MachineGun; Require(gun.Definition == quad, "Equipped Quad survives deployment");
                var target = Dummy(game, EnemyKind.Flyer, (Vector2)gun.Artwork.Muzzle.position + Vector2.right * 4);
                gun.Stats.gravity = 0; gun.Stats.accuracy = 100; int capacity = gun.Ammo;
                gun.TickWeapon(); var sockets = new HashSet<Transform> { gun.Artwork.Muzzle }; gun.TickWeapon(); Require(gun.ShotsFired == 1, "MG shot delay retained");
                for (int i = 1; i < quad.stats.salvoSize; i++) { ForceFire(gun); if (i < 4) sockets.Add(gun.Artwork.Muzzle); }
                Require(sockets.Count == 4 && gun.ShotsFired == 12 && gun.Ammo == capacity - 12 && gun.BattleSalvosFired == 1, "Twelve paid bullets from four distinct sockets");
                Near((float)typeof(AutoTurret).GetField("cooldown", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gun), gun.ReloadTime, "Reload follows full burst");
                foreach (var shot in Object.FindObjectsOfType<Projectile2D>()) { shot.enabled = false; Step(shot, .4f); }
                Require(target.Health < 10000, "Quad rounds deal physical collision damage");
                int count = gun.ShotsFired; game.SetPaused(true); ForceFire(gun); Require(gun.ShotsFired == count, "Pause blocks Quad"); game.SetPaused(false);
                gun.ConfigureAmmunition(2); ForceFire(gun); ForceFire(gun); count = gun.ShotsFired; ForceFire(gun); Require(gun.Ammo == 0 && gun.ShotsFired == count, "Empty partial burst stops"); gun.Resupply(1); ForceFire(gun); Require(gun.ShotsFired == count + 1, "Resupply resumes partial burst");
                passed.Add("PASS: both tank mounts, native Garage equip/save, retained main gun, actual Quad deployment, 12-round/four-muzzle burst, timing, collisions, pause, empty ammo and resupply.");
                Clear(game);
                Vector2 origin = new Vector2(96, BattleGame.GroundHeight + 8);
                var primary = Dummy(game, EnemyKind.Flyer, origin + Vector2.right * 4);
                var inner = Dummy(game, EnemyKind.Flyer, origin + new Vector2(4, 1.2f));
                var outer = Dummy(game, EnemyKind.Flyer, origin + new Vector2(4, 3.3f));
                var outside = Dummy(game, EnemyKind.Flyer, origin + new Vector2(4, 5));
                var ground = Dummy(game, EnemyKind.Ground, origin + new Vector2(4, -1.5f));
                var shell = Shell(origin); Step(shell, .4f);
                Near(primary.Health, 9950, "Flak primary hit exactly once"); Near(inner.Health, 9950, "Inner airborne splash"); Near(outer.Health, 9975, "Half airborne splash"); Near(outside.Health, 10000, "Outside blast unaffected"); Near(ground.Health, 10000, "Airburst excludes ground units");
                Require(!shell.gameObject.activeSelf && shell.transform.position.x < primary.transform.position.x - .5f, "Swept proximity fuse detonates before direct shell contact");
                Clear(game);
                ground = Dummy(game, EnemyKind.Ground, origin + Vector2.right * 4, 60);
                var neighbor = Dummy(game, EnemyKind.Ground, origin + Vector2.right * 5, 60);
                var flyer = Dummy(game, EnemyKind.Flyer, origin + new Vector2(4, 1.5f));
                shell = Shell(origin); Step(shell, .4f);
                Near(ground.Health, 9968, "70% ground armor penetration"); Near(neighbor.Health, 10000, "No ground area damage"); Near(flyer.Health, 10000, "Ground impact does not trigger airburst");
                Clear(game);
                primary = Dummy(game, EnemyKind.Flyer, origin + Vector2.right * 4, 40); shell = Shell(origin); Step(shell, .4f); Near(primary.Health, 9990, "Ground-only penetration does not leak into air damage");
                Clear(game);
                ground = Dummy(game, EnemyKind.Ground, origin + Vector2.right * 2, 60); primary = Dummy(game, EnemyKind.Flyer, origin + Vector2.right * 4);
                shell = Shell(origin); Step(shell, .4f); Near(ground.Health, 9968, "Nearer ground blocker intercepts"); Near(primary.Health, 10000, "Cannot airburst through nearer ground blocker");
                Clear(game);
                primary = Dummy(game, EnemyKind.Flyer, origin + Vector2.right * 4); typeof(EnemyEntity).GetProperty("Health").SetValue(primary, 20f);
                inner = Dummy(game, EnemyKind.Flyer, origin + new Vector2(4, 1.2f)); shell = Shell(origin); Step(shell, .4f); Near(inner.Health, 9950, "Primary defeat cannot cancel captured blast recipients");
                Clear(game);
                primary = Dummy(game, EnemyKind.Flyer, origin + Vector2.right * 6); shell = Shell(origin, 3);
                game.SetPaused(true); var position = shell.transform.position; Step(shell, 1); Require(shell.transform.position == position, "Pause freezes Flak shell"); game.SetPaused(false);
                Step(shell, 1); Near(primary.Health, 10000, "Range expiry cannot damage a distant aircraft");
                shell.Initialize(origin, Vector2.right, 20, 6, Color.cyan, false, 10, 0, combatStats: new GunStats { accuracy = 100 }); Require(!shell.IsFlak88, "Reinitialization clears pooled Flak behavior");
                Clear(game);
                passed.Add("PASS: swept proximity fuse, single primary hit, full/half airborne zones, ground exclusion, 70% ground penetration, no air penetration leak, nearer blockers, lethal primary, range, pause and pooled-state reset.");
                game.ReturnHome(); Equip(game, flak); game.StartBattle(); game.SetStance(TankStance.Defensive); game.enabled = false; game.Stage.enabled = false; StageProgressionAudit.DisableWeapons(game); Clear(game);
                gun = game.MachineGun; gun.Stats.gravity = 0; gun.Stats.accuracy = 100;
                origin = gun.Artwork.Muzzle.position; primary = Dummy(game, EnemyKind.Flyer, origin + Vector2.right * 4); ground = Dummy(game, EnemyKind.Ground, origin + new Vector2(2, -2));
                gun.TickWeapon(); Require(gun.Target == primary && gun.ShotsFired == 1 && gun.Ammo == flak.stats.reserveCapacity - 1, "Flak prioritizes aircraft and spends one shell");
                shell = Object.FindObjectsOfType<Projectile2D>().Single(p => p.IsFlak88); shell.enabled = false; Step(shell, .5f); Require(primary.Health < 10000, "Actual Flak turret deals airborne damage");
                Require(game.Gacha.Banner("equipment").units.Any(u => u.id == "weapon:" + quad.id && u.rarity == UnitRarity.Epic) && game.Gacha.Banner("equipment").units.Any(u => u.id == "weapon:" + flak.id && u.rarity == UnitRarity.Legendary), "Correct supply pools");
                Require(quadBefore == JsonUtility.ToJson(quad) && flakBefore == JsonUtility.ToJson(flak), "Combat preserves source definitions");
                passed.Add("PASS: actual Flak MG turret, aircraft priority, heavy-shell ammo, equipment rarity pools and immutable source definitions.");
                Require(!errors, "No Unity runtime errors"); Finish(0);
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Finish(int code)
        {
            EditorApplication.playModeStateChanged -= Entered; Application.logMessageReceived -= Log; saves?.Dispose(); UnityEngine.Random.state = random;
            EditorSettings.enterPlayModeOptionsEnabled = oldEnabled; EditorSettings.enterPlayModeOptions = oldOptions;
            Directory.CreateDirectory(Output); File.WriteAllText(Output + "Result.txt", (code == 0 ? "PASS" : "FAIL") + "\n" + string.Join("\n", passed));
            Debug.Log("AA_WEAPONS_AUDIT_" + (code == 0 ? "PASS" : "FAIL") + ": " + string.Join(" | ", passed));
            if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.isPlaying = false;
        }
    }
}
