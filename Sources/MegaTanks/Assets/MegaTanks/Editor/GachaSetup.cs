using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class GachaSetup
    {
        static Font font;
        static readonly Color Ink = new Color(.07f,.09f,.13f,1), Gold = new Color(.95f,.74f,.20f,1);
        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
            r.gameObject.layer=5;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f); r.anchoredPosition = new Vector2(x,y); r.sizeDelta = new Vector2(w,h); return r;
        }
        static Text Label(Transform parent, string name, string value, float x, float y, float w, float h, int size=24)
        {
            var text=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Text>(); text.font=font; text.fontSize=size;
            text.alignment=TextAnchor.MiddleCenter; text.color=Color.white; text.text=value; text.raycastTarget=false;
            return text;
        }
        static Button Button(Transform parent, string name, string value, float x, float y, float w, float h, out Text label)
        {
            var r=Rect(parent,name,x,y,w,h);var image=r.gameObject.AddComponent<Image>();image.color=Gold;
            var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.disabledColor=new Color(.3f,.32f,.36f,1);button.colors=colors;
            label=Label(r,"Label",value,0,0,w-16,h-4,22);label.color=Ink;return button;
        }
        [MenuItem("MegaTanks/Gacha/Install Screen")]
        public static void Install()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root=Rect(null,"GachaScreen",0,0,1920,1080);var screen=root.gameObject.AddComponent<GachaScreen>();
            try
            {
                screen.launcher=Button(root,"Supply Launcher","SUPPLIES",810,-350,230,70,out _);
                var backdrop=Rect(root,"Gacha Panel",0,0,1920,1080);screen.panel=backdrop.gameObject;backdrop.gameObject.AddComponent<Image>().color=new Color(.015f,.02f,.03f,.98f);
                var panel=Rect(backdrop,"Supply Console",0,0,1760,960);panel.gameObject.AddComponent<Image>().color=Ink;
                screen.title=Label(panel,"Title","EQUIPMENT SUPPLY",0,415,950,65,42);
                screen.close=Button(panel,"Back","BACK",-740,415,180,60,out _);
                screen.balance=Label(panel,"Gem Balance","GEMS 0",690,415,290,60,30);
                screen.equipmentTab=Button(panel,"Equipment Tab","EQUIPMENT",-205,330,360,65,out _);
                screen.crewTab=Button(panel,"Crew Tab","CREW",205,330,360,65,out _);
                screen.pity=Label(panel,"Pity Status","",-440,230,800,100,24);
                screen.wishlistStatus=Label(panel,"Wishlist Status","",425,230,820,100,22);
                screen.wishButtons=new Button[5];screen.wishLabels=new Text[5];
                for(int i=0;i<5;i++)screen.wishButtons[i]=Button(panel,"Wishlist "+i,"",(i-2)*330,130,315,68,out screen.wishLabels[i]);
                screen.rewardLabels=new Text[10];screen.rewardIcons=new Image[10];
                for(int i=0;i<10;i++)
                {
                    var card=Rect(panel,"Reward "+i,(i%5-2)*325, i<5 ? -5 : -190,305,175);
                    card.gameObject.AddComponent<Image>().color=new Color(.13f,.18f,.23f,1);
                    var art=Rect(card,"Icon",-100,10,72,90).gameObject.AddComponent<Image>();art.preserveAspect=true;art.raycastTarget=false;screen.rewardIcons[i]=art;
                    screen.rewardLabels[i]=Label(card,"Reward Text","",35,0,215,165,21);
                }
                screen.message=Label(panel,"Reward Message","",0,-307,1640,50,22);
                screen.single=Button(panel,"Roll x1","",-260,-390,440,88,out screen.singleLabel);
                screen.multi=Button(panel,"Roll x10","",260,-390,440,88,out screen.multiLabel);
                screen.rates=Label(backdrop,"Current Odds","",0,-500,1800,65,18);
                screen.panel.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/MegaTanks/Resources/GachaScreen.prefab");AssetDatabase.SaveAssets();
                Debug.Log("GACHA_SCREEN_INSTALLED");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
        public static void InstallBatch() { Install(); EditorApplication.Exit(0); }
    }
}
