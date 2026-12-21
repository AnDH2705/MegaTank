using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class StageVictorySetup
    {
        const string CrestPath="Assets/MegaTanks/Art/UI/Victory/VictoryCrest.png";
        [MenuItem("MegaTanks/Configure Victory Rewards")]
        public static void Install()
        {
            AssetDatabase.ImportAsset(CrestPath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(CrestPath);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            const string path="Assets/MegaTanks/Prefabs/UI/Victory.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var screen=prefab.GetComponent<StageVictoryPresentation>()??prefab.AddComponent<StageVictoryPresentation>();
                screen.victoryCrest=AssetDatabase.LoadAssetAtPath<Sprite>(CrestPath);
                PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            Debug.Log("STAGE_VICTORY_SETUP_PASS");
        }
    }
}
