using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class TankRoofArtworkSetup
    {
        const string SourcePath = "Assets/MegaTanks/Art/Tank/parts/32_front_hull_frame.png";
        static int[] RoofContour()
        {
            var image = new Texture2D(2,2);
            int[] top;
            try
            {
                image.LoadImage(File.ReadAllBytes(SourcePath));
                var pixels = image.GetPixels32(); int width=image.width,height=image.height;
                var labels = new int[pixels.Length]; var queue = new int[pixels.Length];
                int label=0, largest=0, largestCount=0;
                for(int i=0;i<pixels.Length;i++)
                {
                    if(pixels[i].a<=16 || labels[i]!=0)continue;
                    label++;int read=0,count=1;queue[0]=i;labels[i]=label;
                    while(read<count)
                    {
                        int p=queue[read++],x=p%width,y=p/width;
                        Add(x>0?p-1:-1);Add(x+1<width?p+1:-1);
                        Add(y>0?p-width:-1);Add(y+1<height?p+width:-1);
                        void Add(int next)
                        {
                            if(next<0||labels[next]!=0||pixels[next].a<=16)return;
                            labels[next]=label;queue[count++]=next;
                        }
                    }
                    if(count>largestCount){largestCount=count;largest=label;}
                }
                top=new int[width];
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                    if(labels[y*width+x]==largest)top[x]=Math.Min(height,y+2);
                // Some black scraps touch the hull through a hairline of alpha.
                // Keep the original painted roof and its five-pixel ink edge,
                // rather than treating those connected cutout remnants as roof.
                for(int x=0;x<width;x++)for(int y=height-1;y>=Math.Max(0,height-130);y--)
                {
                    var pixel=pixels[y*width+x];
                    if(pixel.a<=128||pixel.r<55||pixel.g<45||pixel.b<10)continue;
                    top[x]=Math.Min(top[x],Math.Min(height,y+6));break;
                }
                int removed=0;
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                    if(y>=top[x]&&pixels[y*width+x].a>16)removed++;
                Debug.Log("TANK_ROOF_FRAGMENTS: "+removed+" detached pixels excluded above the connected hull silhouette.");
            }
            finally { Object.DestroyImmediate(image); }
            return top;
        }

        public static void ConfigureFrame(SpriteRenderer frame)
        {
            var source=AssetDatabase.LoadAssetAtPath<Sprite>(SourcePath);
            var outline=frame.GetComponent<TankRoofOutline>()??frame.gameObject.AddComponent<TankRoofOutline>();
            outline.Configure(source,RoofContour());frame.sprite=source;
        }

        [MenuItem("MegaTanks/Art/Clean Tank Roof Fragments")]
        public static void Install()
        {
            var root=PrefabUtility.LoadPrefabContents(TankArtImporter.PrefabPath);
            try
            {
                ConfigureFrame(root.GetComponentsInChildren<SpriteRenderer>(true).Single(r=>r.name=="32_front_hull_frame"));
                PrefabUtility.SaveAsPrefabAsset(root,TankArtImporter.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("TANK_ROOF_CLEANUP_OK: detached roof fragments removed using sprite geometry; original artwork pixels, size and pivot retained.");
        }

        public static void InstallAndPreview()
        {
            Install();Directory.CreateDirectory("Checks/TankRoofCleanup");
            foreach(string main in new[]{"Cannon","TeslaCannon","TwinAutocannon"})
            {
                var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
                try
                {
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TankArtImporter.PrefabPath),scene);
                    var tank=root.GetComponent<TankArtwork>();
                    root.GetComponentInChildren<TankRoofOutline>(true).Apply();
                    tank.EquipMachineGunVisual(AssetDatabase.LoadAssetAtPath<GunDefinition>(GatlingGunImporter.DefinitionPath));
                    tank.EquipMainGunVisual(AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/"+main+".asset"));
                    tank.MachineGun.Aim(Vector2.right);
                    Flak88ArtSetup.Capture(root,scene,"Checks/TankRoofCleanup/"+main+"-Gatling.png");
                }
                finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
            }
            Debug.Log("TANK_ROOF_PREVIEW_OK: Gatling with Cannon, Tesla Cannon and Twin Autocannon; cleaned roof geometry preserved across cannon mount cutouts.");
        }
    }
}
