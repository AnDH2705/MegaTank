using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed partial class CrewHtmlScreen
    {
        bool activeLayoutBuilt;
        Image activeAbilityArt;
        CrewBitmapText activeAbilityTitle, activeAbilityCooldown;
        RectTransform activeDescription;
        readonly List<CrewBitmapText> descriptionWords = new List<CrewBitmapText>();
        static readonly Color SkillGold = new Color(1,.83f,.27f);

        void PlaceDetail(Transform node,float x,float y,float width,float height)
        {
            LoadoutUI.Rect(node.parent,node.name,x,y,width,height);
        }

        CrewBitmapText DetailLabel(Transform parent,string name,string text,float x,float y,float width,float height,float size,bool center=false)
        {
            var label=LoadoutUI.Label(parent,name,nameLabel,text,x,y,width,height,size);
            label.centered=center;label.centerInkBounds=true;return label;
        }

        RectTransform DetailPanel(Transform parent,string name,float x,float y,float width,float height,Color color)
        {
            var r=LoadoutUI.Rect(parent,name,x,y,width,height);
            var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;
            var outline=r.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.48f,.52f,.62f,.7f);outline.effectDistance=new Vector2(.7f,-.7f);
            return r;
        }

        void BuildActiveSkillLayout(Transform wrapper)
        {
            activeLayoutBuilt=true;
            // Retain the original controls, callbacks and tank station hit areas.
            PlaceDetail(wrapper.Find("Detail Panel"),257,0,334,436);
            PlaceDetail(roleLabel.transform,307,4,239,23);roleLabel.fontSize=20;roleLabel.centered=true;
            PlaceDetail(hero.transform,302,25,70,56);
            PlaceDetail(wrapper.Find("Name Ribbon"),377,30,164,24);
            PlaceDetail(nameLabel.transform,384,31,142,22);nameLabel.fontSize=19;
            PlaceDetail(levelLabel.transform,382,56,100,18);levelLabel.fontSize=15;
            PlaceDetail(stars.transform,478,61,60,10);

            var active=LoadoutUI.Rect(wrapper,"Active Skill Card",286,83,267,92);
            var surface=active.gameObject.AddComponent<Image>();surface.color=Color.clear;surface.raycastTarget=true;
            var frame=LoadoutUI.Rect(active,"Gold Metal Frame",0,0,267,92).gameObject.AddComponent<CrewAbilityCardFrame>();frame.raycastTarget=false;
            var glow=frame.gameObject.AddComponent<Outline>();glow.effectColor=new Color(1,.73f,.1f,.35f);glow.effectDistance=new Vector2(1.2f,-1.2f);
            var button=active.gameObject.AddComponent<Button>();button.targetGraphic=surface;button.onClick.AddListener(ShowAbility);
            CanvasButtonFeedback.Register(button);
            var tab=LoadoutUI.Icon(active,"Active Skill Tab",yellowButton,77,-7,120,18);
            tab.preserveAspect=false;
            DetailLabel(tab.transform,"Title","ACTIVE SKILL",3,1,114,15,11,true).color=new Color(.04f,.04f,.04f);
            var iconBorder=LoadoutUI.Icon(active,"Ability Icon Border",null,10,16,73,67);iconBorder.color=SkillGold;
            activeAbilityArt=LoadoutUI.Icon(active,"Ability Icon",null,12,18,69,63);
            activeAbilityTitle=DetailLabel(active,"Ability Name","",92,15,164,20,16);
            activeAbilityTitle.color=SkillGold;
            activeAbilityCooldown=DetailLabel(active,"Ability Cooldown","",94,37,160,13,10);
            var divider=LoadoutUI.Icon(active,"Divider",null,94,52,160,.6f);divider.color=new Color(.8f,.8f,.75f,.7f);
            activeDescription=LoadoutUI.Rect(active,"Ability Description",94,56,159,29);

            PlaceDetail(wrapper.Find("Stats Panel"),279,193,269,76);
            wrapper.Find("Stats Panel").GetComponent<Image>().color=new Color(.85f,.87f,.95f);
            var bonusTab=LoadoutUI.Icon(wrapper,"Crew Bonuses Tab",grayButton,283,179,116,15);
            bonusTab.preserveAspect=false;bonusTab.color=new Color(.32f,.37f,.47f);
            DetailLabel(bonusTab.transform,"Title","CREW BONUSES",4,1,108,13,10,true);
            var line=LoadoutUI.Icon(wrapper,"Bonus Column Divider",null,418,198,.5f,65);line.color=new Color(.7f,.74f,.8f,.4f);
            string[] keys={"atk","hp","accuracy","defense","move_speed","crit_rate"};
            string[] captions={"DAMAGE","HP","ACCURACY","ARMOR","SPEED","CRIT"};
            for(int i=0;i<stats.Length;i++)
            {
                float x=288+(i%2)*133,y=197+(i/2)*23;
                PlaceDetail(wrapper.Find("Stat Icon "+keys[i]),x,y,23,23);
                PlaceDetail(stats[i].transform,x+29,y+9,98,13);
                stats[i].fontSize=10;stats[i].upgradeOnNewLine=false;
                DetailLabel(wrapper,"Crew Stat Caption "+i,captions[i],x+29,y,98,9,7);
            }
            var rank=DetailPanel(wrapper,"Rank Skills Panel",274,286,268,68,new Color(.17f,.19f,.24f));
            rank.SetSiblingIndex(wrapper.Find("Stats Panel").GetSiblingIndex());
            var rankTab=LoadoutUI.Icon(wrapper,"Rank Skills Tab",grayButton,278,272,108,15);
            rankTab.preserveAspect=false;rankTab.color=new Color(.32f,.37f,.47f);
            DetailLabel(rankTab.transform,"Title","RANK SKILLS",4,1,100,13,10,true);
            for(int i=0;i<skillIcons.Length;i++)
            {
                var skillButton=skillIcons[i].GetComponentInParent<Button>();
                PlaceDetail(skillButton.transform,300+i*85,291,47,47);
                if(skillIcons[i].transform!=skillButton.transform)PlaceDetail(skillIcons[i].transform,2,2,43,43);
                PlaceDetail(skillNames[i].transform,290+i*85,339,68,12);skillNames[i].fontSize=10;skillNames[i].centered=true;
                var padlock=LoadoutUI.Rect(skillButton.transform,"Rank Lock",33,32,14,16).gameObject.AddComponent<TechLockBadge>();padlock.raycastTarget=false;
            }
            PlaceDetail(levelUp.transform,268,361,130,34);
            PlaceDetail(ascend.transform,404,361,130,34);
            PlaceDetail(equip.transform,262,401,270,30);
            PlaceDetail(equipLabel.transform,5,2,260,26);equipLabel.fontSize=23;equipLabel.centered=true;equipLabel.centerInkBounds=true;
            PlaceDetail(feedback.transform,283,434,250,10);
            var rosterTitle=wrapper.Find("Roster Title").GetComponent<CrewBitmapText>();rosterTitle.Value="SELECT YOUR CREW:";rosterTitle.fontSize=16;
            PlaceDetail(rosterTitle.transform,567,12,198,27);
            PlaceDetail(rosterScroll.transform,560,50,210,376);
        }

        void PresentActiveSkillLayout(Transform wrapper,CrewDefinition[] roster)
        {
            if(!activeLayoutBuilt)BuildActiveSkillLayout(wrapper);
            roleLabel.Value=RoleTitle(activeRole).ToUpperInvariant();
            nameLabel.Value=selected!=null?selected.displayName.ToUpperInvariant():"EMPTY";
            equipLabel.Value=equipLabel.Value.ToUpperInvariant();
            string[] wallets={"Parts","PetFood","Gems"};
            for(int i=0;i<wallets.Length;i++)PlaceDetail(wrapper.Find("Wallet "+wallets[i]),89+i*71,10,68,24);
            wrapper.Find("Stat Context").gameObject.SetActive(false);
            wrapper.Find("Preview Legend").gameObject.SetActive(false);
            string[] captions={"DAMAGE","HP","ACCURACY","ARMOR","SPEED","CRIT"};
            for(int i=0;i<stats.Length;i++)
            {
                float x=317+(i%2)*133,y=197+(i/2)*23;
                PlaceDetail(stats[i].transform,x,y+9,98,13);stats[i].fontSize=10;stats[i].upgradeOnNewLine=false;
                var caption=wrapper.Find("Crew Stat Caption "+i).GetComponent<CrewBitmapText>();
                PlaceDetail(caption.transform,x,y,98,9);caption.Value=captions[i];caption.fontSize=7;
            }
            bool has=selected!=null;
            activeAbilityArt.sprite=has?selected.abilityIcon:null;activeAbilityArt.enabled=activeAbilityArt.sprite!=null;
            activeAbilityTitle.Value=has?selected.abilityName.ToUpperInvariant():"NO CREW SELECTED";
            activeAbilityCooldown.Value=has?selected.abilityCooldown.ToString("0.#")+"s COOLDOWN":"";
            LayoutAbilityDescription(has?selected.abilityDescription:"");
            for(int i=0;i<skillNames.Length;i++)
            {
                skillNames[i].Value="Rank "+WeaponSkills.UnlockRank(i);
                var padlock=skillIcons[i].GetComponentInParent<Button>().transform.Find("Rank Lock");
                padlock.gameObject.SetActive(!has||!game.Crew.IsAvailable(selected)||!WeaponSkills.Unlocked(game.Progression.Get(selected).Stars,i));
            }
            for(int i=0;i<candidates.Length;i++)
            {
                var member=i<roster.Length?roster[i]:null;
                var badge=LoadoutUI.Icon(candidates[i].button.transform,"Active Skill Badge",member!=null?member.abilityIcon:null,39,37,22,22);
                badge.gameObject.SetActive(member!=null&&member.abilityIcon!=null);
                badge.material=member!=null&&!game.Crew.IsAvailable(member)?lockedMaterial:null;
                badge.transform.SetAsLastSibling();
                candidates[i].equipped.transform.SetAsLastSibling();
                if(member!=null)candidates[i].name.Value=member.displayName.ToUpperInvariant();
            }
            foreach(var button in new[]{levelUp,ascend})
            {
                var label=button==levelUp?levelUpLabel:ascendLabel;
                PlaceDetail(label.transform,3,1,124,13);label.centered=true;label.centerInkBounds=true;label.fontSize=11;
                var cost=button.transform.Find("Resource Cost").GetComponent<CrewBitmapText>();cost.fontSize=12;cost.centerInkBounds=true;
            }
            if(has&&game.Crew.IsAvailable(selected))feedback.gameObject.SetActive(false);
            CanvasButtonFeedback.Register(equip,true);
        }

        void LayoutAbilityDescription(string text)
        {
            // Wrap the actual ability description. Numeric bonuses stand out in green.
            var metrics=JsonUtility.FromJson<CrewBitmapText.Metrics>(nameLabel.metrics.text);
            var advances=new Dictionary<int,float>();foreach(var glyph in metrics.glyphs)advances[glyph.code]=glyph.advance;
            string[] words=text.Split(' ');float size=9;
            for(int attempt=0;attempt<6;attempt++,size-=.5f)
            {
                float x=0,y=0,space=size*.3f;int index=0;
                foreach(string word in words)
                {
                    float width=0;foreach(char c in word)if(advances.TryGetValue(c,out var advance))width+=advance*size/64;
                    if(x>0&&x+width>159){x=0;y+=size*1.18f;}
                    CrewBitmapText label;
                    if(index>=descriptionWords.Count){label=DetailLabel(activeDescription,"Word "+index,"",0,0,1,1,size);descriptionWords.Add(label);}else label=descriptionWords[index];
                    label.gameObject.SetActive(true);PlaceDetail(label.transform,x,y,width+1,size*1.18f);label.fontSize=size;label.Value=word;
                    label.color=System.Text.RegularExpressions.Regex.IsMatch(word,@"\d")?new Color(.3f,1,.12f):LoadoutUI.Ink;
                    x+=width+space;index++;
                }
                for(int i=index;i<descriptionWords.Count;i++)descriptionWords[i].gameObject.SetActive(false);
                if(y+size*1.18f<=29)break;
            }
        }
    }

    // A thin bevel and corner rivets match the approved card without covering its content.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CrewAbilityCardFrame : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;
            Layer(mesh,r,0,8,new Color(.025f,.025f,.03f),new Color(.025f,.025f,.03f));
            Layer(mesh,r,1,7,new Color(1,.91f,.52f),new Color(.65f,.39f,.06f));
            Layer(mesh,r,2.2f,6,new Color(1,.74f,.14f),new Color(1,.74f,.14f));
            Layer(mesh,r,3.3f,5,new Color(.2f,.21f,.23f),new Color(.08f,.09f,.11f));
            foreach(float x in new[]{r.xMin+9,r.xMax-9})foreach(float y in new[]{r.yMin+9,r.yMax-9})
            {
                Disc(mesh,new Vector2(x,y),2.7f,new Color(.035f,.035f,.035f));
                Disc(mesh,new Vector2(x-.3f,y+.3f),1.7f,new Color(.59f,.58f,.51f));
                Disc(mesh,new Vector2(x-.5f,y+.6f),.65f,new Color(.85f,.84f,.76f));
            }
        }
        static void Layer(VertexHelper mesh,Rect r,float inset,float cut,Color top,Color bottom)
        {
            float l=r.xMin+inset,b=r.yMin+inset,t=r.yMax-inset,z=r.xMax-inset;int first=mesh.currentVertCount;
            Vector2[] points={new Vector2(l+cut,b),new Vector2(l,b+cut),new Vector2(l,t-cut),new Vector2(l+cut,t),new Vector2(z-cut,t),new Vector2(z,t-cut),new Vector2(z,b+cut),new Vector2(z-cut,b)};
            mesh.AddVert(r.center,Color.Lerp(bottom,top,.5f),Vector2.zero);
            foreach(var point in points)mesh.AddVert(point,Color.Lerp(bottom,top,Mathf.InverseLerp(b,t,point.y)),Vector2.zero);
            for(int i=0;i<8;i++)mesh.AddTriangle(first,first+1+i,first+1+(i+1)%8);
        }
        static void Disc(VertexHelper mesh,Vector2 center,float radius,Color tint)
        {
            int first=mesh.currentVertCount;mesh.AddVert(center,tint,Vector2.zero);
            for(int i=0;i<12;i++){float angle=i*Mathf.PI/6;mesh.AddVert(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,tint,Vector2.zero);}
            for(int i=0;i<12;i++)mesh.AddTriangle(first,first+1+i,first+1+(i+1)%12);
        }
    }
}
