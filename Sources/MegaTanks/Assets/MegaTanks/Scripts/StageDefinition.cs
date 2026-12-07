using UnityEngine;

namespace MegaTanks
{
    public enum OnboardingLesson { MachineGun, Mortar, Frontline }

    public enum StageEventMode { Random, Fixed }

    [System.Serializable]
    public sealed class StageEvent
    {
        public TentType type;
        [Tooltip("Crew member for Rescue Crew. Leave empty to draw from the crew catalog.")]
        public CrewDefinition crew;
        [Min(0), Tooltip("Ground enemies removed from each regular wave before this fixed event.")]
        public int groundEnemyReduction;
        [Min(0), Tooltip("Flying enemies removed from each regular wave before this fixed event.")]
        public int flyingEnemyReduction;
    }

    public sealed class StageDefinition : ScriptableObject
    {
        [Tooltip("Run the dedicated crew and slot introduction on every attempt.")]
        public bool playerOnboarding;
        public bool AllowsCrewRescue => playerOnboarding && stageNumber >= 1 && stageNumber <= 3;
        public bool AllowsCampEvent(TentType type) => type switch
        {
            TentType.RescueCrew => AllowsCrewRescue,
            TentType.TemporaryLevelUp => stageNumber >= 1 && stageNumber <= 3,
            _ => true
        };
        public OnboardingLesson onboardingLesson;
        [Min(0), Tooltip("Override first-clear account XP. Zero uses the stage default.")]
        public int firstClearAccountExperience;
        [Tooltip("Plays one final battle after this crew member is rescued and aboard, then completes the stage.")]
        public CrewDefinition completeAfterRescuing;
        public int OnboardingRounds => onboardingLesson == OnboardingLesson.MachineGun ? 4 : 2;
        public string stageName = "Stage 1";
        [Min(1)] public int stageNumber = 1;
        [Tooltip("Regular enemy difficulty = this value + the current round number (starting at 1). Boss power uses only its template and stage-configured levels/stars.")]
        public int stageDifficulty;
        [Tooltip("Background preset ID. Leave empty to alternate the default backgrounds by stage.")]
        public string backgroundId;
        [Header("Wave enemies")]
        [Tooltip("Enemy prefab profiles allowed in regular waves. Each profile's Kind controls its formation. The final boss is configured separately.")]
        public EnemyStatsProfile[] spawnableEnemies = System.Array.Empty<EnemyStatsProfile>();
        [Header("Boss encounter (independent of stage difficulty)")]
        public BossEncounterSettings boss = new BossEncounterSettings();
        public static int DefaultDifficulty(int number) => (number - 1) * 10;
        public void InitializeStage(int number)
        {
            stageNumber=Mathf.Max(1,number);stageName="Stage "+stageNumber;
            stageDifficulty=DefaultDifficulty(stageNumber);
        }
        [Header("First completion rewards")]
        [Min(0)] public int firstClearGems = 100;
        [Min(0)] public int firstClearPartsBase = 500;
        [Min(0)] public int firstClearPetFoodBase = 500;
        [Min(0)] public int firstClearResourcesPerStage = 50;
        public long FirstCompletionAccountExperience => firstClearAccountExperience > 0 ? firstClearAccountExperience : 100L + 10L * (Mathf.Max(1, stageNumber) - 1);
        public CurrencyRewards RepeatCompletionRewards => new CurrencyRewards(RewardValue(100,10),RewardValue(100,10));
        public CurrencyRewards FirstCompletionRewards => new CurrencyRewards(RewardValue(firstClearPartsBase,firstClearResourcesPerStage),RewardValue(firstClearPetFoodBase,firstClearResourcesPerStage),Mathf.Max(0,firstClearGems));
        int RewardValue(int initial,int step) => checked(Mathf.Max(0,initial) + (Mathf.Max(1,stageNumber)-1)*Mathf.Max(0,step));
        [Header("Stage length")]
        [Min(2), Tooltip("Number of battles, including the final boss for regular stages. Introduction stages use their authored battle count. Tent stops do not count as rounds.")]
        public int rounds = 5;
        [Header("Encounter weights")]
        [Min(0)] public int battleWeight = 45;
        [Min(0)] public int hardBattleWeight = 20;
        [HideInInspector] public int supplyWeight = 12;
        [HideInInspector] public int repairWeight = 12;
        [HideInInspector] public int randomWeight = 11;
        [HideInInspector]
        public int shopWeight = 10;
        [Header("Camp events")]
        public StageEventMode eventMode;
        [Tooltip("One event per stop, in order. Unlisted stops use the standard camps.")]
        public StageEvent[] fixedEvents = System.Array.Empty<StageEvent>();
        [Tooltip("One entry is drawn per non-vendor stop. Repeated entries increase their chance. An empty list uses the standard camps. Crew rescues are only allowed in onboarding stages 1–3. Tank level-up events are excluded after Stage 3.")]
        public StageEvent[] randomEvents =
        {
            new StageEvent { type = TentType.Upgrade },
            new StageEvent { type = TentType.Repair },
            new StageEvent { type = TentType.Resupply }
        };
        [Min(.1f)] public float waveBreakSeconds = 1.25f;
        public bool randomizeSeed = true;
        public int seed = 10427;
    }
}
