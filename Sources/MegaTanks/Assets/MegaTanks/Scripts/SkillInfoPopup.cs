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
                PopupVisualStyle.Frame(image);
                popup.Title=popup.Label("Skill Title",reference,14,new Color(1,.85f,.35f));
                popup.Status=popup.Label("Skill Status",reference,10,Color.white);
                popup.Body=popup.Label("Skill Description",reference,12,new Color(.94f,.94f,.88f));
                popup.hint=popup.Label("Dismiss Hint",reference,9,new Color(.7f,.75f,.8f));
            }
            popup.Title.Value=Wrap(title,reference,14,264);popup.Status.Value=Wrap(status,reference,10,264);
            popup.Status.color=unlocked?new Color(.35f,1,.75f):new Color(.74f,.76f,.79f);
            popup.Body.Value=Wrap(description,reference,12,264);popup.hint.Value="TAP TO CLOSE";
            float titleHeight=popup.Title.Value.Split('\n').Length*17, statusHeight=popup.Status.Value.Split('\n').Length*12;
            float bodyHeight=popup.Body.Value.Split('\n').Length*14.4f;
            Place(popup.Title,18,14,264,titleHeight);Place(popup.Status,18,20+titleHeight,264,statusHeight);
            Place(popup.Body,18,29+titleHeight+statusHeight,264,bodyHeight);
            float height=61+titleHeight+statusHeight+bodyHeight;Place(popup.hint,18,height-24,264,12);
            var rect=(RectTransform)box.transform;rect.sizeDelta=new Vector2(300,height);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            var parent=(RectTransform)rect.parent;
            rect.anchoredPosition=new Vector2(Mathf.Clamp(330,8,Mathf.Max(8,parent.rect.width-308)),-Mathf.Clamp(120,8,Mathf.Max(8,parent.rect.height-height-8)));
            box.SetActive(true);box.transform.SetAsLastSibling();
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
