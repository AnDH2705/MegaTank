using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CatTanks
{
    public sealed partial class CatTanksGame
    {
        void BattleHUD()
        {
<<<<<<< HEAD
            Panel(24,19,434,75,.97f);
            if(IllustratedButton(35,27,62,56,"II","Pause",content:StudioButtonLayout.Content.Symbol,normalSpriteKey:"blue"))paused=!paused;
            Art(111,31,44,44,RewardIcon("coins"));Text(169,27,271,N(battle.coins)+" xu",subtitle);Text(169,61,271,battle.kills+" mục tiêu bị hạ",small,25);
            Panel(490,19,620,75,.97f);
            Text(514,27,572,battle.classic?$"THỬ THÁCH • ĐỢT {battle.wave+1}/6":battle.arena?"ĐẤU TRƯỜNG • MÔ PHỎNG":$"ẢI {battle.stage.index} • {battle.stage.name}",subtitle);
            Text(514,61,572,$"{Mathf.FloorToInt(battle.time/60):00}:{Mathf.FloorToInt(battle.time%60):00}   •   {battle.spawned}/{battle.waves[battle.wave].count} đã xuất hiện",small,25);
            if(IllustratedButton(1212,27,198,56,"BÁCH KHOA","Book_1_Purple",normalSpriteKey:"blue"))ToggleBook();
            if(IllustratedButton(1422,27,154,56,muted?"Âm: Tắt":"Âm: Bật","UI/music",normalSpriteKey:"blue"))ToggleSound();
            Panel(24,106,496,65,.96f);GuideWidget("fort-hp");Text(42,111,460,$"PHÁO ĐÀI   {N(battle.hp)} / {N(battle.maxHp)} HP",small,26);
            Bar(42,142,460,15,battle.hp/battle.maxHp,C("#81e65a"));
=======
            // Bố cục gọn (01/12/2026): bỏ các khung lớn, thông tin dồn lên góc trên, kỹ năng và lồng gom thành một cụm giữa đáy.
            // Bách khoa và Âm thanh nằm trong Cài đặt (Tạm dừng > Cài đặt).
            // Góc trái trên: tạm dừng, xu, số quái đã hạ. Không có khung nền.
            if(IllustratedButton(20,12,70,64,"II",BattleIcon("IconPause","Pause"),content:StudioButtonLayout.Content.Symbol,normalSpriteKey:"blue"))paused=!paused;
            BattleFrame(lastButton,"PauseGold");
            Art(106,16,56,56,RewardIcon("coins"));Text(170,12,190,N(battle.coins)+" xu",subtitle);Text(170,44,190,battle.kills+" mục tiêu bị hạ",small,25);
            // Dải tên ải, một dòng, ba ô: tên ải, thời gian, số quái đã xuất hiện.
            BattlePlate(364,10,878,66,"TitleStrip");
            Art(382,21,44,44,"Battle");
            Text(436,10,384,battle.classic?$"THỬ THÁCH • ĐỢT {battle.wave+1}/6":battle.arena?"ĐẤU TRƯỜNG • MÔ PHỎNG":$"ẢI {battle.stage.index} • {battle.stage.name}",subtitle,66,align:TextAnchor.MiddleLeft,size:23);
            string clock=$"{Mathf.FloorToInt(battle.time/60):00}:{Mathf.FloorToInt(battle.time%60):00}";
            if(BattleSprite("IconClock")){Art(838,24,38,38,"Interface/Battle/IconClock");Text(882,10,84,clock,subtitle,66,align:TextAnchor.MiddleLeft);}
            else Text(832,10,128,clock,subtitle,66,align:TextAnchor.MiddleCenter);
            Art(972,24,38,38,BattleIcon("IconPaw","Interface/Cats/Tab-monsters"));
            Text(1018,10,212,$"{battle.spawned}/{battle.waves[battle.wave].count} đã xuất hiện",small,66,align:TextAnchor.MiddleLeft);
            // Máu pháo đài, ngay dưới là năng lượng: icon, nhãn, thanh. Không có khung nền.
            Art(30,100,50,50,BattleIcon("IconFortressCat","cat-0"));Text(90,102,300,$"PHÁO ĐÀI   {N(battle.hp)} / {N(battle.maxHp)} HP",small,26);
            Bar(82,130,280,18,battle.hp/battle.maxHp,C("#81e65a"));
            Art(38,160,38,38,BattleIcon("IconEnergy","Interface/Cats/PowerIcon"));Text(90,158,300,$"NĂNG LƯỢNG   {N(battle.energy)} / 600",small,26);
            Bar(82,186,264,16,battle.energy/600,gold);
            // Góc phải trên: quái đang tiến đến.
>>>>>>> ui/battle-hud
            float hp=battle.enemies.Where(e=>!e.dead).Sum(e=>e.hp),max=battle.enemies.Where(e=>!e.dead).Sum(e=>e.maxHp);
            Art(1268,100,48,48,BattleIcon("IconHorde","Skull"));Text(1326,102,250,battle.enemies.Count(e=>!e.dead)+" QUÁI ĐANG TIẾN ĐẾN",small,26);
            Bar(1316,130,254,18,hp/Mathf.Max(1,max),C("#ff6973"));
            // Cụm nút giữa đáy: kỹ năng rồi tới lồng thú và lồng trăng, cùng một hàng, canh giữa màn hình.
            const float slotW=120,slotH=112,slotGap=13,slotY=748;
            int slots=battle.skills.Count+(battle.CaptureEnabled?2:0);
            float slotX=800-(slots*(slotW+slotGap)-slotGap)/2;
            for(int i=0;i<battle.skills.Count;i++)
            {
                var skill=battle.skills[i];float x=slotX+i*(slotW+slotGap),cd=battle.Cooldown(skill.id);
                bool available=cd<=0&&battle.energy>=skill.cost&&!paused&&modal=="";
<<<<<<< HEAD
                if(Button(x,742,135,112,"",available))battle.UseSkill(skill.id);
                GuideButton("skill-"+skill.id);
                if(!dispatchOnly&&available)SetButtonSprite(lastButton,"cats-tab-selected");
                Art(x+48,750,34,34,"skill-"+skill.id);Text(x+10,750,30,(i+1).ToString(),hudMeta);
                Text(x+10,789,117,skill.name,hudText,38);
                Text(x+10,828,117,cd>0?Mathf.CeilToInt(cd)+"s hồi":skill.cost+" NL",hudMeta,26);
=======
                if(Button(x,slotY,slotW,slotH,"",available))battle.UseSkill(skill.id);
                // Mỗi nhóm kỹ năng một màu khung. Thiếu ảnh mới thì giữ cách cũ (xanh ngọc khi dùng được).
                string frame=SkillFrame(skill.id);
                if(BattleSprite(frame))BattleFrame(lastButton,frame);
                else if(!dispatchOnly&&available)SetButtonSprite(lastButton,"cats-tab-selected");
                // Nút kỹ năng không xám cả khối khi chưa bấm được; trạng thái thể hiện bằng lớp phủ hồi chiêu bên dưới.
                if(!dispatchOnly){var tint=lastButton.button.colors;tint.disabledColor=Color.white;lastButton.button.colors=tint;}
                Art(x+36,slotY+8,48,48,"skill-"+skill.id);
                // Hồi chiêu: lớp tối phủ kín nút rồi rút dần lên trên, màu nút hiện lại từ đáy theo thời gian hồi. Thiếu năng lượng thì phủ kín.
                SkillShade(x,slotY,slotW,slotH,frame,cd>0?(skill.cooldown>0?Mathf.Clamp01(cd/skill.cooldown):1):battle.energy<skill.cost?1:0);
                if(BattleSprite("NumberBadge")){Art(x+2,slotY+2,30,30,"Interface/Battle/NumberBadge");Text(x+2,slotY+2,30,(i+1).ToString(),hudMeta,30,align:TextAnchor.MiddleCenter);}
                else Text(x+8,slotY+6,24,(i+1).ToString(),hudMeta,24,align:TextAnchor.MiddleCenter);
                Text(x+4,slotY+58,slotW-8,skill.name,hudText,26,align:TextAnchor.MiddleCenter);
                string price=cd>0?Mathf.CeilToInt(cd)+"s hồi":skill.cost+" NL",priceIcon=cd>0?"IconHourglass":"IconEnergy";
                if(BattleSprite(priceIcon)){Art(x+24,slotY+85,20,20,"Interface/Battle/"+priceIcon);Text(x+48,slotY+84,68,price,hudMeta,22,align:TextAnchor.MiddleLeft);}
                else Text(x+4,slotY+84,slotW-8,price,hudMeta,22,align:TextAnchor.MiddleCenter);
>>>>>>> ui/battle-hud
            }
            if(battle.CaptureEnabled)
            {
                float cageX=slotX+battle.skills.Count*(slotW+slotGap);
                if(IllustratedButton(cageX,slotY,slotW,slotH,$"Lồng thú ×{battle.cages}\n[C]","item-beastCage",
                    !paused&&battle.cages>0,content:StudioButtonLayout.Content.Tile))battle.Catch(false);
                BattleFrame(lastButton,"SkillBlue");
                if(IllustratedButton(cageX+slotW+slotGap,slotY,slotW,slotH,$"Lồng trăng ×{battle.moonCages}\n[Shift+C]","item-moonCage",
                    !paused&&battle.moonCages>0,content:StudioButtonLayout.Content.Tile))battle.Catch(true);
                BattleFrame(lastButton,"SkillBlue");
            }
            var target=battle.enemies.Find(e=>e.id==battle.targetId&&!e.dead);
            if(target!=null)
            {
                Panel(550,111,500,61,.95f);Text(570,116,460,target.def.name+" • "+(target.hp/target.maxHp).ToString("P0")+" HP",label,27);
                if(battle.CaptureEnabled)Text(570,141,460,CaptureHint(target),small,25);
            }
            int floating=0;
            foreach(var fx in battle.effects)
            {
                if(fx.kind!="text")continue;
                var p=Camera.main.WorldToScreenPoint(fx.position+Vector2.up*(1-fx.life/fx.maxLife)*50);var ui=ToUI(new Vector2(p.x,Screen.height-p.y));
                FloatingText(floating++,ui,fx);
            }
        }
        // Ảnh HUD riêng của màn chiến đấu nằm trong Resources/Art/Interface/Battle. File nào chưa có thì HUD dùng ảnh cũ.
        readonly Dictionary<string,Sprite> battleSprites=new Dictionary<string,Sprite>();
        Sprite BattleSprite(string name)
        {
            if(!battleSprites.TryGetValue(name,out var sprite)){sprite=Resources.Load<Sprite>("Art/Interface/Battle/"+name);battleSprites[name]=sprite;}
            return sprite;
        }
        string BattleIcon(string name,string fallback)=>BattleSprite(name)?"Interface/Battle/"+name:fallback;
        void BattleFrame(Widget item,string name)
        {
            if(dispatchOnly||item==null)return;
            var sprite=BattleSprite(name);if(sprite)StudioNineSlice.Apply(item.image,sprite,18);
        }
        void BattlePlate(float x,float y,float w,float h,string name)
        {
            var sprite=BattleSprite(name);
            if(!sprite){Panel(x,y,w,h,.97f);return;}
            if(dispatchOnly)return;
            var item=GetWidget("image",x,y,w,h);StudioNineSlice.Apply(item.image,sprite,18);item.image.color=Color.white;
        }
        void SkillShade(float x,float y,float w,float h,string frame,float amount)
        {
            if(dispatchOnly)return;
            var item=GetWidget("image",x,y,w,h);var sprite=BattleSprite(frame);
            item.image.sprite=sprite?sprite:CatsFrame("Violet");item.image.overrideSprite=null;item.image.preserveAspect=false;
            item.image.type=Image.Type.Filled;item.image.fillMethod=Image.FillMethod.Vertical;item.image.fillOrigin=(int)Image.OriginVertical.Top;
            item.image.fillAmount=amount;item.image.color=new Color(.04f,.03f,.10f,.66f);item.image.raycastTarget=false;item.image.enabled=amount>0;
        }
        static string SkillFrame(string id)=>id switch
        {
            "heal" or "rally"=>"SkillGold",
            "barrage" or "orbital" or "kamikaze"=>"SkillRed",
            "shield" or "decoy"=>"SkillCyan",
            "freeze" or "magnet"=>"SkillViolet",
            _=>"SkillBlue"
        };
        string CaptureHint(Actor target)
        {
            bool boss=target.def.boss;
            float threshold=Battle.CaptureHealthThreshold(boss);
            if(battle.IsDazed(target))
                return $"Kiệt sức · còn {battle.DazeLeft(target):0.0}s để ném "+(boss?"Lồng trăng [Shift+C].":"lồng [C] / [Shift+C].");
            if(!Battle.IsWeakEnoughToCapture(target))
                return boss?$"Trùm: dưới {threshold:0%} HP, cần Lồng trăng.":$"Giảm HP còn {threshold:0%} hoặc thấp hơn để bắt.";
            if(!boss&&battle.cages>0)return "Đủ điều kiện ném Lồng thú [C].";
            if(battle.moonCages>0)return "Đủ điều kiện ném Lồng trăng [Shift+C].";
            return boss?"Cần Lồng trăng để bắt trùm.":"Hết lồng đã mang.";
        }
        void PausePopup()
        {
            PopupFrame(480,230,640,450,"Tạm dừng",false);
            Art(512,290,170,170,"cat-0");
            Text(700,300,390,"Nghỉ một chút nhé!",subtitle,40);
            Text(700,344,390,(battle.classic?"Thử thách trăng":battle.arena?"Đấu trường":$"Ải {battle.stage.index:00}")+$" · {Mathf.FloorToInt(battle.time/60):00}:{Mathf.FloorToInt(battle.time%60):00}\nPháo đài {N(battle.hp)} / {N(battle.maxHp)} HP",small,60);
            if(IllustratedButton(520,480,560,80,"TIẾP TỤC","Play",primary:true))paused=false;
            Enlarge(26);
            if(IllustratedButton(520,578,270,66,"Cài đặt","Interface/Cats/SettingsIcon",normalSpriteKey:"blue"))modal="settings";
            if(Button(810,578,270,66,"Rút lui"))ReturnFromBattle();
        }
    }
}
