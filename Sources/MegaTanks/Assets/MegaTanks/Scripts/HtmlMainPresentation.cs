using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    // Thai-edit's home chrome, with main's account and wallet as the source of truth.
    public sealed class HtmlMainPresentation : MonoBehaviour
    {
        public Sprite profileFrame,avatar,expRail,expFill,counterFrame,coin,gear;
        Text level,xp,parts,food,gems; Image progress;
        RectTransform R(Transform parent,string name,float x,float y,float w,float h)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        Image I(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
        {var i=R(parent,name,x,y,w,h).gameObject.AddComponent<Image>();i.sprite=sprite;i.raycastTarget=false;return i;}
        Text T(string name,float x,float y,float w,float h,int size)
        {var t=R(transform,name,x,y,w,h).gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontStyle=FontStyle.BoldAndItalic;t.fontSize=size;t.color=Color.white;t.raycastTarget=false;return t;}
        void Start()
        {
            I(transform,"Player Profile Frame",profileFrame,25,20,430,106).type=Image.Type.Sliced;
            I(transform,"Player Avatar",avatar,38,28,90,90).preserveAspect=true;
            level=T("Account Level",155,27,275,42,32);xp=T("Account EXP",155,71,260,24,18);
            I(transform,"EXP Rail",expRail,153,98,275,9);progress=I(transform,"EXP Progress",expFill,153,98,275,9);progress.type=Image.Type.Filled;progress.fillMethod=Image.FillMethod.Horizontal;
            food=Counter(930,BattleGame.Instance.UI.CurrencyIcon(CurrencyType.PetFood),"Pet Food");parts=Counter(1213,gear,"Parts");gems=Counter(1495,BattleGame.Instance.UI.CurrencyIcon(CurrencyType.Gems),"Gems");
        }
        Text Counter(float x,Sprite icon,string label)
        {var frame=I(transform,label+" Counter",counterFrame,x+45,49,220,48);frame.type=Image.Type.Sliced;frame.color=new Color(1,1,1,.8f);I(transform,label+" Icon",icon,x,37,66,66).preserveAspect=true;var text=T(label+" Amount",x+60,47,190,52,32);text.alignment=TextAnchor.MiddleRight;return text;}
        void LateUpdate()
        {
            var game=BattleGame.Instance;if(game?.StageRewards==null||level==null)return;var account=game.StageRewards.AccountProgress;
            level.text="ACCOUNT LV. "+account.Level;xp.text="EXP "+account.ExperienceIntoLevel.ToString("N0")+" / "+account.ExperienceRequired.ToString("N0");progress.fillAmount=account.ExperienceRequired>0?(float)account.ExperienceIntoLevel/account.ExperienceRequired:1;
            parts.text=game.Wallet.Parts.ToString("N0");food.text=game.Wallet.PetFood.ToString("N0");gems.text=game.Wallet.Gems.ToString("N0");
        }
    }
}
