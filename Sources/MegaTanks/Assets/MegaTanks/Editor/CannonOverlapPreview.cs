using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class CannonOverlapPreview
    {
        public static void Run()
        {
            Directory.CreateDirectory("Checks/CannonOverlap");
            foreach(string path in new[]{TankArtImporter.PrefabPath,HeavyTankSetup.PrefabPath})
            foreach(float angle in new[]{-55f,0f,55f})
            {
                var scene=EditorSceneManager.NewPreviewScene();
                try
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                    var gun=root.GetComponent<TankArtwork>().MainGun;
                    gun.ResetVisual();gun.Aim(Quaternion.Euler(0,0,angle)*Vector2.right);
                    var cameraObject=new GameObject("Cannon detail camera");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,scene);
                    var camera=cameraObject.AddComponent<Camera>();camera.scene=scene;camera.orthographic=true;camera.orthographicSize=1.2f;camera.aspect=1.25f;
                    camera.transform.position=gun.transform.position+new Vector3(.3f,0,-10);
                    camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.3f,.36f,.43f);
                    var target=RenderTexture.GetTemporary(750,600,24);var previous=RenderTexture.active;
                    try
                    {
                        camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                        var image=new Texture2D(750,600,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,750,600),0,0);image.Apply();
                        File.WriteAllBytes("Checks/CannonOverlap/"+prefab.name+"-"+angle+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
                    }
                    finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
                }
                finally{EditorSceneManager.ClosePreviewScene(scene);}
            }
            Debug.Log("CANNON_OVERLAP_PREVIEW_OK: both tanks at -55, 0 and +55 degrees. "+Path.GetFullPath("Checks/CannonOverlap"));
        }
    }
}
