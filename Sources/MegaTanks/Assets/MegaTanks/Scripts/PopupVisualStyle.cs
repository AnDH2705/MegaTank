using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    // Decorations never receive input; original bindings and callbacks remain in charge.
    public static class PopupVisualStyle
    {
        static CrewBitmapText font;
        static bool Secondary(string name)=>name=="Battle Settings"||name=="Return Home"||name=="Result Home"||name=="Cancel Leave";
        public static void Configure(CrewBitmapText reference)=>font=reference;
        public static void CloseButton(Button button,Sprite icon)
        {
            Frame(button.image,false,false);
            var symbol=new GameObject("Close Symbol",typeof(RectTransform),typeof(Image));symbol.transform.SetParent(button.transform,false);
            var rect=(RectTransform)symbol.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(8,8);rect.offsetMax=new Vector2(-8,-8);
            var image=symbol.GetComponent<Image>();image.sprite=icon;image.color=Color.white;image.preserveAspect=true;image.raycastTarget=false;
            CanvasButtonFeedback.Register(button);
        }
        public static void Frame(Image image,bool gold=false,bool bolts=true)
        {
            if(image==null)return;
            image.color=Color.clear;
            var child=image.transform.Find("Metal frame");
            if(child==null)
            {
                var r=new GameObject("Metal frame",typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(image.transform,false);
                r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.SetAsFirstSibling();
                var frame=r.gameObject.AddComponent<PopupMetalFrame>();frame.gold=gold;frame.bolts=bolts;frame.raycastTarget=false;
            }
        }
        public static void Typography(Text text,bool heading=false)
        {
            if(text==null)return;
            text.fontStyle=FontStyle.BoldAndItalic;
            if(font==null)return;
            var mirror=text.GetComponent<PopupBitmapLabel>()??text.gameObject.AddComponent<PopupBitmapLabel>();
            mirror.Configure(text,font,heading);
        }
        public static void Apply(UIView view)
        {
            foreach(var image in view.GetComponentsInChildren<Image>(true))
            {
                string name=image.name;
                if(name=="Popup Panel"||name=="Pause Panel")Frame(image);
                else if(name=="Screen Background")
                {
                    image.color=new Color(.02f,.025f,.035f,.72f);
                    if(image.transform.Find("Metal frame")==null)
                    {
                        var r=new GameObject("Metal frame",typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(image.transform,false);
                        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(65,45);r.offsetMax=new Vector2(-65,-45);
                        var frame=r.gameObject.AddComponent<PopupMetalFrame>();frame.raycastTarget=false;
                    }
                }
                else if(name=="Popup Header"||name.StartsWith("Decor "))image.color=Color.clear;
                else if(name=="Fill"||name=="Switch Fill")image.color=new Color(1,.79f,.12f);
            }
            foreach(var button in view.GetComponentsInChildren<Button>(true))
            {
                if(button.name=="Dismiss Backdrop")continue;
                if(button.name=="Close Popup"){Frame(button.image,false,false);continue;}
                if(button.image!=null&&button.GetComponent<Slider>()==null)Frame(button.image,!Secondary(button.name),false);
            }
            foreach(var text in view.GetComponentsInChildren<Text>(true))
            {
                bool title=text.name.Contains("Title");
                if(text.name=="Sound Label"||text.name=="Music Label"||text.name=="Vibration Label")Typography(text);
                if(title||text.name=="Label")Typography(text,title);
                if(text.name=="Label"&&text.transform.parent.GetComponent<Button>()!=null&&text.transform.parent.name!="Dismiss Backdrop")text.color=Secondary(text.transform.parent.name)?new Color(1,.96f,.85f):new Color(.08f,.065f,.025f);
                else if(title)text.color=new Color(1,.96f,.85f);
            }
        }
    }
}
