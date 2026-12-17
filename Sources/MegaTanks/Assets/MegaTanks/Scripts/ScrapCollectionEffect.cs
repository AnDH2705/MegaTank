using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Each piece bursts out of the chosen card, then curves into the live HUD counter.
    public sealed class ScrapCollectionEffect : MonoBehaviour
    {
        readonly RectTransform[] pieces = new RectTransform[7];
        readonly Vector2[] scatter = new Vector2[7];
        RectTransform root, destination;
        Vector2 start;
        BattleGame game;
        float age;
        int run;
        public static void Show(BattleGame game,Transform parent,Vector3 from,RectTransform target,Sprite art)
        {
            var effect=game.CreateEncounterTransient<ScrapCollectionEffect>("Scrap collection");
            effect.gameObject.AddComponent<RectTransform>();
            effect.transform.SetParent(parent,false);
            effect.root=(RectTransform)effect.transform;
            effect.root.anchorMin=Vector2.zero;effect.root.anchorMax=Vector2.one;
            effect.root.offsetMin=effect.root.offsetMax=Vector2.zero;
            var canvas=effect.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting=true;canvas.sortingOrder=2500;
            effect.game=game;effect.run=game.RunId;effect.destination=target;
            effect.start=effect.root.InverseTransformPoint(from);
            for(int i=0;i<effect.pieces.Length;i++)
            {
                var obj=new GameObject("Scrap "+i,typeof(RectTransform),typeof(Image));
                var rect=obj.GetComponent<RectTransform>();rect.SetParent(effect.root,false);
                rect.anchorMin=rect.anchorMax=Vector2.one*.5f;
                rect.sizeDelta=Vector2.one*(i%2==0?34:28);
                var image=obj.GetComponent<Image>();image.sprite=art;image.preserveAspect=true;image.raycastTarget=false;
                rect.anchoredPosition=effect.start;rect.localScale=Vector3.zero;
                effect.pieces[i]=rect;
                float angle=(35+i*23)*Mathf.Deg2Rad;
                effect.scatter[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(70+i%3*27);
            }
        }
        void Update()
        {
            if(game==null || !game.Deployed || game.RunId!=run || destination==null){Destroy(gameObject);return;}
            if(game.Paused)return;
            age+=Time.unscaledDeltaTime;
            Vector2 end=root.InverseTransformPoint(destination.TransformPoint(destination.rect.center));
            bool flying=false;
            for(int i=0;i<pieces.Length;i++)
            {
                float t=age-i*.055f;
                if(t<0)continue;
                if(t>=1.05f){pieces[i].gameObject.SetActive(false);continue;}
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
                pieces[i].localRotation=Quaternion.Euler(0,0,age*(i%2==0?240:-190));
            }
            if(!flying && age>1.05f)Destroy(gameObject);
        }
        void OnDestroy(){if(game!=null)game.ForgetEncounterTransient(gameObject);}
    }
}
