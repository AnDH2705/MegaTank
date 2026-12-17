using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed partial class CanvasGameUI
    {
        int inspectedNode=-1;
        sealed class AmmoCounter
        {
            public readonly CrewRole Role;
            public readonly Text Value, Status;
            public readonly Image Bar;
            public readonly GameObject Alert;
            public (bool open, bool manned, int amount, int capacity)? Displayed;
            public int RunId=-1;
            public int? PreviousAmmo;
            public float AlertUntil;

            public AmmoCounter(UIView view, string key, CrewRole role)
            {
                Role=role;
                Value=view.Get<Text>(key+" Value");
                Status=view.Get<Text>(key+" Status");
                Bar=view.Get<Image>(key+" Bar");
                Alert=view.Get<RectTransform>(key+" Empty Alert").gameObject;
            }
        }
        AmmoCounter mgCounter, cannonCounter, mortarCounter;

        public static int RestoredAmmo(int amount,int capacity,float fraction)=>Mathf.Max(0,Mathf.Min(capacity-amount,Mathf.CeilToInt(capacity*Mathf.Max(0,fraction))));

        string CardPreview(CardDefinition card)
        {
            if(card.effect==CardEffect.WeaponBehavior) return card.EffectText + "\nWorks with " + string.Join(", ", System.Array.ConvertAll(card.compatibleWeapons, w => w.displayName));
            if(card.effect==CardEffect.Scraps)return card.EffectText;
            if(card.effect==CardEffect.Resupply)
            {
                int mg=RestoredAmmo(game.MachineGun.Ammo,game.MachineGun.ReserveCapacity,card.fraction);
                int cannon=RestoredAmmo(game.MainGun.Ammo,game.MainGun.ReserveCapacity,card.fraction);
                int mortar=RestoredAmmo(game.Mortar.Ammo,game.Mortar.Stats.reserveCapacity,card.fraction);
                return "Restore "+Mathf.RoundToInt(card.fraction*100)+"% ammo\nANTI AIR +"+mg+" · MAIN GUN +"+cannon+"\nMORTAR +"+mortar+
                    (mg+cannon+mortar==0?"\nFULL AMMO — no benefit":
                    (game.MachineGun.Ammo==game.MachineGun.ReserveCapacity||game.MainGun.Ammo==game.MainGun.ReserveCapacity||game.Mortar.Ammo==game.Mortar.Stats.reserveCapacity?"\nFull reserves get no ammo":"\nCapped to reserve space"));
            }
            if(card.effect==CardEffect.Repair)
            {
                float after=Mathf.Min(game.MaxHull,game.Hull+Mathf.Ceil(game.MaxHull*card.fraction));
                return "Restore "+Mathf.RoundToInt(card.fraction*100)+"% hull\nHULL "+game.Hull.ToString("0.#")+" → "+after.ToString("0.#")+
                    (game.Hull>=game.MaxHull?"\nFULL HULL — no benefit":"\n+"+(after-game.Hull).ToString("0.#")+" HP (capped at "+game.MaxHull.ToString("0.#")+")");
            }
            if(card.effect==CardEffect.MaxHull)
            {
                // Use the same starting maximum as ApplyCardEffect, independent of prior upgrades.
                float baseHull=game.StartingMaxHull;
                float gain=baseHull*Mathf.Max(0,card.fraction);
                return card.EffectText+"\nMAX HP "+game.MaxHull.ToString("0.#")+" → "+(game.MaxHull+gain).ToString("0.#")+"\nHULL "+game.Hull.ToString("0.#")+" → "+(game.Hull+gain).ToString("0.#");
            }
            var gun=card.effect==CardEffect.CannonDamage?game.MainGun:game.MachineGun;
            return card.EffectText+"\nDAMAGE "+gun.DamagePerShot.ToString("0.##")+" → "+(gun.DamagePerShot+gun.Stats.damage*Mathf.Max(0,card.fraction)).ToString("0.##");
        }

        void UpdateAmmoWarning(AmmoCounter counter,int amount,int capacity)
        {
            if(game.RunId!=counter.RunId){counter.RunId=game.RunId;counter.PreviousAmmo=null;counter.AlertUntil=0;}
            if(counter.PreviousAmmo>0&&amount==0)counter.AlertUntil=Time.unscaledTime+3;
            counter.PreviousAmmo=amount;
            bool empty=amount<=0,low=!empty&&capacity>0&&(float)amount/capacity<=.2f;
            counter.Status.text=empty?"! EMPTY":low?"! LOW AMMO":"";
            counter.Status.color=empty?layout.criticalHull:layout.hurtHull;
            counter.Bar.color=empty?layout.criticalHull:low?layout.hurtHull:layout.healthyHull;
            bool alert=empty&&Time.unscaledTime<counter.AlertUntil&&game.Stage.Mode==StageMode.Combat&&!game.Paused;
            counter.Alert.SetActive(alert);
        }

        string RunResources()=>"HULL "+game.Hull.ToString("0.#")+" / "+game.MaxHull.ToString("0.#")+
            "     AMMO  ANTI AIR "+game.MachineGun.Ammo+" / "+game.MachineGun.ReserveCapacity+
            " · MAIN GUN "+game.MainGun.Ammo+" / "+game.MainGun.ReserveCapacity+
            " · MORTAR "+game.Mortar.Ammo+" / "+game.Mortar.Stats.reserveCapacity;

        void DrawRouteInspection()
        {
            var v=View(UIScreen.Route);Text(v,"Route Resources",RunResources());
            bool valid=inspectedNode>=0&&game.Stage.CanSelect(inspectedNode);
            v.Get<Button>("Enter Route Node").interactable=valid;
            var node=valid?game.Stage.Route.Get(inspectedNode):null;
            foreach(Transform child in v.Get<ScrollRect>("Route Scroll").content)
            {
                var outline=child.GetComponent<Outline>();if(outline!=null)outline.enabled=valid&&child.name=="Node "+inspectedNode;
            }
            Text(v,"Route Inspection",valid?"ROUND "+(node.round+1)+" · "+StageNodeIcons.Name(node.type).ToUpperInvariant()+"\n"+EncounterDescription(node.type):"Select a connected node to inspect it, then press Enter.");
            Click(v,"Enter Route Node",()=>{if(inspectedNode>=0&&game.Stage.CanSelect(inspectedNode)){int id=inspectedNode;inspectedNode=-1;game.Stage.SelectNode(id);}});
        }

        public static string EncounterDescription(StageNodeType type)
        {
            switch(type)
            {
                case StageNodeType.Shop:return "Spend scraps · Normal repair, Normal resupply and 6 random cards.";
                case StageNodeType.HardBattle:return "3 waves · Choose one reward after all three waves.";
                case StageNodeType.Battle:return "1 wave · Choose one reward after victory.";
                case StageNodeType.Supply:return "Ammo supply · One free card and an optional paid card.";
                case StageNodeType.Repair:return "Hull repair · One free card and an optional paid card.";
                case StageNodeType.Boss:return "Final battle · Defeat the boss to clear the stage.";
                default:return "Unknown encounter · Revealed after entering.";
            }
        }

        string DefeatSummary()=>"ROUND "+game.Stage.CurrentRoundNumber+" / "+game.Stage.Definition.rounds+
            "     ENEMIES DEFEATED "+game.EnemiesDefeated+"     SCORE "+game.Score+
            "\n\n"+RunResources()+"\n\nLOADOUT\nANTI AIR: "+game.Equipment.MachineGun.displayName+
            " · MAIN GUN: "+game.Equipment.Cannon.displayName+" · MORTAR: "+game.Equipment.MortarSlot.displayName;
    }
}
