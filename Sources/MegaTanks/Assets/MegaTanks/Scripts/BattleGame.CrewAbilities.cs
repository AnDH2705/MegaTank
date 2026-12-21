using UnityEngine;

namespace MegaTanks
{
    public sealed partial class BattleGame
    {
        sealed class AbilityState
        {
            public CrewDefinition member;
            public float remaining;
            public int empowered = -1;
            public bool manualCastRequested;
        }
        readonly AbilityState[] abilities = { new(), new(), new(), new(), new() };
        float evasiveTime;
        public bool AutoCast { get; private set; } = true;

        public void SetAutoCast(bool enabled)
        {
            AutoCast = enabled && AutoCastAvailable;
            foreach (var state in abilities) state.manualCastRequested = false;
        }

        internal void UseAbility(CrewDefinition member)
        {
            bool guided = AwaitingTutorialSkill && member != null && member.role == CrewRole.Gunner
                && deployed && !paused && Hull > 0 && Stage.Mode == StageMode.Combat;
            if ((!Running && !guided) || member == null || member != ActiveCrew(member.role)
                || !IsWeaponSlotOpen(member.role) || AbilityRemaining(member) > 0) return;
            var state = abilities[(int)member.role];
            state.manualCastRequested = true;
            if (guided)
            {
                AbilityLesson = CrewAbilityLesson.None;
                DismissOnboardingDialogue();
            }
        }

        internal float AbilityRemaining(CrewDefinition member)
        {
            var state = abilities[(int)member.role];
            return state.member == member ? state.remaining : member.abilityCooldown;
        }

        internal static bool CanChargeAbility(CommandoUnit unit) =>
            !unit.IsUnconscious && (unit.Role == CrewRole.Commando || unit.CanManStation);

        void ResetAbilities(bool newRun)
        {
            evasiveTime = 0;
            foreach (var state in abilities)
            {
                state.empowered = -1;
                state.manualCastRequested = false;
                if (newRun) state.member = null;
            }
        }

        void TickAbilities(float delta)
        {
            evasiveTime = Mathf.Max(0, evasiveTime - delta);
            foreach (var unit in alliedCrew)
            {
                if (!Running) break;
                var role = unit.Role;
                var member = ActiveCrew(role);
                var state = abilities[(int)role];
                if (state.member != member)
                {
                    state.member = member;
                    state.remaining = member != null ? member.abilityCooldown : 0;
                    state.empowered = -1;
                    state.manualCastRequested = false;
                }
                if (member == null || !IsWeaponSlotOpen(role) || !CanChargeAbility(unit)) continue;
                state.remaining = Mathf.Max(0, state.remaining - delta);
                if (state.remaining > 0 || (!AutoCast && !state.manualCastRequested)) continue;
                if (role == CrewRole.Driver && TryDriverAbility(member))
                    TriggerAbility(state, TankAimPoint, Artwork.transform);
                if (role == CrewRole.Commando && unit.TryCommandoAbility(member))
                    TriggerAbility(state, unit.AimPoint, unit.transform);
            }
        }

        void TriggerAbility(AbilityState state, Vector2 point, Transform owner)
        {
            state.manualCastRequested = false;
            state.remaining = Mathf.Max(1, state.member.abilityCooldown);
            if (Running)
                foreach (var unit in alliedCrew)
                    if (unit.Role == state.member.role)
                    {
                        CrewAbilityEffect.CastFlash(state.member, unit.AbilityHighlightRenderer);
                        break;
                    }
            if (Running && (state.member.role == CrewRole.Driver || state.member.role == CrewRole.Commando))
                CrewAbilityEffect.Support(state.member, point, owner);
        }

        bool TryDriverAbility(CrewDefinition member)
        {
            switch (member.skillFamily)
            {
                case CrewSkillFamily.Legacy:
                    if (!enemies.Exists(e => e != null && e.Alive && e.InWeaponRange)) return false;
                    evasiveTime = 4;
                    return true;
                case CrewSkillFamily.Tess:
                    if (Hull > MaxHull * .85f) return false;
                    Hull = Mathf.Min(MaxHull,Hull + MaxHull * .15f);
                    return true;
                case CrewSkillFamily.Jun:
                    bool Low(CrewRole role,int ammo,int capacity) => IsWeaponSlotOpen(role) && capacity > 0 && ammo <= capacity * .7f;
                    if (!Low(CrewRole.Gunner,MainGun.Ammo,MainGun.ReserveCapacity) &&
                        !Low(CrewRole.SubGunner,MachineGun.Ammo,MachineGun.ReserveCapacity) &&
                        !Low(CrewRole.WeaponSpecialist,Mortar.Ammo,Mortar.ReserveCapacity)) return false;
                    if (IsWeaponSlotOpen(CrewRole.Gunner)) MainGun.Resupply(.15f);
                    if (IsWeaponSlotOpen(CrewRole.SubGunner)) MachineGun.Resupply(.15f);
                    if (IsWeaponSlotOpen(CrewRole.WeaponSpecialist)) Mortar.Resupply(.15f);
                    return true;
                default: return false;
            }
        }

        void EmpowerSalvo(TankShotContext shot, EnemyEntity target)
        {
            if (!shot.normal || !IsWeaponManned(shot.role)) return;
            var state = abilities[(int)shot.role];
            var member = state.member;
            if (member == null || member != ActiveCrew(shot.role)) return;
            if (shot.leading && state.remaining <= 0 && (AutoCast || state.manualCastRequested))
            {
                if (member.skillFamily == CrewSkillFamily.Kestrel && target?.Kind != EnemyKind.Flyer) return;
                state.empowered = shot.salvo;
                TriggerAbility(state, shot.origin, Artwork.transform);
                if (member.skillFamily == CrewSkillFamily.Wrench && shot.ammoSpent && Mortar.TryRestoreOneRound())
                    shot.refundOnMiss = false;
            }
            if (state.empowered != shot.salvo) return;
            if (member.skillFamily == CrewSkillFamily.Kestrel && target?.Kind != EnemyKind.Flyer) return;
            shot.abilitySource = member;
            switch (member.skillFamily)
            {
                case CrewSkillFamily.Legacy:
                    if (shot.role == CrewRole.Gunner) { shot.damageMultiplier *= 1.75f; shot.accuracyBonus += 20; }
                    else if (shot.role == CrewRole.SubGunner) shot.damageMultiplier *= 1.5f;
                    else shot.damageMultiplier *= 2;
                    break;
                case CrewSkillFamily.Flint: shot.criticalBonus += 50; shot.damageMultiplier *= 1.35f; break;
                case CrewSkillFamily.Sable: shot.abilityPenetration = 50; shot.accuracyBonus += 30; shot.damageMultiplier *= 1.6f; break;
                case CrewSkillFamily.Bram: shot.suppressing = true; shot.damageMultiplier *= 1.4f; break;
                case CrewSkillFamily.Kestrel:
                    if (target?.Kind == EnemyKind.Flyer) { shot.accuracyBonus += 30; shot.damageMultiplier *= 1.8f; }
                    break;
                case CrewSkillFamily.Wrench: shot.accuracyBonus += 25; shot.damageMultiplier *= 1.4f; break;
                case CrewSkillFamily.Rivet: shot.abilityPenetration = 60; shot.damageMultiplier *= 1.65f; break;
            }
        }

        internal float AbilityReloadCut(CrewRole role, int salvo)
        {
            var state = abilities[(int)role];
            if (state.empowered != salvo || state.member == null) return 0;
            if (state.member.skillFamily == CrewSkillFamily.Flint) return .5f;
            return role == CrewRole.SubGunner && state.member.UsesLegacySkills ? .6f : 0;
        }
    }

    public sealed partial class CommandoUnit
    {
        internal bool TryCommandoAbility(CrewDefinition source)
        {
            if (!Active || rescuing || member != source || Health <= 0 || IsUnconscious) return false;
            if (source.UsesLegacySkills)
            {
                if (Health > MaxHealth * .7f) return false;
                Health = Mathf.Min(MaxHealth,Health + MaxHealth * .3f);
                healthBar?.SetHealth(Health / MaxHealth);
                return true;
            }
            bool stun = source.skillFamily == CrewSkillFamily.Moss;
            bool used = false;
            foreach (var target in game.SkillTargets(AimPoint,null,3,stun ? int.MaxValue : 3,true))
            {
                if (!game.Running || !target.Alive) continue;
                if (stun)
                {
                    if (target.Boss != null || target.CommandoOwner != null) continue;
                    target.Stun(2);
                }
                else
                {
                    CrewAbilityEffect.Support(source, target.transform.position, null);
                    var hit = PrepareIntegratedCrewHit(target,new DamageAttack(weapon.damage * 2.5f,weapon));
                    if (target.ReceiveAttack(hit).Hit) RecordIntegratedCrewHit(target);
                    game.Vfx.Impact(target.transform.position,true);
                }
                used = true;
            }
            return used;
        }
    }
}
