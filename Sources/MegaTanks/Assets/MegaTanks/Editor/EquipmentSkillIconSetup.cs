using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace MegaTanks.Editor
{
    public static class EquipmentSkillIconSetup
    {
        const string Folder="Assets/MegaTanks/Art/UI/EquipmentSkills/";
        [MenuItem("MegaTanks/UI/Apply Equipment Skill Icons")]
        public static void Apply()
        {
            int count=0;
            foreach(string category in new[]{"Weapons","Armor","Accessories"})
            foreach(string file in Directory.GetFiles("Assets/MegaTanks/Data/"+category,"*.asset"))
            {
                var item=AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(file.Replace('\\','/'));if(item==null)continue;
                string name=Path.GetFileNameWithoutExtension(file);var icons=new Sprite[3];
                for(int i=0;i<3;i++)
                {
                    string path=Folder+name+"-"+(i+1)+".png";
                    if(!File.Exists(path))throw new InvalidOperationException("Missing skill icon: "+path);
                    AssetDatabase.ImportAsset(path);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                    importer.mipmapEnabled=false;importer.maxTextureSize=256;importer.textureCompression=TextureImporterCompression.Uncompressed;
                    importer.filterMode=FilterMode.Bilinear;importer.alphaIsTransparency=false;
                    var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();icons[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if(icons[i]==null||Mathf.Abs(icons[i].rect.width-icons[i].rect.height)>1)throw new InvalidOperationException("Invalid square skill sprite: "+path);
                    count++;
                }
                item.skillIcons=icons;EditorUtility.SetDirty(item);
            }
            AssetDatabase.SaveAssets();Debug.Log("EQUIPMENT_SKILL_ICON_SETUP_PASS: "+count+" item-specific skill icons assigned.");
        }
        public static void ApplyAndCheck(){Apply();EquipmentSkillIconAudit.Run();}
    }
}
