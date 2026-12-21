using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class CrewActiveSkillLayoutAudit
    {
        static StageRewardSaveScope saves;
        static bool previous,errors;
        static EnterPlayModeOptions options;
        static int step;
        static double next,deadline;
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        public static void Run()
        {
            previous=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            saves=new StageRewardSaveScope(PlayerUnlocks.SaveKey,BattleGame.PendingMachineGunRevealKey);
            var catalog=AssetDatabase.LoadAssetAtPath<FrontendCatalog>("Assets/MegaTanks/Data/UI/Frontend.asset");
            PlayerPrefs.SetString(PlayerCrew.DefaultSaveKey,"{\"memberIds\":[\"\",\"\",\"\",\"\",\"\"],\"rescuedIds\":["+string.Join(",",catalog.crew.members.Select(m=>"\""+m.id+"\""))+"]}");
            PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey,"{\"version\":2,\"totalAccountExperience\":225,\"clearedStages\":[1,2,3,4],\"pending\":[]}");
            PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey,"{\"step\":4}");
            PlayerPrefs.SetString(PlayerWallet.DefaultSaveKey,"{\"parts\":900,\"petFood\":900,\"gems\":1234}");
            PlayerPrefs.DeleteKey(PlayerProgression.DefaultSaveKey);
            PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);PlayerPrefs.DeleteKey(BattleGame.PendingMortarRevealKey);
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;Application.logMessageReceived+=Log;
            step=0;next=EditorApplication.timeSinceStartup+1;deadline=next+60;EditorApplication.update+=Tick;
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.5;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Crew layout audit timed out.");
                var game=BattleGame.Instance;
                var screen=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Crew).GetComponent<CrewHtmlScreen>();
                if(step++==0){game.UI.OpenPopup("Crew");Require(game.UI.Popup=="Crew","Crew screen opens.");return;}
                var wrapper=screen.nameLabel.transform.parent;
                if(step==2)
                {
                    foreach(var member in game.Frontend.crew.members)
                    {
                        screen.SelectStation(member.role);
                        var roster=game.Frontend.crew.members.Where(m=>m!=null&&m.role==member.role).ToArray();
                        screen.SelectCandidate(Array.IndexOf(roster,member));
                        Require(wrapper.Find("Active Skill Card/Ability Icon").GetComponent<Image>().sprite==member.abilityIcon,"Selected ability icon matches "+member.name);
                        Require(wrapper.Find("Active Skill Card/Ability Name").GetComponent<CrewBitmapText>().Value==member.abilityName.ToUpperInvariant(),"Ability name matches "+member.name);
                        for(int i=0;i<roster.Length;i++)Require(screen.candidates[i].button.transform.Find("Active Skill Badge").GetComponent<Image>().sprite==roster[i].abilityIcon,"Roster badge matches its crew.");
                        Require(screen.stats.All(stat=>stat.gameObject.activeInHierarchy),"Zero stats remain visible.");
                    }
                    screen.SelectStation(CrewRole.Gunner);screen.SelectCandidate(0);
                    ItemProgressionAudit.Capture(game,"Crew-Active-Skill");
                    ItemProgressionAudit.Press(wrapper.Find("Active Skill Card").GetComponent<Button>());
                    Require(screen.tooltip.activeSelf,"Active card opens ability details.");
                    ItemProgressionAudit.Capture(game,"Crew-Active-Skill-Details");
                    screen.tooltip.GetComponent<SkillInfoPopup>().DismissBackdrop.onClick.Invoke();
                    Require(!screen.tooltip.activeSelf,"Outside tap dismisses details.");
                    int food=game.Wallet.PetFood,level=game.Progression.Get(screen.Selected).Level;
                    ItemProgressionAudit.Press(screen.levelUp);
                    Require(game.Progression.Get(screen.Selected).Level==level+1&&game.Wallet.PetFood==food-ProgressionRules.LevelCost(level),"Existing upgrade button spends correct food.");
                    ItemProgressionAudit.Press(screen.equip);Require(game.Crew.Get(CrewRole.Gunner)==screen.Selected,"Existing equip button assigns selected crew.");
                    game.Progression.TryGrantFragments(screen.Selected,1000);screen.Refresh();
                    int stars=game.Progression.Get(screen.Selected).Stars;
                    ItemProgressionAudit.Press(screen.ascend);Require(game.Progression.Get(screen.Selected).Stars==stars+1,"Existing ascend button increases rank.");
                    return;
                }
                ItemProgressionAudit.Capture(game,"Crew-Active-Skill-Upgraded");
                for(int i=0;i<3;i++)
                {
                    ItemProgressionAudit.Press(screen.skillIcons[i].GetComponentInParent<Button>());
                    Require(screen.tooltip.activeSelf,"Rank skill details remain clickable.");screen.tooltip.GetComponent<SkillInfoPopup>().DismissBackdrop.onClick.Invoke();
                }
                Require(!errors,"No runtime errors.");
                Debug.Log("CREW_ACTIVE_SKILL_LAYOUT_PASS: all 15 crew ability cards and roster badges, upgrade costs, equip, ascend, rank and active details.");Finish(0);
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {
            EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=Entered;Application.logMessageReceived-=Log;
            saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previous;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);
        }
    }
}
