using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace MegaTanks
{
    [RequireComponent(typeof(Button))]
    public sealed class ButtonClickFeedback : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,ISelectHandler,IDeselectHandler,ISubmitHandler
    {
        Button button;
        readonly List<ButtonSurfaceEffect> effects=new List<ButtonSurfaceEffect>();
        bool hover,held,focused,disabled;
        float submitUntil;
        public float Press {get;private set;}
        public float Highlight {get;private set;}
        public bool Disabled=>button==null||!button.isActiveAndEnabled||!button.IsInteractable();
        public float Depth=>Mathf.Clamp(((RectTransform)transform).rect.height*.045f,.7f,4f);
        void Awake(){button=GetComponent<Button>();RefreshGraphics();}
        public void RefreshGraphics()
        {
            if(button==null)button=GetComponent<Button>();effects.Clear();
            var frame=transform.Find("Metal frame");
            foreach(var graphic in GetComponentsInChildren<Graphic>(true))
            {
                if(graphic.GetComponentInParent<Button>()!=button)continue;
                var effect=graphic.GetComponent<ButtonSurfaceEffect>()??graphic.gameObject.AddComponent<ButtonSurfaceEffect>();
                effect.Owner=this;
                effect.Surface=frame!=null?graphic.transform==frame:graphic==button.targetGraphic;
                effects.Add(effect);
            }
        }
        void LateUpdate()
        {
            bool off=Disabled;
            if(off){held=false;submitUntil=0;}
            float press=off?0:Mathf.MoveTowards(Press,held&&hover||Time.unscaledTime<submitUntil?1:0,Time.unscaledDeltaTime*20);
            float light=off?0:Mathf.MoveTowards(Highlight,hover||focused?1:0,Time.unscaledDeltaTime*12);
            if(off==disabled&&Mathf.Approximately(press,Press)&&Mathf.Approximately(light,Highlight))return;
            disabled=off;Press=press;Highlight=light;Dirty();
        }
        void Dirty(){foreach(var effect in effects)if(effect!=null)effect.Refresh();}
        void OnDisable(){hover=held=focused=false;submitUntil=0;Press=Highlight=0;Dirty();}
        public void OnPointerEnter(PointerEventData e){hover=true;}
        public void OnPointerExit(PointerEventData e){hover=false;}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&!Disabled){held=true;hover=true;}}
        public void OnPointerUp(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)held=false;}
        public void OnSelect(BaseEventData e){focused=true;}
        public void OnDeselect(BaseEventData e){focused=false;held=false;}
        public void OnSubmit(BaseEventData e){if(!Disabled)submitUntil=Time.unscaledTime+.1f;}
    }
}
