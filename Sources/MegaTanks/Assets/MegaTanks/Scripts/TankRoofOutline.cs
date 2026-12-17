using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    // Render the source frame inside its painted roof silhouette, excluding cutout scraps.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TankRoofOutline : MonoBehaviour
    {
        [SerializeField] Sprite source;
        [SerializeField] int[] roof;
        Mesh mesh;
        MeshRenderer display;
        bool cutout;
        Rect cut;

        public void Configure(Sprite original,int[] contour) { source=original;roof=contour; }
        void OnEnable()=>Apply();
        void OnDisable(){if(display!=null)display.enabled=false;}

        public void SetCannonCutout(bool enabled,Rect region)
        {
            bool changed=cutout!=enabled||cut!=region;
            cutout=enabled;cut=region;
            if(mesh==null)Apply();else if(changed)BuildMesh();
        }

        public void Apply()
        {
            if(source==null||roof==null||roof.Length==0)return;
            var original=GetComponent<SpriteRenderer>();
            if(mesh==null)
            {
                var part=new GameObject("Clean hull frame");part.layer=gameObject.layer;
                part.transform.SetParent(transform,false);
                mesh=new Mesh{name="Clean hull frame"};part.AddComponent<MeshFilter>().sharedMesh=mesh;
                display=part.AddComponent<MeshRenderer>();display.sharedMaterial=original.sharedMaterial;
                display.sortingLayerID=original.sortingLayerID;display.sortingOrder=original.sortingOrder;
                var properties=new MaterialPropertyBlock();original.GetPropertyBlock(properties);
                properties.SetTexture("_MainTex",source.texture);display.SetPropertyBlock(properties);
                BuildMesh();
            }
            original.enabled=false;display.enabled=true;
        }

        void BuildMesh()
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            var colors=new List<Color>();var color=GetComponent<SpriteRenderer>().color;
            for(int x=0;x<roof.Length;)
            {
                int end=x+1;while(end<roof.Length&&roof[end]==roof[x])end++;
                if(roof[x]>0)
                {
                    if(!cutout||end<=cut.xMin||x>=cut.xMax)Quad(x,end,0,roof[x]);
                    else
                    {
                        Quad(x,Mathf.Min(end,cut.xMin),0,roof[x]);
                        Quad(Mathf.Max(x,cut.xMax),end,0,roof[x]);
                        float left=Mathf.Max(x,cut.xMin),right=Mathf.Min(end,cut.xMax);
                        Quad(left,right,0,Mathf.Min(roof[x],cut.yMin));
                        Quad(left,right,Mathf.Max(0,cut.yMax),roof[x]);
                    }
                }
                x=end;
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();

            void Quad(float left,float right,float bottom,float top)
            {
                if(right<=left||top<=bottom)return;
                int start=vertices.Count;
                Point(left,bottom);Point(left,top);Point(right,top);Point(right,bottom);
                triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
                triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
            }
            void Point(float x,float y)
            {
                Vector2 pixel=new Vector2(x,y);
                vertices.Add((pixel-source.pivot)/source.pixelsPerUnit);
                uv.Add(new Vector2((pixel.x+source.rect.x)/source.texture.width,(pixel.y+source.rect.y)/source.texture.height));
                colors.Add(color);
            }
        }

        void OnDestroy()
        {if(mesh!=null){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
    }
}