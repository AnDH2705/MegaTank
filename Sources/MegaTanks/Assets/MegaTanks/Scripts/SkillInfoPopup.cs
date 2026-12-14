using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    // Shared equipment/crew popup using the same AntiqueOliCom atlas as their screens.
    public sealed class SkillInfoPopup : MonoBehaviour
    {
        public CrewBitmapText Title { get; private set; }
        public CrewBitmapText Status { get; private set; }
        public CrewBitmapText Body { get; private set; }
        CrewBitmapText hint;
        GameObject backdrop;
        Image divider;
        Button close;
        public Button DismissBackdrop => backdrop != null ? backdrop.GetComponent<Button>() : null;
        public void Dismiss() => gameObject.SetActive(false);
        void OnDisable() { if(backdrop!=null)backdrop.SetActive(false); }
        void OnDestroy() { if(backdrop!=null)Destroy(backdrop); }
        CrewBitmapText Label(string name,CrewBitmapText source,float size,Color color)
        {
            var node=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(CrewBitmapText));node.transform.SetParent(transform,false);
            var rect=(RectTransform)node.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            var text=node.GetComponent<CrewBitmapText>();text.atlas=source.atlas;text.metrics=source.metrics;text.fontSize=size;text.color=color;text.raycastTarget=false;return text;
        }
        public static void Show(GameObject box,CrewBitmapText reference,CanvasUISkin skin,string title,string status,string description,bool unlocked)
        {
            var popup=box.GetComponent<SkillInfoPopup>();if(popup==null)popup=box.AddComponent<SkillInfoPopup>();
            if(popup.Title==null)
            {
                var legacy=box.transform.Find("Text").GetComponent<Text>();legacy.enabled=false;
                var image=box.GetComponent<Image>();image.sprite=skin.panel;image.type=Image.Type.Sliced;image.color=new Color(.10f,.12f,.16f,1);
                PopupVisualStyle.Frame(image,false,false);
                var frame=box.transform.Find("Metal frame").GetComponent<PopupMetalFrame>();
                frame.rectangular=true;frame.bolts=false;frame.SetVerticesDirty();
                image.raycastTarget=true;
                // The panel consumes clicks without dismissing while its close button and backdrop dismiss explicitly.
                box.GetComponent<Button>().onClick.RemoveAllListeners();
                popup.Title=popup.Label("Skill Title",reference,16,new Color(1,.85f,.35f));
                popup.Status=popup.Label("Skill Status",reference,10,Color.white);
                popup.Body=popup.Label("Skill Description",reference,14,new Color(.96f,.97f,.98f));
                popup.hint=popup.Label("Dismiss Hint",reference,9,new Color(.7f,.75f,.8f));
                var line=new GameObject("Header Divider",typeof(RectTransform),typeof(Image));line.transform.SetParent(box.transform,false);
                popup.divider=line.GetComponent<Image>();popup.divider.color=new Color(1,.79f,.25f,.35f);popup.divider.raycastTarget=false;
                var button=new GameObject("Close Skill Info",typeof(RectTransform),typeof(Image),typeof(Button));button.transform.SetParent(box.transform,false);
                popup.close=button.GetComponent<Button>();popup.close.onClick.AddListener(popup.Dismiss);
                PopupVisualStyle.CloseButton(popup.close,skin.close);
            }
            var parent=(RectTransform)box.transform.parent;
            float width=Mathf.Min(400,parent.rect.width-32),content=width-56;
            popup.Title.Value=Wrap(title,reference,16,content-44);popup.Status.Value=Wrap(status,reference,10,content);
            popup.Status.color=unlocked?new Color(.35f,1,.75f):new Color(.74f,.76f,.79f);
            popup.Body.Value=Wrap(description,reference,14,content);popup.hint.Value="TAP OUTSIDE TO CLOSE";
            float titleHeight=popup.Title.Value.Split('\n').Length*19.2f, statusHeight=popup.Status.Value.Split('\n').Length*12;
            float bodyHeight=popup.Body.Value.Split('\n').Length*16.8f;
            Place(popup.Title,28,28,content-44,titleHeight);Place(popup.Status,28,36+titleHeight,content,statusHeight);
            float bodyTop=58+titleHeight+statusHeight;
            Place(popup.Body,28,bodyTop,content,bodyHeight);
            float height=bodyTop+bodyHeight+63;Place(popup.hint,28,height-42,content,12);
            var lineRect=(RectTransform)popup.divider.transform;lineRect.anchorMin=lineRect.anchorMax=lineRect.pivot=new Vector2(0,1);lineRect.anchoredPosition=new Vector2(28,-bodyTop+12);lineRect.sizeDelta=new Vector2(content,1);
            var closeRect=(RectTransform)popup.close.transform;closeRect.anchorMin=closeRect.anchorMax=closeRect.pivot=new Vector2(1,1);closeRect.anchoredPosition=new Vector2(10,10);closeRect.sizeDelta=new Vector2(32,32);
            var rect=(RectTransform)box.transform;rect.sizeDelta=new Vector2(width,height);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;
            box.SetActive(true);box.transform.SetAsLastSibling();
            popup.ShowBackdrop();
        }
        void ShowBackdrop()
        {
            var root=transform.parent.GetComponentInParent<Canvas>().rootCanvas;
            int order=root.sortingOrder+100;
            if(backdrop==null)
            {
                backdrop=new GameObject("Dismiss Backdrop",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(Image),typeof(Button));
                backdrop.transform.SetParent(root.transform,false);
                var rect=(RectTransform)backdrop.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                var image=backdrop.GetComponent<Image>();image.color=new Color(.015f,.02f,.03f,.76f);image.raycastTarget=true;
                var button=backdrop.GetComponent<Button>();button.transition=Selectable.Transition.None;button.onClick.AddListener(Dismiss);
            }
            var overlay=backdrop.GetComponent<Canvas>();overlay.overrideSorting=true;overlay.sortingLayerID=root.sortingLayerID;overlay.sortingOrder=order;
            var panel=GetComponent<Canvas>();if(panel==null)panel=gameObject.AddComponent<Canvas>();panel.overrideSorting=true;panel.sortingLayerID=root.sortingLayerID;panel.sortingOrder=order+1;
            if(GetComponent<GraphicRaycaster>()==null)gameObject.AddComponent<GraphicRaycaster>();
            backdrop.SetActive(true);backdrop.transform.SetAsLastSibling();
        }
        static void Place(CrewBitmapText text,float x,float y,float width,float height)
        {text.rectTransform.anchoredPosition=new Vector2(x,-y);text.rectTransform.sizeDelta=new Vector2(width,height);}
        static string Wrap(string value,CrewBitmapText reference,float fontSize,float width)
        {
            var metrics=JsonUtility.FromJson<CrewBitmapText.Metrics>(reference.metrics.text);var advances=new Dictionary<int,float>();
            foreach(var glyph in metrics.glyphs)advances[glyph.code]=glyph.advance*fontSize/64;
            var result=new List<string>();
            foreach(string paragraph in value.Split('\n'))
            {
                string line="";float used=0;
                foreach(string word in paragraph.Split(' '))
                {
                    float length=0;foreach(char c in word)if(advances.TryGetValue(c,out float a))length+=a;
                    float space=advances.TryGetValue(' ',out float s)?s:fontSize*.3f;
                    if(line.Length>0&&used+space+length>width){result.Add(line);line="";used=0;}
                    if(line.Length>0){line+=" ";used+=space;}line+=word;used+=length;
                }
                result.Add(line);
            }
            return string.Join("\n",result);
        }
    }
}
