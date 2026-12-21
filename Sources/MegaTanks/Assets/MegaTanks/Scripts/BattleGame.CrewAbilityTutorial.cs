namespace MegaTanks
{
    public enum CrewAbilityLesson { None, Briefing, ManualTap, AutoCast }

    public sealed partial class BattleGame
    {
        public CrewAbilityLesson AbilityLesson { get; private set; }
        public bool AwaitingTutorialSkill => AbilityLesson == CrewAbilityLesson.ManualTap;
        public bool AutoCastAvailable => Stage.Definition.stageNumber >= 2;

        void ResetCrewAbilityTutorial()
        {
            AbilityLesson = CrewAbilityLesson.None;
            DismissOnboardingDialogue();
        }

        void BeginCrewAbilityTutorial()
        {
            SetAutoCast(AutoCast);
            if (!OnboardingActive || Stage.CurrentRoundNumber != 1) return;
            if (Lesson == OnboardingLesson.MachineGun)
            {
                AbilityLesson = CrewAbilityLesson.Briefing;
                ShowOnboardingDialogue(CrewRole.Gunner,
                    "Each cat has an active skill. Mine boosts the next cannon shot, and Pip's helps us dodge attacks.");
            }
            else if (Lesson == OnboardingLesson.Mortar)
            {
                SetAutoCast(false);
                AbilityLesson = CrewAbilityLesson.AutoCast;
                ShowOnboardingDialogue(CrewRole.Driver,
                    "Auto Cast is unlocked! Turn on the checkbox beside our skill icons to use ready skills automatically. Leave it off for manual control.");
            }
        }

        bool AdvanceCrewAbilityTutorialDialogue()
        {
            if (AbilityLesson == CrewAbilityLesson.ManualTap) return true;
            if (AbilityLesson == CrewAbilityLesson.Briefing)
            {
                AbilityLesson = CrewAbilityLesson.ManualTap;
                // Make this first demonstration ready without waiting through a cooldown.
                var state = abilities[(int)CrewRole.Gunner];
                state.member = ActiveCrew(CrewRole.Gunner);
                state.remaining = 0;
                state.empowered = -1;
                state.manualCastRequested = false;
                ShowOnboardingDialogue(CrewRole.Gunner,
                    "Tap my glowing skill icon below to prepare a powerful cannon shot! After use, wait for READY to activate it again.");
                return true;
            }
            if (AbilityLesson == CrewAbilityLesson.AutoCast) AbilityLesson = CrewAbilityLesson.None;
            return false;
        }
    }
}
