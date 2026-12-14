using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;
namespace MegaTanks.Editor
{
    public static class EquipmentSkillIconAudit
    {
        [Serializable] sealed class UnlockFixture {public List<string> items=new List<string>();}
        static StageRewardSaveScope saves;static EquipmentDefinition[] items;static int index=-1;
        static double next;static bool previous,errors;static EnterPlayModeOptions options;
        static readonly MethodInfo Draw=typeof(EquipmentHtmlScreen).GetMethod("DrawStats",BindingFlags.Instance|BindingFlags.NonPublic);
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        static void Press(Button button)
        {
            // Exercise existing UI callbacks directly; batch GameView size does not affect artwork coverage.
            Require(button.isActiveAndEnabled&&button.interactable,"Skill information remains clickable.");
            button.onClick.Invoke();
        }
        static void CheckModalInput(SkillInfoPopup popup)
        {
            Canvas.ForceUpdateCanvases();
            var pointer=new PointerEventData(EventSystem.current){position=new Vector2(Screen.width*.02f,Screen.height*.5f)};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Require(hits.Count>0&&hits[0].gameObject==popup.DismissBackdrop.gameObject,"Backdrop intercepts pointer input before background controls.");
            var root=popup.GetComponent<Canvas>().rootCanvas;
            pointer.position=RectTransformUtility.WorldToScreenPoint(root.renderMode==RenderMode.ScreenSpaceOverlay?null:root.worldCamera,popup.transform.TransformPoint(Vector3.zero));
            hits.Clear();EventSystem.current.RaycastAll(pointer,hits);
            Require(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(popup.transform),"Popup receives input above the backdrop.");
        }
        static void CheckSkillLayout(Transform box)
        {
            Require(box.Find("Metal frame").GetComponent<PopupMetalFrame>().rectangular,"Skill popup uses a rectangular frame.");
            var rect=((RectTransform)box).rect;var inside=new Rect(rect.xMin+16,rect.yMin+16,rect.width-32,rect.height-32);
            foreach(string name in new[]{"Skill Title","Skill Status","Skill Description","Dismiss Hint"})
            {
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(box,box.Find(name));
                Require(inside.Contains((Vector2)bounds.min)&&inside.Contains((Vector2)bounds.max),name+" is padded inside the popup border.");
            }
            var title=RectTransformUtility.CalculateRelativeRectTransformBounds(box,box.Find("Skill Title"));
            var close=RectTransformUtility.CalculateRelativeRectTransformBounds(box,box.Find("Close Skill Info"));
            var closeRect=(RectTransform)box.Find("Close Skill Info");
            Require(closeRect.anchorMin==Vector2.one&&closeRect.anchorMax==Vector2.one&&closeRect.pivot==Vector2.one&&closeRect.anchoredPosition==new Vector2(10,10),"Close button overlaps the top-right corner at X 10, Y 10.");
            Require(title.max.x<close.min.x,"Title leaves room for the close button.");
        }
        public static void Run()
        {
            try
            {
                items=new[]{"Weapons","Armor","Accessories"}.SelectMany(category=>Directory.GetFiles("Assets/MegaTanks/Data/"+category,"*.asset"))
                    .Select(path=>AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(path.Replace('\\','/'))).Where(item=>item!=null).OrderBy(item=>item.name).ToArray();
                var distinct=new HashSet<Sprite>();
                foreach(var item in items)
                {
                    Require(item.skillIcons!=null&&item.skillIcons.Length==3,item.name+" must have three icons.");
                    foreach(var icon in item.skillIcons)Require(icon!=null&&distinct.Add(icon),"Every item skill needs its own generated sprite.");
                }
                Require(items.Length==27&&distinct.Count==81,"All 27 items / 81 icons are covered.");
                saves=new StageRewardSaveScope(PlayerUnlocks.SaveKey,BattleGame.PendingMachineGunRevealKey);
                var fixture=new UnlockFixture();foreach(var item in items)fixture.items.Add(item is WeaponDefinition w?"weapon:"+w.id:item is ArmorDefinition a?"armor:"+a.id:"accessory:"+((AccessoryDefinition)item).id);
                PlayerPrefs.SetString(PlayerUnlocks.SaveKey,JsonUtility.ToJson(fixture));PlayerPrefs.DeleteKey(PlayerProgression.DefaultSaveKey);
                PlayerPrefs.DeleteKey(BattleGame.PendingMachineGunRevealKey);
                PlayerPrefs.DeleteKey(BattleGame.PendingMortarRevealKey);
                PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey,"{\"version\":2,\"totalAccountExperience\":225,\"clearedStages\":[],\"pending\":[]}");
                EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);previous=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
                EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
                EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Entered(PlayModeStateChange state)
        {if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;Application.logMessageReceived+=Log;next=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;}
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.2;
            try
            {
                var game=BattleGame.Instance;var view=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment);var screen=view.GetComponent<EquipmentHtmlScreen>();
                if(index<0)
                {
                    game.UI.OpenEquipment();
                    screen.transform.Find("Equipment Design 770x436/Skill 0").GetComponent<Button>().onClick.Invoke();
                    index=0;next=EditorApplication.timeSinceStartup+1;return;
                }
                if(index==items.Length)
                {game.UI.OpenPopup("Crew");index++;next=EditorApplication.timeSinceStartup+1;return;}
                if(index>items.Length)
                {
                    var crew=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Crew).GetComponent<CrewHtmlScreen>();
                    foreach(CrewRole role in Enum.GetValues(typeof(CrewRole)))
                    {
                        crew.SelectStation(role);if(crew.Selected==null)continue;
                        for(int i=0;i<3;i++)
                        {
                            Press(crew.skillIcons[i].GetComponentInParent<Button>());
                            var popup=crew.tooltip.GetComponent<SkillInfoPopup>();
                            Require(popup.DismissBackdrop.gameObject.activeSelf&&crew.tooltipText.text.Contains(RankSkills.Description(crew.Selected,i)),"Crew skill uses the shared modal and retains its description.");
                            Require(((RectTransform)crew.tooltip.transform).rect.height<=((RectTransform)crew.tooltip.transform.parent).rect.height-16,"Crew description fits on screen.");
                            popup.DismissBackdrop.onClick.Invoke();
                            Require(!crew.tooltip.activeSelf&&!popup.DismissBackdrop.gameObject.activeSelf,"Crew backdrop dismisses and clears blocker.");
                        }
                    }
                    crew.SelectStation(CrewRole.Gunner);Press(crew.skillIcons[0].GetComponentInParent<Button>());
                    var finalPopup=crew.tooltip.GetComponent<SkillInfoPopup>();ItemProgressionAudit.Capture(game,"SkillPopup-Crew");game.UI.ClosePopup();
                    Require(!finalPopup.DismissBackdrop.gameObject.activeSelf,"Closing the parent screen clears the blocker.");
                    Require(!errors,"No runtime errors.");Debug.Log("EQUIPMENT_SKILL_ICONS_PASS: 81 distinct sprites / 27 items, locked and unlocked artwork, and all skill tooltip callbacks.");
                    Debug.Log("SKILL_POPUP_PASS: rendered pointer raycasts, background blocking, outside tap, close button, reopening, description bounds, crew skill popups, and parent-screen cleanup.");Finish(0);return;
                }
                // Raycast only after a rendered frame: newly enabled UI graphics have depth -1 until Canvas renders.
                if(index==0)CheckModalInput(screen.GetComponentInChildren<SkillInfoPopup>());
                var item=items[index++];int part=item.Type==EquipmentType.MachineGun?0:item.Type==EquipmentType.Cannon?1:item.Type==EquipmentType.Mortar?2:item.Type==EquipmentType.Armor?4:6;
                screen.SelectPart(part);var candidates=game.Frontend.inventory.Where(e=>e!=null&&e.Type==item.Type&&game.Unlocks.IsUnlocked(e)).ToArray();
                int candidate=Array.IndexOf(candidates,item);Require(candidate>=0,"Item exists in live inventory: "+item.name);screen.SelectCandidate(candidate);Require(screen.Selected==item,"Selection changes to "+item.name);
                var wrapper=screen.transform.Find("Equipment Design 770x436");bool ranked=RankSkills.Has(item);
                Draw.Invoke(screen,new object[]{new ProgressionState(1,0,0)});
                for(int i=0;i<3;i++)
                {
                    var icon=wrapper.Find("Skill "+i+"/Icon").GetComponent<Image>();Require(icon.sprite==item.skillIcons[i],item.name+" binds its own skill "+i);
                    Require(ranked?icon.material==screen.template.lockedMaterial:icon.material!=screen.template.lockedMaterial,"Existing lock treatment is retained.");
                    if(ranked)
                    {
                        Press(wrapper.Find("Skill "+i).GetComponent<Button>());
                        var box=wrapper.Find("Skill Tooltip");Require(box.gameObject.activeSelf&&box.Find("Text").GetComponent<Text>().text.Contains(RankSkills.Description(item,i)),"Skill tooltip retains "+item.name+" skill "+i+". Active="+box.gameObject.activeSelf+" Actual="+box.Find("Text").GetComponent<Text>().text);
                        var popup=box.GetComponent<SkillInfoPopup>();Canvas.ForceUpdateCanvases();
                        string expected=popup.Title.Value.Replace("\n"," ")+"\n"+popup.Status.Value.Replace("\n"," ")+"\n"+RankSkills.Description(item,i);
                        Require(box.Find("Text").GetComponent<Text>().text==expected,"Rank popup contains only the selected skill, without weapon behavior.");
                        CheckSkillLayout(box);
                        var backdrop=popup.DismissBackdrop;Require(backdrop!=null&&backdrop.isActiveAndEnabled,"Modal backdrop is visible.");
                        Press(box.GetComponent<Button>());Require(box.gameObject.activeSelf,"Reading the description does not dismiss it.");
                        Require(((RectTransform)box).rect.height<=((RectTransform)wrapper).rect.height-16,"Description fits within the screen: "+item.name);
                        if((i==2&&(item.name=="Cannon"||item.name=="TeslaCannon"))||(i==0&&item.name=="QuadAAGun"))ItemProgressionAudit.Capture(game,"SkillPopup-"+item.name);
                        ExecuteEvents.Execute(backdrop.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
                        Require(!box.gameObject.activeSelf&&!backdrop.gameObject.activeSelf,"Outside tap closes popup and clears input blocker.");
                        Press(wrapper.Find("Skill "+i).GetComponent<Button>());Press(popup.GetComponentsInChildren<Button>().Single(b=>b.name=="Close Skill Info"));
                        Require(!box.gameObject.activeSelf&&!backdrop.gameObject.activeSelf,"Close button clears popup and blocker after reopening.");
                    }
                }
                if(item.name=="Cannon")ItemProgressionAudit.Capture(game,"EquipmentSkills-Cannon-Locked");
                Draw.Invoke(screen,new object[]{new ProgressionState(1,15,0)});
                for(int i=0;i<3;i++)Require(wrapper.Find("Skill "+i+"/Icon").GetComponent<Image>().material!=screen.template.lockedMaterial,"Unlocked skill uses full-color artwork.");
                if(new[]{"MachineGun","Mortar","TeslaCannon","HeavyArmor","AutoLoader","Medikit","ReconDrone"}.Contains(item.name))ItemProgressionAudit.Capture(game,"EquipmentSkills-"+item.name);
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {EditorApplication.update-=Tick;Application.logMessageReceived-=Log;saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previous;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);}
    }
}
