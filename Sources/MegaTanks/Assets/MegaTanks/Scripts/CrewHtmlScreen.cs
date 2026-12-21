using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed partial class CrewHtmlScreen : MonoBehaviour
    {
        [Serializable] public sealed class Station { public CrewRole role; public Button button; public Image portrait, outline, plate; public CrewBitmapText label; [NonSerialized] public GameObject lockBadge; }
        [Serializable] public sealed class Candidate { public Button button; public Image portrait, selected, equipped; public CrewBitmapText name; }
        [Serializable] public sealed class Skill { public string role, name, purpose; public Sprite icon; }
        public Station[] stations;
        public Candidate[] candidates;
        public Skill[] skills;
        public Sprite normalPortrait, meleePortrait, emptyPortrait, yellowButton, grayButton, normalPlate, selectedPlate;
        public Material lockedMaterial;
        public Image hero, ascendProgress, fragmentIcon;
        public Image[] skillIcons;
        public Button back, equip, levelUp, ascend;
        public CrewBitmapText roleLabel, nameLabel, levelLabel, equipLabel, levelUpLabel, ascendLabel, feedback;
        public CrewBitmapText[] stats, skillNames;
        public UIStarStrip stars;
        public GameObject tooltip;
        public Text tooltipText;
        public ScrollRect rosterScroll;
        BattleGame game;
        CrewRole activeRole = CrewRole.Gunner;
        CrewDefinition selected;
        CrewDefinition[] eligible = Array.Empty<CrewDefinition>();
        float feedbackUntil;
        public CrewRole ActiveRole => activeRole;
        public CrewDefinition Selected => selected;
        public int VisibleCount => eligible.Length;
        public void Show(BattleGame owner)
        {
            bool opening = game != owner || selected == null;
            game = owner;
            if(opening) SelectStation(CrewRole.Gunner); else Refresh();
        }
        void Awake()
        {
            LoadoutUI.Grid(rosterScroll);
            hero.raycastTarget = true;
            var abilityButton = hero.GetComponent<Button>() ?? hero.gameObject.AddComponent<Button>();
            abilityButton.targetGraphic = hero;
            abilityButton.onClick.AddListener(ShowAbility);
            tooltip.GetComponent<Button>().onClick.AddListener(()=>tooltip.SetActive(false));
            back.onClick.AddListener(()=>game?.UI.ClosePopup());
            foreach(var s in stations) { var role=s.role; s.button.onClick.AddListener(()=>SelectStation(role)); }
            for(int i=0;i<candidates.Length;i++) { int index=i; candidates[i].button.onClick.AddListener(()=>SelectCandidate(index)); }
            for(int i=0;i<skillIcons.Length;i++) { int index=i; skillIcons[i].GetComponentInParent<Button>().onClick.AddListener(()=>ShowSkill(index)); }
            equip.onClick.AddListener(Equip);
            levelUp.onClick.AddListener(()=> { if(game!=null && selected!=null && game.Crew.IsAvailable(selected) && !game.Deployed && game.Progression.TryLevelUp(selected)) { Refresh(); Message("LEVEL UP!"); } });
            ascend.onClick.AddListener(()=> { if(game==null||selected==null||game.Deployed)return; bool owned=game.Crew.IsAvailable(selected); if(owned?game.Progression.TryStarUp(selected):game.Gacha.TryUnlock(selected)){Refresh();Message(owned?"ASCENDED!":"CREW UNLOCKED!");} });
        }
        void OnDisable() { if(tooltip!=null) tooltip.SetActive(false); selected=null; }
        void Update()
        {
            if(feedback != null && feedback.gameObject.activeSelf && Time.unscaledTime>feedbackUntil) feedback.gameObject.SetActive(false);
            if(Input.GetKeyDown(KeyCode.Escape) && tooltip.activeSelf) tooltip.SetActive(false);
        }
        public void SelectStation(CrewRole role)
        {
            if(game==null)return; activeRole=role;
            eligible=(game.Frontend.crew?.members??Array.Empty<CrewDefinition>()).Where(m=>m!=null&&m.role==role).ToArray();
            selected=game.Crew.Get(role)??eligible.FirstOrDefault();
            rosterScroll.verticalNormalizedPosition=1; tooltip.SetActive(false); Refresh();
        }
        public void SelectCandidate(int index)
        {
            if(index<0||index>=eligible.Length)return;
            selected=eligible[index];tooltip.SetActive(false);Refresh();
        }
        public void Equip()
        {
            if(game==null||game.Deployed||selected==null||!game.IsWeaponSlotOpen(activeRole))return;
            if(game.Crew.Equip(selected,(int)activeRole)) { Refresh(); Message("CREW EQUIPPED"); }
        }
        Sprite Portrait(CrewDefinition member)=>member==null?emptyPortrait:member.portrait!=null?member.portrait:member.role==CrewRole.Commando?meleePortrait:normalPortrait;
        static int UnlockIndex(CrewRole role)=>role==CrewRole.SubGunner?0:role==CrewRole.Gunner?1:role==CrewRole.WeaponSpecialist?2:role==CrewRole.Driver?3:4;
        void StationLock(Station station,int required,bool locked)
        {
            station.portrait.material=locked?lockedMaterial:null;
            if(locked&&station.lockBadge==null)
            {
                var badge=new GameObject("Tank Level Lock",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));badge.transform.SetParent(station.portrait.transform,false);station.lockBadge=badge;
                var rect=(RectTransform)badge.transform;rect.anchorMin=new Vector2(0,1);rect.anchorMax=new Vector2(1,1);rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-3);rect.sizeDelta=new Vector2(-6,20);
                var image=badge.GetComponent<Image>();image.color=new Color(.11f,.11f,.15f,.95f);image.raycastTarget=false;
                var textObject=new GameObject("Unlock Level",typeof(RectTransform),typeof(CanvasRenderer),typeof(CrewBitmapText));textObject.transform.SetParent(rect,false);
                var textRect=(RectTransform)textObject.transform;textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=textRect.offsetMax=Vector2.zero;
                var text=textObject.GetComponent<CrewBitmapText>();text.atlas=nameLabel.atlas;text.metrics=nameLabel.metrics;text.fontSize=10;text.centered=true;text.color=new Color(1,.86f,.24f);text.raycastTarget=false;text.Value="LV."+required;
            }
            if(station.lockBadge!=null)station.lockBadge.SetActive(locked);
        }
        int RequiredLevel(CrewRole role)=>role==CrewRole.Gunner?game.TankProfile.mainGunUnlockLevel:role==CrewRole.SubGunner?game.TankProfile.subGunUnlockLevel:role==CrewRole.WeaponSpecialist?game.TankProfile.specialWeaponUnlockLevel:1;
        public void Refresh()
        {
            if(game==null)return;
            var wrapper=nameLabel.transform.parent;
            LoadoutUI.Wallet(wrapper,nameLabel,game);
            
            foreach(var s in stations)
            {
                if(s.role==CrewRole.Gunner)s.label.Value="MAIN GUN";
                else if(s.role==CrewRole.SubGunner)s.label.Value="ANTI AIR";
                s.portrait.sprite=Portrait(game.Crew.Get(s.role));
                int required=RequiredLevel(s.role);StationLock(s,required,!game.IsWeaponSlotOpen(s.role));
                s.outline.gameObject.SetActive(s.role==activeRole);
                s.plate.sprite=s.role==activeRole?selectedPlate:normalPlate;
                s.label.color=s.role==activeRole?new Color(.06f,.07f,.09f):Color.white;
            }
            for(int i=0;i<candidates.Length;i++)
            {
                var c=candidates[i];var member=i<eligible.Length?eligible[i]:null;
                c.button.gameObject.SetActive(member!=null);
                c.portrait.sprite=Portrait(member);c.button.interactable=member!=null;
                c.portrait.material=member!=null&&!game.Crew.IsAvailable(member)?lockedMaterial:null;
                c.selected.gameObject.SetActive(member!=null&&member==selected);
                c.equipped.gameObject.SetActive(member!=null&&game.Crew.Get(activeRole)==member);
                c.name.Value=member!=null?member.displayName:"";
                if(member!=null)
                {
                    LoadoutUI.Card(c.button.transform,nameLabel,Portrait(member),member.displayName,game.Progression.Get(member),true,member==selected,game.Crew.Get(activeRole)==member,c.portrait.material,c.portrait);
                    c.selected.gameObject.SetActive(false);
                    LoadoutUI.Rect(c.button.transform,c.equipped.name,47,39,15,15);c.equipped.transform.SetAsLastSibling();
                }
            }
            roleLabel.Value=selected!=null&&!selected.UsesLegacySkills?selected.rarity.ToString().ToUpperInvariant()+" "+RoleTitle(activeRole):RoleTitle(activeRole);
            bool has=selected!=null;hero.gameObject.SetActive(has);hero.sprite=Portrait(selected);
            bool owned=has&&game.Crew.IsAvailable(selected);hero.material=owned?null:lockedMaterial;
            nameLabel.Value=has?selected.displayName:"EMPTY";
            var p=game.Progression.Get(selected);stars.Stars=has?p.Stars:0;levelLabel.Value=has?"LV."+p.Level:"";
            if(has)
            {
                var s=selected.stats;
                CrewStat[] sources={s.damageBonus,s.hp,s.accuracy,s.armor,s.speed,s.criticalChance};
                string[] suffix={"%","","%","","","%"};
                string[] captions={"DAMAGE BONUS %","BONUS HP","ACCURACY %","ARMOR","SPEED BONUS","CRIT %"};
                for(int i=0;i<stats.Length;i++)
                {
                    float current=sources[i].AtLevel(p.Level,p.Stars),next=sources[i].AtLevel(p.Level+1,p.Stars);
                    stats[i].Value=current.ToString("0.##")+suffix[i];stats[i].color=LoadoutUI.Ink;stats[i].fontSize=12;stats[i].upgradeOnNewLine=true;
                    stats[i].UpgradeValue=owned&&ProgressionRules.LevelCost(p.Level)>0&&!Mathf.Approximately(current,next)?next.ToString("0.##")+suffix[i]:"";
                    var r=stats[i].rectTransform;
                    r.sizeDelta=new Vector2(i%2==0?74:60,30);
                    LoadoutUI.Label(r.parent,"Crew Stat Caption "+i,nameLabel,captions[i],r.anchoredPosition.x,-r.anchoredPosition.y-9,r.rect.width,9,6);
                }
            }
            else foreach(var s in stats){s.Value="--";s.UpgradeValue="";}
            LoadoutUI.Label(wrapper,"Stat Context",nameLabel,"SELECTED CREW BONUSES",344,126,196,10,7);
            LoadoutUI.Label(wrapper,"Preview Legend",nameLabel,"CURRENT > NEXT LEVEL",344,253,196,10,7);
            var roleSkills=skills.Where(s=>s.role==RoleKey(activeRole)).ToArray();
            for(int i=0;i<skillIcons.Length;i++)
            {
                bool exists=i<roleSkills.Length;skillIcons[i].gameObject.SetActive(exists);
                if(exists)
                {
                    bool unlocked=owned&&WeaponSkills.Unlocked(p.Stars,i);
                    skillIcons[i].sprite=selected!=null&&selected.skillIcons!=null&&i<selected.skillIcons.Length&&selected.skillIcons[i]!=null
                        ?selected.skillIcons[i]:roleSkills[i].icon;
                    skillIcons[i].material=unlocked?null:lockedMaterial;
                    skillIcons[i].color=unlocked?Color.white:new Color(.65f,.65f,.65f,1);
                    skillNames[i].Value="Rank "+WeaponSkills.UnlockRank(i)+"\n"+(unlocked?"Unlocked":"Locked");
                }
            }
            bool assigned=has&&game.Crew.Get(activeRole)==selected;
            bool slotOpen=game.IsWeaponSlotOpen(activeRole);
            equip.interactable=game.Crew.CanEquip(selected,(int)activeRole)&&slotOpen&&!game.Deployed&&!assigned;
            equipLabel.Value=assigned?"Equipped":"Equip";
            int cost=ProgressionRules.LevelCost(p.Level), fragments=ProgressionRules.StarCost(p.Stars);
            if(!owned)equipLabel.Value="LOCKED";
            else if(!slotOpen||!game.Crew.CanEquip(selected,(int)activeRole))equipLabel.Value="SLOT LOCKED";
            levelUp.interactable=owned&&!game.Deployed&&game.Progression.CanLevelUp(selected);
            levelUpLabel.Value=cost>0?"LEVEL UP!":"MAX LEVEL";
            levelUp.GetComponent<Image>().color=levelUp.interactable?Color.white:new Color(.7f,.7f,.7f);
            if(!owned)fragments=game.Gacha.Config.unlockFragments;
            bool ready=owned?game.Progression.CanStarUp(selected):game.Gacha.CanUnlock(selected);
            ascend.interactable=ready&&!game.Deployed;ascend.image.sprite=ready?yellowButton:grayButton;
            ascendLabel.Value=!has?"--":fragments<=0?"MAX":ready?(owned?"ASCEND":"UNLOCK"):p.Fragments+"/"+fragments;
            ascendLabel.color=ready?Color.black:Color.white;
            fragmentIcon.gameObject.SetActive(has&&!ready&&fragments>0);
            ascendProgress.gameObject.SetActive(has&&!ready&&fragments>0);
            ascendProgress.fillAmount=fragments>0?Mathf.Clamp01((float)p.Fragments/fragments):0;
            string levelReason=!has?"SELECT CREW":!owned?"RECRUIT FIRST":game.Deployed?"IN BATTLE":cost<=0?"MAX LEVEL":game.Wallet.PetFood<cost?"NEED FOOD":"";
            string starReason=!has?"SELECT CREW":game.Deployed?"IN BATTLE":fragments<=0?"MAX STARS":p.Fragments<fragments?"NEED SHARDS":"";
            LoadoutUI.ActionCost(levelUp,levelUpLabel,nameLabel,game.UI.CurrencyIcon(CurrencyType.PetFood),has&&owned?cost:0,"LEVEL UP",levelReason);
            LoadoutUI.ActionCost(ascend,ascendLabel,nameLabel,fragmentIcon.sprite,has?fragments:0,owned?"ASCEND":"UNLOCK",starReason);
            fragmentIcon.gameObject.SetActive(false);ascendProgress.gameObject.SetActive(false);
            // Costs are live values; the reference's placeholder 9999 stats are never used.
            feedback.Value=has?owned?"TAP PORTRAIT FOR ACTIVE ABILITY":game.Unlocks.Requirement(selected)+" • RESCUE FIRST":"Select a crew member";
            if(has&&!owned)feedback.Value=(selected.UsesLegacySkills?"RESCUE OR UNLOCK: ":"RECRUIT OR UNLOCK: ")+p.Fragments+"/"+game.Gacha.Config.unlockFragments+" FRAGMENTS";
            feedback.gameObject.SetActive(true);feedbackUntil=float.PositiveInfinity;
            PresentActiveSkillLayout(wrapper, eligible);
        }
        void Message(string value){feedback.Value=value;feedback.gameObject.SetActive(true);feedbackUntil=Time.unscaledTime+2;}
        void ShowAbility()
        {
            if (selected == null) return;
            string status = selected.abilityCooldown.ToString("0.#") + " SEC COOLDOWN";
            SkillInfoPopup.Show(tooltip,nameLabel,game.UI.Skin,selected.abilityName,status,selected.abilityDescription,true);
            tooltip.SetActive(true);
        }
        void ShowSkill(int index)
        {
            if(selected==null||index<0||index>2)return;
            int threshold=WeaponSkills.UnlockRank(index);bool unlocked=game.Crew.IsAvailable(selected)&&WeaponSkills.Unlocked(game.Progression.Get(selected).Stars,index);
            string title=selected.displayName+" - RANK "+threshold;
            string status=unlocked?"UNLOCKED":"LOCKED - ASCEND TO "+threshold+" STARS";
            string description=RankSkills.Description(selected,index);
            tooltipText.text=title+"\n"+status+"\n"+description;
            SkillInfoPopup.Show(tooltip,nameLabel,game.UI.Skin,title,status,description,unlocked);
            tooltip.SetActive(true);
        }
        public static string RoleKey(CrewRole role)=>role==CrewRole.Gunner?"cannon":role==CrewRole.SubGunner?"mg":role==CrewRole.WeaponSpecialist?"mortar":role==CrewRole.Driver?"driver":"melee";
        public static string RoleTitle(CrewRole role)=>role==CrewRole.Gunner?"Main Gun":role==CrewRole.SubGunner?"Anti Air":role==CrewRole.WeaponSpecialist?"Tank Mortar":role==CrewRole.Driver?"Tank Driver":"Melee Fighter";
    }
}
