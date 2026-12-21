using System.Linq;
using UnityEngine.UI;
namespace MegaTanks
{
    public sealed partial class CanvasGameUI
    {
        void DrawStageCompletionRewards()
        {
            var view=View(UIScreen.Victory);var receipt=game.StageRewards.LastReceipt;
            if(receipt==null)return;
            string status = receipt.paid ? "REWARDS ADDED TO YOUR BALANCE" : "CURRENCY SAVED • WAITING FOR WALLET SPACE";
            if (receipt.crew?.Count > 0)
            {
                var items = receipt.crew.GroupBy(item => item.memberId).Select(group =>
                {
                    var item = group.First();
                    int fragments = group.Sum(reward => reward.fragments);
                    string recruited = group.Any(reward => reward.recruited) ? " RECRUITED" : "";
                    string fragmentLabel = fragments > 0 ? $" +{fragments} FRAG." : "";
                    return item.displayName.ToUpperInvariant() + recruited + fragmentLabel;
                });
                status = "CREW REWARDS  •  " + string.Join("  •  ", items) + (receipt.paid ? "" : "  •  CURRENCY SAVED");
            }
            var rewardStatus = view.Get<Text>("Completion Reward Status");
            rewardStatus.resizeTextForBestFit = true;
            rewardStatus.resizeTextMinSize = 12;
            rewardStatus.resizeTextMaxSize = rewardStatus.fontSize;
            rewardStatus.text = status;
            string firstClearTitle = receipt.firstClear
                ? $"FIRST COMPLETION BONUS\n+{receipt.accountExperience:N0} ACCOUNT XP"
                : "FIRST COMPLETION BONUS • ALREADY COLLECTED";
            Text(view, "First Completion Title", firstClearTitle);
            var account = game.StageRewards.AccountProgress;
            var detail = view.Get<Text>("Result Detail");
            if (game.OnboardingActive && game.Stage.Definition.onboardingLesson != OnboardingLesson.Frontline)
                detail.text = $"ACCOUNT LEVEL {account.Level} • {game.OnboardingRecruit.displayName.ToUpperInvariant()} JOINED YOUR CREW";
            else if (game.OnboardingActive)
                detail.text = $"ACCOUNT LEVEL {account.Level} • {game.OnboardingUnlockName} PERMANENTLY UNLOCKED\nAVAILABLE FROM THE START OF FUTURE STAGES";
            else detail.text += $"    ACCOUNT LV {account.Level}  •  {account.ExperienceIntoLevel:N0}/{account.ExperienceRequired:N0} XP";
            foreach(string group in new[]{"Repeat Rewards","First Completion Rewards","Total Rewards"})
            {
                var amounts=group=="Repeat Rewards"?receipt.repeat:group=="First Completion Rewards"?receipt.bonus:receipt.Total;
                Text(view,group+"/Parts/Amount","+"+amounts.parts.ToString("N0"));
                Text(view,group+"/PetFood/Amount","+"+amounts.petFood.ToString("N0"));
                Text(view,group+"/Gems/Amount","+"+amounts.gems.ToString("N0"));
            }
            view.GetComponent<StageVictoryPresentation>()?.Present(view, game,
                View(UIScreen.Crew).GetComponent<CrewHtmlScreen>().nameLabel);
        }
    }
}
