using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    public sealed class PopupBitmapLabel : MonoBehaviour
    {
        Text source;CrewBitmapText label;bool heading;
        public void Configure(Text text,CrewBitmapText reference,bool isHeading)
        {
            source=text;heading=isHeading;
            if(label==null)
            {
                var rect=new GameObject("Styled lettering",typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(transform,false);
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                label=rect.gameObject.AddComponent<CrewBitmapText>();label.raycastTarget=false;
            }
            label.atlas=reference.atlas;label.metrics=reference.metrics;Sync();
        }
        void LateUpdate()=>Sync();
        void Sync()
        {
            if(source==null||label==null)return;
            source.enabled=false;label.color=source.color;
            if(label.fontSize!=source.fontSize){label.fontSize=source.fontSize;label.SetVerticesDirty();}
            label.centered=source.alignment==TextAnchor.MiddleCenter||source.alignment==TextAnchor.UpperCenter||source.alignment==TextAnchor.LowerCenter;
            string value=System.Text.RegularExpressions.Regex.Replace(source.text??"","<.*?>","");
            string next="";
            if(heading&&value.Contains("→")){var parts=value.Split('→');value=parts[0].TrimEnd();next=parts[1].TrimStart();}
            else value=value.Replace("→",">").Replace("•","|");
            if(label.Value!=value)label.Value=value;
            if(label.UpgradeValue!=next)label.UpgradeValue=next;
        }
    }
}
