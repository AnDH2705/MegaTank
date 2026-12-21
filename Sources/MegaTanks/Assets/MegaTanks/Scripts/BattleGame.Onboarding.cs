using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class BattleGame
    {
        public bool OnboardingActive { get; private set; }
        public bool OnboardingDialogueOpen => DialogueSpeaker != null;
        public CrewDefinition DialogueSpeaker { get; private set; }
        public string DialogueText { get; private set; }
        bool explainedBattle;
        float lessonBattleTime;
        int lessonStartingShots;
        bool firstFlyerMissPending;
        OnboardingLesson Lesson => Stage.Definition.onboardingLesson;
        internal CrewDefinition OnboardingRecruit
        {
            get
            {
                string id = Lesson switch
                {
                    OnboardingLesson.Mortar => "mochi",
                    OnboardingLesson.Frontline => "olive",
                    _ => "ember"
                };
                return System.Array.Find(Frontend.crew.members, member => member != null && member.id == id)
                    ?? throw new System.InvalidOperationException("The introduction stage requires " + id + " in the crew catalog.");
            }
        }
        internal string OnboardingUnlockName => Lesson switch
        {
            OnboardingLesson.Mortar => "MORTAR SLOT",
            OnboardingLesson.Frontline => "COMMANDO'S SLOT",
            _ => "ANTI AIR SLOT"
        };

        internal CrewDefinition OnboardingMember(CrewRole role)
        {
            var member = System.Array.Find(Frontend.crew.members, candidate => candidate != null && candidate.role == role);
            if (member == null) throw new System.InvalidOperationException("Onboarding needs crew for " + role);
            return member;
        }

        void PrepareOnboarding()
        {
            ResetCrewAbilityTutorial();
            firstFlyerMissPending = false;
            OnboardingActive = Stage.Definition.AllowsCrewRescue;
            explainedBattle = false;
            lessonBattleTime = 0;
            if (!OnboardingActive) return;
            rescuedCrew[CrewRole.Gunner] = OnboardingMember(CrewRole.Gunner);
            rescuedCrew[CrewRole.Driver] = OnboardingMember(CrewRole.Driver);
            if (Lesson >= OnboardingLesson.Mortar)
                rescuedCrew[CrewRole.SubGunner] = OnboardingMember(CrewRole.SubGunner);
            if (Lesson == OnboardingLesson.Frontline)
                rescuedCrew[CrewRole.WeaponSpecialist] = OnboardingMember(CrewRole.WeaponSpecialist);
        }

        internal StageEvent OnboardingCamp(int round)
        {
            if (Lesson != OnboardingLesson.MachineGun)
                return new StageEvent { type = TentType.TemporaryLevelUp };
            return round == 0 ? new StageEvent { type = TentType.Upgrade }
                : round == 1 ? new StageEvent { type = TentType.TemporaryLevelUp }
                : new StageEvent { type = TentType.RescueCrew, crew = OnboardingRecruit };
        }

        internal void ShowOnboardingDialogue(CrewRole role, string message)
        {
            DialogueSpeaker = OnboardingMember(role);
            DialogueText = message;
            tankVelocity = Vector2.zero;
        }

        public void DismissOnboardingDialogue()
        {
            if (AdvanceCrewAbilityTutorialDialogue()) return;
            DialogueSpeaker = null;
            DialogueText = null;
        }

        void TickOnboarding(float deltaTime)
        {
            if (!OnboardingActive || !Running || explainedBattle) return;
            int teachingRound = Lesson == OnboardingLesson.MachineGun ? 2 : 1;
            if (Stage.CurrentRoundNumber != teachingRound) return;
            lessonBattleTime += deltaTime;
            if (Lesson == OnboardingLesson.Frontline || lessonBattleTime < 2f || MainGun.ShotsFired <= lessonStartingShots) return;
            ExplainOnboardingBattle();
        }

        internal void ExplainOnboardingBattle()
        {
            if (!OnboardingActive || explainedBattle) return;
            if (Lesson == OnboardingLesson.MachineGun && Stage.CurrentRoundNumber != 2) return;
            explainedBattle = true;
            switch (Lesson)
            {
                case OnboardingLesson.MachineGun:
                    firstFlyerMissPending = true;
                    ShowOnboardingDialogue(CrewRole.Gunner, "These flyers are hard to hit with the cannon! A machine gun would make this easier.");
                    break;
                case OnboardingLesson.Mortar:
                    ShowOnboardingDialogue(CrewRole.SubGunner, "Look at that crowd! We need heavy firepower. A mortar could hit several enemies with one shell.");
                    break;
                case OnboardingLesson.Frontline:
                    ShowOnboardingDialogue(CrewRole.Driver, "Those Trojan Cats released melee attackers! We need a frontline fighter to block them before they reach our tank.");
                    break;
            }
        }

        internal void ExplainOnboardingUnlock()
        {
            switch (Lesson)
            {
                case OnboardingLesson.MachineGun:
                    ShowOnboardingDialogue(CrewRole.Driver, "The MG will help against flyers! But we need a crew member to man it.");
                    break;
                case OnboardingLesson.Mortar:
                    ShowOnboardingDialogue(CrewRole.Driver, "The mortar slot is open! We need a specialist to fire it. Let's rescue Mochi up ahead.");
                    break;
                case OnboardingLesson.Frontline:
                    ShowOnboardingDialogue(CrewRole.Driver, "The commando's slot is open! Let's rescue Olive to block those melee attackers.");
                    break;
            }
        }

        bool ConsumeOnboardingFlyerMiss(CrewRole role, bool normal, bool leading, EnemyEntity target)
        {
            if (!firstFlyerMissPending || !OnboardingActive || Lesson != OnboardingLesson.MachineGun
                || Stage.CurrentRoundNumber != 2 || role != CrewRole.Gunner || !normal || !leading
                || target == null || target.Kind != EnemyKind.Flyer) return false;
            firstFlyerMissPending = false;
            return true;
        }

        void SpawnOnboardingWave()
        {
            int round = Stage.CurrentRoundNumber;
            lessonStartingShots = MainGun.ShotsFired;
            if (Lesson == OnboardingLesson.Frontline)
            {
                SpawnTrojanCatIntroductionWave();
                return;
            }
            int ground = Lesson == OnboardingLesson.Mortar ? (round == 1 ? 6 : 10) : round == 2 ? 0 : 2;
            int flyers = Lesson == OnboardingLesson.MachineGun && (round == 2 || round == 4) ? 2 : 0;
            float spawnX = Artwork.transform.position.x + 14f;
            CameraPan.SetEnemySpawn(spawnX);
            for (int i = 0; i < ground; i++)
                SpawnOnboardingEnemy(EnemyKind.Ground, new Vector2(spawnX + i * 1.8f, GroundHeight + .7f));
            for (int i = 0; i < flyers; i++)
                SpawnOnboardingEnemy(EnemyKind.Flyer, new Vector2(spawnX + i * 2.5f, FlyingEnemyHeight + i % 2 * flyingEnemyLaneSpacing));
            // Pause at the first flyer encounter before any weapon gets its first combat tick.
            if (Lesson == OnboardingLesson.MachineGun && round == 2) ExplainOnboardingBattle();
        }

        void SpawnTrojanCatIntroductionWave()
        {
            float carrierX = Artwork.transform.position.x + 14f;
            CameraPan.SetEnemySpawn(carrierX);
            for (int i = 0; i < 2; i++)
            {
                var carrier = enemyDataManager.Get(TrojanScrapCat.EnemyId).AtDifficulty(0);
                carrier.baseHealth = 140;
                carrier.baseSpeed = 1.5f;
                SpawnEnemy(carrier, new Vector2(carrierX + i * 3f, GroundHeight + .7f), 0);
            }
        }

        void SpawnOnboardingEnemy(EnemyKind kind, Vector2 position)
        {
            var enemy = enemyDataManager.Get(kind).AtDifficulty(0);
            enemy.baseHealth = kind == EnemyKind.Flyer ? 35 : 55;
            enemy.armor = enemy.evasion = 0;
            enemy.baseSpeed = kind == EnemyKind.Flyer ? .45f : .65f;
            enemy.advanceInsideRange = new Vector2(1, 2);
            enemy.weapon.damage = 1;
            enemy.weapon.salvoSize = 1;
            enemy.weapon.reloadTime = 5;
            enemy.weapon.range = 6;
            SpawnEnemy(enemy, position, 0);
        }

        internal void CompleteOnboarding()
        {
            if (!OnboardingActive) return;
            DismissOnboardingDialogue();
            var members = new List<CrewDefinition>(rescuedCrew.Values);
            StageRewards.SaveOnboardingCrew(members.ToArray(), OnboardingRecruit);
            if (Lesson == OnboardingLesson.MachineGun)
                PlayerPrefs.SetString(PendingMachineGunRevealKey, StageRewards.AccountProgress.Level.ToString(System.Globalization.CultureInfo.InvariantCulture));
            else if (Lesson == OnboardingLesson.Mortar)
                PlayerPrefs.SetString(PendingMortarRevealKey, StageRewards.AccountProgress.Level.ToString(System.Globalization.CultureInfo.InvariantCulture));
            else ShowPermanentUpgradeReveal(OnboardingRecruit.role, StageRewards.AccountProgress.Level);
        }
    }
}
