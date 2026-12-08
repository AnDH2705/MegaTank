using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace MegaTanks.Editor
{
    public static class FrontendPortAudit
    {
        static int step;static double next,deadline;static bool errors,done;static string output;
        static StageRewardSaveScope saves;
        static Dictionary<string,string> equipment=new Dictionary<string,string>();
        static HashSet<string> existing=new HashSet<string>();
        static bool priorOptions;static EnterPlayModeOptions options;
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        public static void Run()
        {
            output=Environment.GetCommandLineArgs().SkipWhile(a=>a!="-frontendPortOutput").Skip(1).FirstOrDefault()??"Checks/FrontendPort";Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"errors.txt"),"");File.WriteAllText(Path.Combine(output,"validation.txt"),"RUNNING");
            saves=new StageRewardSaveScope();foreach(var key in new[]{BattleGame.SelectedTankSaveKey,"MegaTanks.Equipment.MachineGun","MegaTanks.Equipment.Cannon","MegaTanks.Equipment.Mortar","MegaTanks.Equipment.Armor","MegaTanks.Equipment.Armor.1","MegaTanks.Accessory.1","MegaTanks.Accessory.2"}){if(PlayerPrefs.HasKey(key))existing.Add(key);equipment[key]=PlayerPrefs.GetString(key,"");}
            if(Environment.GetCommandLineArgs().Contains("-frontendFreshProfile")){foreach(var key in new[]{PlayerWallet.DefaultSaveKey,PlayerProgression.DefaultSaveKey,StageCompletionRewards.DefaultSaveKey,PlayerCrew.DefaultSaveKey})PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);priorOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            Application.logMessageReceived+=Log;EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception){errors=true;File.AppendAllText(Path.Combine(output,"errors.txt"),message+"\n"+trace+"\n");}}
        static void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;deadline=EditorApplication.timeSinceStartup+60;next=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;}
        static void Click(Button button)
        {
            Require(button!=null&&button.interactable,"Button must be interactable: "+button?.name);Canvas.ForceUpdateCanvases();
            var r=(RectTransform)button.transform;var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
            Require(hits.Count>0&&hits[0].gameObject==button.gameObject,"Raycast blocked for "+button.name+" by "+hits.FirstOrDefault().gameObject?.name);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        static void Shot(BattleGame game,string name)
        {
            var canvas=game.UI.GetComponent<Canvas>();var cam=game.TankCamera;var target=RenderTexture.GetTemporary(1920,1080,24);var previous=cam.targetTexture;var active=RenderTexture.active;var mode=canvas.renderMode;var world=canvas.worldCamera;float plane=canvas.planeDistance;var safe=game.UI.GetComponent<UICanvasLayout>().safeArea;var scale=safe.localScale;var position=safe.anchoredPosition;
            try{cam.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;safe.localScale=Vector3.one;safe.anchoredPosition=Vector2.zero;Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=target;var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
            finally{cam.targetTexture=previous;RenderTexture.active=active;canvas.renderMode=mode;canvas.worldCamera=world;canvas.planeDistance=plane;safe.localScale=scale;safe.anchoredPosition=position;RenderTexture.ReleaseTemporary(target);}
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.5;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"UI audit timed out");var game=BattleGame.Instance;Require(game!=null&&game.UI!=null,"Battle and frontend initialized");var layout=game.UI.GetComponent<UICanvasLayout>();var crew=layout.View(UIScreen.Crew).GetComponent<CrewHtmlScreen>();var equip=layout.View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
                switch(step++)
                {
                    case 0:
                        Require(!game.Deployed,"Starts on Home");Require(layout.View(UIScreen.Home).GetComponent<HtmlMainPresentation>()!=null,"Home presentation present");
                        var supplies=UnityEngine.Object.FindObjectOfType<GachaScreen>();
                        var launcher=(RectTransform)supplies.launcher.transform;var tech=layout.View(UIScreen.Home).Get<RectTransform>("Tech");
                        Require(launcher.parent==tech.parent&&launcher.anchoredPosition.x==tech.anchoredPosition.x
                            &&launcher.anchoredPosition.y<tech.anchoredPosition.y&&launcher.sizeDelta==tech.sizeDelta
                            &&launcher.GetComponentInChildren<Text>(true)==null,"Supplies is aligned beneath Tech and uses only an icon");
                        Shot(game,"Home");Click(supplies.launcher);Require(supplies.IsOpen,"Supplies opens from Home");break;
                    case 1:
                        Click(UnityEngine.Object.FindObjectOfType<GachaScreen>().close);
                        Click(layout.View(UIScreen.Home).Get<Button>("Crew"));break;
                    case 2:Require(game.UI.Popup=="Crew"&&crew.VisibleCount>0,"Crew roster opens");foreach(var role in (CrewRole[])Enum.GetValues(typeof(CrewRole)))crew.SelectStation(role);crew.SelectStation(CrewRole.Gunner);Shot(game,"Crew");Click(crew.back);break;
                    case 3:Require(game.UI.Popup=="","Crew back returns Home");Click(layout.View(UIScreen.Home).Get<Button>("Equipment"));break;
                    case 4:Require(equip.VisibleCount>0,"Equipment roster opens");for(int i=0;i<8;i++)equip.SelectPart(i);equip.SelectPart(1);Require(equip.Selected==game.Equipment.Cannon,"Current cannon selected");Shot(game,"Equipment");game.Wallet.TryAdd(CurrencyType.Parts,10000);int before=game.Progression.Get(equip.Selected).Level;int food=game.Wallet.PetFood;Click(equip.UpgradeButton);Require(game.Progression.Get(equip.Selected).Level==before+1&&game.Wallet.PetFood==food,"Upgrade uses main Parts and level save");break;
                    case 5:
                        var originalHull=game.TankProfile;equip.SelectPart(3);
                        var hulls=game.Frontend.tanks.Where(game.Unlocks.IsUnlocked).ToArray();
                        Require(equip.VisibleCount==hulls.Length,"Garage shows only unlocked hulls");
                        int otherHull=Array.FindIndex(hulls,h=>h!=originalHull);
                        if(otherHull>=0){equip.SelectCandidate(otherHull);var hull=(TankDefinition)equip.Selected;equip.Equip();Require(game.TankProfile==hull,"Hull selection updates the game");Shot(game,"Equipment-Heavy");equip.SelectCandidate(Array.IndexOf(hulls,originalHull));equip.Equip();Require(game.TankProfile==originalHull,"Hull restored");}
                        equip.SelectPart(2);var originalMortar=game.Equipment.MortarSlot;var missiles=game.Frontend.inventory.Where(e=>e!=null&&e.Type==EquipmentType.Mortar&&game.Unlocks.IsUnlocked(e)).ToArray();int other=Array.FindIndex(missiles,e=>e!=originalMortar);if(other>=0&&game.Equipment.IsSlotOpen(EquipmentType.Mortar)){equip.SelectCandidate(other);equip.Equip();Require(game.Equipment.MortarSlot==missiles[other],"Alternate mortar/missiles equip");equip.SelectCandidate(Array.IndexOf(missiles,originalMortar));equip.Equip();}
                        equip.SelectPart(2);Require(equip.VisibleCount==missiles.Length,"Garage shows only unlocked mortars and missile packs");equip.SelectPart(4);Shot(game,"Equipment-Armor");Click(equip.transform.Find("Equipment Design 770x436/Back").GetComponent<Button>());break;
                    case 6:Click(layout.View(UIScreen.Home).Get<Button>("Play"));break;
                    case 7:Require(game.Deployed&&game.Stage!=null,"Play starts main battle");if(Environment.GetCommandLineArgs().Contains("-frontendFreshProfile"))Require(game.OnboardingActive,"Fresh profile starts main onboarding");game.ReturnHome();Require(!game.Deployed,"Battle returns Home");Require(!errors,"No runtime errors");Finish(true);break;
                }
            }
            catch(Exception e){File.AppendAllText(Path.Combine(output,"errors.txt"),e+"\n");Debug.LogException(e);Finish(false);}
        }
        static void Finish(bool success)
        {
            if(done)return;done=true;EditorApplication.update-=Tick;Application.logMessageReceived-=Log;saves?.Dispose();foreach(var pair in equipment){if(existing.Contains(pair.Key))PlayerPrefs.SetString(pair.Key,pair.Value);else PlayerPrefs.DeleteKey(pair.Key);}PlayerPrefs.Save();Time.timeScale=1;EditorSettings.enterPlayModeOptionsEnabled=priorOptions;EditorSettings.enterPlayModeOptions=options;
            File.WriteAllText(Path.Combine(output,"validation.txt"),success?"PASS: Home, real raycast navigation, all crew roles, equipment categories, missile roster, armor, saved upgrades using Parts, Play and Return Home. Saves restored. No runtime errors.":"FAIL: see errors.txt");
            if(Application.isBatchMode)EditorApplication.Exit(success?0:1);else EditorApplication.isPlaying=false;
        }
    }
}
