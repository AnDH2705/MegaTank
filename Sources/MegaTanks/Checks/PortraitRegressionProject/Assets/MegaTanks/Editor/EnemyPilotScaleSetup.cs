using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class EnemyPilotScaleSetup
    {
        // Match the roughly .55-unit head of the player's 1.15-unit seated driver.
        static readonly string[] Names={"GroundEnemyMGCar","GroundEnemyTankette","FlyingEnemyPropeller1","FlyingEnemyHelicopter1"};
        static readonly float[] Widths={1.8f,2.4f,2.2f,4.8f};
        [MenuItem("MegaTanks/Match Enemy Pilot Sizes")]
        public static void Run()
        {
            foreach(var pair in Names.Select((name,index)=>(name,index)))
            {
                string path="Assets/MegaTanks/Prefabs/Enemies/"+pair.name+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var stats=root.GetComponent<EnemyStatsProfile>().stats;
                    stats.artworkWidth=Widths[pair.index];
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();Preview();
        }
        public static void Preview()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var driver=AssetDatabase.LoadAllAssetsAtPath("Assets/MegaTanks/Art/UI/Crew/Equipped/Olive-equipped.png").OfType<Sprite>().Single();
                for(int i=0;i<Names.Length;i++)
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MegaTanks/Prefabs/Enemies/"+Names[i]+".prefab");
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                    var pilot=root.GetComponent<HelicopterArtwork>()?.Pilot;
                    if(pilot!=null){pilot.Initialize(false);pilot.AnimationState.SetAnimation(0,"sit_drive",true);pilot.Update(0);pilot.LateUpdate();}
                    var renderers=root.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
                    foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    float width=root.GetComponent<EnemyStatsProfile>().stats.ScaledArtworkWidth;
                    root.transform.localScale=Vector3.one*(width/bounds.size.x);
                    bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    root.transform.position=new Vector3(1-bounds.center.x,3.6f-i*2.8f-bounds.max.y,0);
                    var reference=new GameObject("Player driver reference");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(reference,scene);
                    var sprite=reference.AddComponent<SpriteRenderer>();sprite.sprite=driver;
                    reference.transform.localScale=Vector3.one*(1.15f/Mathf.Max(driver.bounds.size.x,driver.bounds.size.y));
                    reference.transform.position=new Vector3(-4,3.6f-i*2.8f-.575f,0);
                    Debug.Log("PILOT_SCALE: "+Names[i]+" width="+width);
                }
                var obj=new GameObject("Comparison camera");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obj,scene);
                var camera=obj.AddComponent<Camera>();camera.scene=scene;camera.orthographic=true;camera.orthographicSize=6.4f;
                camera.aspect=1.25f;camera.transform.position=new Vector3(0,-1.8f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.14f,.17f,.21f);
                var target=RenderTexture.GetTemporary(1600,1280,24);var previous=RenderTexture.active;
                try
                {
                    camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                    var image=new Texture2D(1600,1280,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1600,1280),0,0);image.Apply();
                    Directory.CreateDirectory("Checks/EnemyPilotScale");File.WriteAllBytes("Checks/EnemyPilotScale/Comparison.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
                }
                finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
                Debug.Log("PILOT_SCALE_OK: "+Path.GetFullPath("Checks/EnemyPilotScale/Comparison.png"));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
