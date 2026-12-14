using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class AAWeaponSetup
    {
        public const string QuadPath = "Assets/MegaTanks/Data/Weapons/QuadAAGun.asset";
        public const string FlakPath = "Assets/MegaTanks/Data/Weapons/Flak88.asset";
        const string ArtRoot = "Assets/MegaTanks/Art/Weapons/AAVariants/";

        [MenuItem("MegaTanks/Configure Quad AA Gun And Flak 88")]
        public static void Install()
        {
            Directory.CreateDirectory(ArtRoot); Directory.CreateDirectory("Assets/MegaTanks/Prefabs/Weapons"); AssetDatabase.Refresh();
            var mg = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/MachineGun.asset");
            var cannon = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/Cannon.asset");
            var quad = Create(QuadPath, "Quad AA Gun", "weapon.sub.quad-aa", true, mg);
            var flak = Create(FlakPath, "Flak 88", "weapon.sub.flak88", false, cannon);
            foreach (var weapon in new[] { quad, flak })
            {
                if (weapon.artworkPrefab == null) weapon.artworkPrefab = weapon == quad ? QuadAAArtSetup.BuildPrefab() : Mount(false);
                bool improvedBarrel = weapon == flak && EnsureFlakBarrel(weapon.artworkPrefab);
                if (weapon.icon == null || improvedBarrel) weapon.icon = Icon(weapon.artworkPrefab, weapon.name);
                EditorUtility.SetDirty(weapon);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<FrontendCatalog>(CanvasUISetup.CatalogPath);
            catalog.inventory = (catalog.inventory ?? Array.Empty<EquipmentDefinition>()).Concat(new EquipmentDefinition[] { quad, flak }).Distinct().ToArray();
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            Debug.Log("AA_WEAPONS_SETUP_OK: Epic Quad AA Gun and Legendary Flak 88, both in the Anti Air slot; tuned definitions, four-barrel/88 mounts and icons.");
        }
        static GunDefinition Create(string path, string title, string id, bool quad, GunDefinition source)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<GunDefinition>(path);
            if (weapon != null) return weapon;
            weapon = ScriptableObject.CreateInstance<GunDefinition>();
            weapon.displayName = title; weapon.id = id; weapon.rarity = quad ? UnitRarity.Epic : UnitRarity.Legendary;
            weapon.skillFamily = quad ? WeaponSkillFamily.QuadAA : WeaponSkillFamily.Flak88;
            weapon.stats = source.stats.Copy();
            weapon.stats.fireMode = quad ? GunFireMode.QuadAA : GunFireMode.Flak88;
            weapon.stats.preferredTarget = EnemyKind.Flyer;
            if (quad)
            {
                weapon.stats.salvoSize *= 4;
                weapon.stats.reserveCapacity *= 4;
            }
            else
            {
                weapon.stats.flakProximityRadius = .75f;
                weapon.stats.flakFullDamageRadius = 2.5f;
                weapon.stats.flakHalfDamageRadius = 4;
                weapon.stats.flakGroundPenetration = 70;
                weapon.stats.flakAirDamageMultiplier = 1;
                weapon.stats.projectileWidth = .8f;
            }
            AssetDatabase.CreateAsset(weapon, path); return weapon;
        }
        static GunArtwork Mount(bool quad)
        {
            var tank = AssetDatabase.LoadAssetAtPath<TankArtwork>(TankArtImporter.PrefabPath);
            var root = Object.Instantiate((quad ? tank.MachineGun : tank.MainGun).gameObject);
            root.name = quad ? "Quad AA Gun" : "Flak 88";
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var gun = root.GetComponent<GunArtwork>(); var data = new SerializedObject(gun);
            var barrel = (Transform)data.FindProperty("recoilPart").objectReferenceValue;
            var socket = (Transform)data.FindProperty("muzzle").objectReferenceValue;
            var flash = (SpriteClipPlayer)data.FindProperty("muzzleEffect").objectReferenceValue;
            float angle = data.FindProperty("artworkAngle").floatValue;
            try
            {
                if (quad)
                {
                    var barrels = new Transform[4]; var sockets = new Transform[4];
                    Vector3 rest = barrel.localPosition;
                    for (int i = 0; i < 4; i++)
                    {
                        var part = i == 0 ? barrel : Object.Instantiate(barrel, barrel.parent, false);
                        part.name = "AA barrel " + (i + 1);
                        part.localPosition = rest + new Vector3((i % 2) * .12f, (.5f - i / 3f) * .48f, 0);
                        part.localScale = new Vector3(.95f, .65f, 1);
                        var renderer = part.GetComponent<SpriteRenderer>(); renderer.sortingOrder = 65 + i;
                        barrels[i] = part;
                        sockets[i] = i == 0 ? socket : part.GetComponentsInChildren<Transform>(true).First(t => t.name == socket.name);
                    }
                    gun.Configure(barrel, socket, flash, angle, .04f);
                    gun.ConfigureBarrels(barrels, sockets);
                }
                else
                {
                    root.transform.localScale = Vector3.one * .72f;
                    var shield = new GameObject("Flak armored shield").AddComponent<SpriteRenderer>();
                    shield.transform.SetParent(root.transform, false);
                    var source = tank.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "07_main_gun_mantlet");
                    shield.sprite = source.sprite; shield.sortingOrder = 64;
                    shield.transform.localPosition = new Vector3(.25f, -.08f, 0);
                    shield.transform.localScale = Vector3.one * .5f;
                    barrel.GetComponent<SpriteRenderer>().sortingOrder = 66;
                    gun.Configure(barrel, socket, flash, angle, .1f);
                }
                string path = "Assets/MegaTanks/Prefabs/Weapons/" + (quad ? "QuadAAGun" : "Flak88") + ".prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<GunArtwork>();
            }
            finally { Object.DestroyImmediate(root); }
        }
        static Sprite Icon(GunArtwork prefab, string name)
        {
            var root = Object.Instantiate(prefab); var camera = new GameObject("AA icon camera").AddComponent<Camera>();
            var texture = new RenderTexture(256, 256, 24); var previous = RenderTexture.active;
            try
            {
                root.transform.position = new Vector3(0, 1500, 0);
                foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 30;
                var renderers = root.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.sqrMagnitude > 0).ToArray();
                var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                camera.orthographic = true; camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.15f;
                camera.transform.position = bounds.center + Vector3.back * 10;
                camera.cullingMask = 1 << 30; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
                camera.targetTexture = texture; camera.Render(); RenderTexture.active = texture;
                var image = new Texture2D(256, 256, TextureFormat.RGBA32, false); image.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); image.Apply();
                string path = ArtRoot + name + "Icon.png"; File.WriteAllBytes(path, image.EncodeToPNG()); Object.DestroyImmediate(image);
                AssetDatabase.ImportAsset(path); var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null; texture.Release();
                Object.DestroyImmediate(texture); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(root.gameObject);
            }
        }
        static bool EnsureFlakBarrel(GunArtwork prefab)
        {
            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.transform.Find("Flak gun pivot") != null
                    || root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "88 mm barrel extension")) return false;
                string path = ArtRoot + "FlakBarrel.png";
                var pixels = new Texture2D(320, 40, TextureFormat.RGBA32, false);
                for (int y = 0; y < 40; y++) for (int x = 0; x < 320; x++)
                {
                    int edge = Mathf.Min(y, 39 - y);
                    bool collar = x < 18 || x > 265;
                    int inset = collar ? 0 : 8;
                    Color color = edge < inset ? Color.clear : edge < inset + 3 ? new Color(.08f, .08f, .1f)
                        : Color.Lerp(new Color(.19f, .2f, .23f), new Color(.62f, .64f, .66f), y / 39f);
                    if (x > 278 && x < 307 && y > 14 && y < 26) color = new Color(.06f, .06f, .07f);
                    if (x >= 313 && y > 5 && y < 35) color = new Color(.04f, .04f, .05f);
                    pixels.SetPixel(x, y, color);
                }
                File.WriteAllBytes(path, pixels.EncodeToPNG()); Object.DestroyImmediate(pixels); AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 160; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(0, .5f);
                importer.SetTextureSettings(settings); importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
                var data = new SerializedObject(root.GetComponent<GunArtwork>());
                var barrel = (Transform)data.FindProperty("recoilPart").objectReferenceValue;
                var socket = (Transform)data.FindProperty("muzzle").objectReferenceValue;
                float angle = data.FindProperty("artworkAngle").floatValue;
                var extension = new GameObject("88 mm barrel extension").AddComponent<SpriteRenderer>();
                extension.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); extension.sortingOrder = 67;
                extension.transform.SetParent(barrel, false); extension.transform.localPosition = socket.localPosition;
                extension.transform.localRotation = Quaternion.Euler(0, 0, angle);
                socket.localPosition += Quaternion.Euler(0, 0, angle) * Vector3.right * extension.sprite.bounds.size.x;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath); return true;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        [MenuItem("MegaTanks/Playtesting/Grant Quad AA Gun And Flak 88")]
        public static void GrantForPlaytest()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FrontendCatalog>(CanvasUISetup.CatalogPath);
            var defaults = AssetDatabase.LoadAssetAtPath<WeaponLoadout>("Assets/MegaTanks/Data/Weapons/StartingLoadout.asset");
            var game = EditorApplication.isPlaying ? BattleGame.Instance : null;
            var unlocks = game != null ? game.Unlocks : new PlayerUnlocks(null, defaults, catalog, () => catalog.tanks[0]);
            foreach (var path in new[] { QuadPath, FlakPath })
                if (!unlocks.TryUnlock(AssetDatabase.LoadAssetAtPath<GunDefinition>(path))) throw new InvalidOperationException("Cannot acquire " + path);
            Debug.Log("AA_WEAPONS_PLAYTEST_GRANTED: Quad AA Gun and Flak 88 acquired; equip in Garage > Anti Air. Saved levels, stars, currencies and loadouts preserved.");
        }
    }
}
