using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PopupMetalFrame : MaskableGraphic
    {
        public bool gold, bolts=true;
        public bool rectangular;
        void LateUpdate()
        {var button=transform.parent!=null?transform.parent.GetComponent<Button>():null;canvasRenderer.SetAlpha(button!=null&&!button.IsInteractable()&&GetComponent<ButtonSurfaceEffect>()==null?.45f:1f);}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;bool button=transform.parent!=null&&transform.parent.GetComponent<Button>()!=null;
            float unit=rectangular?1f:button?Mathf.Clamp(Mathf.Min(r.width,r.height)/100f,.65f,1.8f):Mathf.Clamp(Mathf.Min(r.width,r.height)/240f,.35f,2f);
            Layer(mesh,r,0,rectangular?0:18*unit,new Color(.025f,.025f,.03f));
            Layer(mesh,r,3*unit,rectangular?0:16*unit,gold?new Color(1,.73f,.1f):new Color(.72f,.68f,.57f));
            Layer(mesh,r,7*unit,rectangular?0:13*unit,gold?new Color(.55f,.31f,.06f):new Color(.21f,.23f,.26f));
            Layer(mesh,r,12*unit,rectangular?0:10*unit,gold?new Color(1,.77f,.08f):new Color(.13f,.15f,.18f));
            if(!bolts)return;
            float inset=22*unit;
            foreach(float x in new[]{r.xMin+inset,r.xMax-inset})foreach(float y in new[]{r.yMin+inset,r.yMax-inset})
            {Disc(mesh,new Vector2(x,y),7*unit,new Color(.03f,.03f,.035f));Disc(mesh,new Vector2(x-1,y+1),5*unit,new Color(.57f,.55f,.48f));}
        }
        static void Layer(VertexHelper m,Rect r,float inset,float cut,Color c)
        {
            float l=r.xMin+inset,b=r.yMin+inset,t=r.yMax-inset,z=r.xMax-inset;
            cut=Mathf.Min(cut,Mathf.Min(z-l,t-b)*.25f);int start=m.currentVertCount;
            Vector2[] points={new Vector2(l+cut,b),new Vector2(l,b+cut),new Vector2(l,t-cut),new Vector2(l+cut,t),new Vector2(z-cut,t),new Vector2(z,t-cut),new Vector2(z,b+cut),new Vector2(z-cut,b)};
            m.AddVert(r.center,c,Vector2.zero);foreach(var p in points)m.AddVert(p,c,Vector2.zero);
            for(int i=0;i<8;i++)m.AddTriangle(start,start+1+i,start+1+(i+1)%8);
        }
        static void Disc(VertexHelper m,Vector2 p,float radius,Color c)
        {int s=m.currentVertCount;m.AddVert(p,c,Vector2.zero);for(int i=0;i<12;i++){float a=i*Mathf.PI/6;m.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,c,Vector2.zero);}for(int i=0;i<12;i++)m.AddTriangle(s,s+1+i,s+1+(i+1)%12);}
    }
}
