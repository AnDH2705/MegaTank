using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Tech-only painted metal plates: runtime text stays crisp and all hit boxes stay unchanged.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TechMetalPlate : MaskableGraphic
    {
        public Color face = new Color(.13f,.14f,.16f), rim = new Color(.63f,.59f,.49f);
        public bool bolts;
        public float cut = 14, bevel = 6;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r=rectTransform.rect;
            Layer(vh,r,0,cut,new Color(.025f,.022f,.018f),new Color(.01f,.01f,.015f));
            Layer(vh,r,2,cut-1,Color.Lerp(rim,Color.white,.5f),Color.Lerp(Color.black,rim,.55f));
            Layer(vh,r,5,cut-3,rim,Color.Lerp(Color.black,rim,.63f));
            Layer(vh,r,5+bevel,Mathf.Max(2,cut-bevel),new Color(.025f,.025f,.03f),new Color(.04f,.035f,.025f));
            Layer(vh,r,7+bevel,Mathf.Max(2,cut-bevel-2),Color.Lerp(face,Color.white,.12f),Color.Lerp(Color.black,face,.73f));
            if(!bolts)return;
            float inset=Mathf.Min(22,Mathf.Min(r.width,r.height)*.19f);
            foreach(float x in new[]{r.xMin+inset,r.xMax-inset}) foreach(float y in new[]{r.yMin+inset,r.yMax-inset})
            {
                Disc(vh,new Vector2(x,y),6,new Color(.025f,.02f,.015f));
                Disc(vh,new Vector2(x-1,y+1),4,Color.Lerp(rim,Color.white,.35f));
            }
        }
        static void Layer(VertexHelper vh,Rect r,float inset,float cut,Color top,Color bottom)
        {
            float l=r.xMin+inset,b=r.yMin+inset,t=r.yMax-inset,z=r.xMax-inset;
            if(z<=l||t<=b)return;
            cut=Mathf.Clamp(cut,0,Mathf.Min(z-l,t-b)*.3f);
            Vector2[] p={new Vector2(l+cut,b),new Vector2(l,b+cut),new Vector2(l,t-cut),new Vector2(l+cut,t),new Vector2(z-cut,t),new Vector2(z,t-cut),new Vector2(z,b+cut),new Vector2(z-cut,b)};
            int s=vh.currentVertCount; vh.AddVert(r.center,Color.Lerp(bottom,top,.5f),Vector2.zero);
            foreach(var point in p)vh.AddVert(point,Color.Lerp(bottom,top,Mathf.InverseLerp(b,t,point.y)),Vector2.zero);
            for(int i=0;i<8;i++)vh.AddTriangle(s,s+1+i,s+1+(i+1)%8);
        }
        static void Disc(VertexHelper vh,Vector2 p,float radius,Color color)
        {
            int s=vh.currentVertCount;vh.AddVert(p,color,Vector2.zero);
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6;vh.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,color,Vector2.zero);}
            for(int i=0;i<12;i++)vh.AddTriangle(s,s+1+i,s+1+(i+1)%12);
        }
    }
}
