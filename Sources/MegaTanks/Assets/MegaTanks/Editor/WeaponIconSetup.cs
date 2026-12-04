using System;
using UnityEditor;
using UnityEngine;
namespace MegaTanks.Editor
{
    public static class WeaponIconSetup
    {
        [MenuItem("MegaTanks/UI/Apply Painted Weapon Icons")]
        public static void Apply()
        {
            foreach(string name in new[]{"MachineGun","Mortar"})
            {
                string path="Assets/MegaTanks/Art/UI/WeaponIcons/"+name+".png";
                AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=512;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if(sprite==null)throw new InvalidOperationException("Missing generated sprite "+name);
                var definition=AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/MegaTanks/Data/Weapons/"+name+".asset");
                definition.icon=sprite;EditorUtility.SetDirty(definition);
                var pixels=new Texture2D(2,2);pixels.LoadImage(System.IO.File.ReadAllBytes(path));
                if(pixels.GetPixel(0,0).a!=0)throw new InvalidOperationException("Icon needs a transparent background.");
                UnityEngine.Object.DestroyImmediate(pixels);
            }
            AssetDatabase.SaveAssets();Debug.Log("PAINTED_WEAPON_ICONS_PASS: MG and mortar sprite imports, transparent backgrounds and definition bindings.");
        }
        public static void ApplyAndCheck(){Apply();PopupStyleAudit.Run();}
    }
}
