using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class CrewAbilityIconSetup
    {
        const string Path = "Assets/MegaTanks/Art/Crew/ActiveAbilities.png";
        [MenuItem("MegaTanks/Art/Slice crew ability icons")]
        public static void Run()
        {
            string[] names = { "Milo","Flint","Sable","Ember","Bram","Kestrel","Mochi","Wrench",
                "Rivet","Pip","Tess","Jun","Olive","Moss","Fern" };
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            float cell = width / 4f;
#pragma warning disable CS0618
            importer.spritesheet = names.Select((name,i) => new SpriteMetaData {
                name = name, alignment = (int)SpriteAlignment.Center,
                rect = new Rect(Mathf.Round(i%4*cell)+2, Mathf.Round((3-i/4)*cell)+2,
                    Mathf.Floor(cell)-4, Mathf.Floor(cell)-4)
            }).ToArray();
#pragma warning restore CS0618
            importer.SaveAndReimport();
            foreach (var icon in AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>())
            {
                var member = AssetDatabase.LoadAssetAtPath<CrewDefinition>("Assets/MegaTanks/Data/Crew/"+icon.name+".asset");
                member.abilityIcon = icon;
                EditorUtility.SetDirty(member);
                AssetDatabase.SaveAssetIfDirty(member);
            }
            Debug.Log("ABILITY_ICONS_IMPORTED");
        }
    }
}
