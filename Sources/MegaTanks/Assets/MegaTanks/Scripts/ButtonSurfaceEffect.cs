using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    // Mesh-only motion keeps hit boxes, layout groups, slot positions and raycasts stable.
    public sealed class ButtonSurfaceEffect : BaseMeshEffect,IMaterialModifier
    {
        public static Material DisabledMaterial;
        public ButtonClickFeedback Owner;
        public bool Surface;
        Material gray,sourceMaterial;
        bool wasDisabled;
        readonly List<UIVertex> vertices=new List<UIVertex>();
        public void Refresh()
        {
            if(graphic==null)return;graphic.SetVerticesDirty();
            bool off=Owner!=null&&Owner.Disabled;if(off!=wasDisabled){wasDisabled=off;graphic.SetMaterialDirty();}
        }
        public Material GetModifiedMaterial(Material original)
        {
            if(!IsActive()||Owner==null||!Owner.Disabled||DisabledMaterial==null)return original;
            if(original.shader==DisabledMaterial.shader)return original;
            if(gray==null||sourceMaterial!=original)
            {
                if(gray!=null)Destroy(gray);gray=new Material(DisabledMaterial){hideFlags=HideFlags.HideAndDontSave};
                gray.CopyPropertiesFromMaterial(original);sourceMaterial=original;
            }
            return gray;
        }
        protected override void OnDestroy(){if(gray!=null)Destroy(gray);base.OnDestroy();}
        public override void ModifyMesh(VertexHelper helper)
        {
            if(!IsActive()||Owner==null)return;
            vertices.Clear();helper.GetUIVertexStream(vertices);helper.Clear();
            float press=Owner.Press,light=Owner.Highlight,depth=Owner.Depth;
            bool disabled=Owner.Disabled;
            var r=((RectTransform)transform).rect;
            if(Surface&&!disabled)
            {
                // Use the original mesh/texture alpha so icon and angled-button shadows retain their silhouette.
                for(int i=0;i<vertices.Count;i++)
                {
                    var shadow=vertices[i];shadow.position.y-=depth*(1.35f-.9f*press);
                    shadow.color=new Color(0,0,0,((Color)shadow.color).a*.65f*(1-.7f*press));
                    helper.AddVert(shadow);
                }
                for(int i=0;i<vertices.Count;i+=3)helper.AddTriangle(i,i+1,i+2);
            }
            int start=helper.currentVertCount;
            if(Surface&&!disabled&&light>.001f)
            {
                foreach(var offset in new[]{Vector2.left,Vector2.right,Vector2.up,Vector2.down})
                {
                    int first=helper.currentVertCount;
                    foreach(var original in vertices)
                    {
                        var edge=original;edge.position+=(Vector3)(offset*.8f);edge.position.y-=press*depth;
                        edge.color=new Color(1,.94f,.72f,((Color)original.color).a*light*.55f);helper.AddVert(edge);
                    }
                    for(int i=0;i<vertices.Count;i+=3)helper.AddTriangle(first+i,first+i+1,first+i+2);
                }
                start=helper.currentVertCount;
            }
            for(int i=0;i<vertices.Count;i++)
            {
                var vertex=vertices[i];var c=(Color)vertex.color;
                vertex.position.y-=press*depth;
                if(disabled)
                {
                    float gray=c.r*.299f+c.g*.587f+c.b*.114f;
                    c=new Color(gray,gray,gray,c.a*.6f);
                }
                else if(Surface)
                {
                    float y=Mathf.InverseLerp(r.yMin,r.yMax,vertex.position.y);
                    float brightness=Mathf.Lerp(.78f,1.12f,y)+light*.13f-press*.08f;
                    c.r=Mathf.Clamp01(c.r*brightness+light*.035f);c.g=Mathf.Clamp01(c.g*brightness+light*.03f);c.b=Mathf.Clamp01(c.b*brightness+light*.02f);
                }
                else if(!(graphic is Text)&&!(graphic is CrewBitmapText))
                {c.r=Mathf.Clamp01(c.r*(1+light*.1f));c.g=Mathf.Clamp01(c.g*(1+light*.1f));c.b=Mathf.Clamp01(c.b*(1+light*.1f));}
                vertex.color=c;helper.AddVert(vertex);
            }
            for(int i=0;i<vertices.Count;i+=3)helper.AddTriangle(start+i,start+i+1,start+i+2);
        }
    }
}
