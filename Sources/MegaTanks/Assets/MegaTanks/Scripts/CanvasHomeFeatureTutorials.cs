using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public enum TechGuideStep { Intro, Open, Research, Complete, Done }
    public enum SupplyGuideStep { Intro, Open, Roll, Claim, Garage, Equip, Complete, Done }

    public sealed partial class CanvasGameUI
    {
        public const string HomeFeatureSaveKey="MegaTanks.HomeFeatureTutorials";
        [Serializable] sealed class HomeFeatureSave
        {
            public bool techUnlocked,suppliesUnlocked;
            public TechGuideStep tech;
            public SupplyGuideStep supply;
        }
        HomeFeatureSave homeFeatures;
        bool supplyRewardSeen;
        HomeFeatureSave HomeFeatures
        {
            get
            {
                if(homeFeatures!=null)return homeFeatures;
                try{homeFeatures=JsonUtility.FromJson<HomeFeatureSave>(PlayerPrefs.GetString(HomeFeatureSaveKey,"{}"));}
                catch(ArgumentException){}
                return homeFeatures??(homeFeatures=new HomeFeatureSave());
            }
        }
        public bool TechUnlocked=>HomeFeatures.techUnlocked&&game.StageRewards.HasCleared(5);
        public bool SuppliesUnlocked=>HomeFeatures.suppliesUnlocked&&game.StageRewards.HasCleared(6);
        public TechGuideStep TechGuide=>HomeFeatures.tech;
        public SupplyGuideStep SupplyGuide=>HomeFeatures.supply;
        public bool TechTutorialRequired=>TechUnlocked&&TechGuide!=TechGuideStep.Done;
        public bool SupplyTutorialRequired=>SuppliesUnlocked&&SupplyGuide!=SupplyGuideStep.Done;
        public bool HomeTutorialRequired=>GarageTutorialRequired||TechTutorialRequired||SupplyTutorialRequired;
        bool RequiresHomeTutorialAfterVictory=>HomeTutorialRequired
            ||(game.Stage.Definition.stageNumber==5&&!TechUnlocked)
            ||(game.Stage.Definition.stageNumber==6&&!SuppliesUnlocked);
        void SaveHomeFeatures()
        {PlayerPrefs.SetString(HomeFeatureSaveKey,JsonUtility.ToJson(HomeFeatures));PlayerPrefs.Save();}
        void TechStep(TechGuideStep step){HomeFeatures.tech=step;SaveHomeFeatures();}
        void SupplyStep(SupplyGuideStep step){HomeFeatures.supply=step;SaveHomeFeatures();}
        public void RefreshHomeGuides()
        {
            RefreshGarageTutorial();
            RefreshHomeFeatureTutorials();
        }
        void RefreshHomeFeatureTutorials()
        {
            // Milestones reveal their controls only on the home screen, after the reward screen.
            if(!game.Deployed&&!game.UpgradeRevealOpen)
            {
                bool changed=false;
                if(game.StageRewards.HasCleared(5)&&!HomeFeatures.techUnlocked){HomeFeatures.techUnlocked=true;changed=true;}
                if(game.StageRewards.HasCleared(6)&&!HomeFeatures.suppliesUnlocked){HomeFeatures.suppliesUnlocked=true;changed=true;}
                if(changed)SaveHomeFeatures();
            }
            Active(View(UIScreen.Home),"Tech",TechUnlocked);
            if(gachaScreen!=null)gachaScreen.launcher.gameObject.SetActive(SuppliesUnlocked);
            if(game.Deployed||game.UpgradeRevealOpen||GarageTutorialRequired)return;
            if(TechTutorialRequired)RefreshTechGuide();
            else if(SupplyTutorialRequired)RefreshSupplyGuide();
        }
        void RefreshTechGuide()
        {
            var screen=View(UIScreen.Tech).GetComponent<TechTreeScreen>();
            switch(TechGuide)
            {
                case TechGuideStep.Intro:
                    if(popup!="")ClosePopup();
                    PresentHomeGuide("TECH UNLOCKED","We can research permanent improvements now! Open Tech and let's research our first upgrade.",null,
                        ()=>{TechStep(TechGuideStep.Open);RefreshHomeGuides();});
                    break;
                case TechGuideStep.Open:
                    if(popup=="Tech"){TechStep(TechGuideStep.Research);RefreshHomeGuides();return;}
                    if(popup!="")ClosePopup();
                    PresentHomeGuide("OPEN TECH","Tap Tech to view the research tree. Research bonuses stay with your account.",View(UIScreen.Home).Get<Button>("Tech"),()=>{});
                    break;
                case TechGuideStep.Research:
                    if(game.Tech.IsUnlocked(0)){TechStep(TechGuideStep.Complete);RefreshHomeGuides();return;}
                    if(popup!="Tech")OpenPopup("Tech");
                    screen.Select(0);screen.RevealSelected();
                    var first=game.Tech.Nodes[0];
                    PresentHomeGuide("YOUR FIRST RESEARCH",$"Research {first.Reward} for {first.Cost:N0} Parts. Research bonuses apply permanently to your account.",screen.purchase,()=>{});
                    break;
                case TechGuideStep.Complete:
                    PresentHomeGuide("RESEARCH COMPLETE","That improvement is permanent! Come back to Tech to research more as your account grows.",null,
                        ()=>{TechStep(TechGuideStep.Done);ClosePopup();RefreshHomeGuides();});
                    break;
            }
        }
        void RefreshSupplyGuide()
        {
            switch(SupplyGuide)
            {
                case SupplyGuideStep.Intro:
                    if(popup!="")ClosePopup();
                    PresentHomeGuide("SUPPLIES UNLOCKED","Supplies can give us new equipment! Let's open one free equipment supply and fit the armor inside.",null,
                        ()=>{SupplyStep(SupplyGuideStep.Open);RefreshHomeGuides();});
                    break;
                case SupplyGuideStep.Open:
                    if(gachaScreen.IsOpen){SupplyStep(SupplyGuideStep.Roll);RefreshHomeGuides();return;}
                    PresentHomeGuide("OPEN SUPPLIES","Tap Supplies to open your free equipment supply.",gachaScreen.launcher,()=>{});
                    break;
                case SupplyGuideStep.Roll:
                    if(game.Gacha.TutorialSupplyClaimed){SupplyStep(SupplyGuideStep.Claim);RefreshHomeGuides();return;}
                    if(!gachaScreen.IsOpen)gachaScreen.Open();
                    PresentHomeGuide("ONE FREE SUPPLY","Open a single equipment supply. This first one is free and guarantees Basic Armor.",gachaScreen.single,()=>{});
                    break;
                case SupplyGuideStep.Claim:
                    if(!gachaScreen.IsOpen){gachaScreen.Open();gachaScreen.ShowTutorialArmorReward();supplyRewardSeen=true;}
                    var reveal=gachaScreen.caseReveal;
                    if(reveal==null){SupplyStep(SupplyGuideStep.Garage);RefreshHomeGuides();return;}
                    if(reveal.IsOpen)
                    {
                        supplyRewardSeen=true;
                        if(reveal.Playing){if(garageGuide!=null)garageGuide.gameObject.SetActive(false);return;}
                        PresentHomeGuide("BASIC ARMOR ACQUIRED","Your new armor increases the tank's protection. Continue, then we'll equip it in the Garage.",reveal.continueButton,()=>{});
                    }
                    else if(supplyRewardSeen)
                    {
                        SupplyStep(SupplyGuideStep.Garage);gachaScreen.Hide();supplyRewardSeen=false;RefreshHomeGuides();
                    }
                    else {gachaScreen.ShowTutorialArmorReward();supplyRewardSeen=true;}
                    break;
                case SupplyGuideStep.Garage:
                    if(popup=="Equipment"){SupplyStep(SupplyGuideStep.Equip);RefreshHomeGuides();return;}
                    PresentHomeGuide("EQUIP YOUR NEW ARMOR","Open the Garage to equip the Basic Armor you just acquired.",View(UIScreen.Home).Get<Button>("Equipment"),()=>{});
                    break;
                case SupplyGuideStep.Equip:
                    if(popup!="Equipment")OpenEquipment();
                    var armor=game.Frontend.inventory.OfType<ArmorDefinition>().Single(item=>item.id=="armor.basic");
                    if(game.Equipment.GetEquipped(EquipmentType.Armor,0)==armor)
                    {SupplyStep(SupplyGuideStep.Complete);RefreshHomeGuides();return;}
                    var equipment=View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();equipment.SelectPart(4);
                    var choices=game.Frontend.inventory.Where(item=>item!=null&&item.Type==EquipmentType.Armor&&game.Unlocks.IsUnlocked(item)).ToArray();
                    equipment.SelectCandidate(Array.IndexOf(choices,armor));
                    PresentHomeGuide("EQUIP BASIC ARMOR","Tap Equip to fit your new armor to the tank. Its protection will be available in future battles.",equipment.EquipButton,()=>{});
                    break;
                case SupplyGuideStep.Complete:
                    PresentHomeGuide("ARMOR EQUIPPED","Your tank is better protected! Return to Supplies to find more equipment and fit it in the Garage.",null,
                        ()=>{SupplyStep(SupplyGuideStep.Done);ClosePopup();RefreshHomeGuides();});
                    break;
            }
        }
    }
}
