using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class BattleGame
    {
        float trackGuardAdvanceTime, trackGuardEvasionReady, trackGuardEvasionUntil;
        float trackGuardReloadReady, trackGuardReloadUntil;
        float fieldServiceRepairTime, compartmentRepairTime;
        float counterfireReady, counterfireSalvoUntil;
        bool fieldServiceTriggered, compartmentRepairTriggered, compartmentReloadTriggered, compartmentDeepRepairTriggered;
        readonly HashSet<CrewRole> compartmentReloadUsed = new HashSet<CrewRole>();

        bool AdvancingInCombat => Running && Stage?.Mode == StageMode.Combat
            && Stance == TankStance.Aggressive && tankVelocity.sqrMagnitude > .0001f;

        void ResetAdvancedArmor()
        {
            trackGuardAdvanceTime = trackGuardEvasionReady = trackGuardEvasionUntil = 0;
            trackGuardReloadReady = trackGuardReloadUntil = 0;
            fieldServiceRepairTime = compartmentRepairTime = 0;
            counterfireReady = counterfireSalvoUntil = 0;
            fieldServiceTriggered = compartmentRepairTriggered = compartmentReloadTriggered = compartmentDeepRepairTriggered = false;
            compartmentReloadUsed.Clear();
        }

        float ApplyAdvancedArmorReload(CrewRole role, float duration)
        {
            if (skillClock < trackGuardReloadUntil)
            {
                duration *= .80f;
                trackGuardReloadUntil = 0;
                RankSkillCue.Cancel("Track guard reload", Artwork.transform);
            }
            if (compartmentReloadTriggered && compartmentReloadUsed.Add(role)) duration *= .75f;
            return duration;
        }

        void RepairFieldServiceAfterRound()
        {
            int tier = ArmorTier(ArmorSkillFamily.FieldService);
            if (tier < 1) return;
            RestoreSkillHull(tier >= 2 && Hull < MaxHull * .50f ? 40 : 25);
        }

        void TickAdvancedArmor(float delta)
        {
            if (ArmorTier(ArmorSkillFamily.TrackGuard) >= 3 && AdvancingInCombat)
            {
                trackGuardAdvanceTime += delta;
                if (trackGuardAdvanceTime >= 2f && skillClock >= trackGuardReloadReady)
                {
                    trackGuardReloadUntil = skillClock + 4f;
                    trackGuardReloadReady = skillClock + 12f;
                    RankSkillCue.Show("Track guard reload", TankAimPoint, Color.yellow, 1f, 4f, Artwork.transform);
                }
            }
            else trackGuardAdvanceTime = 0;

            RestoreTimedArmorHull(ref fieldServiceRepairTime, delta, 9f);
            RestoreTimedArmorHull(ref compartmentRepairTime, delta, 10f);
        }

        void RestoreTimedArmorHull(ref float remaining, float delta, float hpPerSecond)
        {
            float active = Mathf.Min(remaining, delta);
            if (active <= 0) return;
            remaining -= active;
            RestoreSkillHull(active * hpPerSecond);
        }

        void OnAdvancedArmorHullDamage(float lost)
        {
            if (ArmorTier(ArmorSkillFamily.TrackGuard) >= 2 && AdvancingInCombat && skillClock >= trackGuardEvasionReady)
            {
                trackGuardEvasionUntil = skillClock + 3f;
                trackGuardEvasionReady = skillClock + 12f;
                RankSkillCue.Show("Track guard evasion", TankAimPoint, Color.cyan, 1f, 3f, Artwork.transform);
            }

            bool Crossed(float fraction)
            {
                float threshold = MaxHull * fraction;
                return Hull < threshold && Hull + lost >= threshold;
            }

            if (!fieldServiceTriggered && ArmorTier(ArmorSkillFamily.FieldService) >= 3 && Crossed(.25f))
            {
                fieldServiceTriggered = true;
                fieldServiceRepairTime = 5f;
                RankSkillCue.Show("Field-service repair", TankAimPoint, Color.green, 1.25f, 5f, Artwork.transform);
            }

            int compartmentTier = ArmorTier(ArmorSkillFamily.Compartmented);
            float newRepairTime = 0;
            if (compartmentTier >= 1 && !compartmentRepairTriggered && Crossed(.60f))
            {
                compartmentRepairTriggered = true;
                newRepairTime += 4f;
            }
            if (compartmentTier >= 2 && !compartmentReloadTriggered && Crossed(.35f)) compartmentReloadTriggered = true;
            if (compartmentTier >= 3 && !compartmentDeepRepairTriggered && Crossed(.20f))
            {
                compartmentDeepRepairTriggered = true;
                newRepairTime += 6f;
            }
            if (newRepairTime > 0)
            {
                // Both repairs restore 10 HP per second. Queue their time rather than multiplying the rate.
                compartmentRepairTime += newRepairTime;
                RankSkillCue.Cancel("Compartment repair", Artwork.transform);
                RankSkillCue.Show("Compartment repair", TankAimPoint, Color.green, 1.45f, compartmentRepairTime, Artwork.transform);
            }

            int counterfireTier = ArmorTier(ArmorSkillFamily.Counterfire);
            if (counterfireTier < 1 || skillClock < counterfireReady) return;
            counterfireReady = skillClock + 10f;
            MainGun.ShortenCurrentReload(.20f);
            if (counterfireTier >= 2) MachineGun.ShortenCurrentReload(.20f);
            if (counterfireTier >= 3 && lost >= MaxHull * .08f)
            {
                counterfireSalvoUntil = skillClock + 5f;
                RankSkillCue.Show("Counterfire salvo", TankAimPoint, new Color(1f, .65f, .25f), 1f, 5f, Artwork.transform);
            }
        }
    }
}
