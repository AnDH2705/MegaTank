using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class TechTreeSetup
    {
        public const string DefinitionPath = "Assets/MegaTanks/Resources/TechTree.asset";
        const string PrefabPath = "Assets/MegaTanks/Prefabs/UI/Tech.prefab";
        const string Artwork = "Assets/MegaTanks/Art/UI/TechTree/";
        static readonly Color Ink = new Color(.12f,.13f,.15f), Gold = new Color(1,.77f,.24f), Metal = new Color(.64f,.6f,.5f);
        static Font font;
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);Place(r,x,y,w,h);return r;
        }
        static void Place(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        static Image Panel(Transform parent,string name,float x,float y,float w,float h,Color color)
        {
            var image=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;return image;
        }
        static TechMetalPlate Plate(Transform parent,string name,float x,float y,float w,float h,Color face,Color rim,bool bolts=false)
        {
            var p=Rect(parent,name,x,y,w,h).gameObject.AddComponent<TechMetalPlate>();
            p.face=face;p.rim=rim;p.bolts=bolts;p.raycastTarget=false;return p;
        }
        static void Frame(Image image,Color face,Color rim,bool bolts=false)
        {
            image.color=Color.clear;
            var old=image.transform.Find("Metal frame");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var frame=Plate(image.transform,"Metal frame",0,0,1,1,face,rim,bolts);
            var r=frame.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.SetAsFirstSibling();
            frame.cut=bolts?28:14;frame.bevel=bolts?7:4;
        }
        static Image Icon(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
        {
            var image=Panel(parent,name,x,y,w,h,Color.white);image.sprite=sprite;image.preserveAspect=true;return image;
        }
        static Text Label(Transform parent,string name,string value,float x,float y,float w,float h,int size,Color color,bool center=false)
        {
            var text=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Text>();
            text.font=font;text.fontSize=size;text.fontStyle=FontStyle.BoldAndItalic;
            text.text=value;text.color=color;text.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            text.raycastTarget=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;return text;
        }
        static Button Action(Transform parent,string name,string value,float x,float y,float w,float h)
        {
            var image=Panel(parent,name,x,y,w,h,Gold);image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            Frame(image,new Color(1,.7f,.025f),new Color(1,.86f,.27f));
            Label(button.transform,"Caption",value,14,10,w-28,h-20,42,new Color(.075f,.055f,.015f),true);return button;
        }
        static void ImportArtwork()
        {
            foreach(var id in new[]{"hp","damage","armor","accuracy","evasion"})
            {
                var importer=AssetImporter.GetAtPath(Artwork+id+".png") as TextureImporter;
                if(importer==null)throw new System.InvalidOperationException("Missing tech illustration: "+id);
                if(importer.textureType==TextureImporterType.Sprite&&importer.maxTextureSize==512)continue;
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.maxTextureSize=512;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            }
        }
        [MenuItem("MegaTanks/Configure Tech Tree")]
        public static void Install()
        {
            ImportArtwork();
            var definition=AssetDatabase.LoadAssetAtPath<TechTreeDefinition>(DefinitionPath);
            if(definition==null)
            {
                definition=ScriptableObject.CreateInstance<TechTreeDefinition>();definition.SetTestDefaults();AssetDatabase.CreateAsset(definition,DefinitionPath);
            }
            definition.Validate();
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if(root.transform.Find("Tech Illustrated Layout v8")!=null)return;
                var view=root.GetComponent<UIView>();font=view.Get<Text>("Popup Title").font;
                foreach(Transform child in root.transform.Cast<Transform>().ToArray())
                    if(child.name.StartsWith("Tech ")||child.name=="Unlock Tech")Object.DestroyImmediate(child.gameObject);
                var screen=root.GetComponent<TechTreeScreen>()??root.AddComponent<TechTreeScreen>();
                Rect(root.transform,"Tech Illustrated Layout v8",0,0,0,0);
                var body=view.Get<Image>("Popup Panel");Place(body.rectTransform,90,65,1740,965);Frame(body,Ink,Metal,true);
                view.Get<Image>("Popup Header").gameObject.SetActive(false);
                Plate(root.transform,"Tech Title Plate",540,25,840,110,new Color(.14f,.14f,.15f),Metal,true).raycastTarget=true;
                var heading=view.Get<Text>("Popup Title");Place(heading.rectTransform,575,44,770,72);
                heading.text="TECH ADVANCEMENT";heading.fontSize=46;heading.color=Gold;heading.alignment=TextAnchor.MiddleCenter;heading.transform.SetAsLastSibling();
                var close=view.Get<Button>("Close Popup");Place((RectTransform)close.transform,1765,55,65,65);close.image.sprite=null;
                foreach(Transform child in close.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                PopupVisualStyle.CloseButton(close,AssetDatabase.LoadAssetAtPath<CanvasUISkin>("Assets/MegaTanks/Data/UI/LayerLabSkin.asset").close);
                view.Get<RectTransform>("Placeholder").gameObject.SetActive(false);
                screen.account=Label(root.transform,"Tech Account","",160,190,1600,35,21,new Color(.8f,.8f,.76f));
                var viewport=Rect(root.transform,"Tech Viewport",150,240,1100,695);
                var backdrop=viewport.gameObject.AddComponent<Image>();backdrop.color=new Color(0,0,0,.005f);viewport.gameObject.AddComponent<RectMask2D>();
                screen.scroll=viewport.gameObject.AddComponent<ScrollRect>();screen.scroll.viewport=viewport;
                screen.scroll.horizontal=true;screen.scroll.vertical=false;screen.scroll.movementType=ScrollRect.MovementType.Clamped;screen.scroll.scrollSensitivity=-75;
                screen.content=Rect(viewport,"Tech Nodes",0,0,11800,695);screen.scroll.content=screen.content;
                var orange=new Color(.85f,.28f,.025f);var teal=new Color(.02f,.64f,.53f);
                Plate(screen.content,"Firepower Banner",82.5f,105,295,49,orange,new Color(1,.62f,.13f));
                Label(screen.content,"Firepower","FIREPOWER",98.5f,113,263,33,28,new Color(1,.95f,.77f),true);
                Plate(screen.content,"Survivability Banner",55,576,350,49,teal,new Color(.16f,.95f,.81f));
                Label(screen.content,"Survivability","SURVIVABILITY",71,584,318,33,28,new Color(.9f,1,1),true);
                var hub=Plate(screen.content,"Account Start",14,309,112,112,new Color(.24f,.24f,.23f),Metal,true);
                Icon(hub.transform,"Start Star",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MegaTanks/Art/UI/CrewHtml/decor/star_gold.png"),24,22,64,64);
                Label(hub.transform,"Start Caption","ACCOUNT\nTECH START",-4,116,120,56,18,new Color(1,.94f,.76f),true);
                var track=Panel(root.transform,"Tech Scroll Track",155,940,1085,10,new Color(.06f,.06f,.065f));track.raycastTarget=true;
                var scrollbar=track.gameObject.AddComponent<Scrollbar>();scrollbar.direction=Scrollbar.Direction.LeftToRight;
                var handle=Panel(track.transform,"Handle",0,0,110,10,Gold);handle.raycastTarget=true;scrollbar.handleRect=handle.rectTransform;scrollbar.targetGraphic=handle;
                screen.scroll.horizontalScrollbar=scrollbar;
                screen.nodeTemplate=BuildNode(root.transform);screen.nodeTemplate.gameObject.SetActive(false);
                screen.connectionTemplate=Panel(root.transform,"Tech Connection Template",0,0,200,8,Color.gray);
                screen.connectionTemplate.rectTransform.pivot=Vector2.one*.5f;
                screen.connectionTemplate.gameObject.SetActive(false);
                screen.statIcons=new[]{"hp","damage","armor","accuracy","evasion"}.Select(id=>AssetDatabase.LoadAssetAtPath<Sprite>(Artwork+id+".png")).ToArray();
                Panel(root.transform,"Tech Detail Border",1268,245,3,690,Metal);
                Plate(root.transform,"Tech Detail Heading Plate",1290,252,450,65,new Color(.17f,.15f,.12f),Metal);
                screen.title=Label(root.transform,"Tech Selected Title","",1310,265,410,39,29,Gold,true);
                screen.selectedIcon=Icon(root.transform,"Tech Selected Icon",screen.statIcons[0],1390,326,250,230);
                screen.reward=Label(root.transform,"Tech Selected Reward","",1290,559,450,60,40,Gold,true);
                Label(root.transform,"Tech Permanent","PERMANENT ACCOUNT BONUS",1290,622,450,30,20,new Color(1,.95f,.82f),true);
                Panel(root.transform,"Tech Divider",1290,661,450,3,Metal);
                screen.requirements=Label(root.transform,"Tech Requirements","",1290,677,450,72,18,Color.white,true);
                var home=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MegaTanks/Prefabs/UI/Home.prefab").GetComponent<UIView>();
                Icon(root.transform,"Tech Cost Icon",home.Get<Image>("Currency Balances/Parts/Icon").sprite,1430,764,44,44);
                screen.cost=Label(root.transform,"Tech Cost","",1487,760,250,50,38,Gold);
                screen.purchase=Action(root.transform,"Unlock Tech","RESEARCH",1290,821,450,86);screen.purchaseLabel=screen.purchase.GetComponentInChildren<Text>();
                screen.feedback=Label(root.transform,"Tech Feedback","",1290,916,450,30,16,new Color(1,.94f,.8f),true);
                Panel(root.transform,"Tech Footer Divider",155,958,1585,2,Metal);
                var check=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MegaTanks/Art/UI/CrewHtml/decor/check_equipped.png");
                Icon(root.transform,"Tech Researched Legend Icon",check,170,969,25,25);
                Label(root.transform,"Tech Researched Legend","RESEARCHED",205,970,155,25,17,new Color(1,.95f,.8f));
                var available=Plate(root.transform,"Tech Available Legend Icon",395,971,24,24,new Color(.12f,.12f,.13f),Gold);available.bevel=0;available.cut=3;
                Label(root.transform,"Tech Available Legend","AVAILABLE",430,970,140,25,17,new Color(1,.95f,.8f));
                var locked=Rect(root.transform,"Tech Locked Legend Icon",605,970,23,25).gameObject.AddComponent<TechLockBadge>();locked.raycastTarget=false;
                Label(root.transform,"Tech Locked Legend","LOCKED",640,970,110,25,17,new Color(1,.95f,.8f));
                Label(root.transform,"Tech Hint","DRAG OR SCROLL TO EXPLORE",940,970,790,25,17,new Color(.8f,.8f,.75f));
                screen.totals=Label(root.transform,"Tech Totals","",170,999,1560,22,16,new Color(.78f,.78f,.74f));
                close.transform.SetAsLastSibling();view.CaptureBindings();PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);AssetDatabase.SaveAssets();}
            Debug.Log("TECH_TREE_SETUP_PASS");
        }
        static TechNodeView BuildNode(Transform parent)
        {
            var root=Panel(parent,"Tech Node Template",0,0,128,128,Color.clear);root.rectTransform.pivot=Vector2.one*.5f;root.raycastTarget=true;
            var node=root.gameObject.AddComponent<TechNodeView>();node.border=root;
            node.button=root.gameObject.AddComponent<Button>();node.button.targetGraphic=root;node.button.navigation=new Navigation{mode=Navigation.Mode.None};
            node.selection=Plate(root.transform,"Selected Outline",0,0,135,135,new Color(1,.69f,.06f),new Color(1,.92f,.39f));node.selection.bevel=2;node.selection.cut=9;
            node.icon=Icon(root.transform,"Stat Icon",null,-6,-6,140,140);
            node.check=Icon(root.transform,"Research Check",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MegaTanks/Art/UI/CrewHtml/decor/check_equipped.png"),120,95,35,35);
            node.padlock=Rect(root.transform,"Locked Badge",120,95,29,33).gameObject.AddComponent<TechLockBadge>();node.padlock.raycastTarget=false;
            node.check.transform.SetAsLastSibling();node.padlock.transform.SetAsLastSibling();
            node.lockedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/MegaTanks/Art/UI/CrewHtml/LockedSkill.mat");
            return node;
        }
        public static void InstallBatch(){Install();}
    }
}
