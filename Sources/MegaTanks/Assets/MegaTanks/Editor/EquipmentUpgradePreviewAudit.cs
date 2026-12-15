using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks.Editor
{
    public static class EquipmentUpgradePreviewAudit
    {
        static StageRewardSaveScope saves;
        static double next;
        static int phase;
        static bool previousOptions;
        static EnterPlayModeOptions options;
        static string oldValue;
        public static void Run()
        {
            saves=new StageRewardSaveScope(PlayerUnlocks.SaveKey);previousOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;next=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;}
        static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.5;
            try
            {
                var game=BattleGame.Instance;
                var screen=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>();
                switch(phase++)
                {
                    case 0:game.UI.OpenEquipment();screen.SelectPart(1);break;
                    case 1:
                        var root=screen.transform.Find("Equipment Design 770x436");
                        var damage=root.Find("Stat atk").GetComponent<CrewBitmapText>();
                        Require(!root.Find("Cost and Feedback").gameObject.activeSelf,"White summary is removed.");
                        var weapon=(WeaponDefinition)screen.Selected;var state=game.Progression.Get(weapon);var stats=game.PreviewWeaponStats(weapon);
                        var expected=ProgressionRules.Damage(PlayerProgression.BaseDamage(weapon),state.Level+1,state.Stars)*(1+stats.damageBonus/100);
                        Require(damage.UpgradeValue==expected.ToString("0.##"),"Damage preview matches next level with stars and bonuses.");
                        foreach(string key in new[]{"hp","accuracy","defense","move_speed","crit_rate"})
                            Require(root.Find("Stat "+key).GetComponent<CrewBitmapText>().UpgradeValue=="","Fixed weapon stats have no upgrade arrow.");
                        Canvas.ForceUpdateCanvases();var mesh=damage.canvasRenderer.GetMesh();bool green=false,white=false;
                        foreach(var c in mesh.colors32){green|=c.g>200&&c.r<100;white|=c.r>200&&c.g>200&&c.b>200;}
                        Require(green&&white,"Current value renders warm white and upgrade arrow/target render green.");
                        oldValue=damage.UpgradeValue;ItemProgressionAudit.Capture(game,"Equipment-Green-Upgrade-Preview");
                        game.Wallet.TryAdd(CurrencyType.Parts,ProgressionRules.LevelCost(state.Level));screen.Upgrade();break;
                    case 2:
                        var updated=screen.transform.Find("Equipment Design 770x436/Stat atk").GetComponent<CrewBitmapText>();
                        Require(updated.Value==oldValue,"Upgrading consumes the previewed next-level value.");
                        Require(updated.UpgradeValue!=oldValue,"Preview refreshes after upgrade.");
                        game.Unlocks.TryUnlock(game.Frontend.inventory.OfType<ArmorDefinition>().First());
                        screen.SelectPart(4);break;
                    case 3:
                        var armor=screen.Selected as ArmorDefinition;
                        Require(armor!=null,"Armor available for preview.");
                        var p=game.Progression.Get(armor);
                        var hp=screen.transform.Find("Equipment Design 770x436/Stat atk").GetComponent<CrewBitmapText>();
                        Require(hp.UpgradeValue==(Mathf.Approximately(armor.HitPoints(p.Level,p.Stars),armor.HitPoints(p.Level+1,p.Stars))?"":armor.HitPoints(p.Level+1,p.Stars).ToString("0.##")),"Armor only previews HP when it changes.");
                        CheckAccessories(game,screen);
                        game.UI.ClosePopup();Debug.Log("EQUIPMENT_UPGRADE_PREVIEW_PASS: weapon and armor previews, accessory stat captions and artwork, and hidden per-level slot.");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void CheckAccessories(BattleGame game,EquipmentHtmlScreen screen)
        {
            var root=screen.transform.Find("Equipment Design 770x436");
            var caption=root.Find("Stat Caption 0").GetComponent<CrewBitmapText>();
            var value=root.Find("Stat atk").GetComponent<CrewBitmapText>();
            var icon=root.Find("Stat Icon atk").GetComponent<Image>();
            var previousIcon=icon.sprite;
            var secondIcon=root.Find("Stat Icon hp").GetComponent<Image>();
            var accessories=game.Frontend.inventory.OfType<AccessoryDefinition>().ToArray();
            foreach(var accessory in accessories)game.Unlocks.TryUnlock(accessory);
            screen.SelectPart(6);
            var candidates=accessories.Where(item=>game.Unlocks.IsUnlocked(item)).ToArray();
            Require(candidates.Length==accessories.Length&&screen.ActivePart==6,"All accessories are available for preview.");
            for(int i=0;i<candidates.Length;i++)
            {
                screen.SelectCandidate(i);
                var accessory=candidates[i];
                Require(screen.Selected==accessory,"Expected accessory selected: "+accessory.name);
                var expected=accessory.bonusType switch
                {
                    AccessoryBonusType.ReloadSpeed => ("RELOAD SPEED %","reload_speed"),
                    AccessoryBonusType.Accuracy => ("ACCURACY %","accuracy"),
                    AccessoryBonusType.Evasion => ("EVASION %","evasion"),
                    AccessoryBonusType.Repair => ("HULL REPAIR %","05_heal"),
                    AccessoryBonusType.CrewRegeneration => ("CREW REGEN %","hp"),
                    AccessoryBonusType.AmmoResupply => ("AMMO RESUPPLY %","ammo"),
                    _ => ("HEAVY DAMAGE REDUCTION %","defense")
                };
                Require(caption.Value==expected.Item1&&icon.sprite!=null&&icon.sprite.name==expected.Item2,"Accessory uses its own stat caption and icon: "+accessory.name);
                Require(!secondIcon.enabled&&root.Find("Stat Caption 1").GetComponent<CrewBitmapText>().Value==""
                    &&root.Find("Stat hp").GetComponent<CrewBitmapText>().Value=="","Per-level icon, caption and value are hidden.");
                Require(!root.Find("Stat Icon accuracy").GetComponent<Image>().enabled,"The accessory level does not display an unrelated combat icon.");
                int level=game.Progression.Get(accessory).Level;
                float current=accessory.Bonus(level),next=accessory.Bonus(level+1);
                Require(value.Value==current.ToString("0.##")+"%"&&value.UpgradeValue==
                    (ProgressionRules.LevelCost(level)>0&&!Mathf.Approximately(current,next)?next.ToString("0.##")+"%":""),"Accessory uses its next-level preview.");
                if(accessory.skillFamily==AccessorySkillFamily.ReconDrone)ItemProgressionAudit.Capture(game,"EquipmentStats-ReconDrone");
            }
            screen.SelectPart(4);
            Require(icon.sprite==previousIcon&&secondIcon.enabled,"Switching away from accessories restores the default stat icons.");
        }
        static void Finish(int code)
        {EditorApplication.update-=Tick;saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previousOptions;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);}
    }
}
