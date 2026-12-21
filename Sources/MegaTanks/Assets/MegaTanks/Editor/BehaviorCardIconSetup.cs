using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class BehaviorCardIconSetup
    {
        public const string Folder = "Assets/MegaTanks/Art/Cards/Legendary/";
        public static Sprite Load(CardBehavior behavior) => AssetDatabase.LoadAssetAtPath<Sprite>(Folder+behavior+".png");

        [MenuItem("MegaTanks/Cards/Import Legendary Behavior Icons")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            var catalog=AssetDatabase.LoadAssetAtPath<CardCatalog>(CardDataImporter.CatalogPath);
            var cards=catalog.cards.Where(c=>c.effect==CardEffect.WeaponBehavior).ToArray();
            if(cards.Length!=10)throw new Exception("Expected ten legendary behavior cards.");
            foreach(var card in cards)
            {
                string path=Folder+card.behavior+".png";
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer==null)throw new Exception("Missing legendary card icon: "+path);
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false;
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=512;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.filterMode=FilterMode.Bilinear;
                importer.wrapMode=TextureWrapMode.Clamp;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteAlignment=(int)SpriteAlignment.Center;
                settings.spritePivot=Vector2.one*.5f;
                settings.spriteMeshType=SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                card.art=Load(card.behavior);
                if(card.art==null || !importer.DoesSourceTextureHaveAlpha())throw new Exception("Invalid icon: "+path);
            }
            if(cards.Select(c=>c.art).Distinct().Count()!=10)throw new Exception("Legendary icons must be distinct.");
            catalog.Validate();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            Debug.Log("LEGENDARY_CARD_ICONS_OK: ten unique transparent icons assigned to their matching cards.");
        }
    }
}
