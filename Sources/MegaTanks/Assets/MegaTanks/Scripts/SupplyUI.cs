using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public static class SupplyUI
    {
        static RectTransform Place(Transform t,float x,float y,float w,float h)
        {
            var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
        }
        static Image Image(Transform parent,string name,float x,float y,float w,float h)
        {
            var node=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));node.transform.SetParent(parent,false);
            Place(node.transform,x,y,w,h);return node.GetComponent<Image>();
        }
        static void Metal(Button b,bool gold=true)
        {
            PopupVisualStyle.Frame(b.image,gold,false);CanvasButtonFeedback.Register(b,true);
            foreach(var text in b.GetComponentsInChildren<Text>(true)){text.color=gold?new Color(.1f,.08f,.03f):LoadoutUI.Ink;PopupVisualStyle.Typography(text);}
        }
        static Text Label(Transform parent,string name,Text source,string value,float x,float y,float w,float h,int size)
        {
            var node=new GameObject(name,typeof(RectTransform),typeof(Text));node.transform.SetParent(parent,false);
            var text=node.GetComponent<Text>();text.font=source.font;text.fontSize=size;text.text=value;text.color=LoadoutUI.Ink;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            Place(node.transform,x,y,w,h);return text;
        }
        public static void Apply(GachaScreen screen,CanvasGameUI ui)
        {
            var console=screen.title.transform.parent;
            screen.panel.transform.Find("Crew Case Backdrop").gameObject.SetActive(false);
            screen.panel.GetComponent<Image>().color=new Color(.025f,.03f,.04f,.96f);
            PopupVisualStyle.Frame(console.GetComponent<Image>(),false,false);
            console.Find("Metal frame").GetComponent<PopupMetalFrame>().rectangular=true;
            foreach(var text in screen.GetComponentsInChildren<Text>(true))
            {
                text.color=LoadoutUI.Ink;
                if(text==screen.title||text.name=="Case Caption"||text==screen.caseReveal.heading||text.name=="Saved Notice")PopupVisualStyle.Typography(text,true);
            }
            foreach(var button in screen.GetComponentsInChildren<Button>(true))Metal(button,button!=screen.close);
            Place(console.Find("Military Supply Case"),0,-35,520,345);
            Place(console.Find("Case Caption"),0,-235,1000,40);
            Place(screen.message.transform,0,-282,1550,64);screen.message.fontSize=22;
            Place(screen.single.transform,-260,-375,440,88);Place(screen.multi.transform,260,-375,440,88);
            Place(screen.balance.transform,700,415,240,60);
            var gem=Image(console,"Gem Icon",550,415,48,48);gem.sprite=ui.CurrencyIcon(CurrencyType.Gems);gem.preserveAspect=true;gem.raycastTarget=false;
            // Odds stay one tap away, with room for each probability and the duplicate rules.
            var ratesButton=Image(console,"Drop Rates",0,-450,280,42);var buttonRates=ratesButton.gameObject.AddComponent<Button>();buttonRates.targetGraphic=ratesButton;
            Label(ratesButton.transform,"Label",screen.singleLabel,"DROP RATES",0,0,260,38,20);
            Metal(buttonRates,false);screen.dropRates=buttonRates;
            var overlay=Image(screen.panel.transform,"Drop Rates Overlay",0,0,1920,1080);overlay.color=new Color(0,0,0,.8f);
            var dismiss=overlay.gameObject.AddComponent<Button>();dismiss.targetGraphic=overlay;dismiss.transition=Selectable.Transition.None;
            var card=Image(overlay.transform,"Rates Panel",0,0,1260,740);PopupVisualStyle.Frame(card,false,false);
            var consume=card.gameObject.AddComponent<Button>();consume.targetGraphic=card;consume.transition=Selectable.Transition.None;
            card.transform.Find("Metal frame").GetComponent<PopupMetalFrame>().rectangular=true;
            var heading=Label(card.transform,"Rates Title",screen.title,"DROP RATES",0,290,1000,65,40);PopupVisualStyle.Typography(heading,true);
            screen.rates.transform.SetParent(card.transform,false);Place(screen.rates.transform,0,-30,1110,540);
            screen.rates.fontSize=25;screen.rates.alignment=TextAnchor.UpperLeft;screen.rates.horizontalOverflow=HorizontalWrapMode.Wrap;
            var close=Image(card.transform,"Close Drop Rates",0,0,56,56).gameObject.AddComponent<Button>();
            close.targetGraphic=close.GetComponent<Image>();
            PopupVisualStyle.CloseButton(close,ui.Skin.close);var cr=(RectTransform)close.transform;cr.anchorMin=cr.anchorMax=cr.pivot=Vector2.one;cr.anchoredPosition=new Vector2(10,10);
            dismiss.onClick.AddListener(()=>overlay.gameObject.SetActive(false));close.onClick.AddListener(()=>overlay.gameObject.SetActive(false));
            buttonRates.onClick.AddListener(()=>{overlay.gameObject.SetActive(true);overlay.transform.SetAsLastSibling();});
            screen.ratesPanel=overlay.gameObject;overlay.gameObject.SetActive(false);
            var rewardFrame=Image(screen.caseReveal.overlay.transform,"Reward Metal Panel",0,0,1760,960);rewardFrame.raycastTarget=false;
            PopupVisualStyle.Frame(rewardFrame,false,false);rewardFrame.transform.Find("Metal frame").GetComponent<PopupMetalFrame>().rectangular=true;
            rewardFrame.transform.SetSiblingIndex(1);screen.caseReveal.rewardFrame=rewardFrame.gameObject;rewardFrame.gameObject.SetActive(false);
            Place(screen.caseReveal.continueButton.transform,0,-425,360,75);
            Place(screen.caseReveal.overlay.transform.Find("Saved Notice"),0,-340,1600,50);
            screen.caseReveal.overlay.transform.SetAsLastSibling();
        }
        public static void Tabs(GachaScreen screen,bool crew)
        {
            foreach(var button in new[]{screen.equipmentTab,screen.crewTab})
            {
                bool active=button==screen.crewTab?crew:!crew;
                var frame=button.transform.Find("Metal frame").GetComponent<PopupMetalFrame>();frame.gold=active;frame.SetVerticesDirty();
                // Tabs remain navigable controls; active state is communicated by their metal finish.
                button.interactable=true;
                button.GetComponentInChildren<Text>(true).color=active?new Color(.1f,.08f,.03f):LoadoutUI.Ink;
            }
        }
    }
}
