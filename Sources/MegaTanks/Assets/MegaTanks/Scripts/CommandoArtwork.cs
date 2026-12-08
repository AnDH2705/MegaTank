using Spine.Unity;
using UnityEngine;
namespace MegaTanks
{
    public sealed class CommandoArtwork : MonoBehaviour
    {
        [SerializeField] SkeletonAnimation animation;
        [SerializeField] string attackAnimation="shovel_attack";
        [SerializeField] string moveAnimation="walk";
        System.Action pendingImpact;
        Spine.TrackEntry attackEntry;
        MeshRenderer meshRenderer;
        Color combatTint = Color.white;
        public bool IsAttacking=>animation.AnimationState.GetCurrent(0) is Spine.TrackEntry entry&&entry.Animation.Name==attackAnimation&&!entry.IsComplete;
        public SkeletonAnimation Animation=>animation;
        public string CurrentAnimation=>animation.AnimationState.GetCurrent(0)?.Animation.Name;
        public void Configure(SkeletonAnimation visual,string attack="shovel_attack"){animation=visual;attackAnimation=attack;ResetVisual();}
        internal void SetCombatMaterial(Material material)
        {
            var overrides = animation.CustomMaterialOverride;
            overrides.Clear();
            if (material != null)
                overrides[animation.skeletonDataAsset.atlasAssets[0].PrimaryMaterial] = material;
        }

        internal void SetVisible(bool visible)
        {
            if (meshRenderer == null) meshRenderer = animation.GetComponent<MeshRenderer>();
            meshRenderer.enabled = visible;
        }
        internal void SetCombatTint(Color tint) => combatTint = tint;

        public void ResetVisual()
        {
            CancelAttack();
            animation.Initialize(false);animation.UpdateTiming=UpdateTiming.ManualUpdate;
            animation.AnimationState.ClearTracks();animation.Skeleton.SetToSetupPose();animation.Skeleton.ScaleX=1;
            animation.AnimationState.SetAnimation(0,"idle",true);Advance(0);
        }
        public void Face(float direction){if(Mathf.Abs(direction)>.0001f)animation.Skeleton.ScaleX=direction<0?-1:1;}
        internal void SetPhysicsReference(Transform reference)
        {
            if (animation.PhysicsMovementRelativeTo != reference)
                animation.PhysicsMovementRelativeTo = reference;
        }

        public void Locomotion(bool moving)
        {
            var current=animation.AnimationState.GetCurrent(0);
            if(current!=null&&current.Animation.Name==attackAnimation&&!current.IsComplete)return;
            string next=moving?moveAnimation:"idle";
            if(current==null||current.Animation.Name!=next)animation.AnimationState.SetAnimation(0,next,true);
        }
        public void Sit()
        {
            const string seated = "sit_drive";
            var state = animation.AnimationState;
            if (CurrentAnimation != seated && animation.Skeleton.Data.FindAnimation(seated) != null)
                state.SetAnimation(0, seated, true);
        }
        public void CancelAttack(){pendingImpact=null;attackEntry=null;}
        void OnDisable()=>CancelAttack();
        void Impact(Spine.TrackEntry entry)
        {
            if(entry!=attackEntry)return;
            var callback=pendingImpact;pendingImpact=null;callback?.Invoke();
        }
        public void Attack(System.Action onImpact=null)
        {
            CancelAttack();
            attackEntry=animation.AnimationState.SetAnimation(0,attackAnimation,false);pendingImpact=onImpact;
            attackEntry.Event+=(entry,evt)=>{if(evt.Data.Name.IndexOf("hit",System.StringComparison.OrdinalIgnoreCase)>=0)Impact(entry);};
            // A skeleton without hit events still resolves a single impact at the end of its swing.
            attackEntry.Complete+=Impact;
            attackEntry.Interrupt+=entry=>{if(entry==attackEntry)CancelAttack();};
            animation.AnimationState.AddAnimation(0,"idle",true,0);
        }
        public float Die()
        {
            CancelAttack();
            var entry=animation.AnimationState.SetAnimation(0,"death",false);
            return entry.Animation.Duration;
        }
        public void Advance(float seconds)
        {
            animation.Update(Mathf.Max(0,seconds));
            animation.Skeleton.R=combatTint.r;animation.Skeleton.G=combatTint.g;animation.Skeleton.B=combatTint.b;
            animation.LateUpdate();
        }
    }
}
