using System.Collections.Generic;
using UnityEngine;
namespace MegaTanks
{
    public sealed class RankSkillCue : MonoBehaviour
    {
        static Material cueMaterial;
        static readonly List<RankSkillCue> active=new List<RankSkillCue>();
        float remaining, dropHeight, dropDuration; Transform follow; bool bound; Vector3 offset; LineRenderer line;
        void OnEnable()=>active.Add(this);
        void OnDisable()=>active.Remove(this);
        internal static void Clear()
        {
            for(int i=active.Count-1;i>=0;i--)RemoveCue(i);
        }
        public static void Cancel(string label,Transform owner=null)
        {
            for(int i=active.Count-1;i>=0;i--)
            {
                var cue=active[i];
                if(cue.name==label&&(owner==null||cue.follow==owner))RemoveCue(i);
            }
        }
        static void RemoveCue(int index)
        {
            var cue=active[index];
            active.RemoveAt(index);
            cue.gameObject.SetActive(false);
            Destroy(cue.gameObject);
        }
        public static void Show(string label,Vector2 position,Color color,float radius,float duration,Transform follow=null,Sprite artwork=null,float drop=0)
        {
            var cue=new GameObject(label).AddComponent<RankSkillCue>();cue.transform.position=position;cue.remaining=duration;cue.follow=follow;cue.bound=follow!=null;
            if(follow!=null)cue.offset=cue.transform.position-follow.position;
            cue.dropHeight=drop; cue.dropDuration=duration;
            cue.transform.position+=Vector3.up*drop;
            if(cueMaterial==null)cueMaterial=new Material(Shader.Find("Sprites/Default"));
            cue.line=cue.gameObject.AddComponent<LineRenderer>();cue.line.sharedMaterial=cueMaterial;cue.line.useWorldSpace=false;
            cue.line.loop=true;cue.line.positionCount=32;cue.line.startWidth=cue.line.endWidth=.045f;cue.line.sortingOrder=90;
            cue.line.startColor=cue.line.endColor=color;
            for(int i=0;i<32;i++){float angle=i*Mathf.PI*2/32;cue.line.SetPosition(i,new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*radius);}
            if(artwork!=null)
            {
                var visual=new GameObject("Accessory artwork").AddComponent<SpriteRenderer>();
                visual.transform.SetParent(cue.transform,false);
                visual.sprite=artwork;
                visual.sortingOrder=92;
                visual.transform.localScale=Vector3.one*(radius*2/Mathf.Max(artwork.bounds.size.x,artwork.bounds.size.y));
            }
            if(label=="Afterimage"&&BattleGame.Instance.Artwork!=null)
            {
                foreach(var source in BattleGame.Instance.Artwork.GetComponentsInChildren<SpriteRenderer>())
                {
                    if(!source.enabled||source.sprite==null)continue;
                    var ghost=new GameObject("Afterimage sprite").AddComponent<SpriteRenderer>();ghost.sprite=source.sprite;ghost.color=new Color(.3f,.9f,1,.28f);ghost.sortingOrder=source.sortingOrder+1;
                    ghost.transform.SetParent(cue.transform,true);ghost.transform.position=source.transform.position+Vector3.left*.35f;ghost.transform.rotation=source.transform.rotation;ghost.transform.localScale=source.transform.lossyScale;
                }
            }
            if(label=="Evasion smoke")
                for(int i=0;i<5;i++)ShapeFactory.Create("Smoke puff",cue.transform,new Vector2((i-2)*.45f,.15f*Mathf.Sin(i)),Vector2.one*1.1f,new Color(.65f,.7f,.8f,.2f),true,89);
            if(label=="Repair drones")
                for(int i=0;i<3;i++)
                {
                    Vector2 point=new Vector2((i-1)*.8f,1+Mathf.Abs(i-1)*.3f);
                    ShapeFactory.Create("Repair drone",cue.transform,point,new Vector2(.3f,.15f),new Color(.4f,1,.6f),false,92);
                    ShapeFactory.Create("Drone light",cue.transform,point+Vector2.down*.2f,new Vector2(.07f,.3f),new Color(.4f,1,.6f,.4f),false,91);
                }
            if(label=="Medical pulse")
            {
                ShapeFactory.Create("Medical cross horizontal",cue.transform,Vector2.zero,new Vector2(.7f,.15f),Color.green,false,93);
                ShapeFactory.Create("Medical cross vertical",cue.transform,Vector2.zero,new Vector2(.15f,.7f),Color.green,false,93);
            }
            if(label=="Lock on")
            {
                ShapeFactory.Create("Reticle horizontal",cue.transform,Vector2.zero,new Vector2(1.7f,.025f),color,false,93);
                ShapeFactory.Create("Reticle vertical",cue.transform,Vector2.zero,new Vector2(.025f,1.7f),color,false,93);
            }
            if(label=="Driver cover")ShapeFactory.Create("Cover barrier",cue.transform,new Vector2(.9f,0),new Vector2(.12f,2),new Color(.4f,.8f,1,.4f),false,91);
        }
        void Update()
        {
            if(BattleGame.Instance==null){Destroy(gameObject);return;}
            if(bound&&follow==null){Destroy(gameObject);return;}
            if(!BattleGame.Instance.Running)return;
            if(follow!=null)transform.position=follow.position+offset;
            if(dropHeight>0)transform.position+=Vector3.up*dropHeight*Mathf.SmoothStep(0,1,remaining/dropDuration);
            remaining-=Time.deltaTime;if(remaining<=0)Destroy(gameObject);
        }
    }
    public sealed class RankSkillDelay : MonoBehaviour
    {
        float remaining;System.Action action;
        public static void Schedule(float delay,System.Action callback)
        {var pending=BattleGame.Instance.CreateEncounterTransient<RankSkillDelay>("Skill echo delay");pending.remaining=delay;pending.action=callback;}
        void OnDestroy(){if(BattleGame.Instance!=null)BattleGame.Instance.ForgetEncounterTransient(gameObject);}
        void Update()
            => Tick(Time.deltaTime);
        public void Tick(float delta)
        {if(BattleGame.Instance==null||!BattleGame.Instance.Running)return;remaining-=delta;if(remaining>0)return;enabled=false;var callback=action;action=null;callback?.Invoke();Destroy(gameObject);}
    }
}
