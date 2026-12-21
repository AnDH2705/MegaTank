using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed partial class CombatHudPresentation
    {
        GameObject dialogue;
        Image speakerPortrait;
        Text speakerName, dialogueBody;
        CrewDefinition displayedSpeaker;
        Button dialogueContinue;

        void BuildOnboardingDialogue()
        {
            var panel = Image(transform, "Crew dialogue", null, Ink, 460, 180, 1000, 270);
            panel.raycastTarget = true;
            PopupVisualStyle.Frame(panel);
            dialogue = panel.gameObject;
            speakerPortrait = Image(panel.transform, "Speaker portrait", null, Color.white, 25, 30, 150, 150);
            speakerName = Label(panel.transform, "Speaker", "", 200, 20, 740, 35, 28);
            speakerName.color = Gold;
            dialogueBody = Label(panel.transform, "Dialogue", "", 200, 65, 740, 115, 28);
            dialogueBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogueBody.verticalOverflow = VerticalWrapMode.Truncate;
            var next = Image(panel.transform, "Continue", null, Gold, 730, 195, 230, 55);
            next.raycastTarget = true;
            var button = next.gameObject.AddComponent<Button>();
            dialogueContinue = button;
            button.targetGraphic = next;
            button.onClick.AddListener(() => BattleGame.Instance.DismissOnboardingDialogue());
            Label(next.transform, "Label", "CONTINUE", 0, 0, 230, 55, 24, TextAnchor.MiddleCenter).color = Ink;
            PopupVisualStyle.Frame(next,true,false);
            PopupVisualStyle.Typography(speakerName,true);
            PopupVisualStyle.Typography(next.GetComponentInChildren<Text>());
            dialogue.SetActive(false);
        }

        void RefreshOnboardingDialogue(BattleGame game)
        {
            dialogue.SetActive(game.OnboardingDialogueOpen && !game.Paused && game.Hull > 0);
            if (!dialogue.activeSelf) return;
            if(displayedSpeaker!=game.DialogueSpeaker)
            {
                displayedSpeaker=game.DialogueSpeaker;
                speakerPortrait.sprite=displayedSpeaker.portrait;
                speakerName.text=displayedSpeaker.displayName.ToUpperInvariant();
            }
            dialogueBody.text = game.DialogueText;
            dialogueContinue.gameObject.SetActive(!game.AwaitingTutorialSkill);
            if(dialogue.transform.GetSiblingIndex()!=transform.childCount-1)dialogue.transform.SetAsLastSibling();
        }
    }
}
