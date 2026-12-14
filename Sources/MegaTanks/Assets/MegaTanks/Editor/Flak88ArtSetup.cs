using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class Flak88ArtSetup
    {
        public const string ArtRoot = "Assets/MegaTanks/Art/Weapons/AAVariants/";
        public const string PrefabPath = "Assets/MegaTanks/Prefabs/Weapons/Flak88.prefab";
        const float PixelsPerUnit = 450;
        const float NativeAngle = 20;
        static readonly Vector2 Pivot = new Vector2(240, 478);
        static readonly Vector2 Foot = new Vector2(240, 279);
        static readonly Vector2 Muzzle = new Vector2(923, 797);

        static Sprite ImportPart(string name, Vector2 anchor)
        {
            string path = ArtRoot + name + ".png";
            AssetDatabase.ImportAsset(path);
            var image = new Texture2D(2, 2);
            Rect region;
            int width, height;
            try
            {
                image.LoadImage(File.ReadAllBytes(path));
                width = image.width; height = image.height;
                if (width != 1254 || height != 1254)
                    throw new InvalidOperationException("Review Flak sprite anchors after changing source dimensions.");
                var pixels = image.GetPixels32();
                int left = width, bottom = height, right = -1, top = -1;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (pixels[y * width + x].a > 16)
                    { left = Math.Min(left, x); right = Math.Max(right, x); bottom = Math.Min(bottom, y); top = Math.Max(top, y); }
                if (right < left) throw new InvalidOperationException("Empty Flak sprite: " + path);
                left = Math.Max(0, left - 3); bottom = Math.Max(0, bottom - 3);
                right = Math.Min(width - 1, right + 3); top = Math.Min(height - 1, top + 3);
                region = new Rect(left, bottom, right - left + 1, top - bottom + 1);
            }
            finally { Object.DestroyImmediate(image); }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048; importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritesheet = new[] { new SpriteMetaData {
                name = name, rect = region, alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2((anchor.x - region.x) / region.width, (anchor.y - region.y) / region.height)
            } };
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
        }

        [MenuItem("MegaTanks/Art/Rebuild Split Flak 88")]
        public static void Install()
        {
            var support = ImportPart("Flak88Base", Foot);
            var rotatingGun = ImportPart("Flak88Gun", Pivot);
            var definition = AssetDatabase.LoadAssetAtPath<GunDefinition>(AAWeaponSetup.FlakPath);
            string tuning = JsonUtility.ToJson(definition);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var gun = root.GetComponent<GunArtwork>();
                var flash = root.GetComponentInChildren<SpriteClipPlayer>(true);
                flash.transform.SetParent(root.transform, false);
                foreach (var child in root.transform.Cast<Transform>().ToArray())
                    if (child != flash.transform) Object.DestroyImmediate(child.gameObject);
                root.name = "Flak88"; root.transform.localScale = Vector3.one * 1.15f;
                var fixedBase = Part(root.transform, "Flak fixed support", support, 65);
                // The original MG pivot sits slightly above the roof mounting surface.
                fixedBase.localPosition = Vector3.down * .08f;
                var pivot = new GameObject("Flak gun pivot").transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = (Vector3)((Pivot - Foot) / PixelsPerUnit) + fixedBase.localPosition;
                var barrel = Part(pivot, "Flak rotating gun", rotatingGun, 66);
                var socket = new GameObject("Flak muzzle").transform;
                socket.SetParent(barrel, false); socket.localPosition = (Muzzle - Pivot) / PixelsPerUnit;
                flash.transform.SetParent(socket, false);
                flash.transform.localPosition = Vector3.zero;
                flash.transform.localRotation = Quaternion.Euler(0, 0, NativeAngle);
                flash.transform.localScale = Vector3.one * .65f;
                flash.Stop();
                gun.Configure(barrel, socket, flash, NativeAngle, .035f);
                gun.ConfigureAimingPart(pivot);
                gun.ConfigureSecondBarrel(null, null, null);
                gun.ConfigureBarrels(Array.Empty<Transform>(), Array.Empty<Transform>());
                gun.ConfigureMuzzleEffects(Array.Empty<Transform>());
                gun.SetIncludesMachineGunReceiver(true);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            if (JsonUtility.ToJson(definition) != tuning)
                throw new InvalidOperationException("Flak artwork changed weapon tuning or its garage icon.");
            Debug.Log("FLAK_88_SPLIT_ART_INSTALLED: fixed pedestal and independently aiming gun; existing weapon definition and icon retained.");
        }

        static Transform Part(Transform parent, string name, Sprite sprite, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite; renderer.sortingOrder = order;
            return renderer.transform;
        }

        public static void InstallAndAudit()
        {
            Install();
            Directory.CreateDirectory("Checks/Flak88Parts");
            foreach (string tankPath in new[] { TankArtImporter.PrefabPath, HeavyTankSetup.PrefabPath })
            {
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var tankObject = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(tankPath), scene);
                    var tank = tankObject.GetComponent<TankArtwork>();
                    tank.EquipMachineGunVisual(AssetDatabase.LoadAssetAtPath<GunDefinition>(AAWeaponSetup.FlakPath));
                    var gun = tank.MachineGun; gun.ResetVisual();
                    var support = gun.transform.Find("Flak fixed support");
                    var pivot = gun.transform.Find("Flak gun pivot");
                    Vector3 position = support.position; Quaternion rotation = support.rotation;
                    Vector3 rootPosition = gun.transform.position;
                    Require(gun.IncludesMachineGunReceiver, "Flak must replace the original MG receiver");
                    Require(gun.GetComponentsInChildren<SpriteRenderer>().Count(r => r.enabled && r.sprite != null) == 2, "Exactly two Flak artwork layers");
                    foreach (float angle in new[] { -20f, 0f, 45f, 80f })
                    {
                        var direction = (Vector2)(Quaternion.Euler(0, 0, angle) * Vector3.right);
                        gun.Aim(direction);
                        Require(Vector3.Distance(support.position, position) < .0001f && Quaternion.Angle(support.rotation, rotation) < .001f,
                            "Support moved while aiming " + angle);
                        Require(Vector3.Distance(gun.transform.position, rootPosition) < .0001f, "Weapon mount moved");
                        Require(Vector2.Angle(gun.FireDirection, direction) < .02f, "Barrel direction and projectile direction disagree");
                        var expectedMuzzle = pivot.TransformPoint((Muzzle - Pivot) / PixelsPerUnit);
                        Require(Vector3.Distance(gun.Muzzle.position, expectedMuzzle) < .0001f, "Muzzle detached from the gun");
                        Capture(tankObject, scene, "Checks/Flak88Parts/" + tankObject.name + "-" + angle + ".png");
                    }
                    gun.Fire(true); gun.ResetVisual();
                    Require(Quaternion.Angle(pivot.localRotation, Quaternion.identity) < .001f, "Gun failed to return to its resting angle");
                    Require(Vector3.Distance(support.position, position) < .0001f, "Reset moved the fixed base");
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            Debug.Log("FLAK_88_SPLIT_ART_OK: both tanks, four aim angles, stationary base, aligned muzzle, firing/reset and two generated sprite layers.");
        }

        static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }

        internal static void Capture(GameObject tank, UnityEngine.SceneManagement.Scene scene, string path)
        {
            var cameraObject = new GameObject("Flak preview camera");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>(); camera.scene = scene;
            var renderers = tank.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite != null).ToArray();
            var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            camera.orthographic = true; camera.aspect = 1.25f;
            camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / camera.aspect) * 1.12f;
            camera.transform.position = bounds.center + Vector3.back * 10;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.24f, .28f, .32f);
            var target = RenderTexture.GetTemporary(1000, 800, 24); var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                var image = new Texture2D(1000, 800, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, 1000, 800), 0, 0); image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG()); Object.DestroyImmediate(image);
            }
            finally
            {
                camera.targetTexture = null; RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target); Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
