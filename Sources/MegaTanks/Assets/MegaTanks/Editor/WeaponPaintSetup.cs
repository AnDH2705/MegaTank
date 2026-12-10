using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class WeaponPaintSetup
    {
        public const string Root = "Assets/MegaTanks/Art/Weapons/Paint/";
        public static readonly string[] TankPaths = {
            "Assets/MegaTanks/Prefabs/TankCutaway.prefab", "Assets/MegaTanks/Prefabs/HeavyTank.prefab" };

        [MenuItem("MegaTanks/Art/Install Weapon Paint Masks")]
        public static void Install() => Install(false);

        [MenuItem("MegaTanks/Art/Regenerate Weapon Paint Masks")]
        public static void Regenerate() => Install(true);

        static void Install(bool regenerate)
        {
            Directory.CreateDirectory(Root); AssetDatabase.Refresh();
            Palette("Green", new Color(.12f,.15f,.045f), new Color(.43f,.46f,.22f), new Color(.9f,.9f,.58f));
            Palette("Blue", new Color(.005f,.025f,.17f), new Color(.015f,.32f,.83f), new Color(.48f,.96f,1));
            Palette("Red", new Color(.17f,.014f,.025f), new Color(.72f,.07f,.09f), new Color(1,.57f,.4f));
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "MaskedPaint.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("MegaTanks/Masked Sprite Paint"));
                AssetDatabase.CreateAsset(material, Root + "MaskedPaint.mat");
            }
            for (int i = 0; i < TankPaths.Length; i++)
            {
                var tank = PrefabUtility.LoadPrefabContents(TankPaths[i]);
                try
                {
                    var art = tank.GetComponent<TankArtwork>();
                    foreach (var sprite in tank.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        Vector2[] polygon = null; Vector4[] holes = Array.Empty<Vector4>();
                        // Hand-selected surface boundaries in normalized image coordinates,
                        // measured from the top left. These never select by source hue.
                        switch (sprite.name)
                        {
                            case "08_main_gun_barrel":
                                // The complete cannon is painted, including its collar and rim.
                                polygon = Points(-1,-1, 2,-1, 2,2, -1,2); break;
                            case "06_main_cannon_barrel":
                                // This handmade barrel belongs only to the heavy tank and stays blue.
                                var fixedPaint = sprite.GetComponent<WeaponPaintMask>();
                                if (fixedPaint != null)
                                {
                                    var original = fixedPaint.unpaintedMaterial;
                                    Object.DestroyImmediate(fixedPaint);
                                    if (original != null) sprite.sharedMaterial = original;
                                }
                                continue;
                            case "35_roof_gun_receiver":
                                polygon = Points(.06f,.31f, .97f,.31f, .99f,1, .03f,1); break;
                            case "08_roof_machine_gun":
                                polygon = Points(.23f,.30f, .58f,.30f, .58f,.81f, .23f,.81f); break;
                            case "09_mortar_barrel":
                                // The entire tube inherits paint; the brass muzzle lip stays metal.
                                float lip = i == 0 ? .17f : .225f;
                                polygon = Points(-1,lip, 2,lip, 2,2, -1,2);
                                if (i == 0) holes = new[] {
                                    new Vector4(.215f,.307f,.033f,.012f),
                                    new Vector4(.76f,.307f,.033f,.012f),
                                    new Vector4(.30f,.914f,.033f,.012f) };
                                break;
                        }
                        if (polygon == null) continue;
                        var paint = sprite.GetComponent<WeaponPaintMask>();
                        if (paint == null) { paint = sprite.gameObject.AddComponent<WeaponPaintMask>(); paint.unpaintedMaterial = sprite.sharedMaterial; }
                        string maskName = sprite.name == "09_mortar_barrel" ? (i == 0 ? "Medium_" : "Heavy_") + sprite.name : sprite.name;
                        string maskPath = Root + maskName + "_Mask.png";
                        // Reinstall preserves any artist edits to existing masks.
                        if (regenerate || !File.Exists(maskPath)) CreateMask(sprite.sprite.texture, polygon, holes, maskPath);
                        paint.mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
                        paint.paintMaterial = material;
                        paint.shadeRange = i == 0 ? new Vector2(.10f,.86f) : new Vector2(.025f,.65f);
                    }
                    art.SetPaintPalette(AssetDatabase.LoadAssetAtPath<TankPaintPalette>(Root + (i == 0 ? "Green" : "Blue") + ".asset"));
                    PrefabUtility.SaveAsPrefabAsset(tank, TankPaths[i]);
                }
                finally { PrefabUtility.UnloadPrefabContents(tank); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("WEAPON_PAINT_SETUP_OK: cannon/MG/mortar paint coverage; handmade heavy cannon retains its original blue artwork.");
        }
        static void Palette(string name, Color shadow, Color middle, Color highlight)
        {
            string path = Root + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<TankPaintPalette>(path) != null) return;
            var palette = ScriptableObject.CreateInstance<TankPaintPalette>();
            palette.shadow = shadow; palette.midtone = middle; palette.highlight = highlight;
            AssetDatabase.CreateAsset(palette, path);
        }
        static Vector2[] Points(params float[] values)
            => Enumerable.Range(0, values.Length / 2).Select(i => new Vector2(values[i*2], values[i*2+1])).ToArray();
        static bool Inside(Vector2 p, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                if ((polygon[i].y > p.y) != (polygon[j].y > p.y)
                    && p.x < (polygon[j].x - polygon[i].x) * (p.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                    inside = !inside;
            return inside;
        }
        static void CreateMask(Texture2D source, Vector2[] polygon, Vector4[] holes, string path)
        {
            var mask = new Texture2D(source.width, source.height, TextureFormat.RGB24, false, true);
            var pixels = new Color32[source.width * source.height];
            for (int y = 0; y < source.height; y++) for (int x = 0; x < source.width; x++)
            {
                int coverage = 0;
                for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                {
                    var p = new Vector2((x + .25f + sx*.5f) / source.width, 1 - (y + .25f + sy*.5f) / source.height);
                    bool selected = Inside(p, polygon);
                    // Explicit ellipses protect the slots and fasteners independently of hue.
                    foreach (var hole in holes)
                        if (new Vector2((p.x-hole.x)/hole.z, (p.y-hole.y)/hole.w).sqrMagnitude < 1) selected = false;
                    if (selected) coverage++;
                }
                byte value = (byte)(coverage * 255 / 4);
                pixels[y*source.width+x] = new Color32(value,value,value,255);
            }
            mask.SetPixels32(pixels); mask.Apply(); File.WriteAllBytes(path, mask.EncodeToPNG()); Object.DestroyImmediate(mask);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = false;
            importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.isReadable = true;
            importer.SaveAndReimport();
        }
    }
}
