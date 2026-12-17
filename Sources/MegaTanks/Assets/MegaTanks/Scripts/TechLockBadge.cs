using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // A small mesh padlock avoids relying on font glyphs for locked technology tiles.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TechLockBadge : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;
                Vector2 center=new Vector2(r.center.x,r.yMin+r.height*.55f);
                Quad(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r.width*.31f,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r.width*.31f,
                    center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r.width*.17f,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r.width*.17f,new Color(.09f,.08f,.06f));
            }
            Box(vh,r.xMin,r.yMin,r.width,r.height*.63f,new Color(.06f,.055f,.04f));
            Box(vh,r.xMin+3,r.yMin+3,r.width-6,r.height*.63f-6,new Color(.87f,.84f,.72f));
            Box(vh,r.center.x-2,r.yMin+r.height*.16f,4,r.height*.25f,new Color(.08f,.07f,.05f));
        }
        static void Box(VertexHelper v,float x,float y,float w,float h,Color c)=>Quad(v,new Vector2(x,y),new Vector2(x,y+h),new Vector2(x+w,y+h),new Vector2(x+w,y),c);
        static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {int s=v.currentVertCount;v.AddVert(a,color,Vector2.zero);v.AddVert(b,color,Vector2.zero);v.AddVert(c,color,Vector2.zero);v.AddVert(d,color,Vector2.zero);v.AddTriangle(s,s+1,s+2);v.AddTriangle(s,s+2,s+3);}
    }
}
