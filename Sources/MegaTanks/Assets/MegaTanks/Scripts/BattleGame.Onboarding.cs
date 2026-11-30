using UnityEngine;

namespace MegaTanks
{
    public sealed partial class BattleGame
    {
        public bool OnboardingActive { get; private set; }
        public bool OnboardingDialogueOpen => DialogueSpeaker != null;
        public CrewDefinition DialogueSpeaker { get; private set; }
        public string DialogueText { get; private set; }
        bool explainedFlyers;
        float flyerBattleTime;
        int flyingEncounterShots;

        internal CrewDefinition OnboardingMember(CrewRole role)
        {
            var member = System.Array.Find(Frontend.crew.members, candidate => candidate != null && candidate.role == role);
            if (member == null) throw new System.InvalidOperationException("Onboarding needs crew for " + role);
            return member;
        }

        void PrepareOnboarding()
        {
            OnboardingActive = Stage.Definition.playerOnboarding && !StageRewards.HasCleared(Stage.Definition.stageNumber);
            explainedFlyers = false;
            flyerBattleTime = 0;
            if (!OnboardingActive) return;
            rescuedCrew[CrewRole.Gunner] = OnboardingMember(CrewRole.Gunner);
            rescuedCrew[CrewRole.Driver] = OnboardingMember(CrewRole.Driver);
        }

        internal void ShowOnboardingDialogue(CrewRole role, string message)
        {
            DialogueSpeaker = OnboardingMember(role);
            DialogueText = message;
            tankVelocity = Vector2.zero;
        }

        public void DismissOnboardingDialogue()
        {
            DialogueSpeaker = null;
            DialogueText = null;
        }

        void TickOnboarding(float deltaTime)
        {
            if (!OnboardingActive || !Running || Stage.CurrentRoundNumber != 2 || explainedFlyers) return;
            flyerBattleTime += deltaTime;
            if (flyerBattleTime < 2f || MainGun.ShotsFired <= flyingEncounterShots) return;
            explainedFlyers = true;
            ShowOnboardingDialogue(CrewRole.Gunner, "These flyers are hard to hit with the cannon! A machine gun would make this easier.");
        }

        void SpawnOnboardingWave()
        {
            int round = Stage.CurrentRoundNumber;
            if (round == 2) flyingEncounterShots = MainGun.ShotsFired;
            int ground = round == 2 ? 0 : 2;
            int flyers = round == 2 || round == 4 ? 2 : 0;
            float spawnX = Artwork.transform.position.x + 14f;
            CameraPan.SetEnemySpawn(spawnX);
            for (int i = 0; i < ground; i++)
                SpawnOnboardingEnemy(EnemyKind.Ground, new Vector2(spawnX + i * 2.5f, GroundHeight + .7f));
            for (int i = 0; i < flyers; i++)
                SpawnOnboardingEnemy(EnemyKind.Flyer, new Vector2(spawnX + i * 2.5f, GroundHeight + 4f));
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
            StageRewards.SaveOnboardingCrew(OnboardingMember(CrewRole.Driver), OnboardingMember(CrewRole.Gunner),
                OnboardingMember(CrewRole.SubGunner));
        }
    }
}
