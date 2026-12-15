using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace MegaTanks.Editor
{
    public static class UIReviewAudit
    {
        static StageRewardSaveScope saves;static bool previous,errors;static EnterPlayModeOptions options;
        static int step;static double next;static string target;static int before;
        static void Check(bool value,string message){if(!value)throw new Exception(message);}
        static void Press(Button b){Check(b.interactable,"Action is available: "+b.name);b.onClick.Invoke();}
        static void Capture(BattleGame game,string name)=>ItemProgressionAudit.Capture(game,"UIReview-"+name);
        public static void Run()
        {
            saves=new StageRewardSaveScope(PlayerUnlocks.SaveKey,LocalGachaService.SaveKey,LocalGachaTransaction.JournalKey,BattleGame.SelectedTankSaveKey);
            PlayerPrefs.DeleteKey(PlayerWallet.DefaultSaveKey);PlayerPrefs.DeleteKey(PlayerProgression.DefaultSaveKey);PlayerPrefs.DeleteKey(LocalGachaService.SaveKey);
            var catalog=AssetDatabase.LoadAssetAtPath<FrontendCatalog>("Assets/MegaTanks/Data/UI/Frontend.asset");
            PlayerPrefs.SetString(PlayerCrew.DefaultSaveKey,"{\"rescuedIds\":["+string.Join(",",catalog.crew.members.Select(m=>"\""+m.id+"\""))+"],\"slots\":[\"\",\"\",\"\",\"\",\"\"]}");
            PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey,"{\"version\":2,\"totalAccountExperience\":225,\"clearedStages\":[],\"pending\":[]}");
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);previous=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;Application.logMessageReceived+=Log;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;next=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;}
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Cards(ScrollRect scroll)
        {
            Canvas.ForceUpdateCanvases();var grid=scroll.content.GetComponent<GridLayoutGroup>();
            Check(grid.cellSize==new Vector2(64,84)&&grid.constraintCount==3,"Both inventories use the same three-column card dimensions.");
            foreach(Transform cell in scroll.content)
            {
                if(!cell.gameObject.activeSelf)continue;
                var r=(RectTransform)cell;var p=r.anchoredPosition;
                Check(p.x>=0&&p.x+r.rect.width<=scroll.content.rect.width+.1f,"Card stays inside inventory width.");
                foreach(string name in new[]{"Name","Card Level","Card Stars"})
                {
                    var b=RectTransformUtility.CalculateRelativeRectTransformBounds(cell,cell.Find(name));
                    Check(b.min.x>=r.rect.xMin-.1f&&b.max.x<=r.rect.xMax+.1f&&b.min.y>=r.rect.yMin-.1f&&b.max.y<=r.rect.yMax+.1f,name+" stays inside its card.");
                }
            }
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.8;
            try
            {
                var game=BattleGame.Instance;var layout=game.UI.GetComponent<UICanvasLayout>();
                var equipment=layout.View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
                var crew=layout.View(UIScreen.Crew).GetComponent<CrewHtmlScreen>();
                var root=equipment.transform.Find("Equipment Design 770x436");
                var gacha=UnityEngine.Object.FindObjectOfType<GachaScreen>(true);
                switch(step++)
                {
                    case 0:
                        Check(game.UI.CurrencyIcon(CurrencyType.Gems)!=null,"Gem icon is available.");game.Wallet.TryAdd(CurrencyType.Gems,1234);Capture(game,"Home");
                        foreach(var inventoryItem in game.Frontend.inventory)game.Unlocks.TryUnlock(inventoryItem);
                        game.Wallet.TrySpend(CurrencyType.Parts,game.Wallet.Parts);game.Wallet.TrySpend(CurrencyType.PetFood,game.Wallet.PetFood);
                        game.UI.OpenEquipment();equipment.SelectPart(1);break;
                    case 1:
                        Check(!equipment.UpgradeButton.interactable&&root.Find("Level Up/Label").GetComponent<CrewBitmapText>().Value=="NEED PARTS","Unavailable level upgrade explains missing Parts.");
                        Check(root.Find("Level Up/Resource Cost").GetComponent<CrewBitmapText>().Value=="100","Level button displays only the required Parts cost.");
                        Cards(root.Find("Roster").GetComponent<ScrollRect>());Capture(game,"Equipment-Requirements");
                        game.Wallet.TryAdd(CurrencyType.Parts,1000);target=root.Find("Stat atk").GetComponent<CrewBitmapText>().UpgradeValue;before=game.Wallet.Parts;Press(equipment.UpgradeButton);break;
                    case 2:
                        Check(game.Wallet.Parts==before-100&&root.Find("Stat atk").GetComponent<CrewBitmapText>().Value==target,"Level upgrade charges existing cost and applies preview exactly.");
                        Check(root.Find("Stat accuracy").GetComponent<CrewBitmapText>().Value.EndsWith("%")&&root.Find("Stat defense").GetComponent<CrewBitmapText>().Value.EndsWith("s"),"Weapon accuracy and reload have units.");
                        Check(root.Find("Stat Context").GetComponent<CrewBitmapText>().Value.Contains("LOADOUT"),"Effective weapon stats are labeled as including loadout bonuses.");Capture(game,"Equipment-Weapon");equipment.SelectPart(4);break;
                    case 3:
                        Capture(game,"Equipment-Armor");equipment.SelectPart(6);
                        var item=(AccessoryDefinition)equipment.Selected;var state=game.Progression.Get(item);
                        Check(root.Find("Stat atk").GetComponent<CrewBitmapText>().Value==item.Bonus(state.Level).ToString("0.##")+"%","Accessory preview uses selected item's bonus.");Capture(game,"Equipment-Accessory");game.UI.OpenPopup("Crew");crew.SelectStation(CrewRole.Gunner);break;
                    case 4:
                        Check(crew.Selected!=null&&game.Crew.IsAvailable(crew.Selected),"Crew fixture is recruited.");
                        var member=crew.Selected;var p=game.Progression.Get(member);var s=member.stats;
                        CrewStat[] sources={s.damageBonus,s.hp,s.accuracy,s.armor,s.speed,s.criticalChance};string[] units={"%","","%","","","%"};
                        for(int i=0;i<sources.Length;i++)
                        {
                            float current=sources[i].AtLevel(p.Level,p.Stars),after=sources[i].AtLevel(p.Level+1,p.Stars);
                            Check(crew.stats[i].Value==current.ToString("0.##")+units[i],"Crew displays current selected-member stat, including zero.");
                            Check(crew.stats[i].UpgradeValue==(Mathf.Approximately(current,after)?"":after.ToString("0.##")+units[i]),"Only changing crew stats have next-level targets.");
                        }
                        Check(crew.stats.Any(t=>t.UpgradeValue!=""),"Fixture exercises crew upgrade preview.");
                        Check(!crew.levelUp.interactable&&crew.levelUpLabel.Value=="NEED FOOD","Crew explains insufficient food.");
                        Cards(crew.rosterScroll);Capture(game,"Crew-Requirements");game.Wallet.TryAdd(CurrencyType.PetFood,1000);target=crew.stats[0].UpgradeValue;before=game.Wallet.PetFood;Press(crew.levelUp);break;
                    case 5:
                        Check(game.Wallet.PetFood==before-100&&crew.stats[0].Value==target,"Crew upgrade charges original cost and matches stat target.");
                        Capture(game,"Crew-Upgraded");game.UI.ClosePopup();Press(gacha.launcher);break;
                    case 6:
                        Check(gacha.IsOpen&&gacha.dropRates.gameObject.activeInHierarchy&&!gacha.ratesPanel.activeSelf,"Supply screen exposes rates without showing crowded odds text.");
                        Capture(game,"Supply");Press(gacha.dropRates);break;
                    case 7:
                        Check(gacha.rates.gameObject.activeInHierarchy&&gacha.rates.text.Contains("Duplicate units:"),"Drop Rates contains probabilities and duplicate rules.");
                        Canvas.ForceUpdateCanvases();
                        var canvas=gacha.GetComponentInParent<Canvas>().rootCanvas;
                        var point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,gacha.ratesPanel.transform.TransformPoint(new Vector3(-850,0,0)));
                        var pointer=new PointerEventData(EventSystem.current){position=point};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                        string diagnostic="First hit: "+(hits.Count>0?hits[0].gameObject.name:"none")+" point "+point+" screen "+Screen.width+"x"+Screen.height+" depth "+gacha.ratesPanel.GetComponent<Image>().depth+" target "+gacha.ratesPanel.GetComponent<Image>().raycastTarget;
                        Capture(game,"Drop-Rates");Check(hits.Count>0&&hits[0].gameObject==gacha.ratesPanel,"Rates overlay blocks background input. "+diagnostic);
                        gacha.ratesPanel.transform.Find("Rates Panel").GetComponent<Button>().onClick.Invoke();Check(gacha.ratesPanel.activeSelf,"Tapping inside rates keeps the panel open.");
                        Press(gacha.ratesPanel.transform.Find("Rates Panel/Close Drop Rates").GetComponent<Button>());Check(!gacha.ratesPanel.activeSelf,"Rates X closes the modal.");Press(gacha.dropRates);
                        gacha.ratesPanel.GetComponent<Button>().onClick.Invoke();Check(!gacha.ratesPanel.activeSelf,"Outside tap closes rates.");
                        game.Wallet.TryAdd(CurrencyType.Gems,10000);before=game.Wallet.Gems;Press(gacha.single);break;
                    case 8:
                        Check(game.Wallet.Gems==before-game.Gacha.Config.singleCost,"Supply styling preserves roll cost.");gacha.caseReveal.Skip();Capture(game,"Supply-Rewards");
                        Press(gacha.caseReveal.continueButton);Press(gacha.close);Check(!gacha.IsOpen,"Supply screen closes normally.");
                        Check(!errors,"UI review has no runtime errors.");Debug.Log("UI_REVIEW_PASS: requirements, actual upgrade costs, crew previews, fixed zero stats, stat units/context, inventory bounds, gem art, rates modal input, and supply roll behavior.");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {
            EditorApplication.update-=Tick;Application.logMessageReceived-=Log;saves?.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled=previous;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);
        }
    }
}
