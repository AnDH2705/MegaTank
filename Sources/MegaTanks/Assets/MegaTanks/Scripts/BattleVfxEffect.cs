using UnityEngine;

namespace MegaTanks
{
    public sealed class BattleVfxEffect : MonoBehaviour
    {
        BattleVfxClip clip;
        SpriteRenderer sprite;
        Transform anchor;
        bool attached;
        Vector3 anchorDirection;
        float age, lifetime;
        GameObject particleObject;
        MegaTankVFX.VfxAutoRelease particleRelease;
        bool particleMode, finished;
        public GameObject ParticleObject => particleObject;
        internal int Version { get; private set; }

        internal void Activate()
        {
            Version++;
            gameObject.SetActive(true);
        }

        internal bool IsPlaying(int version)=>Version==version&&!finished&&gameObject.activeInHierarchy;

        internal void Cancel(int version)
        {
            if(!IsPlaying(version))return;
            finished=true;
            gameObject.SetActive(false);
        }

        public void ConfigureParticle(GameObject prefab,BattleVfxKind kind,Vector2 position,Vector2 direction,
            float scale,Transform follow,bool projectile)
        {
            Kind=kind;particleMode=true;anchor=follow;attached=follow!=null;
            transform.position=position;
            transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            if(attached)anchorDirection=anchor.InverseTransformVector(direction);
            particleObject=MegaTankVFX.VfxAutoRelease.Spawn(prefab,position,transform.rotation,scale,!projectile);
            particleObject.transform.SetParent(transform,true);
            particleRelease=particleObject.GetComponent<MegaTankVFX.VfxAutoRelease>();
            if(projectile)particleRelease.Lifetime=float.PositiveInfinity;
        }

        internal void DetachFrom(Transform source,Vector2 position)
        {
            if(source==null||anchor!=source)return;
            if(particleMode)Detach(position);
            else finished=true;
        }

        // Stop emission without removing the existing world-space smoke and trail.
        void Detach(Vector2 position)
        {
            if(!particleMode)return;
            transform.position=position;
            attached=false;anchor=null;
            if(particleObject!=null&&particleObject.transform.parent==transform)
                particleRelease.StopEmission();
        }

        internal void Recycle()
        {
            if(particleObject!=null&&particleObject.transform.parent==transform)particleRelease.ReturnToPool();
            particleObject=null;particleRelease=null;
            clip=null;anchor=null;
            attached=particleMode=finished=false;
            age=lifetime=0;
            transform.localScale=Vector3.one;
            if(sprite!=null){sprite.enabled=false;sprite.color=Color.white;}
        }
        public BattleVfxKind Kind { get; private set; }
        public float Age => age;

        public void Configure(BattleVfxKind kind, BattleVfxClip data, float size, int order,
            Transform follow, float seconds, Vector2 direction)
        {
            Kind=kind;clip=data;anchor=follow;attached=follow!=null;lifetime=seconds;
            if(sprite==null)sprite=gameObject.AddComponent<SpriteRenderer>();
            sprite.enabled=true;sprite.sprite=clip.frames[0];
            sprite.sortingOrder=order;
            transform.localScale=Vector3.one*(size/(sprite.sprite.rect.width/sprite.sprite.pixelsPerUnit));
            transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            if(attached) anchorDirection=anchor.InverseTransformVector(direction);
        }

        public bool Tick(float delta)
        {
            if(finished)return false;
            if(attached)
            {
                if(anchor==null || !anchor.gameObject.activeInHierarchy)
                {
                    if(particleMode)Detach(transform.position);
                    else return false;
                }
                if(attached)
                {
                transform.position=anchor.position;
                Vector3 direction=anchor.TransformVector(anchorDirection);
                transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                }
            }
            age+=delta;
            if(particleMode)return particleObject!=null&&particleObject.activeSelf&&particleObject.transform.parent==transform;
            int frame=Mathf.FloorToInt(age*clip.framesPerSecond);
            if((lifetime>0&&age>=lifetime)||(!clip.loop&&frame>=clip.frames.Length))return false;
            var next=clip.frames[clip.loop?frame%clip.frames.Length:frame];
            if(sprite.sprite!=next)sprite.sprite=next;
            if(Kind==BattleVfxKind.GroundFire&&lifetime>0)
                sprite.color=new Color(1,1,1,Mathf.Clamp01((lifetime-age)/.4f));
            return true;
        }
    }
}
