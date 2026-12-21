using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public enum GarageTutorialStep { Remark, OpenGarage, UpgradeCannon, Complete, Finished }

    public sealed partial class CanvasGameUI
    {
        public const string GarageTutorialSaveKey = "MegaTanks.GarageTutorial";
        [Serializable] sealed class GarageTutorialSave
        {
            public GarageTutorialStep step;
            public string cannonId;
            public int targetLevel;
        }
        GarageTutorialSave garageLesson;
        RectTransform garageGuide, garageFocus, garagePanel;
        readonly RectTransform[] garageShades = new RectTransform[4];
        Text garageTitle, garageMessage;
        Button garageNext, garageProxy;
        public Button GarageTutorialTarget { get; private set; }
        public GarageTutorialStep GarageStep => GarageLesson.step;
        // Keep the home controls hidden until the crew has introduced them after the rewards.
        public bool GarageAndCrewUnlocked => game.StageRewards.HasCleared(4)
            && GarageStep != GarageTutorialStep.Remark;
        public bool GarageTutorialRequired => game.StageRewards.HasCleared(4)
            && GarageStep != GarageTutorialStep.Finished;
        GarageTutorialSave GarageLesson
        {
            get
            {
                if(garageLesson!=null)return garageLesson;
                try{garageLesson=JsonUtility.FromJson<GarageTutorialSave>(PlayerPrefs.GetString(GarageTutorialSaveKey,"{}"));}
                catch(ArgumentException){}
                return garageLesson??(garageLesson=new GarageTutorialSave());
            }
        }
        void SaveGarageStep(GarageTutorialStep step)
        {
            GarageLesson.step=step;
            PlayerPrefs.SetString(GarageTutorialSaveKey,JsonUtility.ToJson(GarageLesson));PlayerPrefs.Save();
        }
        GunDefinition TutorialCannon => game.Frontend.inventory.OfType<GunDefinition>().FirstOrDefault(item=>item.id==GarageLesson.cannonId);

        public void RefreshGarageTutorial()
        {
            Active(View(UIScreen.Home),"Equipment",GarageAndCrewUnlocked);
            Active(View(UIScreen.Home),"Crew",GarageAndCrewUnlocked);
            bool visible=!game.Deployed&&!game.UpgradeRevealOpen&&GarageTutorialRequired;
            if(garageGuide!=null && (visible || game.Deployed || game.UpgradeRevealOpen || (!TechTutorialRequired&&!SupplyTutorialRequired)))
                garageGuide.gameObject.SetActive(visible);
            if(!visible){GarageTutorialTarget=null;return;}
            if(garageGuide==null)BuildGarageGuide();
            garageGuide.gameObject.SetActive(true);
            garageGuide.SetAsLastSibling();
            GarageTutorialTarget=null;
            string title,body;
            switch(GarageStep)
            {
                case GarageTutorialStep.Remark:
                    if(popup!="")ClosePopup();
                    title="MILO";
                    body="The enemies are getting stronger! Let's use our Parts in the Garage to upgrade the main cannon. Crew management is unlocked too.";
                    break;
                case GarageTutorialStep.OpenGarage:
                    title="GARAGE AND CREW UNLOCKED";
                    body="Open the Garage to strengthen your tank. You can also manage your team from Crew.";
                    if(popup=="Equipment"){SaveGarageStep(GarageTutorialStep.UpgradeCannon);RefreshGarageTutorial();return;}
                    if(popup!="")ClosePopup();
                    GarageTutorialTarget=View(UIScreen.Home).Get<Button>("Equipment");
                    break;
                case GarageTutorialStep.UpgradeCannon:
                    if(popup!="Equipment")OpenEquipment();
                    var equipment=View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
                    equipment.SelectPart(1);
                    var cannon=TutorialCannon;
                    if(cannon==null)throw new InvalidOperationException("The garage lesson needs its saved main cannon.");
                    var candidates=game.Frontend.inventory.Where(item=>item!=null&&item.Type==EquipmentType.Cannon&&game.Unlocks.IsUnlocked(item)).ToArray();
                    equipment.SelectCandidate(Array.IndexOf(candidates,cannon));
                    if(game.Progression.Get(cannon).Level>=GarageLesson.targetLevel)
                    {SaveGarageStep(GarageTutorialStep.Complete);RefreshGarageTutorial();return;}
                    int cost=ProgressionRules.LevelCost(game.Progression.Get(cannon).Level);
                    title="UPGRADE YOUR MAIN CANNON";
                    body=$"Spend {cost:N0} Parts to level up {cannon.displayName} once. This increases its damage permanently.";
                    GarageTutorialTarget=equipment.UpgradeButton;
                    break;
                default:
                    title="READY FOR TOUGHER ENEMIES";
                    body="Your cannon is stronger! Visit the Garage to upgrade equipment, or Crew to manage your cats.";
                    break;
            }
            PresentHomeGuide(title,body,GarageTutorialTarget,ContinueGarageLesson);
        }
        void ContinueGarageLesson()
        {
            if(GarageStep==GarageTutorialStep.Remark)
            {
                var cannon=game.Equipment.Cannon;
                GarageLesson.cannonId=cannon.id;
                int level=game.Progression.Get(cannon).Level;
                GarageLesson.targetLevel=level==int.MaxValue?level:level+1;
                int cost=ProgressionRules.LevelCost(level);
                // A returning player may have already spent their stage rewards.
                if(cost>game.Wallet.Parts)game.Wallet.TryAdd(CurrencyType.Parts,cost-game.Wallet.Parts);
                SaveGarageStep(cost>0?GarageTutorialStep.OpenGarage:GarageTutorialStep.Complete);
            }
            else if(GarageStep==GarageTutorialStep.Complete){SaveGarageStep(GarageTutorialStep.Finished);ClosePopup();}
            RefreshGarageTutorial();
        }
        RectTransform GarageRect(string name,Transform parent)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;return rect;
        }
        Image GarageImage(string name,Transform parent,Color color)
        {
            var rect=GarageRect(name,parent);var image=rect.gameObject.AddComponent<Image>();image.color=color;return image;
        }
        Text GarageText(string name,Transform parent,Vector2 position,Vector2 size,int fontSize)
        {
            var rect=GarageRect(name,parent);rect.anchoredPosition=position;rect.sizeDelta=size;
            var label=rect.gameObject.AddComponent<Text>();label.font=View(UIScreen.Home).Get<Text>("Stage Name Plate/Selected Stage").font;
            label.fontSize=fontSize;label.alignment=TextAnchor.MiddleCenter;label.color=Color.white;label.raycastTarget=false;return label;
        }
        void BuildGarageGuide()
        {
            garageGuide=GarageRect("Garage Introduction",root);garageGuide.sizeDelta=new Vector2(1920,1080);
            var canvas=garageGuide.gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=3100;
            garageGuide.gameObject.AddComponent<GraphicRaycaster>();
            for(int i=0;i<4;i++)garageShades[i]=GarageImage("Dim "+i,garageGuide,new Color(0,0,0,.75f)).rectTransform;
            garageFocus=GarageRect("Highlighted Control",garageGuide);
            for(int i=0;i<4;i++)
            {
                var edge=GarageImage("Gold Edge "+i,garageFocus,new Color(1,.79f,.2f));edge.raycastTarget=false;
                var r=edge.rectTransform;
                r.anchorMin=new Vector2(i==1?1:0,i==3?1:0);r.anchorMax=new Vector2(i==0?0:1,i==2?0:1);
                r.offsetMin=new Vector2(-4,-4);r.offsetMax=new Vector2(4,4);
            }
            var proxyImage=GarageImage("Tutorial Action",garageFocus,Color.clear);
            proxyImage.rectTransform.anchorMin=Vector2.zero;proxyImage.rectTransform.anchorMax=Vector2.one;
            proxyImage.rectTransform.offsetMin=proxyImage.rectTransform.offsetMax=Vector2.zero;
            garageProxy=proxyImage.gameObject.AddComponent<Button>();garageProxy.targetGraphic=proxyImage;
            garageProxy.onClick.AddListener(()=>
            {
                var target=GarageTutorialTarget;
                if(target!=null&&target.isActiveAndEnabled&&target.interactable)target.onClick.Invoke();
                RefreshHomeGuides();
            });
            var ink=new Color(.14f,.16f,.21f,.94f);
            var panel=GarageImage("Crew Instruction",garageGuide,ink);
            PopupVisualStyle.Frame(panel);
            garagePanel=panel.rectTransform;garagePanel.sizeDelta=new Vector2(1000,270);
            var speaker=GarageImage("Speaker portrait",garagePanel,Color.white);
            speaker.rectTransform.anchoredPosition=new Vector2(-400,30);speaker.rectTransform.sizeDelta=new Vector2(150,150);
            speaker.sprite=game.OnboardingMember(CrewRole.Gunner).portrait;speaker.preserveAspect=true;speaker.raycastTarget=false;
            garageTitle=GarageText("Title",garagePanel,new Vector2(70,97.5f),new Vector2(740,35),28);
            garageTitle.alignment=TextAnchor.MiddleLeft;garageTitle.color=CombatHudPresentation.Gold;
            garageMessage=GarageText("Message",garagePanel,new Vector2(70,12.5f),new Vector2(740,115),28);
            garageMessage.alignment=TextAnchor.MiddleLeft;garageMessage.fontStyle=FontStyle.Bold;
            garageMessage.horizontalOverflow=HorizontalWrapMode.Wrap;garageMessage.verticalOverflow=VerticalWrapMode.Truncate;
            var next=GarageImage("Continue",garagePanel,CombatHudPresentation.Gold);next.rectTransform.sizeDelta=new Vector2(230,55);next.rectTransform.anchoredPosition=new Vector2(345,-87.5f);
            garageNext=next.gameObject.AddComponent<Button>();garageNext.targetGraphic=next;
            var nextLabel=GarageText("Label",next.transform,Vector2.zero,new Vector2(230,55),24);nextLabel.color=ink;
            PopupVisualStyle.Frame(next,true,false);
            PopupVisualStyle.Typography(garageTitle,true);PopupVisualStyle.Typography(nextLabel);
            garageNext.onClick.AddListener(ContinueGarageLesson);
        }
        void PresentHomeGuide(string title,string body,Button target,Action next)
        {
            if(garageGuide==null)BuildGarageGuide();
            garageGuide.gameObject.SetActive(true);garageGuide.SetAsLastSibling();
            GarageTutorialTarget=target;garageTitle.text=title;garageMessage.text=body;
            garageNext.gameObject.SetActive(target==null);
            garageNext.GetComponentInChildren<Text>().text="CONTINUE";
            garageNext.onClick.RemoveAllListeners();garageNext.onClick.AddListener(()=>next());
            PositionGarageGuide();
        }
        void PositionGarageGuide()
        {
            Canvas.ForceUpdateCanvases();
            var bounds=new Rect(-960,-540,1920,1080);
            Rect hole=new Rect(0,0,0,0);
            bool focused=GarageTutorialTarget!=null;
            garageFocus.gameObject.SetActive(focused);
            if(focused)
            {
                var corners=new Vector3[4];((RectTransform)GarageTutorialTarget.transform).GetWorldCorners(corners);
                var min=(Vector2)garageGuide.InverseTransformPoint(corners[0]);var max=(Vector2)garageGuide.InverseTransformPoint(corners[2]);
                hole=Rect.MinMaxRect(min.x-8,min.y-8,max.x+8,max.y+8);
                garageFocus.anchoredPosition=hole.center;garageFocus.sizeDelta=hole.size;
                garageProxy.interactable=GarageTutorialTarget.interactable;
            }
            void Shade(int index,float x,float y,float width,float height)
            {garageShades[index].anchoredPosition=new Vector2(x+width*.5f,y+height*.5f);garageShades[index].sizeDelta=new Vector2(Mathf.Max(0,width),Mathf.Max(0,height));}
            Shade(0,bounds.xMin,bounds.yMin,focused?hole.xMin-bounds.xMin:bounds.width,bounds.height);
            Shade(1,hole.xMax,bounds.yMin,focused?bounds.xMax-hole.xMax:0,bounds.height);
            Shade(2,hole.xMin,bounds.yMin,hole.width,focused?hole.yMin-bounds.yMin:0);
            Shade(3,hole.xMin,hole.yMax,hole.width,focused?bounds.yMax-hole.yMax:0);
            garagePanel.anchoredPosition=new Vector2(0,focused?(hole.center.y>0?-360:360):225);
        }
    }
}
