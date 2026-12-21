using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Presentation only: the stage receipt remains the sole source of earned rewards.
    public sealed class StageVictoryPresentation : MonoBehaviour
    {
        public Sprite victoryCrest;
        static readonly Color Gold = new Color(1,.8f,.22f), Cream = new Color(1,.95f,.8f);
        CrewBitmapText font, stage, bonus, level, xpGain, xpProgress, levelUp, message, crew;
        readonly CrewBitmapText[] amounts = new CrewBitmapText[3], breakdowns = new CrewBitmapText[3];
        readonly CanvasGroup[] cards = new CanvasGroup[3];
        Image xpFill;
        RectTransform content;
        Button replay, home;
        StageRewardReceipt receipt;
        long totalExperience;
        int[] totals;
        float elapsed;
        bool built;

        public void Present(UIView view, BattleGame game, CrewBitmapText reference)
        {
            if (!built) Build(view, reference);
            var next = game.StageRewards.LastReceipt;
            if (next == null) return;
            if (receipt == null || receipt.id != next.id)
            {
                receipt = next; elapsed = 0;
                totals = new[] { next.Total.parts, next.Total.petFood, next.Total.gems };
                totalExperience = game.StageRewards.TotalAccountExperience;
            }
            stage.Value = "STAGE " + receipt.stageNumber + " COMPLETE";
            bonus.Value = receipt.firstClear ? "FIRST CLEAR BONUS INCLUDED" : "STAGE REWARDS";
            int[] normal = { receipt.repeat.parts, receipt.repeat.petFood, receipt.repeat.gems };
            int[] first = { receipt.bonus.parts, receipt.bonus.petFood, receipt.bonus.gems };
            for (int i=0; i<3; i++)
                breakdowns[i].Value = !receipt.firstClear || first[i] == 0 ? "STAGE REWARD" :
                    normal[i] == 0 ? first[i].ToString("N0") + " FIRST CLEAR" : normal[i].ToString("N0") + " + " + first[i].ToString("N0") + " FIRST CLEAR";
            xpGain.Value = "+" + receipt.accountExperience.ToString("N0") + " XP";
            message.Value = receipt.paid ? "REWARDS ADDED TO YOUR BALANCE" : "REWARDS SAVED - WAITING FOR WALLET SPACE";
            string[] recruits = (receipt.crew ?? new System.Collections.Generic.List<CrewRescueReward>())
                .GroupBy(r=>r.memberId).Select(g => g.First().displayName.ToUpperInvariant() +
                    (g.Any(r=>r.recruited) ? " RECRUITED" : "") +
                    (g.Sum(r=>r.fragments)>0 ? " +" + g.Sum(r=>r.fragments) + " FRAG." : "")).ToArray();
            crew.Value = string.Join("  |  ", recruits);
            if (game.OnboardingActive && game.Stage.Definition.onboardingLesson == OnboardingLesson.Frontline)
                crew.Value = game.OnboardingUnlockName.ToUpperInvariant() + " PERMANENTLY UNLOCKED";
            // The existing Result handler owns these buttons and the tutorial replay restriction.
            Place((RectTransform)home.transform, replay.gameObject.activeSelf ? 990 : 660, 925, 590, 82);
            TickAnimation();
        }

        void Update()
        {
            if (!built || receipt == null || elapsed >= 1.9f) return;
            elapsed = Mathf.Min(1.9f, elapsed + Time.unscaledDeltaTime);
            TickAnimation();
        }
        void TickAnimation()
        {
            for (int i=0;i<3;i++)
            {
                float t = Mathf.Clamp01((elapsed - i*.16f)/.65f);
                cards[i].alpha = Mathf.Clamp01(t*3);
                cards[i].transform.localScale = Vector3.one * Mathf.Lerp(.94f,1,1-Mathf.Pow(1-t,3));
                amounts[i].Value = "+" + ((int)Math.Round(totals[i]*(double)(1-Mathf.Pow(1-t,3)))).ToString("N0");
            }
            float progress = Mathf.Clamp01((elapsed-.65f)/1.15f);
            long earned = progress >= 1 ? receipt.accountExperience : (long)(receipt.accountExperience*(double)progress);
            var account = new PlayerAccountProgress(totalExperience-receipt.accountExperience+earned);
            var before = new PlayerAccountProgress(totalExperience-receipt.accountExperience);
            level.Value = "LV. " + account.Level;
            levelUp.Value = account.Level > before.Level ? "LEVEL UP!" : "ACCOUNT";
            xpFill.rectTransform.sizeDelta = new Vector2(1022 * (float)((double)account.ExperienceIntoLevel/account.ExperienceRequired), 8);
            xpProgress.Value = account.ExperienceIntoLevel.ToString("N0") + " / " + account.ExperienceRequired.ToString("N0") + " XP";
        }

        void Build(UIView view, CrewBitmapText reference)
        {
            font = reference;
            replay = view.Get<Button>("Play Again"); home = view.Get<Button>("Result Home");
            var sprites = new[] { "Parts", "PetFood", "Gems" }.Select(id=>view.Get<Image>("Total Rewards/"+id+"/Icon").sprite).ToArray();
            foreach (Transform child in transform.Cast<Transform>().ToArray())
                if (child != replay.transform && child != home.transform) child.gameObject.SetActive(false);
            content = Rect(transform,"Victory presentation",0,0,1920,1080);
            var shade = Rect(content,"Backdrop",-2000,-2000,5920,5080).gameObject.AddComponent<Image>();
            shade.color = new Color(.015f,.02f,.03f,.78f); shade.raycastTarget = true;
            Plate(content,"Reward panel",200,155,1520,880,new Color(.12f,.135f,.16f),new Color(.7f,.66f,.54f),true);
            var crest = Rect(content,"Victory crest",470,20,980,255).gameObject.AddComponent<Image>();
            CenterImage(crest);
            crest.sprite = victoryCrest; crest.preserveAspect = true; crest.raycastTarget = false;
            if (victoryCrest == null) Label(content,"Victory fallback","VICTORY!",490,80,940,120,100,Gold);
            stage = Label(content,"Stage complete","",350,270,1220,55,48,Cream);
            Plate(content,"First clear ribbon",600,335,720,45,new Color(.85f,.43f,.015f),Gold);
            bonus = Label(content,"Bonus caption","",620,341,680,30,27,new Color(.1f,.065f,.02f));
            for (int i=0;i<3;i++)
            {
                var card = Rect(content,"Reward card "+i,300+i*450,402,420,300);
                cards[i] = card.gameObject.AddComponent<CanvasGroup>(); cards[i].blocksRaycasts = false;
                Plate(card,"Card metal",0,0,420,300,new Color(.105f,.115f,.14f),new Color(.38f,.38f,.36f));
                var icon = Rect(card,"Reward icon",120,16,180,151).gameObject.AddComponent<Image>();
                CenterImage(icon);
                icon.sprite = sprites[i]; icon.preserveAspect=true;icon.raycastTarget=false;
                amounts[i] = Label(card,"Total amount","",30,166,360,66,64,Gold);
                Label(card,"Currency",new[]{"PARTS","PET FOOD","GEMS"}[i],30,232,360,32,28,Cream);
                breakdowns[i] = Label(card,"Reward breakdown","",28,271,364,20,18,new Color(.78f,.75f,.65f));
            }
            Plate(content,"Account progression",300,720,1320,116,new Color(.095f,.11f,.13f),new Color(.44f,.42f,.35f));
            Plate(content,"Level badge",320,730,180,96,new Color(.35f,.23f,.055f),Gold);
            level = Label(content,"Account level","",335,741,150,43,39,Gold);
            levelUp = Label(content,"Level up","",335,787,150,25,22,Cream);
            Label(content,"Account heading","ACCOUNT LEVEL",540,734,600,32,29,Cream,false);
            xpGain = Label(content,"Earned XP","",1310,734,270,32,30,Gold);
            Plate(content,"XP track",540,777,1040,22,new Color(.055f,.065f,.075f),new Color(.5f,.48f,.4f));
            xpFill = Rect(content,"XP fill",549,784,1022,8).gameObject.AddComponent<Image>();
            xpFill.color=Gold;xpFill.raycastTarget=false;
            xpProgress = Label(content,"XP progress","",540,803,1040,24,21,new Color(.8f,.8f,.75f));
            message = Label(content,"Credit status","",330,848,1260,25,22,new Color(.72f,.71f,.66f));
            crew = Label(content,"Crew rewards","",300,882,1320,28,23,Cream);
            StyleButton(view,replay,"PLAY AGAIN",340,new Color(.31f,.34f,.37f),new Color(.62f,.63f,.6f),Cream);
            StyleButton(view,home,"CONTINUE  >",990,new Color(1,.65f,.01f),Gold,new Color(.075f,.045f,.01f));
            replay.transform.SetAsLastSibling();home.transform.SetAsLastSibling();
            built = true;
        }
        void StyleButton(UIView view,Button button,string caption,float x,Color face,Color rim,Color textColor)
        {
            Place((RectTransform)button.transform,x,925,590,82);
            foreach(Transform child in button.transform) child.gameObject.SetActive(false);
            var oldFrame=button.transform.Find("Metal frame");if(oldFrame!=null)oldFrame.name="Legacy metal frame";
            button.image.color=Color.clear;
            Plate(button.transform,"Metal frame",0,0,590,82,face,rim,true);
            view.Get<Text>(button.name+"/Label").text=caption;
            Label(button.transform,"Victory caption",caption,25,14,540,54,43,textColor);
            CanvasButtonFeedback.Register(button,true);
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);Place(r,x,y,w,h);return r;
        }
        static void Place(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        static void CenterImage(Image image)
        {
            var r=image.rectTransform;r.pivot=new Vector2(.5f,.5f);
            r.anchoredPosition+=new Vector2(r.sizeDelta.x*.5f,-r.sizeDelta.y*.5f);
        }
        static void Plate(Transform parent,string name,float x,float y,float w,float h,Color face,Color rim,bool bolts=false)
        {
            var p=Rect(parent,name,x,y,w,h).gameObject.AddComponent<TechMetalPlate>();p.face=face;p.rim=rim;p.bolts=bolts;p.cut=bolts?26:16;p.bevel=4;p.raycastTarget=false;
        }
        CrewBitmapText Label(Transform parent,string name,string value,float x,float y,float w,float h,float size,Color color,bool centered=true)
        {
            var label=Rect(parent,name,x,y,w,h).gameObject.AddComponent<CrewBitmapText>();
            label.atlas=font.atlas;label.metrics=font.metrics;label.fontSize=size;label.color=color;label.centered=centered;label.centerInkBounds=true;label.raycastTarget=false;label.Value=value;return label;
        }
    }
}
