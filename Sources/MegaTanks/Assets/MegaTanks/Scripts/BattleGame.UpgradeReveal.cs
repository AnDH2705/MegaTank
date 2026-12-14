using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public enum UpgradeRevealStep { None, Offer, Opening, Result, Ready }

    public sealed partial class BattleGame
    {
        public const string PendingMachineGunRevealKey = "MegaTanks.PendingMachineGunReveal";
        public const string PendingMortarRevealKey = "MegaTanks.PendingMortarReveal";
        public UpgradeRevealStep UpgradeStep { get; private set; }
        public bool UpgradeRevealOpen => UpgradeStep != UpgradeRevealStep.None;
        public bool PermanentUpgradeReveal { get; private set; }
        public int UpgradeFromLevel { get; private set; }
        public int UpgradeToLevel { get; private set; }
        public CrewRole UpgradeRole { get; private set; }
        public float UpgradeRevealProgress { get; private set; }
        public int TemporaryTankLevels => temporaryLevels;
        float upgradeCameraFocus;
        readonly List<string> upgradeSlots = new List<string>();
        public string UpgradeSlotName => string.Join(" / ", upgradeSlots);
        public Vector3 UpgradeFocusPoint => UpgradeStep == UpgradeRevealStep.Ready
            ? alliedCrew.Find(unit => unit.Role == UpgradeRole).transform.position : UpgradeRole switch
        {
            CrewRole.Gunner => Vector3.Lerp(Artwork.MainGun.transform.position, Artwork.MainGun.Muzzle.position, .5f),
            CrewRole.SubGunner => Vector3.Lerp(Artwork.MachineGun.transform.position, Artwork.MachineGun.Muzzle.position, .5f),
            CrewRole.WeaponSpecialist => Vector3.Lerp(Artwork.Mortar.transform.position, Artwork.Mortar.Muzzle.position, .5f),
            _ => TankAimPoint
        };
        public Sprite UpgradeIcon => UpgradeRole switch
        {
            CrewRole.Gunner => startingLoadout.cannon.icon,
            CrewRole.SubGunner => startingLoadout.machineGun.icon,
            CrewRole.WeaponSpecialist => startingLoadout.mortar.icon,
            CrewRole.Commando => OnboardingMember(CrewRole.Commando).portrait,
            _ => null
        };

        static string UpgradeRoleName(CrewRole role) => role switch
        {
            CrewRole.Gunner => "MAIN GUN",
            CrewRole.SubGunner => "ANTI AIR",
            CrewRole.WeaponSpecialist => "MORTAR",
            CrewRole.Commando => "COMMANDO'S",
            _ => "TANK"
        };

        internal void BeginTemporaryUpgradeReveal()
        {
            PermanentUpgradeReveal = false;
            UpgradeFromLevel = TankLevel;
            UpgradeToLevel = TankLevel == int.MaxValue ? TankLevel : TankLevel + 1;
            upgradeSlots.Clear();
            UpgradeRole = CrewRole.Driver;
            foreach (var role in new[] { CrewRole.Gunner, CrewRole.SubGunner, CrewRole.WeaponSpecialist })
            {
                if (IsWeaponSlotOpen(role) || !tankDefinition.IsWeaponSlotOpen(role, UpgradeToLevel)) continue;
                if (upgradeSlots.Count == 0) UpgradeRole = role;
                upgradeSlots.Add(UpgradeRoleName(role));
            }
            if (OnboardingActive && Lesson == OnboardingLesson.Frontline)
            {
                UpgradeRole = CrewRole.Commando;
                upgradeSlots.Add(UpgradeRoleName(CrewRole.Commando));
            }
            UpgradeRevealProgress = 0;
            UpgradeStep = UpgradeRevealStep.Offer;
            tankVelocity = Vector2.zero;
        }

        public void ContinueUpgradeReveal()
        {
            if (UpgradeStep == UpgradeRevealStep.Offer)
            {
                UpgradeRevealProgress = 0;
                UpgradeStep = UpgradeRevealStep.Opening;
                ApplyTemporaryTankLevel();
                return;
            }
            if (UpgradeStep != UpgradeRevealStep.Result && UpgradeStep != UpgradeRevealStep.Ready) return;
            bool explain = UpgradeStep == UpgradeRevealStep.Result && !PermanentUpgradeReveal && OnboardingActive;
            if (PermanentUpgradeReveal && !deployed
                && (UpgradeRole == CrewRole.SubGunner || UpgradeRole == CrewRole.WeaponSpecialist))
            {
                PlayerPrefs.DeleteKey(UpgradeRole == CrewRole.SubGunner ? PendingMachineGunRevealKey : PendingMortarRevealKey);
                PlayerPrefs.Save();
            }
            UpgradeStep = UpgradeRevealStep.None;
            if (explain) ExplainOnboardingUnlock();
            else if (PermanentUpgradeReveal && !deployed) ShowPendingHomeUpgrade();
        }

        internal void ShowWeaponReady(CrewRole role)
        {
            if (role != CrewRole.Gunner && role != CrewRole.SubGunner && role != CrewRole.WeaponSpecialist) return;
            PermanentUpgradeReveal = false;
            UpgradeRole = role;
            upgradeSlots.Clear();
            upgradeSlots.Add(UpgradeRoleName(role));
            UpgradeFromLevel = UpgradeToLevel = TankLevel;
            UpgradeRevealProgress = 1;
            UpgradeStep = UpgradeRevealStep.Ready;
            tankVelocity = Vector2.zero;
        }

        void ShowPendingHomeUpgrade()
        {
            if (deployed) return;
            if (int.TryParse(PlayerPrefs.GetString(PendingMachineGunRevealKey, ""), out int level) && level >= 2)
            {
                ShowPermanentUpgradeReveal(CrewRole.SubGunner, level);
                return;
            }
            if (int.TryParse(PlayerPrefs.GetString(PendingMortarRevealKey, ""), out level) && level >= 3)
                ShowPermanentUpgradeReveal(CrewRole.WeaponSpecialist, level);
        }

        void ShowPermanentUpgradeReveal(CrewRole role, int accountLevel)
        {
            PermanentUpgradeReveal = true;
            UpgradeRole = role;
            upgradeSlots.Clear();
            upgradeSlots.Add(UpgradeRoleName(UpgradeRole));
            UpgradeToLevel = accountLevel;
            UpgradeFromLevel = Mathf.Max(1, UpgradeToLevel - 1);
            UpgradeRevealProgress = 0;
            UpgradeStep = UpgradeRevealStep.Opening;
        }

        void TickUpgradeReveal(float deltaTime)
        {
            upgradeCameraFocus = Mathf.MoveTowards(upgradeCameraFocus,
                UpgradeRevealOpen && !PermanentUpgradeReveal ? 1 : 0, deltaTime * 4);
            if (paused || UpgradeStep != UpgradeRevealStep.Opening) return;
            float previous = UpgradeRevealProgress;
            UpgradeRevealProgress = Mathf.Clamp01(UpgradeRevealProgress + deltaTime / 1.2f);
            if (!PermanentUpgradeReveal && previous < .5f && UpgradeRevealProgress >= .5f) UpdateWeaponSlotArtwork();
            if (UpgradeRevealProgress >= 1) UpgradeStep = UpgradeRevealStep.Result;
        }

        void ResetUpgradeReveal()
        {
            UpgradeStep = UpgradeRevealStep.None;
            PermanentUpgradeReveal = false;
            UpgradeRevealProgress = upgradeCameraFocus = 0;
        }

        void FocusUpgradeCamera(float aspect)
        {
            if (upgradeCameraFocus <= 0) return;
            float focus = Mathf.SmoothStep(0, 1, upgradeCameraFocus);
            battleCamera.orthographicSize *= Mathf.Lerp(1, .82f, focus);
            var target = UpgradeFocusPoint + Vector3.right * (battleCamera.orthographicSize * aspect * .4f)
                + Vector3.up * .4f;
            target.z = -10;
            battleCamera.transform.position = Vector3.Lerp(battleCamera.transform.position, target, focus);
        }
    }
}
