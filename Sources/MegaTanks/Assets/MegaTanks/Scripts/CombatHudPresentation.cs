using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Visual adapter: existing HUD bindings, buttons, ammo warnings and game rules stay authoritative.
    public sealed partial class CombatHudPresentation : MonoBehaviour
    {
        public Sprite cannonAmmo, mgAmmo, mortarAmmo, partsIcon;
        sealed class RouteStop
        {
            public RectTransform Rect;
            public Image Icon;
            public Text Caption;
            public (StageNodeType node, bool camp, bool known, bool vendor, TentType tent)? Displayed;
        }
        readonly List<RouteStop> stops=new List<RouteStop>();
        UIView view;
        RouteUISkin route;
        Text tankName, parts, scraps, eventMessage;
        Text hullLabel;
        Image hullBar;
        (string name, int level)? tankDisplay;
        (int levels, string message)? eventDisplay;
        (int hull, int maximum)? hullDisplay;
        int? displayedParts, displayedScraps;
        RectTransform strip;
        Image progress;
        bool built;
        int runId=-1;
        readonly Dictionary<int,TentType> revealedCamps=new Dictionary<int,TentType>();
        static readonly Color Ink=new Color(.14f,.16f,.21f,.94f);
        internal static readonly Color Gold=new Color(1,.8f,.22f);

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);Place(r,x,y,w,h);return r;
        }
        static void Place(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        static Image Image(Transform parent,string name,Sprite sprite,Color color,float x,float y,float w,float h)
        {
            var i=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();i.sprite=sprite;i.color=color;i.raycastTarget=false;i.preserveAspect=sprite!=null;return i;
        }
        static void Plate(Transform parent,string name,Color color,float x,float y,float w,float h)
        {var p=Rect(parent,name,x,y,w,h).gameObject.AddComponent<CombatHudPlate>();p.color=color;p.raycastTarget=false;}
        Text Label(Transform parent,string name,string value,float x,float y,float w,float h,int size,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var t=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Text>();t.font=view.Get<Text>("Hull Anchor/Hull").font;
            t.text=value;t.fontSize=size;t.fontStyle=FontStyle.Bold;t.alignment=align;t.color=Color.white;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }
        void Move(string key,float x,float y,float w,float h)
        {var r=view.Get<RectTransform>(key);r.SetParent(transform,false);Place(r,x,y,w,h);}
        void Hide(string key)=>view.Get<RectTransform>(key).gameObject.SetActive(false);
        public void Build(UIView bindings,CanvasUISkin skin,RouteUISkin routeSkin)
        {
            if(built)return;built=true;view=bindings;route=routeSkin;
            foreach(string key in new[]{"Header","Brand","Round","Encounter","Score","Pan Hint","scraps Counter","scraps Title","scraps Value"})Hide(key);
            foreach(Transform child in transform)if(child.name.StartsWith("Decor "))child.gameObject.SetActive(false);
            Move("Pause",30,40,100,62);view.Get<Image>("Pause").sprite=skin.buttonDark;
            Hide("Pause/Label");view.Get<Image>("Pause/Control Icon").sprite=skin.menu;
            Place(view.Get<RectTransform>("Pause/Control Icon"),30,15,40,32);
            tankName=Label(transform,"Tank identity","TANK",150,40,560,60,29);
            eventMessage = Label(transform, "Camp event message", "", 150, 96, 560, 32, 22);
            eventMessage.color = Gold;
            BuildOnboardingDialogue();
            BuildUpgradeReveal();
            BuildAbilityStrip();

            var track=Rect(transform,"Stage horizon",755,32,505,118);
            Image(track,"Track border",null,Ink,0,39,505,13);
            Image(track,"Track rail",null,new Color(.93f,.89f,.77f),3,42,499,7);
            progress=Image(track,"Travelled rail",null,Gold,3,43,66,5);
            strip=Rect(track,"Upcoming stops",0,0,505,118);strip.gameObject.AddComponent<RectMask2D>();
            for(int i=0;i<6;i++)
            {
                var stop=Rect(strip,"Stop "+i,0,0,100,112);
                var icon=Image(stop,"Icon",null,Color.white,19,14,62,62);
                var caption=Label(stop,"Caption","",-8,80,116,27,17,TextAnchor.MiddleCenter);
                stops.Add(new RouteStop{Rect=stop,Icon=icon,Caption=caption});
                var outline=caption.gameObject.AddComponent<Outline>();outline.effectColor=Ink;outline.effectDistance=new Vector2(2,-2);
            }
            Label(track,"Tank pointer","▼",53,-17,32,30,23,TextAnchor.MiddleCenter).color=Gold;

            var money=Rect(transform,"Battle resources",1350,40,540,66);
            Plate(money,"Scraps plate",Ink,0,7,252,49);
            Image(money,"Scraps icon",route.shop,Color.white,0,0,62,62);
            scraps=Label(money,"Scraps amount","0",67,7,170,49,29,TextAnchor.MiddleRight);
            Plate(money,"Parts plate",Ink,278,7,252,49);
            Image(money,"Parts icon",partsIcon,Color.white,278,0,62,62);
            parts=Label(money,"Parts amount","0",345,7,170,49,29,TextAnchor.MiddleRight);

            Move("Hull Anchor",30,988,620,42);
            var anchor=view.Get<RectTransform>("Hull Anchor");
            var rootImage=anchor.GetComponent<Image>();if(rootImage!=null)rootImage.color=Color.clear;
            Hide("Hull Anchor/Hull Empty");
            Image(anchor,"HP outer border",null,new Color(.1f,.09f,.09f),0,0,620,42).transform.SetAsFirstSibling();
            Image(anchor,"HP rim",null,new Color(.96f,.91f,.78f),3,3,614,36).transform.SetSiblingIndex(1);
            Image(anchor,"HP plate",null,new Color(.13f,.1f,.1f),5,5,610,32).transform.SetSiblingIndex(2);
            hullBar=view.Get<Image>("Hull Anchor/Hull Bar");
            Place(hullBar.rectTransform,5,5,610,32);
            hullBar.preserveAspect=false;
            hullBar.type=UnityEngine.UI.Image.Type.Filled;
            hullBar.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;
            hullBar.fillOrigin=0;
            hullLabel=view.Get<Text>("Hull Anchor/Hull");
            Place(hullLabel.rectTransform,5,5,610,32);
            hullLabel.fontSize=26;
            hullLabel.alignment=TextAnchor.MiddleCenter;
            hullLabel.color=Color.white;
            hullLabel.transform.SetAsLastSibling();
            OutlineText(hullLabel);
            anchor.gameObject.SetActive(true);
            Ammo("cannon",cannonAmmo,30);Ammo("mg",mgAmmo,242);Ammo("mortar",mortarAmmo,454);
        }
        static void OutlineText(Text text)
        {
            var outline=text.GetComponent<Outline>()??text.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color(.05f,.06f,.08f,.95f);
            outline.effectDistance=new Vector2(2,-2);
        }
        void Ammo(string key,Sprite sprite,float x)
        {
            Hide(key+" Counter");Hide(key+" Title");
            Move(key+" Empty Bar",x+34,1038,162,30);
            var empty=view.Get<Image>(key+" Empty Bar");empty.color=new Color(.1f,.12f,.16f,.92f);empty.gameObject.SetActive(true);
            Move(key+" Bar",x+36,1040,158,26);
            var bar=view.Get<Image>(key+" Bar");bar.gameObject.SetActive(true);bar.sprite=ShapeFactory.SquareSprite;bar.type=UnityEngine.UI.Image.Type.Filled;bar.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;bar.fillOrigin=0;bar.preserveAspect=false;
            Move(key+" Value",x+36,1040,158,26);
            var value=view.Get<Text>(key+" Value");value.fontSize=22;value.alignment=TextAnchor.MiddleCenter;value.transform.SetAsLastSibling();
            OutlineText(value);
            var ammo=Rect(transform,key+" Ammo icon",x+6,1041,40,44);
            ammo.localScale=Vector3.one*.65f;
            int count=key=="mg"?3:1;
            for(int i=0;i<count;i++)
            {
                var shell=Image(ammo,"Shell "+i,sprite,Color.white,count==1?-7:-12+i*13,count==1?43:38,count==1?54:43,count==1?25:17);
                shell.rectTransform.localRotation=Quaternion.Euler(0,0,90);
            }
            Move(key+" Status",x,961,198,25);
            var status=view.Get<Text>(key+" Status");
            status.fontSize=17;status.alignment=TextAnchor.MiddleCenter;
            OutlineText(status);
            Move(key+" Empty Alert",30,138+(key=="cannon"?0:key=="mg"?36:72),610,34);
            view.Get<Text>(key+" Empty Alert").alignment=TextAnchor.MiddleLeft;
        }
        public void Refresh(BattleGame game)
        {
            if(!built)return;
            RefreshOnboardingDialogue(game);
            RefreshUpgradeReveal(game);
            RefreshAbilityStrip(game);
            var tank=(name:game.TankProfile.displayName,level:game.TankLevel);
            if(tankDisplay!=tank){tankDisplay=tank;tankName.text=$"{tank.name.ToUpperInvariant()}  •  LV {tank.level}";}
            var campMessage=(levels:game.TemporaryTankLevels,message:game.Stage.Mode==StageMode.ResolvingEvent ? game.Stage.EventMessage : "");
            if(eventDisplay!=campMessage)
            {
                eventDisplay=campMessage;
                eventMessage.text=campMessage.levels>0 ? $"+{campMessage.levels} LEVEL FOR THIS STAGE" : campMessage.message;
            }
            if(displayedParts!=game.Wallet.Parts){displayedParts=game.Wallet.Parts;parts.text=game.Wallet.Parts.ToString("N0");}
            if(displayedScraps!=game.Rewards.Scraps){displayedScraps=game.Rewards.Scraps;scraps.text=game.Rewards.Scraps.ToString("N0");}
            var hull=(current:Mathf.CeilToInt(game.Hull),maximum:Mathf.CeilToInt(game.MaxHull));
            if(hullDisplay!=hull){hullDisplay=hull;hullLabel.text=$"{hull.current} / {hull.maximum} HP";}
            hullBar.fillAmount=game.MaxHull>0 ? Mathf.Clamp01(game.Hull/game.MaxHull) : 0;
            hullBar.color=hullBar.fillAmount<=.3f?new Color(1,.24f,.24f):hullBar.fillAmount<=.6f?Gold:new Color(.3f,.85f,.56f);
            var stage=game.Stage;if(stage.Current==null||stage.Route==null)return;
            if(runId!=game.RunId){runId=game.RunId;revealedCamps.Clear();}
            if(stage.Mode!=StageMode.Combat&&stage.Mode!=StageMode.WaveBreak&&stage.Mode!=StageMode.Victory)
                revealedCamps[stage.Current.round]=stage.CampType;
            float position=stage.HudPosition;int first=Mathf.Max(0,Mathf.FloorToInt(position)-1);
            for(int i=0;i<stops.Count;i++)
            {
                int index=first+i,round=index/2;bool camp=index%2==1;
                var stop=stops[i];bool valid=round<stage.Route.rounds.Count&&(!camp||round<stage.Route.rounds.Count-1);
                float x=69+(index-position)*172;
                bool visible=valid&&x>-65&&x<565;
                if(stop.Rect.gameObject.activeSelf!=visible)stop.Rect.gameObject.SetActive(visible);
                if(!valid)continue;
                var positionOnStrip=new Vector2(x-50,0);
                if(stop.Rect.anchoredPosition!=positionOnStrip)stop.Rect.anchoredPosition=positionOnStrip;
                var node=stage.Route.rounds[round][0];
                TentType revealed=default;
                bool known=camp&&revealedCamps.TryGetValue(round,out revealed);
                bool vendor=camp&&round<stage.Route.rounds.Count-1&&!game.OnboardingActive&&stage.IsScheduledVendor(round);
                var state=(node.type,camp,known,vendor,revealed);
                if(stop.Displayed==state)continue;
                stop.Displayed=state;
                Sprite icon;string caption;
                if(camp)
                {
                    var type=known?revealed:vendor?TentType.Vendor:TentType.Upgrade;
                    icon=!known&&!vendor?route.unknown:type==TentType.Repair?route.repair:type==TentType.Resupply?route.supply:type==TentType.Vendor?route.shop:partsIcon;
                    caption = !known && !vendor ? "EVENT" : type switch
                    {
                        TentType.RescueCrew => "RESCUE",
                        TentType.TemporaryLevelUp => "LEVEL UP",
                        _ => type.ToString().ToUpperInvariant()
                    };
                }
                else{icon=route.IconFor(node.type);caption=node.type==StageNodeType.Boss?"BOSS":node.type==StageNodeType.HardBattle?"HARD BATTLE":"BATTLE";}
                stop.Icon.sprite=icon;stop.Icon.color=!camp&&node.type==StageNodeType.Boss?new Color(1,.4f,.46f):Color.white;
                stop.Caption.text=caption;
            }
        }
    }
}
