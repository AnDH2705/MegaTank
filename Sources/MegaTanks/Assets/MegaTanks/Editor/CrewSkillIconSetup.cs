using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace MegaTanks.Editor
{
    public static class CrewSkillIconSetup
    {
        const string Folder="Assets/MegaTanks/Art/UI/CrewSkills/";
        [MenuItem("MegaTanks/UI/Apply Crew Skill Icons")]
        public static void Apply()
        {
            int count=0;
            foreach(string file in Directory.GetFiles("Assets/MegaTanks/Data/Crew","*.asset"))
            {
                var member=AssetDatabase.LoadAssetAtPath<CrewDefinition>(file.Replace('\\','/'));if(member==null)continue;
                string name=Path.GetFileNameWithoutExtension(file);var icons=new Sprite[3];
                for(int i=0;i<3;i++)
                {
                    string path=Folder+name+"-"+(i+1)+".png";
                    if(!File.Exists(path))throw new InvalidOperationException("Missing crew skill icon: "+path);
                    AssetDatabase.ImportAsset(path);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                    importer.mipmapEnabled=false;importer.maxTextureSize=256;importer.textureCompression=TextureImporterCompression.Uncompressed;
                    importer.filterMode=FilterMode.Bilinear;importer.alphaIsTransparency=false;
                    var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();icons[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if(icons[i]==null||Mathf.Abs(icons[i].rect.width-icons[i].rect.height)>1)throw new InvalidOperationException("Invalid square crew skill sprite: "+path);
                    count++;
                }
                member.skillIcons=icons;EditorUtility.SetDirty(member);AssetDatabase.SaveAssetIfDirty(member);
            }
            Debug.Log("CREW_SKILL_ICON_SETUP_PASS: "+count+" character-specific skill icons assigned.");
        }
        public static void ApplyAndCheck(){Apply();CrewSkillIconAudit.Run();}
    }
}
