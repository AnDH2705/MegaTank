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
        const string ArtRoot = "Assets/MegaTanks/Art/Weapons/MainVariants/";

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

        static GunArtwork BuildMount(bool twin)
        {
            var tank = AssetDatabase.LoadAssetAtPath<TankArtwork>(TankArtImporter.PrefabPath);
            var root = Object.Instantiate(tank.MainGun.gameObject);
            root.name = twin ? "Twin Autocannon" : "Tesla Cannon";
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var gun = root.GetComponent<GunArtwork>();
            var serialized = new SerializedObject(gun);
            var barrel = (Transform)serialized.FindProperty("recoilPart").objectReferenceValue;
            var muzzle = (Transform)serialized.FindProperty("muzzle").objectReferenceValue;
            var flash = (SpriteClipPlayer)serialized.FindProperty("muzzleEffect").objectReferenceValue;
            float angle = serialized.FindProperty("artworkAngle").floatValue;
            try
            {
                if (twin)
                {
                    barrel.name = "Upper autocannon barrel";
                    barrel.localPosition += Vector3.up * .15f;
                    barrel.localScale = new Vector3(.94f, .67f, 1);
                    var lower = Object.Instantiate(barrel, barrel.parent, false);
                    lower.name = "Lower autocannon barrel";
                    lower.localPosition -= Vector3.up * .3f;
                    var lowerMuzzle = lower.GetComponentsInChildren<Transform>(true).First(t => t.name == muzzle.name);
                    var lowerFlash = lower.GetComponentInChildren<SpriteClipPlayer>(true);
                    gun.Configure(barrel, muzzle, flash, angle, .085f);
                    gun.ConfigureSecondBarrel(lower, lowerMuzzle, lowerFlash);
                }
                else
                {
                    barrel.name = "Tesla conductor";
                    foreach (var renderer in barrel.GetComponents<SpriteRenderer>()) renderer.color = new Color(.62f, .75f, .82f);
                    var ring = CoilSprite();
                    Vector3 start = barrel.InverseTransformPoint(root.transform.position);
                    Vector3 end = barrel.InverseTransformPoint(muzzle.position);
                    for (int i = 0; i < 4; i++)
                    {
                        var coil = new GameObject("Capacitor coil " + (i + 1)).AddComponent<SpriteRenderer>();
                        coil.transform.SetParent(barrel, false);
                        coil.transform.localPosition = Vector3.Lerp(start, end, .35f + i * .15f);
                        coil.sprite = ring; coil.sortingOrder = 69;
                        coil.transform.localScale = new Vector3(.16f, .6f, 1);
                    }
                    gun.Configure(barrel, muzzle, flash, angle, .025f);
                }
                string path = "Assets/MegaTanks/Prefabs/Weapons/" + (twin ? "TwinAutocannon" : "TeslaCannon") + ".prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<GunArtwork>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        // A code-authored ring extends the existing cannon art without a new art dependency.
        static Sprite CoilSprite()
        {
            string path = ArtRoot + "TeslaCoil.png";
            if (!File.Exists(path))
            {
                var image = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2((x - 31.5f) / 31, (y - 31.5f) / 31).magnitude;
                    Color color = d > 1 ? Color.clear : d > .86f ? new Color(.12f, .15f, .18f) :
                        d > .65f ? new Color(.77f, .64f, .36f) : d > .49f ? new Color(.16f, .24f, .29f) : new Color(.37f, .93f, 1);
                    image.SetPixel(x, y, color);
                }
                File.WriteAllBytes(path, image.EncodeToPNG()); Object.DestroyImmediate(image);
            }
            return ImportSprite(path);
        }
        static Sprite ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.spritePixelsPerUnit = 64;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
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
                var renderers = root.GetComponentsInChildren<SpriteRenderer>().Where(r => r.sprite != null).ToArray();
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
            Debug.Log("MAIN_WEAPONS_PLAYTEST_GRANTED: both main weapons acquired; equip through Garage > Cannon. Existing levels, stars and loadouts preserved.");
        }
    }
}
