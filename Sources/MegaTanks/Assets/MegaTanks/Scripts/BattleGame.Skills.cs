using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    // Only normal tank projectiles build passives. Bonus/area attacks retain damage
    // snapshots and marks, but never advance counters or trigger more projectiles.
    public sealed class TankShotContext
    {
        public CrewRole role;
        public int salvo;
        public bool normal, leading, overcharged;
        public float damageMultiplier=1;
        internal Vector2 origin;
        internal bool ammoSpent, damaged, refundOnMiss, sableQualified, sableBoosted;
        internal float accuracyBonus, criticalBonus, abilityPenetration;
        internal bool suppressing;
        internal bool forcedMiss;
        internal CrewDefinition abilitySource;
    }
    public sealed partial class BattleGame
    {
        float skillClock, lastHullHit, basicReductionUntil, shieldUntil, shieldHP;
        float lightChargeUntil, lightReady, heavyReady, smokeUntil, smokeReady;
        float pipEvasionUntil, pipReady, stationaryTime, coverUntil, coverReady;
        float droneUntil, medicalTime, repairTime, droneTime, camoConsumed=-100;
        bool shieldUsed, dronesUsed;
        Vector2 previousSkillPosition;
        readonly Dictionary<CrewRole,float> salvoDamage=new Dictionary<CrewRole,float>();
        readonly Dictionary<CrewRole,int> salvoIds=new Dictionary<CrewRole,int>();
        sealed class TargetSkillState
        {
            public float markUntil, lockReady, lockUntil;
            public readonly Queue<float> hits=new Queue<float>();
        }
        readonly Dictionary<EnemyEntity,TargetSkillState> targetSkills=new Dictionary<EnemyEntity,TargetSkillState>();
        EnemyEntity miloTarget, emberTarget;
        int miloHits,miloLastSalvo,emberStacks;
        float miloLastHit,emberLastHit;
        int lastRepairedRound=-1;
        public float SkillShieldHP => skillClock<shieldUntil?shieldHP:0;
        void EndSkillCover(){coverUntil=0;stationaryTime=0;RankSkillCue.Cancel("Driver cover");}
        public int ArmorTier(ArmorSkillFamily family)
        {
            if(Equipment==null||Progression==null)return 0;
            int Tier(ArmorDefinition armor) => armor!=null&&armor.skillFamily==family?WeaponSkills.Tier(Progression.Get(armor).Stars):0;
            return Mathf.Max(Tier(Equipment.Armor),Equipment.ArmorSlotCount>1?Tier(Equipment.SecondArmor):0);
        }
        public int AccessoryTier(AccessoryBonusType type)
        {
            int tier=0;if(Equipment==null)return tier;
            for(int i=0;i<Equipment.AccessorySlotCount;i++)
            {var a=Equipment.Accessories[i];if(a!=null&&a.skillFamily==AccessorySkillFamily.Legacy&&a.bonusType==type)tier=Mathf.Max(tier,WeaponSkills.Tier(Progression.Get(a).Stars));}
            return tier;
        }
        public int CrewSkillTier(CrewRole role)
        {
            var member=ActiveCrew(role);
            return member!=null&&IsWeaponManned(role)?WeaponSkills.Tier(Progression.Get(member).Stars):0;
        }
        public int LegacyCrewTier(CrewRole role)
            => ActiveCrew(role)?.UsesLegacySkills == true ? CrewSkillTier(role) : 0;

        int CrewTier(CrewRole role, CrewSkillFamily family)
            => ActiveCrew(role)?.skillFamily == family ? CrewSkillTier(role) : 0;
        void ApplyArmorSkillStats(TankStats result,ArmorDefinition first,ArmorDefinition second)
        {
            bool basic=false,light=false,heavy=false;
            foreach(var armor in new[]{first,second})
            {
                if(armor==null)continue;int tier=WeaponSkills.Tier(Progression!=null?Progression.Get(armor).Stars:0);
                if(armor.skillFamily==ArmorSkillFamily.Basic&&tier>=1)basic=true;
                if(armor.skillFamily==ArmorSkillFamily.Light&&tier>=1){light=true;if(tier>=2)result.evasion+=5;}
                if(armor.skillFamily==ArmorSkillFamily.Heavy&&tier>=1){heavy=true;if(tier>=2)result.criticalBonusMultiplier*=.7f;}
            }
            if(basic)result.maxHull*=1.10f;
            if(light&&result.advanceSpeed>0)result.advanceSpeed*=1.10f;
            if(heavy)result.armor*=1.20f;
        }
        public void ResetRankSkills(bool newRun=false)
        {
            ResetAdvancedAccessories();
            ResetAdvancedArmor();
            ResetAdvancedCrew();
            ResetAbilities(newRun);
            skillClock=lastHullHit=0;basicReductionUntil=shieldUntil=shieldHP=0;
            lightChargeUntil=lightReady=heavyReady=smokeUntil=smokeReady=0;
            pipEvasionUntil=pipReady=stationaryTime=coverUntil=coverReady=0;
            droneUntil=medicalTime=repairTime=droneTime=0;shieldUsed=dronesUsed=false;
            camoConsumed=-100;
            salvoDamage.Clear();salvoIds.Clear();targetSkills.Clear();miloTarget=emberTarget=null;miloHits=emberStacks=miloLastSalvo=0;
            previousSkillPosition=Artwork!=null?(Vector2)Artwork.transform.position:Vector2.zero;
            if(newRun)lastRepairedRound=-1;
            foreach(var unit in alliedCrew)unit.ResetSkillCounter();
            RankSkillCue.Clear();
        }
        public float TankSkillReloadMultiplier(CrewRole role)
            =>(AccessoryTier(AccessoryBonusType.ReloadSpeed)>=1?.90f:1)*(role==CrewRole.WeaponSpecialist&&LegacyCrewTier(role)>=1?.90f:1);
        public float SkillReloadDuration(CrewRole role,int salvo,float baseDuration)
        {
            float duration=baseDuration*TankSkillReloadMultiplier(role);
            if(AccessoryTier(AccessoryBonusType.ReloadSpeed)>=3&&salvo%5==0)
            {duration*=.5f;RankSkillCue.Show("Rapid feed",TankAimPoint,Color.yellow,1,.7f,Artwork.transform);}
            return ApplyAdvancedCrewReload(role,ApplyAdvancedArmorReload(role,FirstRoundReload(role,duration)));
        }
        public bool PreserveNormalAmmo() => AccessoryTier(AccessoryBonusType.ReloadSpeed)>=2&&Random.value<.15f;
        public TankShotContext TankShot(CrewRole role,int salvo,bool normal,bool leading,EnemyEntity target,
            Vector2 origin=default,int ammoBefore=0,int reserve=0,bool ammoSpent=false)
        {
            if(!salvoIds.TryGetValue(role,out int previous)||previous!=salvo)
            {
                salvoIds[role]=salvo;salvoDamage[role]=1;
                if(normal&&skillClock<lightChargeUntil){salvoDamage[role]=1.25f;lightChargeUntil=0;}
            }
            if(normal&&leading)
            {
                if(role==CrewRole.Gunner&&skillClock<counterfireSalvoUntil)
                {
                    salvoDamage[role]*=1.30f;
                    counterfireSalvoUntil=0;
                    RankSkillCue.Cancel("Counterfire salvo",Artwork.transform);
                }
                if(role==CrewRole.Gunner&&target!=miloTarget){miloTarget=target;miloHits=0;miloLastSalvo=0;}
                if(role==CrewRole.SubGunner&&target!=emberTarget){emberTarget=target;emberStacks=0;}
            }
            var shot=new TankShotContext{role=role,salvo=salvo,normal=normal,leading=leading,origin=origin,ammoSpent=ammoSpent,
                forcedMiss=ConsumeOnboardingFlyerMiss(role,normal,leading,target),
                damageMultiplier=salvoDamage[role],overcharged=normal&&leading&&role==CrewRole.Gunner&&LegacyCrewTier(role)>=3&&salvo%4==0};
            ApplyAdvancedCrewShot(shot,target,ammoBefore,reserve);
            EmpowerSalvo(shot,target);
            return shot;
        }
        public void ApplyAccessoryWeaponSkills(WeaponCombatStats stats)
        {if(AccessoryTier(AccessoryBonusType.Accuracy)>=1){stats.criticalChance+=5;stats.criticalDamage+=50;}}
        public float MarkDamageMultiplier(EnemyEntity target) => targetSkills.TryGetValue(target,out var state)&&skillClock<state.markUntil?1.10f:1;
        public DamageAttack PrepareTankDirectHit(EnemyEntity target,DamageAttack attack,TankShotContext shot)
        {
            float multiplier=1;
            if(shot.role==CrewRole.Gunner&&LegacyCrewTier(shot.role)>=1)
            {
                if(LegacyCrewTier(shot.role)>=2&&target==miloTarget&&miloHits>=3&&skillClock-miloLastHit<4)multiplier*=1.30f;
            }
            if(shot.role==CrewRole.SubGunner&&LegacyCrewTier(shot.role)>=2&&target==emberTarget&&skillClock-emberLastHit<3)
                multiplier*=1+Mathf.Min(5,emberStacks)*.05f;
            if(shot.normal&&AccessoryTier(AccessoryBonusType.Accuracy)>=3&&targetSkills.TryGetValue(target,out var state)&&skillClock<state.lockUntil)
                multiplier*=1.5f;
            if(shot.normal&&HasReconDamageBonus(target))multiplier*=1.25f;
            return PrepareAdvancedCrewHit(target,attack.Scaled(multiplier),shot);
        }
        public void OnTankDirectHit(EnemyEntity target,DamageAttack normalAttack,TankShotContext shot,DamageResult result)
        {
            if(!result.Hit)return;
            if (shot.suppressing && target.Alive && target.Kind == EnemyKind.Ground && target.Boss == null && target.CommandoOwner == null) target.ApplyBramSlow();
            RecordAdvancedCrewHit(target,shot);
            if(shot.normal)
            {
                ConsumeReconSpot(target);
                if(!targetSkills.TryGetValue(target,out var state))targetSkills[target]=state=new TargetSkillState();
                if(AccessoryTier(AccessoryBonusType.Accuracy)>=2)state.markUntil=skillClock+3;
                if(AccessoryTier(AccessoryBonusType.Accuracy)>=3)
                {
                    if(skillClock<state.lockUntil){state.lockUntil=0;state.hits.Clear();RankSkillCue.Cancel("Lock on",target.transform);}
                    else if(skillClock>=state.lockReady)
                    {
                        while(state.hits.Count>0&&skillClock-state.hits.Peek()>3)state.hits.Dequeue();
                        state.hits.Enqueue(skillClock);
                        if(state.hits.Count>=3){state.lockUntil=float.PositiveInfinity;state.lockReady=skillClock+5;state.hits.Clear();RankSkillCue.Show("Lock on",target.transform.position,Color.red,.7f,float.PositiveInfinity,target.transform);}
                    }
                }
                if(shot.role==CrewRole.Gunner&&LegacyCrewTier(shot.role)>=2)
                {
                    if(miloTarget!=target||skillClock-miloLastHit>=4||shot.salvo-miloLastSalvo>1){miloTarget=target;miloHits=0;miloLastSalvo=0;}
                    if(miloLastSalvo!=shot.salvo){miloHits++;miloLastSalvo=shot.salvo;}miloLastHit=skillClock;
                }
                if(shot.role==CrewRole.SubGunner&&LegacyCrewTier(shot.role)>=2)
                {
                    if(emberTarget!=target||skillClock-emberLastHit>=3){emberTarget=target;emberStacks=0;}
                    emberStacks=Mathf.Min(5,emberStacks+1);emberLastHit=skillClock;
                }
            }
            if(shot.overcharged&&LegacyCrewTier(CrewRole.Gunner)>=3)SkillBurst(target.transform.position,target,normalAttack.Scaled(.4f,true),2,int.MaxValue,false,"Overcharge shockwave");
        }
        public EnemyEntity[] SkillTargets(Vector2 position,EnemyEntity primary,float radius,int count,bool groundOnly,bool strictKind=false,EnemyKind kind=EnemyKind.Ground)
        {
            var list=enemies.FindAll(e=>e!=null&&e!=primary&&e.Alive&&e.gameObject.activeInHierarchy&&(!groundOnly||e.Kind==EnemyKind.Ground)
                &&(!strictKind||e.Kind==kind)&&((Vector2)e.transform.position-position).sqrMagnitude<=radius*radius);
            list.Sort((a,b)=>((Vector2)a.transform.position-position).sqrMagnitude.CompareTo(((Vector2)b.transform.position-position).sqrMagnitude));
            if(list.Count>count)list.RemoveRange(count,list.Count-count);return list.ToArray();
        }
        public void SkillBurst(Vector2 position,EnemyEntity primary,DamageAttack attack,float radius,int count,bool groundOnly,string name)
        {
            RankSkillCue.Show(name,position,new Color(1,.7f,.2f),radius,.5f);
            foreach(var enemy in SkillTargets(position,primary,radius,count,groundOnly))enemy.ReceiveAttack(attack);
        }
        public DamageResult ResolveTankSkillAttack(DamageAttack attack,float areaMultiplier,IncomingProjectile incoming=IncomingProjectile.Other)
        {
            var defense=tankStats.Copy();
            if(AccessoryTier(AccessoryBonusType.Evasion)>=1)defense.evasion+=5;
            if (evasiveTime > 0) defense.evasion += 30;
            if(skillClock<smokeUntil)defense.evasion+=15;
            if(LegacyCrewTier(CrewRole.Driver)>=2&&skillClock<pipEvasionUntil)defense.evasion+=10;
            if(skillClock<trackGuardEvasionUntil)defense.evasion+=5;
            float hitRoll=Random.value;
            var result=CombatDamage.Calculate(attack,defense,hitRoll,Random.value,areaMultiplier);
            if(!result.Hit)
            {
                // Only an attack that could have hit without evasion counts as a dodge.
                bool evaded=attack.Accuracy>0&&hitRoll<Mathf.Clamp01(attack.Accuracy*.01f);
                if(evaded&&defense.evasion>0&&ArmorTier(ArmorSkillFamily.Light)>=3&&skillClock>=lightReady)
                {lightChargeUntil=skillClock+3;lightReady=skillClock+6;RankSkillCue.Show("Afterimage",TankAimPoint,Color.cyan,1.1f,.6f);}
                return result;
            }
            float damage=result.Damage;
            if(incoming!=IncomingProjectile.Other&&Equipment!=null)
                damage*=1-Mathf.Clamp01(Equipment.AccessoryBonus(AccessoryBonusType.HeavyProjectileReduction,Progression)*.01f);
            if(skillClock<basicReductionUntil)damage*=.85f;
            if(LegacyCrewTier(CrewRole.Driver)>=3&&skillClock<coverUntil)damage*=.8f;
            if(AccessoryTier(AccessoryBonusType.Evasion)>=2&&skillClock-lastHullHit>=4&&skillClock-camoConsumed>=4&&damage>0){damage*=.85f;camoConsumed=skillClock;}
            if(skillClock<shieldUntil&&shieldHP>0){float absorbed=Mathf.Min(shieldHP,damage);shieldHP-=absorbed;damage-=absorbed;if(shieldHP<=0)RankSkillCue.Cancel("Hull shield");}
            return new DamageResult(result.Hit,result.Critical,damage,result.DamageType);
        }
        void AfterSkillHullDamage(float lost)
        {
            if(lost<=0)return;lastHullHit=skillClock;repairTime=0;
            if(ArmorTier(ArmorSkillFamily.Basic)>=2)basicReductionUntil=skillClock+3;
            if(ArmorTier(ArmorSkillFamily.Heavy)>=3&&skillClock>=heavyReady)
            {
                heavyReady=skillClock+8;var stats=new WeaponCombatStats{accuracy=100};
                SkillBurst(TankAimPoint,null,new DamageAttack(Mathf.Min(lost*.4f,MaxHull*.05f),stats),2.5f,int.MaxValue,true,"Armor shockwave");
            }
            if(Hull<=0)return;
            OnAdvancedArmorHullDamage(lost);
            if(ArmorTier(ArmorSkillFamily.Basic)>=3&&!shieldUsed&&Hull<=MaxHull*.30f)
            {shieldUsed=true;shieldHP=MaxHull*.15f;shieldUntil=skillClock+5;RankSkillCue.Show("Hull shield",TankAimPoint,Color.cyan,1.7f,5,Artwork.transform);}
            if(AccessoryTier(AccessoryBonusType.Evasion)>=3&&skillClock>=smokeReady)
            {smokeUntil=skillClock+3;smokeReady=skillClock+12;RankSkillCue.Show("Evasion smoke",TankAimPoint,new Color(.65f,.7f,.8f),2,3,Artwork.transform);}
            if(LegacyCrewTier(CrewRole.Driver)>=2&&skillClock>=pipReady){pipEvasionUntil=skillClock+3;pipReady=skillClock+8;}
            if(AccessoryTier(AccessoryBonusType.Repair)>=3&&!dronesUsed&&Hull<=MaxHull*.25f)
            {dronesUsed=true;droneUntil=skillClock+5;droneTime=0;RankSkillCue.Show("Repair drones",TankAimPoint,Color.green,1.5f,5,Artwork.transform);}
        }
        public void RestoreSkillHull(float amount){if(Hull>0)Hull=Mathf.Min(MaxHull,Hull+Mathf.Max(0,amount));}
        public void RepairAfterCompletedRound()
        {
            int round=Stage.CurrentRoundNumber;if(lastRepairedRound==round)return;lastRepairedRound=round;
            RepairFieldServiceAfterRound();
            float bonus=Equipment.AccessoryBonus(AccessoryBonusType.Repair,Progression);
            if(AccessoryTier(AccessoryBonusType.Repair)>=1)bonus+=2;
            RestoreSkillHull(MaxHull*bonus*.01f);
            ResupplyAfterCompletedRound();
        }
        public float CrewRegenerationMultiplier => 1+(Equipment!=null?Equipment.AccessoryBonus(AccessoryBonusType.CrewRegeneration,Progression):0)*.01f
            +(AccessoryTier(AccessoryBonusType.CrewRegeneration)>=1?.10f:0);
        public float AdditionalCrewHealing(CommandoUnit unit,float delta) => AccessoryTier(AccessoryBonusType.CrewRegeneration)>=2&&unit.Health<unit.MaxHealth*.5f
            ?Mathf.Min(unit.MaxHealth*.5f-unit.Health,unit.MaxHealth*.02f*delta):0;
        public void TickRankSkills(float delta)
        {
            if(!Running||delta<=0)return;skillClock+=delta;
            TickAbilities(delta);
            if (!Running) return;
            TickReconDrone(delta);
            TickAdvancedArmor(delta);
            Vector2 position=Artwork.transform.position;
            bool moving=(position-previousSkillPosition).sqrMagnitude>.000001f||TankVelocity.sqrMagnitude>.0001f;previousSkillPosition=position;
            TickAdvancedCrew(delta,moving);
            if(moving){stationaryTime=0;coverUntil=0;}else stationaryTime+=delta;
            if(LegacyCrewTier(CrewRole.Driver)>=3&&!moving&&stationaryTime>=1&&skillClock>=coverReady)
            {coverUntil=skillClock+3;coverReady=skillClock+10;RankSkillCue.Show("Driver cover",TankAimPoint,new Color(.4f,.8f,1),1.5f,3,Artwork.transform);}
            if(LegacyCrewTier(CrewRole.Driver)==0){if(coverUntil>0)RankSkillCue.Cancel("Driver cover");coverUntil=pipEvasionUntil=0;stationaryTime=0;}
            if(LegacyCrewTier(CrewRole.Gunner)==0){miloTarget=null;miloHits=0;}
            if(LegacyCrewTier(CrewRole.SubGunner)==0){emberTarget=null;emberStacks=0;}
            if(AccessoryTier(AccessoryBonusType.Repair)>=2&&skillClock-lastHullHit>=5)
            {
                repairTime+=Mathf.Min(delta,skillClock-lastHullHit-5);
                while(repairTime>=1){repairTime-=1;RestoreSkillHull(MaxHull*.01f);}
            }
            if(droneUntil>0)
            {
                float active=Mathf.Max(0,Mathf.Min(delta,droneUntil-(skillClock-delta)));droneTime+=active;
                while(droneTime>=1-.00001f){droneTime-=1;RestoreSkillHull(MaxHull*.03f);}
            }
            if(AccessoryTier(AccessoryBonusType.CrewRegeneration)>=3)
            {
                medicalTime+=delta;
                while(medicalTime>=10)
                {
                    medicalTime-=10;foreach(var unit in alliedCrew)if(unit.InsideTank)unit.HealInside(unit.MaxHealth*.10f);
                    RankSkillCue.Show("Medical pulse",TankAimPoint,Color.green,2,.8f,Artwork.transform);
                }
            }
        }
    }
}
