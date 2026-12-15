using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Shared presentation only; progression and availability remain owned by the game models.
    public static class LoadoutUI
    {
        public static readonly Color Ink = new Color(.96f,.95f,.9f);
        public static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var found=parent.Find(name) as RectTransform;
            var r=found!=null?found:new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            if(found==null)r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        public static CrewBitmapText Label(Transform parent,string name,CrewBitmapText font,string value,float x,float y,float w,float h,float size)
        {
            var r=Rect(parent,name,x,y,w,h);var t=r.GetComponent<CrewBitmapText>()??r.gameObject.AddComponent<CrewBitmapText>();
            t.atlas=font.atlas;t.metrics=font.metrics;t.fontSize=size;t.color=Ink;t.raycastTarget=false;t.Value=value;return t;
        }
        public static Image Icon(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
        {
            var r=Rect(parent,name,x,y,w,h);var image=r.GetComponent<Image>()??r.gameObject.AddComponent<Image>();
            image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        public static void ActionCost(Button button,CrewBitmapText label,CrewBitmapText font,Sprite icon,int required,string action,string reason)
        {
            float width=((RectTransform)button.transform).rect.width;
            label.Value=string.IsNullOrEmpty(reason)?action:reason;label.fontSize=width>100?11:9;
            label.color=button.interactable?new Color(.12f,.1f,.05f):Ink;
            Rect(button.transform,label.name,4,3,width-8,15);
            string amount=required>0?required.ToString("N0"):"";
            const float size=11,iconSize=13,gap=3;
            float textWidth=0;
            var metrics=JsonUtility.FromJson<CrewBitmapText.Metrics>(font.metrics.text);
            foreach(char c in amount)foreach(var glyph in metrics.glyphs)if(glyph.code==c){textWidth+=glyph.advance*size/64;break;}
            float iconWidth=icon!=null?iconSize+gap:0;
            float scale=Mathf.Min(1,(width-12)/Mathf.Max(1,textWidth+iconWidth));
            float left=(width-(textWidth+iconWidth)*scale)*.5f;
            var cost=Label(button.transform,"Resource Cost",font,amount,left+iconWidth*scale,19,textWidth*scale,15,size*scale);cost.centered=true;
            cost.color=button.interactable?new Color(.12f,.1f,.05f):Ink;
            Icon(button.transform,"Resource Icon",icon,left,20,iconSize*scale,iconSize*scale).gameObject.SetActive(required>0&&icon!=null);
            cost.gameObject.SetActive(required>0);
            CanvasButtonFeedback.Register(button,true);
        }
        public static void Card(Transform cell,CrewBitmapText font,Sprite art,string name,ProgressionState state,bool supported,bool selected,bool equipped,Material material=null,Image portrait=null)
        {
            const float width=64,height=84;
            var backing=cell.GetComponent<Image>();backing.sprite=null;backing.color=new Color(.10f,.12f,.16f);backing.material=null;
            if(portrait==backing)portrait=null;
            if(portrait==null)portrait=Icon(cell,"Card Art",art,5,7,54,47);
            else Rect(cell,portrait.name,5,7,54,47);
            portrait.sprite=art;portrait.material=material;portrait.color=Color.white;portrait.preserveAspect=true;portrait.raycastTarget=false;
            var plate=Rect(cell,"Card Name Plate",3,57,width-6,24);var bg=plate.GetComponent<Image>()??plate.gameObject.AddComponent<Image>();bg.color=new Color(.065f,.08f,.11f);bg.raycastTarget=false;
            string cardName=name;
            if(name.Length>14)
            {
                int split=-1,distance=int.MaxValue;
                for(int i=0;i<name.Length;i++)if(name[i]==' '&&Mathf.Abs(name.Length-2*i)<distance){split=i;distance=Mathf.Abs(name.Length-2*i);}
                if(split>0)cardName=name.Substring(0,split)+"\n"+name.Substring(split+1);
            }
            var title=Label(cell,"Name",font,cardName,5,58,width-10,21,7);title.centered=true;
            Label(cell,"Card Level",font,supported?"LV."+state.Level:"",5,1,40,9,6);
            var stars=Rect(cell,"Card Stars",7,49,40,7).GetComponent<UIStarStrip>();
            if(stars==null)stars=cell.Find("Card Stars").gameObject.AddComponent<UIStarStrip>();stars.Stars=supported?state.Stars:0;
            var outline=cell.Find("Selected Outline")??cell.Find("Selection");
            if(outline!=null)outline.gameObject.SetActive(false);
            var border=Rect(cell,"Card Selection",0,0,width,height);border.gameObject.SetActive(selected);border.SetAsLastSibling();
            for(int edge=0;edge<4;edge++)
            {
                var line=Icon(border,"Edge "+edge,null,edge==1?width-1:0,edge==3?height-1:0,edge<2?1:width,edge<2?height:1);
                line.color=new Color(.3f,1,.15f);
            }
            var tick=cell.Find("Equipped Tick");
            if(tick!=null){Rect(cell,tick.name,width-17,39,15,15);tick.gameObject.SetActive(equipped);tick.SetAsLastSibling();}
            title.transform.SetAsLastSibling();
            CanvasButtonFeedback.Register(cell.GetComponent<Button>(),true);
        }
        public static void Grid(ScrollRect scroll)
        {
            var grid=scroll.content.GetComponent<GridLayoutGroup>()??scroll.content.gameObject.AddComponent<GridLayoutGroup>();
            Rect(scroll.transform.parent,scroll.name,560,60,210,366);
            var viewport=scroll.viewport!=null?scroll.viewport:(RectTransform)scroll.transform;
            if(viewport.GetComponent<RectMask2D>()==null)viewport.gameObject.AddComponent<RectMask2D>();
            grid.cellSize=new Vector2(64,84);grid.spacing=new Vector2(4,7);grid.padding=new RectOffset(5,5,5,5);
            grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=3;
            var fitter=scroll.content.GetComponent<ContentSizeFitter>()??scroll.content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit=ContentSizeFitter.FitMode.Unconstrained;fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.content.anchorMin=new Vector2(0,1);scroll.content.anchorMax=Vector2.one;scroll.content.pivot=new Vector2(0,1);
            scroll.content.sizeDelta=new Vector2(0,scroll.content.sizeDelta.y);
        }
        public static void Wallet(Transform wrapper,CrewBitmapText font,BattleGame game)
        {
            string[] names={"Parts","PetFood","Gems"};string[] captions={"PARTS","PET FOOD","GEMS"};
            int[] amounts={game.Wallet.Parts,game.Wallet.PetFood,game.Wallet.Gems};
            for(int i=0;i<3;i++)
            {
                var badge=Rect(wrapper,"Wallet "+names[i],100+i*77,10,73,24);
                var bg=badge.GetComponent<Image>()??badge.gameObject.AddComponent<Image>();bg.color=new Color(.08f,.09f,.12f,.88f);bg.raycastTarget=false;
                Icon(badge,"Icon",game.UI.CurrencyIcon((CurrencyType)i),3,5,15,15);
                Label(badge,"Caption",font,captions[i],21,1,49,9,6);
                Label(badge,"Amount",font,amounts[i].ToString("N0"),21,10,49,12,9);
            }
        }
    }
}
