using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class GachaSetup
    {
        const string Art = "Assets/MegaTanks/Art/UI/CrewCase/";
        static Font font;
        static readonly Color Ink = new Color(.07f,.09f,.13f,1), Gold = new Color(.95f,.74f,.20f,1);
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.gameObject.layer=5;
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
        }
        static Text Label(Transform parent,string name,string value,float x,float y,float w,float h,int size=24)
        {
            var text=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Text>();text.font=font;text.fontSize=size;
            text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.text=value;text.raycastTarget=false;return text;
        }
        static Image Pic(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
        {
            var image=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;
        }
        static Button Button(Transform parent,string name,string value,float x,float y,float w,float h,out Text label)
        {
            var image=Pic(parent,name,null,x,y,w,h);image.raycastTarget=true;image.color=Gold;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;var colors=button.colors;colors.disabledColor=new Color(.3f,.32f,.36f,1);button.colors=colors;
            label=Label(image.transform,"Label",value,0,0,w-16,h-4,22);label.color=Ink;return button;
        }
        static Sprite Sprite(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+name+".png");
        static void PrepareArt()
        {
            AssetDatabase.Refresh();
            string path=Art+"military-case.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            importer.spritesheet=new[]{new SpriteMetaData{name="Closed Case",rect=new Rect(0,0,texture.width*.5f,texture.height*.65f),alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f)}};
            importer.SaveAndReimport();
        }
        [MenuItem("MegaTanks/Gacha/Install Screen")]
        public static void Install()
        {
            PrepareArt();font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root=Rect(null,"GachaScreen",0,0,1920,1080);var screen=root.gameObject.AddComponent<GachaScreen>();
            var reveal=root.gameObject.AddComponent<GachaCaseReveal>();screen.caseReveal=reveal;
            try
            {
                var caseSprite=System.Array.Find(AssetDatabase.LoadAllAssetsAtPath(Art+"military-case.png"),a=>a is Sprite) as Sprite;
                var frame=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MegaTanks/Art/UI/Home/Tank_0005_Rectangle-1-copy-7.png");
                var launcher=Pic(root,"Supply Launcher",frame,1808,-446,110,85);
                launcher.rectTransform.anchorMin=launcher.rectTransform.anchorMax=launcher.rectTransform.pivot=new Vector2(0,1);
                launcher.rectTransform.anchoredPosition=new Vector2(1808,-446);
                launcher.color=new Color(.54f,.66f,.77f,1);launcher.raycastTarget=true;
                screen.launcher=launcher.gameObject.AddComponent<Button>();screen.launcher.targetGraphic=launcher;
                var smallCase=Pic(launcher.transform,"Case Icon",caseSprite,0,0,94,80);smallCase.preserveAspect=true;
                var backdrop=Rect(root,"Gacha Panel",0,0,1920,1080);screen.panel=backdrop.gameObject;backdrop.gameObject.AddComponent<Image>().color=new Color(.015f,.02f,.03f,1);
                var field=Rect(backdrop,"Crew Case Backdrop",0,0,1920,1080).gameObject.AddComponent<RawImage>();field.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"RewardBackdrop.png");field.raycastTarget=false;
                var panel=Rect(backdrop,"Supply Console",0,0,1760,960);panel.gameObject.AddComponent<Image>().color=new Color(.035f,.08f,.15f,.75f);
                screen.title=Label(panel,"Title","EQUIPMENT SUPPLY",0,415,950,65,42);
                screen.close=Button(panel,"Back","BACK",-740,415,180,60,out _);
                screen.balance=Label(panel,"Gem Balance","GEMS 0",690,415,290,60,30);
                screen.equipmentTab=Button(panel,"Equipment Tab","EQUIPMENT",-205,330,360,65,out _);
                screen.crewTab=Button(panel,"Crew Tab","CREW",205,330,360,65,out _);
                screen.pity=Label(panel,"Pity Status","",-440,230,800,100,24);
                screen.wishlistStatus=Label(panel,"Wishlist Status","",425,230,820,100,22);
                screen.wishButtons=new Button[5];screen.wishLabels=new Text[5];
                for(int i=0;i<5;i++)screen.wishButtons[i]=Button(panel,"Wishlist "+i,"",(i-2)*330,130,315,68,out screen.wishLabels[i]);
                var preview=Pic(panel,"Military Supply Case",caseSprite,0,-80,520,345);preview.preserveAspect=true;
                Label(panel,"Case Caption","OPEN A SUPPLY CASE",0,-277,1000,40,28).fontStyle=FontStyle.BoldAndItalic;
                screen.message=Label(panel,"Reward Message","",0,-325,1640,50,22);
                screen.single=Button(panel,"Roll x1","",-260,-405,440,88,out screen.singleLabel);
                screen.multi=Button(panel,"Roll x10","",260,-405,440,88,out screen.multiLabel);
                screen.unlockEquipment=Button(panel,"Unlock Equipment","",-555,-150,440,88,out screen.unlockEquipmentLabel);
                screen.unlockEquipment.gameObject.SetActive(false);
                screen.rates=Label(backdrop,"Current Odds","",0,-500,1800,65,18);
                var overlay=Rect(backdrop,"Case Opening and Rewards",0,0,1920,1080);reveal.overlay=overlay.gameObject;
                overlay.gameObject.AddComponent<Image>().color=new Color32(7,29,54,255);
                var fx=Rect(overlay,"Crate Opening FX",0,0,1920,1080).gameObject.AddComponent<RawImage>();fx.raycastTarget=false;reveal.backdrop=fx;
                reveal.openingSheets=new Texture2D[4];for(int i=0;i<4;i++)reveal.openingSheets[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Opening"+i+".png");
                reveal.rewardBackdrop=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"RewardBackdrop.png");
                reveal.heading=Label(overlay,"Reveal Title","REWARDS",0,420,1200,70,50);reveal.heading.fontStyle=FontStyle.BoldAndItalic;
                reveal.cards=new RectTransform[10];reveal.sheens=new Image[10];screen.rewardLabels=new Text[10];screen.rewardIcons=new Image[10];
                screen.unitFrames = new Image[10];
                screen.shardFrames = new Image[10];
                screen.shardBackings = new Image[10];
                for(int i=0;i<10;i++)
                {
                    var card=Rect(overlay,"Reward "+i,(i%5-2)*295,i<5?175:-145,270,280);reveal.cards[i]=card;
                    var unitFrame = Pic(card, "Unit Frame", null, 0, 28, 192, 192);
                    unitFrame.color = Gold;
                    screen.unitFrames[i] = unitFrame;
                    var window=Rect(card,"Portrait Window",0,28,172,172);window.gameObject.AddComponent<RectMask2D>();
                    Pic(window, "Unit Backing", null, 0, 0, 172, 172).color = Ink;
                    screen.shardBackings[i] = Pic(window,"Shard Backing",Sprite("ShardBacking"),0,0,172,172);
                    var icon=Pic(window,"Reward Portrait",null,0,0,158,158);icon.preserveAspect=true;screen.rewardIcons[i]=icon;
                    screen.shardFrames[i] = Pic(card,"Shard Frame",Sprite("ShardFrame"),0,28,192,192);
                    var gloss=Rect(card,"Sheen Window",0,28,186,186);gloss.gameObject.AddComponent<RectMask2D>();
                    reveal.sheens[i]=Pic(gloss,"Diagonal Sheen",Sprite("Sheen"),0,0,125,186);
                    screen.rewardLabels[i]=Label(card,"Reward Text","",0,-113,270,110,22);
                    var outline=screen.rewardLabels[i].gameObject.AddComponent<Outline>();outline.effectColor=new Color32(7,29,54,255);outline.effectDistance=new Vector2(1,-1);
                }
                reveal.skip=Button(overlay,"Skip Reveal","SKIP",780,455,190,60,out _);
                reveal.continueButton=Button(overlay,"Continue","CONTINUE",0,-450,360,75,out _);
                Label(overlay,"Saved Notice","Rewards saved to your collection",0,-360,1600,50,24);
                overlay.gameObject.SetActive(false);screen.panel.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/MegaTanks/Resources/GachaScreen.prefab");AssetDatabase.SaveAssets();Debug.Log("GACHA_SCREEN_INSTALLED_CREW_CASE");
            }
            finally{Object.DestroyImmediate(root.gameObject);}
        }
        public static void InstallBatch(){Install();EditorApplication.Exit(0);}
    }
}
