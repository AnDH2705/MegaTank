using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Resource icons burst out of the chosen card, then curve into the live HUD counter.
    public sealed class ScrapCollectionEffect : MonoBehaviour
    {
        readonly RectTransform[] pieces = new RectTransform[7];
        readonly Vector2[] scatter = new Vector2[7];
        RectTransform root, destination;
        Vector2 start;
        BattleGame game;
        float age;
        bool ammunition;
        System.Action arrived, interrupted;
        int run;
        public static ScrapCollectionEffect Show(BattleGame game,Transform parent,Vector3 from,RectTransform target,Sprite art,
            string resource="Scrap",bool ammunition=false,float horizontalSpread=0)
        {
            if(target==null || art==null)return null;
            var effect=game.CreateEncounterTransient<ScrapCollectionEffect>(resource+" collection");
            effect.gameObject.AddComponent<RectTransform>();
            effect.transform.SetParent(parent,false);
            effect.root=(RectTransform)effect.transform;
            effect.root.anchorMin=Vector2.zero;effect.root.anchorMax=Vector2.one;
            effect.root.offsetMin=effect.root.offsetMax=Vector2.zero;
            var canvas=effect.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting=true;canvas.sortingOrder=2500;
            effect.game=game;effect.run=game.RunId;effect.destination=target;
            effect.ammunition=ammunition;
            effect.start=effect.root.InverseTransformPoint(from);
            for(int i=0;i<effect.pieces.Length;i++)
            {
                var obj=new GameObject(resource+" "+i,typeof(RectTransform),typeof(Image));
                var rect=obj.GetComponent<RectTransform>();rect.SetParent(effect.root,false);
                rect.anchorMin=rect.anchorMax=Vector2.one*.5f;
                rect.sizeDelta=ammunition?new Vector2(50,24):Vector2.one*(i%2==0?34:28);
                var image=obj.GetComponent<Image>();image.sprite=art;image.preserveAspect=true;image.raycastTarget=false;
                rect.anchoredPosition=effect.start;rect.localScale=Vector3.zero;
                effect.pieces[i]=rect;
                float angle=(35+i*23)*Mathf.Deg2Rad;
                effect.scatter[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(70+i%3*27)
                    + Vector2.right*horizontalSpread;
            }
            return effect;
        }
        internal void WhenCollected(System.Action onArrival,System.Action onInterrupted)
        {arrived=onArrival;interrupted=onInterrupted;}
        void Update()=>Tick(Time.unscaledDeltaTime);
        internal void Tick(float delta)
        {
            if(game==null || !game.Deployed || game.RunId!=run || destination==null){Destroy(gameObject);return;}
            if(game.Paused)return;
            age+=Mathf.Max(0,delta);
            Vector2 end=root.InverseTransformPoint(destination.TransformPoint(destination.rect.center));
            bool flying=false;
            for(int i=0;i<pieces.Length;i++)
            {
                float t=age-i*.055f;
                if(t<0)continue;
                if(t>=1.05f)
                {
                    pieces[i].anchoredPosition=end;
                    if(i==0)
                    {
                        var notify=arrived;arrived=null;interrupted=null;
                        notify?.Invoke();
                    }
                    pieces[i].gameObject.SetActive(false);continue;
                }
                flying=true;
                Vector2 popped=start+scatter[i];
                Vector2 p;
                if(t<.26f)p=Vector2.Lerp(start,popped,1-Mathf.Pow(1-t/.26f,3));
                else
                {
                    float u=Mathf.Pow((t-.26f)/.79f,1.4f);
                    Vector2 control=Vector2.Lerp(popped,end,.5f)+Vector2.up*160;
                    p=(1-u)*(1-u)*popped+2*(1-u)*u*control+u*u*end;
                }
                pieces[i].anchoredPosition=p;
                float scale=t<.16f?Mathf.Lerp(0,1,t/.16f):Mathf.Lerp(1,.55f,Mathf.Clamp01((t-.8f)/.25f));
                pieces[i].localScale=Vector3.one*scale;
                pieces[i].localRotation=Quaternion.Euler(0,0,ammunition?90+Mathf.Sin(t*8+i)*12:age*(i%2==0?240:-190));
            }
            if(!flying && age>1.05f)Destroy(gameObject);
        }
        void OnDisable(){var notify=interrupted;arrived=null;interrupted=null;notify?.Invoke();}
        void OnDestroy(){if(game!=null)game.ForgetEncounterTransient(gameObject);}
    }
}
