using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class MainWeaponSetup
    {
        public const string TwinPath = "Assets/MegaTanks/Data/Weapons/TwinAutocannon.asset";
        public const string TeslaPath = "Assets/MegaTanks/Data/Weapons/TeslaCannon.asset";
        internal const string ArtRoot = "Assets/MegaTanks/Art/Weapons/MainVariants/";
        const string HeavyTwinPrefab = "Assets/MegaTanks/Prefabs/Weapons/TwinAutocannonHeavy.prefab";
        const string HeavyTeslaPrefab = "Assets/MegaTanks/Prefabs/Weapons/TeslaCannonHeavy.prefab";

        [MenuItem("MegaTanks/Configure Epic And Legendary Main Weapons")]
        public static void Install()
        {
            Directory.CreateDirectory(ArtRoot);
            Directory.CreateDirectory("Assets/MegaTanks/Prefabs/Weapons");
            AssetDatabase.Refresh();
            var cannon = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/Cannon.asset");
            var twin = Create(TwinPath, "Twin Autocannon", "weapon.main.twin-autocannon", UnitRarity.Epic, cannon);
            var tesla = Create(TeslaPath, "Tesla Cannon", "weapon.main.tesla", UnitRarity.Legendary, cannon);
            foreach (var item in new[] { twin, tesla })
            {
                if (item.artworkPrefab == null) item.artworkPrefab = BuildMount(item == twin);
                if (item.icon == null) item.icon = RenderIcon(item.artworkPrefab, item.name);
                EditorUtility.SetDirty(item);
            }
            InstallHeavyMounts(twin, tesla);
            TwinAutocannonArtSetup.Install();
            TeslaCannonArtSetup.Install();
            var catalog = AssetDatabase.LoadAssetAtPath<FrontendCatalog>(CanvasUISetup.CatalogPath);
            catalog.inventory = (catalog.inventory ?? Array.Empty<EquipmentDefinition>()).Concat(new EquipmentDefinition[] { twin, tesla }).Distinct().ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("MAIN_WEAPONS_SETUP_OK: Epic Twin Autocannon and Legendary Tesla Cannon; independent tuning, mounts, icons and garage entries.");
        }

        static GunDefinition Create(string path, string title, string id, UnitRarity rarity, GunDefinition cannon)
        {
            var item = AssetDatabase.LoadAssetAtPath<GunDefinition>(path);
            if (item != null) return item; // Re-running setup preserves balancing and art edits.
            bool twin = rarity == UnitRarity.Epic;
            item = ScriptableObject.CreateInstance<GunDefinition>();
            item.displayName = title; item.id = id; item.rarity = rarity;
            item.skillFamily = twin ? WeaponSkillFamily.TwinAutocannon : WeaponSkillFamily.Tesla;
            item.stats = new GunStats
            {
                fireMode = twin ? GunFireMode.TwinAutocannon : GunFireMode.Tesla,
                heavyProjectile = true, preferredTarget = EnemyKind.Ground,
                damage = twin ? 24 : 36, accuracy = twin ? 90 : 100,
                armorPenetration = twin ? 10 : 20,
                range = 10, salvoSize = twin ? 4 : 1, shotDelay = .18f,
                reloadTime = twin ? 5 : 4, reloadSpeed = 100,
                projectileSpeed = 22, gravity = twin ? 3 : 0,
                reserveCapacity = twin ? 160 : 60,
                projectileSprite = cannon.stats.projectileSprite, projectileWidth = .75f,
                chainTargets = 3, chainRange = 3, chainDamageMultiplier = .65f,
                overloadHits = 4, overloadDamageMultiplier = 1.5f
            };
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        static void InstallHeavyMounts(GunDefinition twin, GunDefinition tesla)
        {
            var tank = AssetDatabase.LoadAssetAtPath<TankArtwork>(HeavyTankSetup.PrefabPath);
            if (tank == null) return;
            var twinVisual = AssetDatabase.LoadAssetAtPath<GunArtwork>(HeavyTwinPrefab);
            if (twinVisual == null) twinVisual = BuildMount(twin: true, heavy: true);
            var teslaVisual = AssetDatabase.LoadAssetAtPath<GunArtwork>(HeavyTeslaPrefab);
            if (teslaVisual == null) teslaVisual = BuildMount(twin: false, heavy: true);
            if (tank.GetMainGunVisual(twin) == twinVisual && tank.GetMainGunVisual(tesla) == teslaVisual) return;

            var root = PrefabUtility.LoadPrefabContents(HeavyTankSetup.PrefabPath);
            try
            {
                BindHeavyMounts(root.GetComponent<TankArtwork>());
                PrefabUtility.SaveAsPrefabAsset(root, HeavyTankSetup.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        internal static void BindHeavyMounts(TankArtwork tank)
        {
            var frame = tank.GetComponentsInChildren<SpriteRenderer>(true).Single(r => r.name == "11_front_hull_frame");
            var overrides = new[]
            {
                new TankArtwork.MainGunVisualOverride
                {
                    weapon = AssetDatabase.LoadAssetAtPath<GunDefinition>(TwinPath),
                    artwork = AssetDatabase.LoadAssetAtPath<GunArtwork>(HeavyTwinPrefab)
                },
                new TankArtwork.MainGunVisualOverride
                {
                    weapon = AssetDatabase.LoadAssetAtPath<GunDefinition>(TeslaPath),
                    artwork = AssetDatabase.LoadAssetAtPath<GunArtwork>(HeavyTeslaPrefab)
                }
            };
            // The Heavy Tank's stock mantlet occupies the right edge of the front frame.
            tank.ConfigureMainGunOverrides(frame, new RectInt(950, 455, 247, 269), overrides);
        }

        static GunArtwork BuildMount(bool twin, bool heavy = false)
        {
            string assetName = twin ? "TwinAutocannon" : "TeslaCannon";
            if (heavy) assetName += "Heavy";
            // Pixel coordinates are measured from the upper-left of each source sprite.
            float pixelsPerUnit = twin ? 560 : 548;
            Vector2 pivot = twin ? new Vector2(150, 540) : new Vector2(185, 540);
            Vector2 primaryTip = twin ? new Vector2(1381, 440) : new Vector2(1364, 532);
            float lowerTipY = 625;
            Vector2 spriteSize = new Vector2(twin ? 1456 : 1457, 1080);
            if (heavy)
            {
                pixelsPerUnit = twin ? 600 : 540;
                pivot = new Vector2(twin ? 190 : 247, 506);
                primaryTip = twin ? new Vector2(1454, 404) : new Vector2(1389, 506);
                lowerTipY = 605;
                spriteSize = new Vector2(1536, 1024);
            }
            var sprite = ImportSprite(ArtRoot + assetName + "Assembly.png", pixelsPerUnit,
                new Vector2(pivot.x / spriteSize.x, 1 - pivot.y / spriteSize.y));
            var tank = AssetDatabase.LoadAssetAtPath<TankArtwork>(TankArtImporter.PrefabPath);
            var root = Object.Instantiate(tank.MainGun.gameObject);
            root.name = assetName;
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var gun = root.GetComponent<GunArtwork>();
            var serialized = new SerializedObject(gun);
            var barrel = (Transform)serialized.FindProperty("recoilPart").objectReferenceValue;
            var muzzle = (Transform)serialized.FindProperty("muzzle").objectReferenceValue;
            var flash = (SpriteClipPlayer)serialized.FindProperty("muzzleEffect").objectReferenceValue;
            Vector3 SocketPosition(Vector2 tip) => new Vector3(tip.x - pivot.x, pivot.y - tip.y) / pixelsPerUnit;
            try
            {
                barrel.name = "Cannon assembly";
                barrel.localPosition = Vector3.zero;
                var renderer = barrel.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 20;
                muzzle.localPosition = SocketPosition(primaryTip);
                flash.transform.localRotation = Quaternion.identity;
                gun.Configure(barrel, muzzle, flash, 0, twin ? .085f : .025f, includesMantlet: true);
                if (twin)
                {
                    muzzle.name = "Upper muzzle";
                    var lower = Object.Instantiate(muzzle, barrel, false);
                    lower.name = "Lower muzzle";
                    lower.localPosition = SocketPosition(new Vector2(primaryTip.x, lowerTipY));
                    var lowerFlash = lower.GetComponentInChildren<SpriteClipPlayer>(true);
                    gun.ConfigureSecondBarrel(null, lower, lowerFlash);
                }
                string path = "Assets/MegaTanks/Prefabs/Weapons/" + assetName + ".prefab";
                if (twin) TwinAutocannonArtSetup.SeparateMantlet(root,heavy);
                else TeslaCannonArtSetup.SeparateMantlet(root, heavy);
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<GunArtwork>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Sprite ImportSprite(string path, float pixelsPerUnit = 64, Vector2? pivot = null)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            if (pivot.HasValue)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot.Value;
                importer.SetTextureSettings(settings);
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static Sprite RenderIcon(GunArtwork prefab, string name)
        {
            var root = Object.Instantiate(prefab);
            var camera = new GameObject("Weapon icon camera").AddComponent<Camera>();
            var texture = new RenderTexture(256, 256, 24);
            var previous = RenderTexture.active;
            try
            {
                root.transform.position = new Vector3(0, 1500, 0);
                foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 30;
                var renderers = root.GetComponentsInChildren<Renderer>()
                    .Where(r => r.enabled && (!(r is SpriteRenderer sprite) || sprite.sprite != null)).ToArray();
                var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                camera.orthographic = true; camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.15f;
                camera.transform.position = bounds.center + Vector3.back * 10;
                camera.cullingMask = 1 << 30; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
                camera.targetTexture = texture; camera.Render(); RenderTexture.active = texture;
                var pixels = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); pixels.Apply();
                string path = ArtRoot + name + "Icon.png";
                File.WriteAllBytes(path, pixels.EncodeToPNG()); Object.DestroyImmediate(pixels);
                return ImportSprite(path);
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null; texture.Release();
                Object.DestroyImmediate(texture); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(root.gameObject);
            }
        }

        [MenuItem("MegaTanks/Playtesting/Grant Twin Autocannon And Tesla Cannon")]
        public static void GrantForPlaytest()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FrontendCatalog>(CanvasUISetup.CatalogPath);
            var defaults = AssetDatabase.LoadAssetAtPath<WeaponLoadout>("Assets/MegaTanks/Data/Weapons/StartingLoadout.asset");
            var game = EditorApplication.isPlaying ? BattleGame.Instance : null;
            var unlocks = game != null ? game.Unlocks : new PlayerUnlocks(null, defaults, catalog, () => catalog.tanks[0]);
            foreach (string path in new[] { TwinPath, TeslaPath })
                if (!unlocks.TryUnlock(AssetDatabase.LoadAssetAtPath<GunDefinition>(path))) throw new InvalidOperationException("Cannot grant " + path);
            Debug.Log("MAIN_WEAPONS_PLAYTEST_GRANTED: both main weapons acquired; equip through Garage > Main Gun. Existing levels, stars and loadouts preserved.");
        }
    }
}
