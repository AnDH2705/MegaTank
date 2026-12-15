using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class GatlingSplitArtSetup
    {
        const string ArtRoot = "Assets/MegaTanks/Art/Weapons/Gatling/";
        public const string BasePath = ArtRoot + "GatlingBase.png";
        public const string GunPath = ArtRoot + "GatlingGun.png";
        const float PixelsPerUnit = 1774f / 3f;
        static readonly Vector2 Foot = new Vector2(510,87);
        static readonly Vector2 SupportPivot = new Vector2(493,417);
        static readonly Vector2 GunPivot = new Vector2(510,387);
        static readonly Vector2 Muzzle = new Vector2(1614.34f,392.054f);

        static Sprite ImportPart(string path, Vector2 anchor)
        {
            AssetDatabase.ImportAsset(path);
            var image = new Texture2D(2,2);
            Rect region;
            try
            {
                image.LoadImage(File.ReadAllBytes(path));
                if(image.width!=1774 || image.height!=887)
                    throw new InvalidOperationException("Review Gatling anchors after changing the source image dimensions.");
                var pixels=image.GetPixels32();int left=image.width,bottom=image.height,right=-1,top=-1;
                for(int y=0;y<image.height;y++)for(int x=0;x<image.width;x++)
                    if(pixels[y*image.width+x].a>16)
                    {left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
                if(right<left)throw new InvalidOperationException("Empty Gatling sprite: "+path);
                left=Math.Max(0,left-3);bottom=Math.Max(0,bottom-3);
                right=Math.Min(image.width-1,right+3);top=Math.Min(image.height-1,top+3);
                region=new Rect(left,bottom,right-left+1,top-bottom+1);
            }
            finally { Object.DestroyImmediate(image); }
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit=PixelsPerUnit;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.spritesheet=new[]{new SpriteMetaData{
                name=Path.GetFileNameWithoutExtension(path),rect=region,alignment=(int)SpriteAlignment.Custom,
                pivot=new Vector2((anchor.x-region.x)/region.width,(anchor.y-region.y)/region.height)
            }};
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
        }

        [MenuItem("MegaTanks/Art/Rebuild Split Gatling Gun")]
        public static void Install()
        {
            var support=ImportPart(BasePath,Foot);var rotatingGun=ImportPart(GunPath,GunPivot);
            var definition=AssetDatabase.LoadAssetAtPath<GunDefinition>(GatlingGunImporter.DefinitionPath);
            string before=JsonUtility.ToJson(definition);
            var root=PrefabUtility.LoadPrefabContents(GatlingGunImporter.PrefabPath);
            try
            {
                var gun=root.GetComponent<GunArtwork>();
                var flash=root.GetComponentInChildren<SpriteClipPlayer>(true);
                flash.transform.SetParent(root.transform,false);
                foreach(var child in root.transform.Cast<Transform>().ToArray())
                    if(child!=flash.transform)Object.DestroyImmediate(child.gameObject);
                var fixedBase=Part(root.transform,"Gatling fixed support",support,65);
                fixedBase.localPosition=Vector3.down*.08f;
                // A little extra bracket height keeps the rear receiver clear at steep elevations.
                fixedBase.localScale=new Vector3(1,1.1f,1);
                var pivot=new GameObject("Gatling gun pivot").transform;pivot.SetParent(root.transform,false);
                pivot.localPosition=Vector3.Scale((SupportPivot-Foot)/PixelsPerUnit,fixedBase.localScale)+fixedBase.localPosition;
                var barrel=Part(pivot,"Gatling rotating gun",rotatingGun,66);
                var muzzle=new GameObject("Gatling muzzle").transform;muzzle.SetParent(barrel,false);
                muzzle.localPosition=(Muzzle-GunPivot)/PixelsPerUnit;
                flash.transform.SetParent(muzzle,false);flash.transform.localPosition=Vector3.zero;
                flash.transform.localRotation=Quaternion.identity;flash.Stop();
                gun.Configure(barrel,muzzle,flash,0,.022222223f);
                gun.ConfigureAimingPart(pivot);gun.ConfigureSecondBarrel(null,null,null);
                gun.ConfigureBarrels(Array.Empty<Transform>(),Array.Empty<Transform>());
                gun.ConfigureMuzzleEffects(Array.Empty<Transform>());gun.SetIncludesMachineGunReceiver(true);
                PrefabUtility.SaveAsPrefabAsset(root,GatlingGunImporter.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            if(JsonUtility.ToJson(definition)!=before)throw new InvalidOperationException("Gatling artwork changed the weapon definition.");
            Debug.Log("GATLING_SPLIT_INSTALLED: fixed pedestal and independently aiming gun; tuning and garage icon retained.");
        }

        static Transform Part(Transform parent,string name,Sprite sprite,int order)
        {
            var renderer=new GameObject(name).AddComponent<SpriteRenderer>();renderer.transform.SetParent(parent,false);
            renderer.sprite=sprite;renderer.sortingOrder=order;return renderer.transform;
        }

        public static void InstallAndAudit()
        {
            Install();Directory.CreateDirectory("Checks/GatlingSplit");
            var definition=AssetDatabase.LoadAssetAtPath<GunDefinition>(GatlingGunImporter.DefinitionPath);
            foreach(string path in new[]{TankArtImporter.PrefabPath,HeavyTankSetup.PrefabPath})
            {
                var scene=EditorSceneManager.NewPreviewScene();
                try
                {
                    var tankObject=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),scene);
                    var tank=tankObject.GetComponent<TankArtwork>();tank.EquipMachineGunVisual(definition);
                    var gun=tank.MachineGun;gun.ResetVisual();
                    var support=gun.transform.Find("Gatling fixed support");var pivot=gun.transform.Find("Gatling gun pivot");
                    Vector3 position=support.position;Quaternion rotation=support.rotation;
                    Require(gun.IncludesMachineGunReceiver,"Old receiver must be hidden");
                    foreach(float angle in new[]{-20f,0f,45f,80f})
                    {
                        var direction=(Vector2)(Quaternion.Euler(0,0,angle)*Vector3.right);gun.Aim(direction);
                        Require(Vector3.Distance(support.position,position)<.0001f&&Quaternion.Angle(support.rotation,rotation)<.001f,"Aiming moved the fixed support");
                        Require(Vector2.Angle(gun.FireDirection,direction)<.02f,"Barrel and projectile direction disagree");
                        var expected=pivot.TransformPoint((Muzzle-GunPivot)/PixelsPerUnit);
                        Require(Vector3.Distance(gun.Muzzle.position,expected)<.0001f,"Muzzle detached from the rotating gun");
                        gun.Fire();
                        Flak88ArtSetup.Capture(tankObject,scene,"Checks/GatlingSplit/"+tankObject.name+"-"+angle+".png");
                    }
                    gun.ResetVisual();
                    Require(Quaternion.Angle(pivot.localRotation,Quaternion.identity)<.001f,"Reset did not return the gun to rest");
                    Require(Vector3.Distance(support.position,position)<.0001f,"Reset moved the fixed support");
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            Debug.Log("GATLING_SPLIT_OK: both tanks, fixed base, four aim angles, aligned muzzle, firing/reset; weapon tuning and icon retained.");
        }
        static void Require(bool value,string message)
        {if(!value)throw new InvalidOperationException(message);}
    }
}
