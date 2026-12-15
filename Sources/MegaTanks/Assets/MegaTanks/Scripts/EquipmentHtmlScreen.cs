using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace MegaTanks
{
    // The approved Thai-edit layout, populated entirely from main's inventory and progression.
    public sealed class EquipmentHtmlScreen : MonoBehaviour
    {
        public CrewHtmlScreen template;
        [SerializeField] Sprite reloadSpeedIcon, accuracyIcon, evasionIcon, repairIcon, regenerationIcon, resupplyIcon, reductionIcon;
        [SerializeField] Sprite partsIcon;
        [SerializeField] Sprite hpStatIcon,armorStatIcon,speedStatIcon,ammoStatIcon,rangeStatIcon,reloadTimeStatIcon;
        public int ActivePart {get;private set;}=1;
        public Object Selected {get;private set;}
        public int VisibleCount=>eligible.Length;
        public Button EquipButton=>Find("Equip").GetComponent<Button>();
        public Button UpgradeButton=>Find("Level Up").GetComponent<Button>();
        public Button StarButton=>Find("Ascend").GetComponent<Button>();
        readonly Dictionary<TankDefinition,Texture2D> hullPortraits=new Dictionary<TankDefinition,Texture2D>();
        BattleGame game; Transform wrapper; Object[] eligible=Array.Empty<Object>(); RawImage tank;
        readonly Image[] statIcons = new Image[6];
        readonly Dictionary<string,Sprite> statArtwork=new Dictionary<string,Sprite>();
        Sprite defaultPrimaryIcon;
        float primaryCaptionWidth, primaryValueWidth;
        static readonly string[] Keys={"atk","hp","accuracy","defense","move_speed","crit_rate"};
        static readonly string[] Names={"ANTI AIR","MAIN GUN","MORTAR","TANK HULL","ARMOR 1","ARMOR 2","ACCESSORY 1","ACCESSORY 2"};
        Transform Find(string path)=>wrapper.Find(path);
        CrewBitmapText TextAt(string path)=>Find(path).GetComponent<CrewBitmapText>();
        void Set(string path,string value)=>TextAt(path).Value=value;
        static RectTransform R(Transform parent,string name,float x,float y,float w,float h)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        void Awake()
        {
            wrapper=transform.Find("Equipment Design 770x436");
            for (int i = 0; i < Keys.Length; i++) statIcons[i] = Find("Stat Icon " + Keys[i]).GetComponent<Image>();
            defaultPrimaryIcon = statIcons[0].sprite;
            statArtwork["atk"]=defaultPrimaryIcon;statArtwork["hp"]=hpStatIcon;statArtwork["defense"]=armorStatIcon;
            statArtwork["move_speed"]=speedStatIcon;statArtwork["ammo"]=ammoStatIcon;statArtwork["range"]=rangeStatIcon;
            statArtwork["reload_time"]=reloadTimeStatIcon;statArtwork["accuracy"]=accuracyIcon;statArtwork["evasion"]=evasionIcon;statArtwork["crit_rate"]=statIcons[5].sprite;
            primaryCaptionWidth = TextAt("Stat Caption 0").rectTransform.rect.width;
            primaryValueWidth = TextAt("Stat atk").rectTransform.rect.width;
            foreach(var b in wrapper.GetComponentsInChildren<Button>(true))b.onClick.RemoveAllListeners();
            Find("Back").GetComponent<Button>().onClick.AddListener(()=>game?.UI.ClosePopup());
            // Keep the original three weapon callouts and hull selector; adapt the remaining callouts to main's slots.
            float[] xs={149,209,94,111,14,14,206,206},ys={94,182,182,374,282,312,282,312},ws={89,94,94,183,94,94,124,124};
            for(int i=0;i<Names.Length;i++)
            {
                int part=i;var node=Find("Part "+i);
                if(node==null){node=Instantiate(Find("Part 0"),wrapper);node.name="Part "+i;}
                var r=(RectTransform)node;r.anchoredPosition=new Vector2(xs[i],-ys[i]);r.sizeDelta=new Vector2(ws[i],25);
                var button=node.GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>SelectPart(part));
                CanvasButtonFeedback.Register(button,true);
                var label=node.Find("Label").GetComponent<CrewBitmapText>();label.Value=Names[i];label.fontSize=i<4?12:9;
                var lr=(RectTransform)label.transform;lr.anchoredPosition=new Vector2(5,-4);lr.sizeDelta=new Vector2(ws[i]-10,17);
            }
            var t=R(wrapper,"Tank Preview",75,80,275,277);t.SetSiblingIndex(2);tank=t.gameObject.AddComponent<RawImage>();tank.raycastTarget=false;
            
            EquipButton.onClick.AddListener(Equip);UpgradeButton.onClick.AddListener(Upgrade);
            if(StarButton==null)Find("Ascend").gameObject.AddComponent<Button>().targetGraphic=Find("Ascend").GetComponent<Image>();
            StarButton.onClick.AddListener(Ascend);
            CanvasButtonFeedback.Register(StarButton);
            var gears=Find("Ascend/Upgrade Gears");if(gears!=null)gears.gameObject.SetActive(false);
            var cells=Find("Roster/Content");for(int i=0;i<cells.childCount;i++)BindCell(cells.GetChild(i),i);
            for(int i=0;i<3;i++){int index=i;Find("Skill "+i).GetComponent<Button>().onClick.AddListener(()=>ShowInfo(index));}
            Find("Skill Tooltip").GetComponent<Button>().onClick.AddListener(()=>Find("Skill Tooltip").gameObject.SetActive(false));
            Find("Gear Balance Icon").gameObject.SetActive(false);
            Find("Gear Balance Amount").gameObject.SetActive(false);
            LoadoutUI.Grid(Find("Roster").GetComponent<ScrollRect>());
        }
        void BindCell(Transform cell,int index){var b=cell.GetComponent<Button>();b.onClick.RemoveAllListeners();b.onClick.AddListener(()=>SelectCandidate(index));CanvasButtonFeedback.Register(b,true);}
        public void Show(BattleGame owner,RenderTexture portrait)
        {
            bool opening = game != owner;
            game = owner;
            tank.texture = portrait;
            if (portrait != null)
            {
                float height = 277, width = height * portrait.width / portrait.height;
                tank.rectTransform.sizeDelta = new Vector2(width, height);
                tank.rectTransform.anchoredPosition = new Vector2(75 + (275 - width) / 2, -80);
            }
            if (opening) SelectPart(1); else Refresh();
        }
        void OnDestroy(){foreach(var texture in hullPortraits.Values)if(texture!=null)Destroy(texture);}
        void OnDisable(){game=null;Selected=null;if(wrapper!=null)Find("Skill Tooltip").gameObject.SetActive(false);}
        EquipmentType Type=>ActivePart==0?EquipmentType.MachineGun:ActivePart==1?EquipmentType.Cannon:ActivePart==2?EquipmentType.Mortar:ActivePart<6?EquipmentType.Armor:EquipmentType.Accessory;
        int Slot=>ActivePart==5||ActivePart==7?1:0;
        bool PartAvailable(int part)=>part!=5||game.Equipment.ArmorSlotCount>1;
        Object Equipped()=>ActivePart==3?(Object)game.TankProfile:game.Equipment.GetEquipped(Type,Slot);
        public void SelectPart(int part)
        {
            if(game==null||part<0||part>=Names.Length||!PartAvailable(part)||(part>=6&&part-6>=game.Equipment.AccessorySlotCount))return;ActivePart=part;
            Selected=Equipped();
            Find("Roster").GetComponent<ScrollRect>().verticalNormalizedPosition=1;
            Find("Skill Tooltip").gameObject.SetActive(false);
            Refresh();
        }
        public void SelectCandidate(int index){if(index<0||index>=eligible.Length)return;Selected=eligible[index];Refresh();}
        string Title(Object value)=>value is TankDefinition h?h.displayName:value is EquipmentDefinition e?e.displayName:"EMPTY";
        Sprite Icon(Object value)=>value is EquipmentDefinition e?e.icon:null;
        public void Equip()
        {if(game==null||game.Deployed||Selected==null)return;bool ok=Selected is TankDefinition h?game.SelectTank(h):game.Equipment.Equip((EquipmentDefinition)Selected,Type,Slot);if(ok){game.UI.RefreshEquipmentArtwork();Refresh();}}
        public void Upgrade(){if(game!=null&&!game.Deployed&&Selected!=null)game.Progression.TryLevelUp(Selected);}
        public void Ascend(){if(game==null||game.Deployed||Selected==null)return;game.Progression.TryStarUp(Selected);Refresh();}
        public void Refresh()
        {
            if(game==null)return;
            eligible = ActivePart == 3
                ? (game.Frontend.tanks ?? Array.Empty<TankDefinition>()).Where(game.Unlocks.IsUnlocked).Cast<Object>().ToArray()
                : (game.Frontend.inventory ?? Array.Empty<EquipmentDefinition>())
                    .Where(item => item != null && item.Type == Type && game.Unlocks.IsUnlocked(item)).Cast<Object>().ToArray();
            if (!eligible.Contains(Selected)) Selected = eligible.FirstOrDefault();
            var cells = Find("Roster/Content");
            while (cells.childCount < eligible.Length)
            {
                var cell = Instantiate(cells.GetChild(0), cells);
                int index = cells.childCount - 1;
                cell.name = "Candidate " + index;
                BindCell(cell, index);
            }
            for(int i=0;i<Names.Length;i++){var b=Find("Part "+i).GetComponent<Button>();b.gameObject.SetActive(i!=5||game.Equipment.ArmorSlotCount>1);if(i>=6)b.gameObject.SetActive(i-6<game.Equipment.AccessorySlotCount);b.image.sprite=i==ActivePart?template.yellowButton:template.grayButton;TextAt("Part "+i+"/Label").color=i==ActivePart?Color.black:Color.white;}
            Set("Gear Balance Amount","PARTS "+game.Wallet.Parts.ToString("N0"));
            LoadoutUI.Wallet(wrapper,TextAt("Crew Name"),game);
            Set("Role Title",Names[ActivePart]);Set("Roster Title",eligible.Length==0?"No unlocked items":ActivePart==3?"Select your tank:":"Select equipment:");
            Set("Crew Name",Title(Selected));TextAt("Crew Name").fontSize=12;
            var state=game.Progression.Get(Selected);bool supported=game.Progression.Supports(Selected);
            Set("Crew Level",supported?"LV."+state.Level:"");Find("Crew Stars").GetComponent<UIStarStrip>().Stars=supported?state.Stars:0;
            if(ActivePart==3)foreach(var hull in eligible.OfType<TankDefinition>())if(!hullPortraits.ContainsKey(hull))hullPortraits[hull]=game.UI.CaptureEquipmentTank(hull);
            game.UI.PreviewEquipmentTank(Selected is TankDefinition preview?preview:game.TankProfile);
            var hullHero=Find("Hull Preview");if(hullHero==null){hullHero=R(wrapper,"Hull Preview",363,63,52,65);hullHero.gameObject.AddComponent<RawImage>().raycastTarget=false;}
            hullHero.GetComponent<RawImage>().texture=Selected is TankDefinition h&&hullPortraits.TryGetValue(h,out var thumbnail)?thumbnail:null;hullHero.gameObject.SetActive(Selected is TankDefinition);
            var hero=Find("Hero Portrait").GetComponent<Image>();hero.sprite=Icon(Selected);hero.preserveAspect=true;hero.material=null;hero.gameObject.SetActive(hero.sprite!=null);
            for(int i=0;i<cells.childCount;i++)
            {
                var cell=cells.GetChild(i);
                cell.gameObject.SetActive(i < eligible.Length);
                if (i >= eligible.Length) continue;
                Object value = eligible[i];
                cell.GetComponent<Image>().sprite=template.emptyPortrait;
                var itemArt=cell.Find("Item Art");if(itemArt==null){itemArt=R(cell,"Item Art",4,4,57,56);var image=itemArt.gameObject.AddComponent<Image>();image.raycastTarget=false;image.preserveAspect=true;}
                itemArt.GetComponent<Image>().sprite=Icon(value);itemArt.gameObject.SetActive(Icon(value)!=null);
                var hullArt=cell.Find("Hull Art");if(hullArt==null){hullArt=R(cell,"Hull Art",10,4,45,56);hullArt.gameObject.AddComponent<RawImage>().raycastTarget=false;}
                hullArt.GetComponent<RawImage>().texture=value is TankDefinition hull&&hullPortraits.TryGetValue(hull,out var texture)?texture:null;hullArt.gameObject.SetActive(value is TankDefinition);
                cell.Find("Selected Outline").SetAsLastSibling();cell.Find("Equipped Tick").SetAsLastSibling();cell.Find("Name").SetAsLastSibling();
                cell.Find("Selected Outline").gameObject.SetActive(value==Selected);cell.Find("Equipped Tick").gameObject.SetActive(value==Equipped());cell.Find("Name").GetComponent<CrewBitmapText>().Value=Title(value);
                itemArt.gameObject.SetActive(false);
                LoadoutUI.Card(cell,TextAt("Crew Name"),Icon(value),Title(value),game.Progression.Get(value),game.Progression.Supports(value),value==Selected,value==Equipped());
                if(value is TankDefinition){LoadoutUI.Rect(cell,"Hull Art",8,5,48,48);hullArt.SetAsLastSibling();}
            }
            bool assigned=Selected!=null&&Selected==Equipped();bool slotOpen = Selected is TankDefinition || game.Equipment.IsSlotOpen(Type);
            EquipButton.interactable=!game.Deployed&&Selected!=null&&slotOpen&&!assigned;Set("Equip/Label",!slotOpen?"SLOT LOCKED":assigned?"Equipped":"Equip");
            int cost=ProgressionRules.LevelCost(state.Level),fragments=ProgressionRules.StarCost(state.Stars);
            UpgradeButton.interactable=!game.Deployed&&game.Progression.CanLevelUp(Selected);Set("Level Up/Label",supported?(cost>0?"LEVEL UP!":"MAX LEVEL"):Selected is TankDefinition?"HULL PROFILE":"--");
            StarButton.interactable=!game.Deployed&&game.Progression.CanStarUp(Selected);Set("Ascend/Label",!supported?"--":fragments>0?(StarButton.interactable?"ASCEND":state.Fragments+"/"+fragments):"MAX STARS");
            StarButton.image.sprite=StarButton.interactable?template.yellowButton:template.grayButton;
            string levelReason=Selected==null?"SELECT ITEM":!supported?"HULL PROFILE":game.Deployed?"IN BATTLE":cost<=0?"MAX LEVEL":game.Wallet.Parts<cost?"NEED PARTS":"";
            string starReason=Selected==null?"SELECT ITEM":!supported?"HULL PROFILE":game.Deployed?"IN BATTLE":fragments<=0?"MAX STARS":state.Fragments<fragments?"NEED SHARDS":"";
            LoadoutUI.ActionCost(UpgradeButton,TextAt("Level Up/Label"),TextAt("Crew Name"),game.UI.CurrencyIcon(CurrencyType.Parts),supported?cost:0,"LEVEL UP",levelReason);
            LoadoutUI.ActionCost(StarButton,TextAt("Ascend/Label"),TextAt("Crew Name"),template.fragmentIcon.sprite,supported?fragments:0,"ASCEND",starReason);
            DrawStats(state);Find("Back").SetAsLastSibling();
        }
        void DrawStats(ProgressionState state)
        {
            string[] labels={"DAMAGE","AMMO","ACCURACY %","RELOAD (s)","RANGE (units)","CRIT %"};float[] values=new float[6];float? nextStat=null;string feedback="Select equipment";
            string[] units={"","","%","s","","%"};
            string[] artwork=Selected is ArmorDefinition||Selected is TankDefinition?new[]{"hp","defense","evasion","move_speed","",""}:new[]{"atk","ammo","accuracy","reload_time","range","crit_rate"};
            for(int i=0;i<statIcons.Length;i++)if(statArtwork.TryGetValue(artwork[i],out var sprite))statIcons[i].sprite=sprite;
            var accessory = Selected as AccessoryDefinition;
            if(accessory!=null)statIcons[3].sprite=partsIcon;
            TextAt("Stat Caption 0").rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, primaryCaptionWidth + (accessory != null ? 94 : 0));
            TextAt("Stat atk").rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, primaryValueWidth + (accessory != null ? 94 : 0));
            if(Selected is WeaponDefinition weapon)
            {
                var s=game.PreviewWeaponStats(weapon);float ammo=weapon is GunDefinition gun?gun.stats.reserveCapacity:((MortarDefinition)weapon).stats.reserveCapacity;float reload=weapon is GunDefinition g?g.stats.reloadTime:((MortarDefinition)weapon).stats.reloadTime;float range=weapon is GunDefinition r?r.stats.range:((MortarDefinition)weapon).stats.range;values=new[]{game.Progression.Damage(weapon)*(1+s.damageBonus/100),ammo,s.accuracy+game.AccuracyBonus,WeaponCombatStats.CalculateReloadTime(reload,s.reloadSpeed+game.ReloadSpeedBonus)*game.TankSkillReloadMultiplier(weapon.Type==EquipmentType.Cannon?CrewRole.Gunner:weapon.Type==EquipmentType.MachineGun?CrewRole.SubGunner:CrewRole.WeaponSpecialist),s is GunStats previewGun?previewGun.range:range,s.criticalChance};
                feedback="NEXT DAMAGE: "+(ProgressionRules.Damage(PlayerProgression.BaseDamage(weapon),state.Level+1,state.Stars)*(1+s.damageBonus/100)).ToString("0.##")+" | LEVEL UP: "+ProgressionRules.LevelCost(state.Level).ToString("N0")+" PARTS";
                nextStat=ProgressionRules.Damage(PlayerProgression.BaseDamage(weapon),state.Level+1,state.Stars)*(1+s.damageBonus/100);
            }
            else if(Selected is ArmorDefinition armor){labels=new[]{"BONUS HP","ARMOR","EVASION %","SPEED BONUS","LEVEL","STARS"};units=new[]{"","","%","","",""};values=new[]{armor.HitPoints(state.Level,state.Stars),armor.armor,armor.evasion,armor.speed,state.Level,state.Stars};feedback="NEXT BONUS HP: "+armor.HitPoints(state.Level+1,state.Stars).ToString("0.##");}
            else if(accessory != null)
            {
                var (bonusLabel, bonusIcon) = accessory.bonusType switch
                {
                    AccessoryBonusType.ReloadSpeed => ("RELOAD SPEED %", reloadSpeedIcon),
                    AccessoryBonusType.Accuracy => ("ACCURACY %", accuracyIcon),
                    AccessoryBonusType.Evasion => ("EVASION %", evasionIcon),
                    AccessoryBonusType.Repair => ("HULL REPAIR %", repairIcon),
                    AccessoryBonusType.CrewRegeneration => ("CREW REGEN %", regenerationIcon),
                    AccessoryBonusType.AmmoResupply => ("AMMO RESUPPLY %", resupplyIcon),
                    AccessoryBonusType.HeavyProjectileReduction => ("HEAVY DAMAGE REDUCTION %", reductionIcon),
                    _ => (accessory.StatLabel.ToUpperInvariant() + " %", defaultPrimaryIcon)
                };
                statIcons[0].sprite = bonusIcon;
                labels=new[]{bonusLabel,"","LEVEL","PARTS","",""};
                values=new[]{accessory.Bonus(state.Level),0,state.Level,ProgressionRules.LevelCost(state.Level),0,0};
                units=new[]{"%","","","","",""};
                nextStat=accessory.Bonus(state.Level+1);
                feedback=accessory.StatLabel+" | NEXT: "+nextStat.Value.ToString("0.##")+"%";
            }
            else if(Selected is TankDefinition hull){labels=new[]{"HULL HP","ARMOR","EVASION %","SPEED (units/s)","ARMOR SLOTS","ACCESSORIES"};units=new[]{"","","%","","",""};var s=hull.stats;values=new[]{s.maxHull,s.armor,s.evasion,s.advanceSpeed,hull.ArmorSlots,hull.AccessorySlots};feedback="Choose a tank to update your loadout.";}
            if(Selected is ArmorDefinition nextArmor)nextStat=nextArmor.HitPoints(state.Level+1,state.Stars);
            for(int i=0;i<6;i++)
            {
                bool visible = Selected != null && labels[i].Length != 0;
                // Accessory level is a plain number and has no combat stat icon.
                statIcons[i].enabled = visible && (accessory!=null?i!=2:artwork[i].Length>0);
                Set("Stat Caption "+i,visible?labels[i]:"");var stat=TextAt("Stat "+Keys[i]);
                TextAt("Stat Caption "+i).color=LoadoutUI.Ink;
                stat.Value=visible?values[i].ToString("0.##")+units[i]:"";stat.color=LoadoutUI.Ink;
                // Only actual item stats affected by a level upgrade get a preview; fixed stats stay visible.
                stat.UpgradeValue=i==0&&nextStat.HasValue&&!Mathf.Approximately(values[i],nextStat.Value)
                    &&ProgressionRules.LevelCost(state.Level)>0?nextStat.Value.ToString("0.##")+units[i]:"";
            }
            LoadoutUI.Label(wrapper,"Stat Context",TextAt("Crew Name"),Selected is WeaponDefinition?"WEAPON WITH LOADOUT BONUSES":Selected is TankDefinition?"BASE HULL STATS":"SELECTED ITEM BONUSES",344,126,196,10,7);
            LoadoutUI.Label(wrapper,"Preview Legend",TextAt("Crew Name"),"CURRENT > NEXT LEVEL",344,253,196,10,7);
            Set("Cost and Feedback",Selected is EquipmentDefinition item && !game.Equipment.IsSlotOpen(item.Type)
                ? game.Unlocks.SlotRequirement(item.Type) : game.Unlocks.IsUnlocked(Selected)?feedback:game.Unlocks.Requirement(Selected));
            for(int i=0;i<3;i++)
            {
                bool hasSkill=RankSkills.Has(Selected);
                bool unlocked=hasSkill && game.Unlocks.IsUnlocked(Selected) && WeaponSkills.Unlocked(state.Stars,i);
                Set("Skill Name "+i,hasSkill ? "Rank "+WeaponSkills.UnlockRank(i)+"\n"+(unlocked?"Unlocked":"Locked") : new[]{"Item\nStats","Level\nUpgrade","Star\nUpgrade"}[i]);
                var icon=Find("Skill "+i+"/Icon").GetComponent<Image>();
                var itemArt=Selected as EquipmentDefinition;
                icon.sprite=itemArt!=null&&itemArt.skillIcons!=null&&i<itemArt.skillIcons.Length&&itemArt.skillIcons[i]!=null
                    ?itemArt.skillIcons[i]:template.skillIcons[i].sprite;
                icon.material=hasSkill&&!unlocked?template.lockedMaterial:null;
                icon.color=hasSkill&&!unlocked?new Color(.65f,.65f,.65f,1):Color.white;
            }
            Find("Cost and Feedback").gameObject.SetActive(false);
        }
        void ShowInfo(int index)
        {
            var box=Find("Skill Tooltip");
            bool has=RankSkills.Has(Selected);
            bool unlocked=has&&game.Unlocks.IsUnlocked(Selected)&&WeaponSkills.Unlocked(game.Progression.Get(Selected).Stars,index);
            string title=Title(Selected)+(has?" - RANK "+WeaponSkills.UnlockRank(index):"");
            string status=has?(unlocked?"UNLOCKED":"LOCKED - ASCEND TO "+WeaponSkills.UnlockRank(index)+" STARS"):"ITEM INFORMATION";
            string description=has?RankSkills.Description(Selected,index):TextAt("Cost and Feedback").Value;
            if (!has && Selected is GunDefinition main && main.stats.fireMode != GunFireMode.Ballistic)
            {
                var stats = (GunStats)game.PreviewWeaponStats(main);
                string behavior = stats.fireMode == GunFireMode.TwinAutocannon || stats.fireMode == GunFireMode.QuadAA
                    ? stats.salvoSize + " alternating shells, " + stats.shotDelay.ToString("0.##") + "s apart; one ammo per shell."
                    : "Chains to " + stats.chainTargets + " additional enemies within " + stats.chainRange.ToString("0.#") + " units per jump, retaining " + (stats.chainDamageMultiplier * 100).ToString("0") + "% damage each jump. Every " + stats.overloadHits + " consecutive hits on the same target adds " + (stats.overloadDamageMultiplier * 100).ToString("0") + "% overload damage.";
                if (stats.fireMode == GunFireMode.Flak88)
                    behavior = "Aircraft first. Proximity airburst deals full damage within " + stats.flakFullDamageRadius.ToString("0.#") + " units and half damage within " + stats.flakHalfDamageRadius.ToString("0.#") + ". Flyers only. Ground direct hits gain " + stats.flakGroundPenetration.ToString("0") + " percentage points of armor penetration. One shell per shot.";
                if (stats.fireMode == GunFireMode.IncendiaryRocket)
                    behavior = $"Ground targets only. The rocket hits on impact and leaves burning ground for {stats.zonePulseCount * stats.zonePulseInterval:0.#} seconds.";
                if (stats.fireMode == GunFireMode.Thunderstorm)
                    behavior = $"Aircraft first. The beacon flies to a point above the target and creates a {stats.zonePulseCount * stats.zonePulseInterval:0.#}-second storm. Lightning strikes up to two nearby aircraft per pulse and briefly disrupts ground weapons below.";
                description = behavior + "\n\n" + description;
            }
            box.Find("Text").GetComponent<Text>().text=title+"\n"+status+"\n"+description;
            SkillInfoPopup.Show(box.gameObject,TextAt("Crew Name"),game.UI.Skin,title,status,description,unlocked);
            box.gameObject.SetActive(true);box.SetAsLastSibling();
        }
    }
}
