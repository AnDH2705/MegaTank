using System;
using System.IO;
using System.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class HelicopterEnemySetup
    {
        public const string PropellerId="FlyingEnemyPropeller1",HelicopterId="FlyingEnemyHelicopter1";
        public const string PropellerPath="Assets/MegaTanks/Prefabs/Enemies/FlyingEnemyPropeller1.prefab";
        public const string HelicopterPath="Assets/MegaTanks/Prefabs/Enemies/FlyingEnemyHelicopter1.prefab";
        public const string ArtRoot="Assets/MegaTanks/Art/EnemyVehicles/helicopter/";
        // Explicit one-time migration input. Live content uses PropellerId/PropellerPath.
        const string LegacyPath="Assets/MegaTanks/Prefabs/Enemies/FlyingEnemy1Vehicle.prefab",LegacyId="FlyingEnemy1";
        const float Ppu=600;
        [Serializable] sealed class Layer {public string id,file,parent;public float[] size_px,pivot_canvas_px,pivot_normalized;public int z_order;}
        [Serializable] sealed class Pilot {public float[] socket_px;public float preview_scale;public int draw_order;}
        [Serializable] sealed class Gun {public float[] pivot_px,muzzle_px;public float demo_angle_radians;}
        [Serializable] sealed class Rotor {public float[] pivot_px;public float projection_ratio,opacity;}
        [Serializable] sealed class Rotors {public Rotor main,tail;}
        [Serializable] sealed class Manifest {public float[] origin_px;public Layer[] layers;public Pilot pilot;public Gun gun;public Rotors rotors;}
        static Vector3 Point(float[] p,Manifest m)=>new Vector3((p[0]-m.origin_px[0])/Ppu,(m.origin_px[1]-p[1])/Ppu,0);
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static EnemyStatsProfile RenamePropeller(EnemyDataManager database)
        {
            string beforeGuid=AssetDatabase.AssetPathToGUID(LegacyPath);
            if(!string.IsNullOrEmpty(beforeGuid))
            {
                Require(AssetDatabase.LoadAssetAtPath<GameObject>(PropellerPath)==null,"Both old and new propeller paths exist; refusing to overwrite either prefab.");
                string error=AssetDatabase.MoveAsset(LegacyPath,PropellerPath);Require(string.IsNullOrEmpty(error),error);
                Require(AssetDatabase.AssetPathToGUID(PropellerPath)==beforeGuid,"Propeller rename must preserve its GUID.");
            }
            var root=PrefabUtility.LoadPrefabContents(PropellerPath);
            try
            {
                var profile=root.GetComponent<EnemyStatsProfile>();Require(profile!=null,"Propeller enemy profile missing.");
                root.name=PropellerId;profile.stats.id=PropellerId;PrefabUtility.SaveAsPrefabAsset(root,PropellerPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var serialized=new SerializedObject(database);var legacy=serialized.FindProperty("enemies");
            for(int i=0;i<legacy.arraySize;i++){var id=legacy.GetArrayElementAtIndex(i).FindPropertyRelative("id");if(id.stringValue==LegacyId)id.stringValue=PropellerId;}
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var result=AssetDatabase.LoadAssetAtPath<EnemyStatsProfile>(PropellerPath);
            Require(database.enemyPrefabs.Contains(result),"Existing enemy database reference must survive the rename.");
            if(!string.IsNullOrEmpty(beforeGuid))Debug.Log("PROPELLER_RENAME_OK: preserved GUID "+beforeGuid+" and existing database/stage references.");
            return result;
        }
        static Sprite ImportSprite(Layer layer)
        {
            string path=ArtRoot+layer.file;var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            Require(importer!=null,"Missing supplied helicopter sprite: "+path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=Ppu;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;
            settings.spritePivot=new Vector2(layer.pivot_normalized[0],layer.pivot_normalized[1]);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static SkeletonDataAsset ImportPilot()
        {
            string folder=ArtRoot+"Pilot/";var texture=(TextureImporter)AssetImporter.GetAtPath(folder+"dog-pilot.png");
            texture.textureType=TextureImporterType.Default;texture.alphaIsTransparency=false;texture.mipmapEnabled=false;
            texture.npotScale=TextureImporterNPOTScale.None;texture.textureCompression=TextureImporterCompression.Uncompressed;texture.maxTextureSize=2048;texture.wrapMode=TextureWrapMode.Clamp;texture.SaveAndReimport();
            var skeleton=AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(folder+"dog-pilot_SkeletonData.asset");Require(skeleton!=null,"Spine must import the supplied dog-pilot runtime rig.");
            skeleton.scale=.01f;skeleton.Clear();EditorUtility.SetDirty(skeleton);
            foreach(var atlas in skeleton.atlasAssets)foreach(var material in atlas.Materials)
            {material.shader=Shader.Find("Spine/Skeleton");material.DisableKeyword("_STRAIGHT_ALPHA_INPUT");material.SetFloat("_StraightAlphaInput",0);EditorUtility.SetDirty(material);}
            var data=skeleton.GetSkeletonData(false);Require(data!=null&&data.FindAnimation("sit_drive")!=null&&data.FindAnimation("sit_fire")!=null,"Pilot must contain flying and firing animations.");return skeleton;
        }
        static EnemyStatsProfile BuildHelicopter(EnemyStatsProfile propeller,Manifest manifest,SkeletonDataAsset pilotData)
        {
            var existing=AssetDatabase.LoadAssetAtPath<EnemyStatsProfile>(HelicopterPath);if(existing!=null)return existing;
            var root=new GameObject(HelicopterId);
            try
            {
                var body=new GameObject("Airframe").transform;body.SetParent(root.transform,false);
                var gun=new GameObject("MG aim pivot").transform;gun.SetParent(body,false);gun.localPosition=Point(manifest.gun.pivot_px,manifest);gun.localRotation=Quaternion.Euler(0,0,-manifest.gun.demo_angle_radians*Mathf.Rad2Deg);
                Transform tail=null,projection=null,spin=null;
                foreach(var layer in manifest.layers)
                {
                    Sprite sprite=ImportSprite(layer);Transform parent=body;
                    if(layer.id=="main_rotor")
                    {
                        var anchor=new GameObject("Main rotor anchor").transform;anchor.SetParent(body,false);anchor.localPosition=Point(layer.pivot_canvas_px,manifest);
                        projection=new GameObject("Fixed elliptical rotor projection").transform;projection.SetParent(anchor,false);projection.localScale=new Vector3(1,manifest.rotors.main.projection_ratio,1);
                        spin=new GameObject("Circular texture spin").transform;spin.SetParent(projection,false);parent=spin;
                    }
                    else if(layer.parent=="gun")parent=gun;
                    var part=new GameObject(layer.id).AddComponent<SpriteRenderer>();part.transform.SetParent(parent,false);part.sprite=sprite;part.sortingOrder=layer.z_order;
                    if(layer.id!="main_rotor"&&layer.parent!="gun")part.transform.localPosition=Point(layer.pivot_canvas_px,manifest);
                    float width=layer.size_px[0]/Ppu,height=(layer.id=="main_rotor"?layer.size_px[0]:layer.size_px[1])/Ppu;
                    part.transform.localScale=new Vector3(width/sprite.bounds.size.x,height/sprite.bounds.size.y,1);
                    if(layer.id=="main_rotor")part.color=new Color(1,1,1,manifest.rotors.main.opacity);
                    if(layer.id=="tail_rotor")tail=part.transform;
                }
                var pilot=SkeletonAnimation.NewSkeletonAnimationGameObject(pilotData);pilot.name="Dog pilot Spine";pilot.transform.SetParent(body,false);pilot.UpdateTiming=UpdateTiming.ManualUpdate;
                pilot.AnimationState.SetAnimation(0,"sit_drive",true);pilot.Update(0);pilot.LateUpdate();
                float pilotScale=.5f*manifest.pilot.preview_scale/Ppu/pilotData.scale;pilot.transform.localScale=Vector3.one*pilotScale;
                var seat=pilot.Skeleton.FindBone("seat_anchor");Require(seat!=null,"Pilot seat anchor missing.");
                pilot.transform.localPosition=Point(manifest.pilot.socket_px,manifest)-new Vector3(seat.WorldX,seat.WorldY,0)*pilotScale;
                pilot.GetComponent<MeshRenderer>().sortingOrder=manifest.pilot.draw_order;
                var muzzle=new GameObject("Helicopter MG muzzle").transform;muzzle.SetParent(gun,false);muzzle.localPosition=Point(manifest.gun.muzzle_px,manifest)-Point(manifest.gun.pivot_px,manifest);
                var art=root.AddComponent<EnemyVehicleArtwork>();art.Configure(muzzle,Array.Empty<Transform>(),null,Array.Empty<Sprite>(),false);
                root.AddComponent<HelicopterArtwork>().Configure(body,projection,spin,tail,gun,pilot,muzzle.localPosition);
                var stats=propeller.stats.Copy();stats.id=HelicopterId;stats.artworkPrefab=art;stats.kind=EnemyKind.Flyer;stats.weapon.type=EnemyWeaponType.MachineGun;
                root.AddComponent<EnemyStatsProfile>().stats=stats;PrefabUtility.SaveAsPrefabAsset(root,HelicopterPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            return AssetDatabase.LoadAssetAtPath<EnemyStatsProfile>(HelicopterPath);
        }
        [MenuItem("MegaTanks/Configure Helicopter and Rename Propeller Enemy")]
        public static void Install()
        {
            AssetDatabase.Refresh();var database=AssetDatabase.LoadAssetAtPath<EnemyDataManager>(EnemyDataSetup.AssetPath);
            var propeller=RenamePropeller(database);var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtRoot+"metadata/parts_manifest.json"));
            var helicopter=BuildHelicopter(propeller,manifest,ImportPilot());
            database.enemyPrefabs=database.enemyPrefabs.Concat(new[]{helicopter}).Distinct().ToArray();EditorUtility.SetDirty(database);
            int stages=0;
            foreach(string guid in AssetDatabase.FindAssets("t:StageDefinition",new[]{"Assets/MegaTanks/Data/Stages"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);var stage=AssetDatabase.LoadAssetAtPath<StageDefinition>(path);
                if(!(stage.spawnableEnemies?.Contains(propeller)??false))continue;
                Require(AssetDatabase.GetDependencies(path).Contains(PropellerPath),"Stage reference must still resolve to the renamed propeller prefab: "+path);
                if(!stage.spawnableEnemies.Contains(helicopter)){stage.spawnableEnemies=stage.spawnableEnemies.Concat(new[]{helicopter}).ToArray();EditorUtility.SetDirty(stage);stages++;}
            }
            AssetDatabase.SaveAssets();Debug.Log("HELICOPTER_SETUP_OK: "+PropellerId+" GUID-preserving rename, "+HelicopterId+" layered art, original animated pilot, projected rotor blur, aimed MG and "+stages+" stage rosters updated.");
        }
    }
}
