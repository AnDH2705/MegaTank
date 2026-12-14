using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks.Editor
{
    public static class CrewSkillIconAudit
    {
        [Serializable] sealed class CrewFixture { public string[] memberIds, rescuedIds; }
        static StageRewardSaveScope saves;
        static CrewDefinition[] members;
        static int index;
        static double next;
        static bool previous,errors;
        static EnterPlayModeOptions options;
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        public static void Run()
        {
            previous=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            try
            {
                members=Directory.GetFiles("Assets/MegaTanks/Data/Crew","*.asset")
                    .Select(path=>AssetDatabase.LoadAssetAtPath<CrewDefinition>(path.Replace('\\','/'))).Where(member=>member!=null).OrderBy(member=>member.name).ToArray();
                var sprites=new HashSet<Sprite>();
                foreach(var member in members)
                {
                    Require(member.skillIcons!=null&&member.skillIcons.Length==3,member.name+" has three skill icons.");
                    foreach(var icon in member.skillIcons)Require(icon!=null&&sprites.Add(icon),"Every crew skill has distinct artwork: "+member.name);
                }
                Require(members.Length==15&&sprites.Count==45,"All 15 playable crew / 45 icons are covered.");
                saves=new StageRewardSaveScope(PlayerUnlocks.SaveKey,BattleGame.PendingMachineGunRevealKey);
                PlayerPrefs.SetString(PlayerCrew.DefaultSaveKey,JsonUtility.ToJson(new CrewFixture {memberIds=new string[5],rescuedIds=members.Select(member=>member.id).ToArray()}));
                PlayerPrefs.DeleteKey(PlayerProgression.DefaultSaveKey);
                PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);PlayerPrefs.DeleteKey(BattleGame.PendingMortarRevealKey);
                PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey,"{\"version\":2,\"totalAccountExperience\":225,\"clearedStages\":[],\"pending\":[]}");
                EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);index=-1;errors=false;
                EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
                EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;Application.logMessageReceived+=Log;
            next=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.25;
            try
            {
                var game=BattleGame.Instance;
                var screen=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Crew).GetComponent<CrewHtmlScreen>();
                if(index<0){game.UI.OpenPopup("Crew");index=0;next=EditorApplication.timeSinceStartup+1;return;}
                if(index>=members.Length)
                {
                    game.UI.ClosePopup();Require(!errors,"No runtime errors.");
                    Debug.Log("CREW_SKILL_ICONS_PASS: 45 unique icons / 15 playable crew, same-role switching, rank 0/5/10/15 lock treatment, original skill descriptions, modal dismissal, and source stats preserved.");Finish(0);return;
                }
                var member=members[index++];string originalStats=JsonUtility.ToJson(member.stats);
                screen.SelectStation(member.role);
                var eligible=game.Frontend.crew.members.Where(candidate=>candidate!=null&&candidate.role==member.role).ToArray();
                int candidateIndex=Array.IndexOf(eligible,member);Require(candidateIndex>=0,"Crew exists in live roster.");screen.SelectCandidate(candidateIndex);
                Require(screen.Selected==member,"Crew selection changes to "+member.name);
                Require(game.Crew.IsAvailable(member),"Fixture owns crew: "+member.name);
                game.Progression.TryGrantFragments(member,10000);
                foreach(int rank in new[]{0,5,10,15})
                {
                    while(game.Progression.Get(member).Stars<rank)Require(game.Progression.TryStarUp(member),"Advance fixture rank.");
                    screen.Refresh();
                    for(int i=0;i<3;i++)
                    {
                        var icon=screen.skillIcons[i];bool unlocked=WeaponSkills.Unlocked(rank,i);
                        Require(icon.sprite==member.skillIcons[i],member.name+" displays its own rank "+WeaponSkills.UnlockRank(i)+" artwork.");
                        Require((icon.material==screen.lockedMaterial)==!unlocked,"Skill lock material matches rank.");
                        Require(icon.color==(unlocked?Color.white:new Color(.65f,.65f,.65f,1)),"Skill lock tint matches rank.");
                        var button=icon.GetComponentInParent<Button>();Require(button.isActiveAndEnabled&&button.interactable,"Skill remains inspectable.");button.onClick.Invoke();
                        var popup=screen.tooltip.GetComponent<SkillInfoPopup>();
                        Require(screen.tooltip.activeSelf&&popup.DismissBackdrop.gameObject.activeSelf,"Skill modal opens.");
                        Require(screen.tooltipText.text.Contains(RankSkills.Description(member,i)),"Tooltip retains actual crew skill description.");
                        popup.DismissBackdrop.onClick.Invoke();Require(!screen.tooltip.activeSelf&&!popup.DismissBackdrop.gameObject.activeSelf,"Modal closes cleanly.");
                    }
                    if((rank==0||rank==15)&&new[]{"Milo","Flint","Tess","Bram","Mochi","Olive","Fern"}.Contains(member.name))
                        ItemProgressionAudit.Capture(game,"CrewSkills-"+member.name+"-Rank"+rank);
                }
                Require(JsonUtility.ToJson(member.stats)==originalStats,"Crew stats are unchanged.");
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {
            EditorApplication.update-=Tick;Application.logMessageReceived-=Log;EditorApplication.playModeStateChanged-=Entered;
            saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previous;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);
        }
    }
}
