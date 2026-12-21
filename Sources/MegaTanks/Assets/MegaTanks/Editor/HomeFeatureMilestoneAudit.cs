using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class HomeFeatureMilestoneAudit
    {
        static StageRewardSaveScope saves;
        static bool oldOptions;
        static EnterPlayModeOptions options;
        static int step,gems,parts;
        static float hp;
        static string pity;
        static double readyAt,deadline;
        static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        static void Model()
        {
            var definition=ScriptableObject.CreateInstance<TechTreeDefinition>();definition.SetTestDefaults();
            string key="MegaTanks.FeatureAudit."+Guid.NewGuid();
            try
            {
                definition.Validate();Require(definition.nodes.All(node=>node.Cost==250*(node.requiredLevel-1)),"All 100 tech prices use the new formula.");
                Require(new TechNode{requiredLevel=int.MaxValue}.Cost==-1,"Tech price overflow is rejected.");
                var wallet=new PlayerWallet(key+".wallet");var tech=new PlayerTech(definition,wallet,()=>100,key);
                Require(tech.TryUnlock(0)&&wallet.Parts==0&&tech.Total(TechStat.HitPoints)==10,"The first tech can be researched with zero Parts.");
                wallet.TryAdd(CurrencyType.Parts,249);Require(!tech.TryUnlock(1)&&wallet.Parts==249,"One Part short cannot research the next tech.");
                wallet.TryAdd(CurrencyType.Parts,1);Require(tech.TryUnlock(1)&&wallet.Parts==0&&!tech.TryUnlock(1),"The next tech costs exactly 250 Parts, once.");
                Require(new PlayerTech(definition,new PlayerWallet(key+".wallet"),()=>100,key).UnlockedCount==2,"Free and paid tech persist.");
            }
            finally{PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey(key+".wallet");UnityEngine.Object.DestroyImmediate(definition);}
        }
        public static void Run()
        {
            saves=new StageRewardSaveScope(PlayerUnlocks.SaveKey,LocalGachaService.SaveKey,LocalGachaTransaction.JournalKey,
                BattleGame.PendingMachineGunRevealKey,"MegaTanks.Equipment.Armor","MegaTanks.Equipment.Armor.1");
            oldOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            try
            {
                Model();
                typeof(TechTreeAudit).GetMethod("ModelChecks",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
                foreach(var key in new[]{CanvasGameUI.HomeFeatureSaveKey,LocalGachaService.TutorialSupplyKey,PlayerTech.DefaultSaveKey,
                    LocalGachaService.SaveKey,LocalGachaTransaction.JournalKey,PlayerUnlocks.SaveKey,PlayerWallet.DefaultSaveKey,
                    PlayerProgression.DefaultSaveKey,BattleGame.PendingMachineGunRevealKey,BattleGame.PendingMortarRevealKey,
                    "MegaTanks.Equipment.Armor","MegaTanks.Equipment.Armor.1"})PlayerPrefs.DeleteKey(key);
                PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey,"{\"version\":2,\"totalAccountExperience\":600,\"clearedStages\":[1,2,3,4]}");
                PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey,"{\"step\":4}");
                PlayerPrefs.SetString(PlayerWallet.DefaultSaveKey,"{\"gems\":10000}");PlayerPrefs.Save();
                EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
                EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
                EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;deadline=EditorApplication.timeSinceStartup+90;
            EditorApplication.update+=Check;
        }
        static Button GuideButton(CanvasGameUI ui,string name)=>ui.GetComponentsInChildren<Button>(true).Single(button=>button.name==name&&
            button.transform.parent.name==(name=="Tutorial Action"?"Highlighted Control":"Crew Instruction"));
        static void Continue(CanvasGameUI ui)=>GuideButton(ui,"Continue").onClick.Invoke();
        static void Target(CanvasGameUI ui)=>GuideButton(ui,"Tutorial Action").onClick.Invoke();
        static void Win(BattleGame game,int stage)
        {
            game.SelectStage(game.Frontend.stages.Single(item=>item.stageNumber==stage));game.StartBattle();
            typeof(StageProgression).GetMethod("CompleteStage",Flags).Invoke(game.Stage,null);
        }
        static void Check()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Home feature test timed out at step "+step);
                if(EditorApplication.timeSinceStartup<readyAt)return;
                var game=BattleGame.Instance;var ui=game.UI;ui.RefreshHomeGuides();
                var layout=ui.GetComponent<UICanvasLayout>();var home=layout.View(UIScreen.Home);
                var tech=layout.View(UIScreen.Tech).GetComponent<TechTreeScreen>();var supply=ui.GetComponentInChildren<GachaScreen>(true);
                switch(step++)
                {
                    case 0:
                        Require(!home.Get<Button>("Tech").gameObject.activeSelf&&!supply.launcher.gameObject.activeSelf,"Both launchers are hidden before their milestones.");
                        ui.OpenPopup("Tech");supply.Open();Require(ui.Popup==""&&!supply.IsOpen,"Locked screens reject direct opening.");
                        Require(!game.Tech.TryUnlock(0)&&!game.Gacha.TryRoll("equipment",1,out _)&&!game.Gacha.TryTutorialSupply(out _),"Locked features reject purchases and free grants.");
                        Win(game,5);break;
                    case 1:
                        Require(game.StageRewards.LastReceipt.paid&&!ui.TechUnlocked&&!ui.SuppliesUnlocked,"Winning does not reveal controls on the reward screen.");
                        Require(!layout.View(UIScreen.Victory).Get<Button>("Play Again").gameObject.activeSelf,"Stage 5 requires Home to introduce Tech.");
                        layout.View(UIScreen.Victory).Get<Button>("Result Home").onClick.Invoke();break;
                    case 2:
                        Require(ui.TechUnlocked&&ui.TechGuide==TechGuideStep.Intro&&!ui.SuppliesUnlocked,"Only Tech unlocks after returning from Stage 5.");
                        Continue(ui);Require(ui.GarageTutorialTarget==home.Get<Button>("Tech"),"The guide points to Tech.");Target(ui);
                        Require(ui.TechGuide==TechGuideStep.Research&&tech.SelectedIndex==0,"The first tech is selected.");
                        if(game.Wallet.Parts>0)game.Wallet.TrySpend(CurrencyType.Parts,game.Wallet.Parts);
                        hp=game.BaseTankStats.maxHull;readyAt=EditorApplication.timeSinceStartup+.7;break;
                    case 3:
                        Require(ui.GarageTutorialTarget==tech.purchase&&tech.purchase.interactable&&game.Tech.Nodes[0].Cost==0,"The free first research is guided at zero Parts.");
                        ItemProgressionAudit.Capture(game,"Home-Tech-Research");Target(ui);
                        Require(game.Tech.IsUnlocked(0)&&game.Wallet.Parts==0&&game.BaseTankStats.maxHull==hp+game.Tech.Nodes[0].amount,"Research grants the real permanent bonus with no Parts charge.");
                        Require(!game.Tech.TryUnlock(0)&&ui.TechGuide==TechGuideStep.Complete,"Research cannot be duplicated.");
                        Require(new PlayerTech(Resources.Load<TechTreeDefinition>("TechTree"),new PlayerWallet(),()=>10).IsUnlocked(0),"The research saves.");
                        Continue(ui);Require(!ui.HomeTutorialRequired,"The Tech lesson completes.");Win(game,6);break;
                    case 4:
                        Require(!ui.SuppliesUnlocked&&!supply.launcher.gameObject.activeSelf,"Supplies stay hidden until leaving the Stage 6 reward screen.");
                        Require(!layout.View(UIScreen.Victory).Get<Button>("Play Again").gameObject.activeSelf,"Stage 6 requires Home for Supplies.");
                        layout.View(UIScreen.Victory).Get<Button>("Result Home").onClick.Invoke();break;
                    case 5:
                        Require(ui.SuppliesUnlocked&&ui.SupplyGuide==SupplyGuideStep.Intro&&ui.TechUnlocked,"Supplies unlock independently after Stage 6.");
                        Continue(ui);Require(ui.GarageTutorialTarget==supply.launcher,"The guide points to Supplies.");Target(ui);
                        Require(ui.SupplyGuide==SupplyGuideStep.Roll&&supply.single.interactable&&!supply.multi.interactable&&!supply.crewTab.interactable,"Only the free single equipment supply is available during the lesson.");
                        gems=game.Wallet.Gems;pity=JsonUtility.ToJson(game.Gacha.State("equipment"));
                        readyAt=EditorApplication.timeSinceStartup+.4;break;
                    case 6:
                        ItemProgressionAudit.Capture(game,"Home-Supplies-Free-Single");Target(ui);
                        var armor=game.Frontend.inventory.OfType<ArmorDefinition>().Single(item=>item.id=="armor.basic");
                        Require(game.Gacha.TutorialSupplyClaimed&&game.Unlocks.IsUnlocked(armor)&&game.Wallet.Gems==gems,"The free supply grants Basic Armor without spending Gems.");
                        Require(JsonUtility.ToJson(game.Gacha.State("equipment"))==pity&&!game.Gacha.TryTutorialSupply(out _),"The tutorial cannot repeat or affect paid-roll pity.");
                        // Resume from a saved reward without granting another copy or spending currency.
                        typeof(CanvasGameUI).GetField("homeFeatures",Flags).SetValue(ui,null);
                        typeof(CanvasGameUI).GetField("supplyRewardSeen",Flags).SetValue(ui,false);
                        supply.Hide();ui.RefreshHomeGuides();Require(ui.SupplyGuide==SupplyGuideStep.Claim&&supply.caseReveal.IsOpen,"An interrupted claim resumes its saved reward.");
                        supply.caseReveal.Skip();ui.RefreshHomeGuides();readyAt=EditorApplication.timeSinceStartup+.4;break;
                    case 7:
                        Require(ui.GarageTutorialTarget==supply.caseReveal.continueButton,"The player claims the revealed armor.");
                        ItemProgressionAudit.Capture(game,"Home-Supplies-Armor-Claim");Target(ui);
                        Require(ui.SupplyGuide==SupplyGuideStep.Garage&&ui.GarageTutorialTarget==home.Get<Button>("Equipment"),"The guide returns to Garage.");
                        Target(ui);readyAt=EditorApplication.timeSinceStartup+.8;break;
                    case 8:
                        var equipment=layout.View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
                        Require(ui.SupplyGuide==SupplyGuideStep.Equip&&equipment.ActivePart==4&&equipment.Selected is ArmorDefinition selected&&selected.id=="armor.basic","The newly acquired armor is selected.");
                        Require(ui.GarageTutorialTarget==equipment.EquipButton&&equipment.EquipButton.interactable,"The actual Equip action is highlighted.");
                        parts=game.Wallet.Parts;ItemProgressionAudit.Capture(game,"Home-Supplies-Equip-Armor");Target(ui);
                        Require(game.Equipment.Armor!=null&&game.Equipment.Armor.id=="armor.basic"&&ui.SupplyGuide==SupplyGuideStep.Complete,"The real armor is equipped.");
                        Require(game.Wallet.Gems==gems&&game.Wallet.Parts==parts,"Equipping the free armor has no hidden currency charge.");
                        var loaded=new PlayerEquipment(game.StartingLoadout,game.Frontend,game.Unlocks.IsUnlocked,game.Unlocks.IsSlotOpen);loaded.ConfigureTank(game.TankProfile);
                        Require(loaded.Armor==game.Equipment.Armor,"The equipped armor survives reload.");Continue(ui);
                        typeof(CanvasGameUI).GetField("homeFeatures",Flags).SetValue(ui,null);ui.RefreshHomeGuides();
                        Require(!ui.HomeTutorialRequired&&ui.TechUnlocked&&ui.SuppliesUnlocked,"Completed guides do not repeat after reload.");
                        supply.Open();Require(!supply.singleLabel.text.Contains("FREE"),"Normal paid supplies return after the lesson.");
                        int before=game.Wallet.Gems;Require(game.Gacha.TryRoll("equipment",1,out _)&&game.Wallet.Gems==before-game.Gacha.Config.singleCost,"Normal paid rolling still charges its usual price.");
                        supply.Hide();ui.Play();Require(game.Deployed&&!game.Tech.TryUnlock(1)&&!game.Gacha.TryRoll("equipment",1,out _),"Purchases remain blocked in battle.");
                        Debug.Log("HOME_FEATURE_MILESTONES_PASS tech_stage5 supply_stage6 home_only free_first_tech costs free_armor no_pity_change resume actual_equip persistence paid_roll");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {
            EditorApplication.update-=Check;EditorApplication.playModeStateChanged-=Entered;saves?.Dispose();
            EditorSettings.enterPlayModeOptionsEnabled=oldOptions;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);
        }
    }
}
