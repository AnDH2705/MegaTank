using Spine.Unity;
using UnityEngine;

namespace MegaTanks
{
    [DefaultExecutionOrder(-50)]
    public sealed class HelicopterArtwork : MonoBehaviour
    {
        [SerializeField] Transform airframe,rotorPlane,rotorSpin,tailRotor,gun;
        [SerializeField] SkeletonAnimation pilot;
        [SerializeField] Vector2 gunAxis;
        [SerializeField] float rotorSpeed=720,tailRotorSpeed=1800,bobAmplitude=.025f,bankDegrees=2;
        EnemyEntity owner;
        float time,fireTime;
        Vector2 aimDirection;
        bool aimed;
        Quaternion gunRest;
        Vector3 bodyRest;
        public Transform RotorPlane=>rotorPlane;
        public Transform RotorSpin=>rotorSpin;
        public Transform TailRotor=>tailRotor;
        public Transform Gun=>gun;
        public SkeletonAnimation Pilot=>pilot;
        public string PilotAnimation=>pilot.AnimationState.GetCurrent(0)?.Animation.Name;
        public Vector2 FireDirection=>gun.TransformVector(gunAxis).normalized;
        public void Configure(Transform body,Transform projection,Transform spin,Transform tail,Transform weapon,SkeletonAnimation crew,Vector2 nativeGunAxis)
        {
            airframe=body;rotorPlane=projection;rotorSpin=spin;tailRotor=tail;gun=weapon;pilot=crew;gunAxis=nativeGunAxis.normalized;
        }
        public void Attach(EnemyEntity entity)
        {
            owner=entity;time=fireTime=0;aimed=false;bodyRest=airframe.localPosition;gunRest=gun.localRotation;
            pilot.Initialize(false);pilot.UpdateTiming=UpdateTiming.ManualUpdate;
            pilot.AnimationState.SetAnimation(0,"sit_drive",true);pilot.Update(0);pilot.LateUpdate();
        }
        public void Aim(Vector2 direction)
        {
            if(direction.sqrMagnitude<.000001f)return;
            aimDirection=direction;aimed=true;ApplyAim();
        }
        void ApplyAim()
        {
            var local=gun.parent.InverseTransformVector(aimDirection);
            float angle=Mathf.Atan2(local.y,local.x)-Mathf.Atan2(gunAxis.y,gunAxis.x);
            gun.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
        }
        public void Fire()
        {
            fireTime=.18f;pilot.AnimationState.SetAnimation(0,"sit_fire",false);pilot.Update(0);pilot.LateUpdate();
        }
        void Update()=>Tick(Time.deltaTime);
        public void Tick(float seconds)
        {
            if(owner==null||!owner.Alive||BattleGame.Instance==null||!BattleGame.Instance.Running)return;
            float delta=Mathf.Max(0,seconds);time+=delta;fireTime=Mathf.Max(0,fireTime-delta);
            rotorSpin.Rotate(0,0,-rotorSpeed*delta);tailRotor.Rotate(0,0,-tailRotorSpeed*delta);
            airframe.localPosition=bodyRest+Vector3.up*(Mathf.Sin(time*2.1f)*bobAmplitude);
            airframe.localRotation=Quaternion.Euler(0,0,Mathf.Sin(time*1.3f)*bankDegrees);
            if(aimed)ApplyAim();else gun.localRotation=gunRest;
            if(fireTime<=0&&PilotAnimation!="sit_drive")pilot.AnimationState.SetAnimation(0,"sit_drive",true);
            pilot.Update(delta);pilot.LateUpdate();
        }
    }
}
