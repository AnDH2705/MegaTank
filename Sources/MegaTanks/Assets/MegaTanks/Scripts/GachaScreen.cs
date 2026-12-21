using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed class GachaScreen : MonoBehaviour
    {
        public GameObject panel;
        public GachaCaseReveal caseReveal;
        public Button launcher, close, equipmentTab, crewTab, single, multi;
        public Button unlockEquipment;
        public Text unlockEquipmentLabel;
        public Text title, balance, pity, wishlistStatus, rates, message, singleLabel, multiLabel;
        [SerializeField] bool showLegendaryWishlist;
        public Button[] wishButtons;
        public Text[] wishLabels, rewardLabels;
        public Image[] rewardIcons;
        public Image[] unitFrames, shardFrames, shardBackings;
        public Button dropRates {get;internal set;}
        public GameObject ratesPanel {get;internal set;}
        BattleGame game;
        EquipmentDefinition equipmentToUnlock;
        string gachaId = "equipment";
        public bool IsOpen => panel.activeSelf;
        public void Bind(BattleGame owner, Transform home)
        {
            game = owner;
            launcher.transform.SetParent(home, false);
            launcher.onClick.AddListener(Open);
            close.onClick.AddListener(Hide);
            equipmentTab.onClick.AddListener(() => Select("equipment"));
            crewTab.onClick.AddListener(() => Select("crew"));
            single.onClick.AddListener(() => Roll(1)); multi.onClick.AddListener(() => Roll(10));
            unlockEquipment.onClick.AddListener(UnlockEquipment);
            for (int i = 0; i < wishButtons.Length; i++) { int index = i; wishButtons[i].onClick.AddListener(() => CycleWish(index)); }
            wishlistStatus.gameObject.SetActive(showLegendaryWishlist);
            if (!showLegendaryWishlist)
            {
                var position = pity.rectTransform.anchoredPosition;
                pity.rectTransform.anchoredPosition = new Vector2(0, position.y);
            }
            game.Gacha.Changed += Refresh;
            game.Wallet.Changed += Refresh;
            SupplyUI.Apply(this,home.GetComponentInParent<CanvasGameUI>());
            Hide();
        }
        void OnDestroy() { if (game == null) return; game.Gacha.Changed -= Refresh; game.Wallet.Changed -= Refresh; }
        void Update() { if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) { if(ratesPanel.activeSelf)ratesPanel.SetActive(false);else Hide(); } }
        public void Open() { if (game.Deployed || !game.UI.SuppliesUnlocked) return; game.UI.ClosePopup(); transform.SetAsLastSibling(); panel.SetActive(true); if(game.UI.SupplyTutorialRequired)gachaId="equipment";ClearResults(); Refresh(); }
        public void Hide() { if(caseReveal!=null)caseReveal.Close(); if(ratesPanel!=null)ratesPanel.SetActive(false);panel.SetActive(false); }
        public void Select(string id) { if(gachaId==id||(game.UI.SupplyTutorialRequired&&id!="equipment"))return;gachaId = id; ClearResults(); Refresh(); }
        void ClearResults() { foreach (var label in rewardLabels) label.text = ""; foreach (var icon in rewardIcons) icon.gameObject.SetActive(false); message.text = "Select a supply pool, then roll for units or their fragments."; }
        void Refresh()
        {
            if (game == null) return;
            var service = game.Gacha; var state = service.State(gachaId); var banner = service.Banner(gachaId); var config = service.Config;
            title.text = gachaId == "crew" ? "CREW RECRUITMENT" : "EQUIPMENT SUPPLY";
            balance.text = "GEMS  " + game.Wallet.Gems.ToString("N0");
            bool legendary = banner.units.Any(u => u.rarity == UnitRarity.Legendary);
            pity.text = "Guaranteed unit in " + (config.unitPity - state.rollsSinceUnit) + " rolls\n" +
                (legendary ? "Guaranteed Legendary in " + (config.legendaryPity - state.rollsSinceLegendary) + " rolls" : "Legendary rewards unavailable. Pity progress is retained.");
            if (showLegendaryWishlist)
            {
                var missing = service.MissingClasses(gachaId);
                wishlistStatus.text = "WISHLIST STEERING  " + config.wishlistChances[state.wishlistLevel] + "%\n" +
                    (missing.Length == 0 ? "Active when a Legendary unit drops" : "Inactive - missing: " + string.Join(", ", missing.Select(ClassLabel)));
            }
            for (int i = 0; i < wishButtons.Length; i++)
            {
                bool exists = showLegendaryWishlist && i < banner.classes.Length;
                wishButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;
                string classId = banner.classes[i]; var wish = state.wishlist.FirstOrDefault(w => w.classId == classId);
                wishLabels[i].text = ClassLabel(classId) + "\n" + (wish == null ? "No selection" : Name(service.Definition(wish.unitId)));
                wishButtons[i].interactable = !game.Deployed && banner.units.Any(u => u.classId == classId && u.rarity == UnitRarity.Legendary);
                if (!wishButtons[i].interactable) wishLabels[i].text = ClassLabel(classId) + "\nNo Legendary available";
                wishLabels[i].color = wishButtons[i].interactable ? new Color(.07f,.09f,.13f) : new Color(.85f,.87f,.9f);
            }
            var eligible = config.baseTable.Where(o => banner.units.Any(u => u.rarity == o.rarity)).ToArray();
            float total = eligible.Sum(o => o.weight);
            rates.text = "BASE ODDS (before guarantees)\n\n" + string.Join("\n", eligible.Select(o => o.rarity + (o.unit ? " unit: " : " fragment: ") + (o.weight * 100f / total).ToString("0.##") + "%")) +
                "\n\nEmpty rarity pools reroll.\nDuplicate units: " + config.duplicateFragments + " matching fragments.\nFragment result: " + config.fragmentAmount + ". Unlock cost: " + config.unlockFragments + " matching fragments.";
            singleLabel.text = "ROLL x1\n" + config.singleCost.ToString("N0") + " GEMS";
            multiLabel.text = "ROLL x10\n" + config.multiCost.ToString("N0") + " GEMS";
            single.interactable = !game.Deployed && game.Wallet.Gems >= config.singleCost;
            multi.interactable = !game.Deployed && game.Wallet.Gems >= config.multiCost;
            equipmentToUnlock = gachaId == "equipment" && !game.Deployed
                ? game.Frontend.inventory.FirstOrDefault(service.CanUnlock)
                : null;
            unlockEquipment.gameObject.SetActive(equipmentToUnlock != null);
            if (equipmentToUnlock != null)
                unlockEquipmentLabel.text = "UNLOCK " + equipmentToUnlock.displayName.ToUpperInvariant()
                    + "\n" + config.unlockFragments + " MATCHING FRAGMENTS";
            equipmentTab.interactable = gachaId != "equipment"; crewTab.interactable = gachaId != "crew";
            if(game.UI.SupplyTutorialRequired)
            {
                singleLabel.text="FREE SUPPLY x1\nGUARANTEED BASIC ARMOR";
                single.interactable=!game.Deployed&&!service.TutorialSupplyClaimed;
                multi.interactable=crewTab.interactable=false;
                unlockEquipment.gameObject.SetActive(false);
            }
            equipmentTab.GetComponentInChildren<Text>().color = equipmentTab.interactable ? Color.black : Color.white;
            crewTab.GetComponentInChildren<Text>().color = crewTab.interactable ? Color.black : Color.white;
            SupplyUI.Tabs(this,gachaId=="crew");
            if(game.UI.SupplyTutorialRequired)crewTab.interactable=false;
        }
        void UnlockEquipment()
        {
            var item = equipmentToUnlock;
            if (item != null && (caseReveal == null || !caseReveal.IsOpen) && game.Gacha.TryUnlock(item))
                message.text = item.displayName + " unlocked. Find it in the Garage.";
        }
        static string ClassLabel(string id) => id == "Cannon" ? "Main Gun" : id == "MachineGun" ? "Anti Air" : id == "SubGunner" ? "Sub gunner" : id == "WeaponSpecialist" ? "Weapon specialist" : id;
        static string Name(UnityEngine.Object unit) => unit is CrewDefinition c ? c.displayName : ((EquipmentDefinition)unit).displayName;
        void CycleWish(int index)
        {
            var service = game.Gacha; var banner = service.Banner(gachaId); string classId = banner.classes[index];
            var choices = banner.units.Where(u => u.rarity == UnitRarity.Legendary && u.classId == classId).ToArray();
            if (choices.Length == 0) return;
            var current = service.State(gachaId).wishlist.FirstOrDefault(w => w.classId == classId);
            int at = Array.FindIndex(choices, u => u.id == current?.unitId);
            service.SetWishlist(gachaId, classId, at == choices.Length - 1 ? null : choices[at + 1].id);
        }
        public void Roll(int count)
        {
            if (caseReveal!=null && caseReveal.IsOpen) return;
            GachaResult[] results;
            if(game.UI.SupplyTutorialRequired)
            {
                if(gachaId!="equipment"||count!=1||!game.Gacha.TryTutorialSupply(out results))return;
            }
            else if (!game.Gacha.TryRoll(gachaId, count, out results)) { message.text = "Not enough gems, or rolling is unavailable during battle."; return; }
            ShowResults(results);
        }
        public void ShowTutorialArmorReward()
        {
            if(game.Gacha.TutorialSupplyClaimed)ShowResults(new[]{game.Gacha.TutorialArmorResult()});
        }
        void ShowResults(GachaResult[] results)
        {
            ClearResults();
            for (int i = 0; i < results.Length; i++)
            {
                var result = results[i]; var unit = game.Gacha.Definition(result.unitId);
                // A duplicate still came from a unit roll, even though it pays out fragments.
                unitFrames[i].enabled = result.unit;
                shardFrames[i].enabled = !result.unit;
                shardBackings[i].enabled = !result.unit;
                rewardLabels[i].text = result.rarity.ToString().ToUpperInvariant() + "\n" + Name(unit) + "\n" +
                    (result.unit && !result.duplicate ? "UNLOCKED" : "+" + result.fragments + (result.fragments == 1 ? " fragment" : " fragments") + (result.duplicate ? "\nDuplicate" : ""));
                rewardIcons[i].sprite = unit is CrewDefinition c ? c.portrait : ((EquipmentDefinition)unit).icon;
                rewardIcons[i].gameObject.SetActive(rewardIcons[i].sprite != null);
            }
            message.text = "Rewards saved. Spend " + game.Gacha.Config.unlockFragments + " matching fragments to unlock "
                + (gachaId == "crew" ? "crew from the Crew screen." : "equipment here in Supplies.");
            if(game.UI.SupplyTutorialRequired)message.text="Basic Armor acquired! Equip it in the Garage to protect your tank.";
            if(caseReveal!=null)caseReveal.Begin(results.Length);
            Refresh();
        }
    }
}
