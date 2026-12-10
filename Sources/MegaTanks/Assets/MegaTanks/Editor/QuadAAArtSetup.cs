using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    // Non-destructive Unity sprite rectangles retain the approved image's pixels.
    public static class QuadAAArtSetup
    {
        public const string ArtRoot = "Assets/MegaTanks/Art/Weapons/QuadAAReference/";
        public const string PrefabPath = "Assets/MegaTanks/Prefabs/Weapons/QuadAAGun.prefab";
        const float PixelsPerUnit = 700;
        static readonly Vector2 Origin = new Vector2(750,260);

        [MenuItem("MegaTanks/Art/Rebuild Reference Quad AA Gun")]
        public static void Install()
        {
            var definition = AssetDatabase.LoadAssetAtPath<GunDefinition>(AAWeaponSetup.QuadPath);
            if (definition == null) throw new InvalidOperationException("Configure the AA weapon definitions first.");
            string before = JsonUtility.ToJson(definition.stats), id = definition.id;
            var rarity = definition.rarity;
            definition.artworkPrefab = BuildPrefab();
            Render(definition.artworkPrefab, ArtRoot + "QuadAAAssembly.png",1024,512);
            definition.icon = Render(definition.artworkPrefab,ArtRoot + "QuadAAIcon.png",512,512);
            EditorUtility.SetDirty(definition); AssetDatabase.SaveAssets();
            if (definition.id != id || definition.rarity != rarity || JsonUtility.ToJson(definition.stats) != before)
                throw new Exception("Art rebuild changed gameplay tuning.");
            Debug.Log("QUAD_AA_REFERENCE_ART_OK: approved generated artwork, four independent recoil barrels/muzzles; ID, stats and rarity retained.");
        }

        static Sprite Slice(Texture2D texture, string name, Rect region)
        {
            string path = ArtRoot + name + ".asset";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            sprite = Sprite.Create(texture,region,Vector2.one * .5f,PixelsPerUnit,0,SpriteMeshType.FullRect);
            sprite.name = name; AssetDatabase.CreateAsset(sprite,path); return sprite;
        }
        static Transform AddSlice(Transform parent, Texture2D texture, string name, Rect region, int order)
        {
            var part = new GameObject(name).AddComponent<SpriteRenderer>();
            part.transform.SetParent(parent,false);
            part.sprite = Slice(texture,name,region); part.sortingOrder = order;
            part.transform.localPosition = (region.center - Origin) / PixelsPerUnit;
            return part.transform;
        }

        internal static GunArtwork BuildPrefab()
        {
            AssetDatabase.Refresh();
            string path = ArtRoot + "QuadAASideViewGenerated.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Missing approved Quad AA artwork.");
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 2048; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture.width != 1774 || texture.height != 887) throw new InvalidOperationException("Approved artwork dimensions changed; review slice and muzzle coordinates.");
            var root = new GameObject("Quad AA Gun"); var gun = root.AddComponent<GunArtwork>();
            try
            {
                // The body covers the barrel roots as they recoil behind it.
                AddSlice(root.transform,texture,"GeneratedBody",new Rect(0,0,980,887),75);
                AddSlice(root.transform,texture,"GeneratedLowerShield",new Rect(980,0,100,255),75);
                var barrels = new Transform[4]; var sockets = new Transform[4];
                var effectSockets = new Transform[4];
                float[] rows = { 557,457,357,257 };
                float[] centers = { 601,504,405,304 };
                for (int i = 0; i < 4; i++)
                {
                    barrels[i] = AddSlice(root.transform,texture,"GeneratedBarrel" + (i + 1),new Rect(980,rows[i],794,100),66 + i);
                    sockets[i] = new GameObject("Quad AA muzzle " + (i + 1)).transform;
                    sockets[i].SetParent(barrels[i],false);
                    sockets[i].localPosition = (new Vector2(1643,centers[i]) - new Vector2(1377,rows[i] + 50)) / PixelsPerUnit;
                    // The particle atlas is centered; its flame base is 44% of the
                    // .8-unit MG flash width behind its center. Keep bullets at the tip.
                    effectSockets[i] = new GameObject("Quad AA flame center " + (i + 1)).transform;
                    effectSockets[i].SetParent(sockets[i],false);
                    effectSockets[i].localPosition = Vector3.right * .352f;
                }
                var flash = new GameObject("Quad AA fallback flash").AddComponent<SpriteClipPlayer>();
                flash.transform.SetParent(sockets[0],false); flash.Configure(Array.Empty<Sprite>(),.04f,80);
                gun.Configure(barrels[0],sockets[0],flash,0,.025f); gun.ConfigureBarrels(barrels,sockets);
                gun.ConfigureMuzzleEffects(effectSockets);
                gun.SetIncludesMachineGunReceiver(true);
                return PrefabUtility.SaveAsPrefabAsset(root,PrefabPath).GetComponent<GunArtwork>();
            }
            finally { Object.DestroyImmediate(root); }
        }
        static Sprite Render(GunArtwork prefab, string path, int width, int height, bool firing = false)
        {
            var root = Object.Instantiate(prefab); var camera = new GameObject("Quad reference art camera").AddComponent<Camera>();
            var target = new RenderTexture(width,height,24); var previous = RenderTexture.active;
            try
            {
                root.transform.position = new Vector3(0,1500,0);
                if (firing)
                {
                    root.Aim(new Vector2(1,1));
                    var catalog = AssetDatabase.LoadAssetAtPath<BattleVfxCatalog>("Assets/MegaTanks/Data/Resources/BattleVfx.asset");
                    for (int i = 0; i < 4; i++)
                    {
                        root.SelectBarrel(i);
                        var center = root.Muzzle.Find("Quad AA flame center " + (i + 1));
                        if (center == null || Vector3.Distance(center.localPosition,Vector3.right * .352f) > .001f)
                            throw new Exception("Quad AA flame anchor is not aligned with its barrel.");
                        var effect = Object.Instantiate(catalog.muzzlePrefab,center.position,root.transform.rotation,root.transform);
                        effect.transform.localScale = Vector3.one * (catalog.machineGunMuzzleSize / 1.1f);
                        foreach (var particle in effect.GetComponentsInChildren<ParticleSystem>())
                            particle.Simulate(.02f,false,true,true);
                    }
                }
                foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 30;
                var renderers = root.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.sqrMagnitude > 0).ToArray();
                var bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                camera.orthographic = true; camera.orthographicSize = Mathf.Max(bounds.extents.y,bounds.extents.x / ((float)width / height)) * 1.12f;
                camera.transform.position = bounds.center + Vector3.back * 10; camera.cullingMask = 1 << 30;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear; camera.targetTexture = target; camera.Render();
                RenderTexture.active = target; var pixels = new Texture2D(width,height,TextureFormat.RGBA32,false);
                pixels.ReadPixels(new Rect(0,0,width,height),0,0); pixels.Apply(); File.WriteAllBytes(path,pixels.EncodeToPNG()); Object.DestroyImmediate(pixels);
                if (!path.StartsWith("Assets/",StringComparison.Ordinal)) return null;
                AssetDatabase.ImportAsset(path); var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            finally { RenderTexture.active = previous; camera.targetTexture = null; target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(root.gameObject); }
        }

        public static void BuildAndAudit()
        {
            Install();
            Directory.CreateDirectory("Checks/QuadAAArt");
            Render(AssetDatabase.LoadAssetAtPath<GunArtwork>(PrefabPath),"Checks/QuadAAArt/MuzzleAlignment.png",1024,768,true);
            AAWeaponAudit.Run();
        }
    }
}

