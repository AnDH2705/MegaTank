using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class WeaponPaintAudit
    {
        const string Output = "Checks/WeaponPaint/";
        [MenuItem("MegaTanks/Validate Weapon Paint Masks")]
        public static void Run()
        {
            WeaponPaintSetup.Install();
            RunInstalled();
        }
        public static void RegenerateAndRun()
        {
            WeaponPaintSetup.Regenerate();
            RunInstalled();
        }
        public static void RunInstalled()
        {
            try
            {
                Directory.CreateDirectory(Output);
                var material = AssetDatabase.LoadAssetAtPath<Material>(WeaponPaintSetup.Root + "MaskedPaint.mat");
                Require(material != null && !ShaderUtil.ShaderHasError(material.shader), "Paint shader compiles");
                var sheet = new Texture2D(1024, 1152, TextureFormat.RGBA32, false);
                var mortarSheet = new Texture2D(1024, 384, TextureFormat.RGBA32, false);
                var background = new Color32[1024*1152];
                for (int i=0;i<background.Length;i++) background[i] = new Color32(35,38,46,255);
                sheet.SetPixels32(background);
                int row = 0, protectedPixels = 0, changedPixels = 0;
                foreach (var path in WeaponPaintSetup.TankPaths)
                {
                    var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    try
                    {
                        var art = root.GetComponent<TankArtwork>();
                        var parts = root.GetComponentsInChildren<WeaponPaintMask>(true);
                        bool heavy = path.EndsWith("HeavyTank.prefab", StringComparison.Ordinal);
                        Require(parts.Length == (heavy ? 2 : 3), "Only intended weapons inherit paint on " + path);
                        Array.Sort(parts, (a,b) => PaintOrder(a).CompareTo(PaintOrder(b)));
                        foreach (var paint in parts)
                        {
                            var sprite = paint.GetComponent<SpriteRenderer>();
                            var original = Render(sprite.sprite, paint.unpaintedMaterial, null);
                            bool mortar = sprite.name == "09_mortar_barrel";
                            sheet.SetPixels(0,(5-row)*192,256,192,original.GetPixels());
                            if (mortar) mortarSheet.SetPixels(0,heavy ? 0 : 192,256,192,original.GetPixels());
                            int column = 1;
                            foreach (string name in new[] { "Green", "Blue", "Red" })
                            {
                                var palette = AssetDatabase.LoadAssetAtPath<TankPaintPalette>(WeaponPaintSetup.Root+name+".asset");
                                art.SetPaintPalette(palette);
                                var block = new MaterialPropertyBlock(); sprite.GetPropertyBlock(block);
                                Require(block.GetColor("_PaintMidtone") == palette.midtone, "Tank palette reaches weapon");
                                var painted = Render(sprite.sprite, sprite.sharedMaterial, block);
                                sheet.SetPixels(column*256,(5-row)*192,256,192,painted.GetPixels());
                                if (mortar) mortarSheet.SetPixels(column*256,heavy ? 0 : 192,256,192,painted.GetPixels());
                                if (name == "Red")
                                {
                                    var maskSprite = Sprite.Create(paint.mask, sprite.sprite.rect,
                                        sprite.sprite.pivot / sprite.sprite.rect.size, sprite.sprite.pixelsPerUnit,0,SpriteMeshType.FullRect);
                                    var coverage = Render(maskSprite, paint.unpaintedMaterial, null);
                                    var a = original.GetPixels32(); var b = painted.GetPixels32(); var m = coverage.GetPixels32();
                                    for (int i=0;i<a.Length;i++)
                                    {
                                        Require(Math.Abs(a[i].a-b[i].a)<=1,"Source transparency retained");
                                        int delta = Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b);
                                        bool protectedInterior = m[i].r == 0;
                                        // Exclude the feathered boundary: sub-byte coverage can
                                        // round to zero when the mask is rendered to RGBA8.
                                        int px = i % 256, py = i / 256;
                                        for (int dy=-2;dy<=2 && protectedInterior;dy++) for (int dx=-2;dx<=2;dx++)
                                            if (px+dx>=0 && px+dx<256 && py+dy>=0 && py+dy<192 && m[(py+dy)*256+px+dx].r != 0) protectedInterior = false;
                                        if (protectedInterior && a[i].a > 100) { Require(delta<=3,"Unmasked pixels remain unchanged: " + sprite.sprite.name + " pixel " + i + " original " + a[i] + " painted " + b[i]); protectedPixels++; }
                                        if (m[i].r > 200 && delta > 20 && a[i].a > 100) changedPixels++;
                                    }
                                    Object.DestroyImmediate(coverage); Object.DestroyImmediate(maskSprite);
                                }
                                Object.DestroyImmediate(painted); column++;
                            }
                            // Removing the palette restores the original artwork material.
                            art.SetPaintPalette(null); Require(sprite.sharedMaterial == paint.unpaintedMaterial, "Null palette restores source");
                            Object.DestroyImmediate(original); row++;
                        }
                        if (heavy)
                        {
                            SpriteRenderer fixedCannon = null;
                            foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
                                if (sprite.name == "06_main_cannon_barrel") fixedCannon = sprite;
                            Require(fixedCannon != null && fixedCannon.GetComponent<WeaponPaintMask>() == null,
                                "Handmade heavy cannon has no recoloring component");
                            var original = Render(fixedCannon.sprite, fixedCannon.sharedMaterial, null);
                            sheet.SetPixels(0,(5-row)*192,256,192,original.GetPixels());
                            int column = 1;
                            foreach (string name in new[] { "Green", "Blue", "Red" })
                            {
                                art.SetPaintPalette(AssetDatabase.LoadAssetAtPath<TankPaintPalette>(WeaponPaintSetup.Root+name+".asset"));
                                var painted = Render(fixedCannon.sprite, fixedCannon.sharedMaterial, null);
                                var a = original.GetPixels32(); var b = painted.GetPixels32();
                                for (int i=0;i<a.Length;i++) Require(a[i].Equals(b[i]),"Heavy cannon stays exactly blue for every palette");
                                sheet.SetPixels(column*256,(5-row)*192,256,192,painted.GetPixels());
                                Object.DestroyImmediate(painted); column++;
                            }
                            Object.DestroyImmediate(original); row++;
                        }
                    }
                    finally { Object.DestroyImmediate(root); }
                }
                Require(protectedPixels > 100 && changedPixels > 100, "Visible protected and repainted pixels verified");
                sheet.Apply(); File.WriteAllBytes(Output+"PalettePreview.png",sheet.EncodeToPNG()); Object.DestroyImmediate(sheet);
                mortarSheet.Apply(); File.WriteAllBytes(Output+"MortarPreview.png",mortarSheet.EncodeToPNG()); Object.DestroyImmediate(mortarSheet);
                File.WriteAllText(Output+"Result.txt", "PASS\nShader compiled; five stock weapon masks including both mortars; handmade heavy cannon remains exactly blue under every palette; tank palette propagation; original material fallback; alpha preserved.\n"+
                    protectedPixels+" unmasked rendered pixels unchanged; "+changedPixels+" masked pixels visibly repainted red.\n"+
                    "Preview columns: original, green, blue, red. Rows: medium cannon, medium MG, medium mortar, heavy MG, heavy mortar, heavy cannon. MortarPreview rows: medium mortar, heavy mortar.\n");
                Debug.Log("WEAPON_PAINT_AUDIT_OK");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
        }
        static int PaintOrder(WeaponPaintMask paint) => paint.name == "08_main_gun_barrel" ? 0 : paint.name == "09_mortar_barrel" ? 2 : 1;
        static void Require(bool valid, string message) { if (!valid) throw new Exception(message); }
        static Texture2D Render(Sprite sprite, Material material, MaterialPropertyBlock properties)
        {
            var go = new GameObject("Paint audit sprite"); go.layer = 30;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sharedMaterial = material;
            if (properties != null) renderer.SetPropertyBlock(properties);
            go.transform.position = new Vector3(0,5000,0);
            var camera = new GameObject("Paint audit camera").AddComponent<Camera>();
            var target = new RenderTexture(256,192,24); var previous = RenderTexture.active;
            try
            {
                camera.orthographic = true;
                var bounds = renderer.bounds;
                camera.orthographicSize = Mathf.Max(bounds.extents.y,bounds.extents.x / (256f/192)) * 1.12f;
                camera.transform.position = bounds.center + Vector3.back * 10;
                camera.cullingMask = 1 << 30; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear; camera.targetTexture = target; camera.Render();
                RenderTexture.active = target; var pixels = new Texture2D(256,192,TextureFormat.RGBA32,false);
                pixels.ReadPixels(new Rect(0,0,256,192),0,0); pixels.Apply(); return pixels;
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null; target.Release();
                Object.DestroyImmediate(target); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(go);
            }
        }
    }
}
