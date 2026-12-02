using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
            saves=new StageRewardSaveScope();previousOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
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
                        Canvas.ForceUpdateCanvases();var mesh=damage.canvasRenderer.GetMesh();bool green=false,black=false;
                        foreach(var c in mesh.colors32){green|=c.g>200&&c.r<100;black|=c.r==0&&c.g==0&&c.b==0;}
                        Require(green&&black,"Current value renders black and upgrade arrow/target render green.");
                        oldValue=damage.UpgradeValue;ItemProgressionAudit.Capture(game,"Equipment-Green-Upgrade-Preview");
                        game.Wallet.TryAdd(CurrencyType.Parts,ProgressionRules.LevelCost(state.Level));screen.Upgrade();break;
                    case 2:
                        var updated=screen.transform.Find("Equipment Design 770x436/Stat atk").GetComponent<CrewBitmapText>();
                        Require(updated.Value==oldValue,"Upgrading consumes the previewed next-level value.");
                        Require(updated.UpgradeValue!=oldValue,"Preview refreshes after upgrade.");
                        screen.SelectPart(4);break;
                    case 3:
                        var armor=(ArmorDefinition)screen.Selected;var p=game.Progression.Get(armor);
                        var hp=screen.transform.Find("Equipment Design 770x436/Stat atk").GetComponent<CrewBitmapText>();
                        Require(hp.UpgradeValue==(Mathf.Approximately(armor.HitPoints(p.Level,p.Stars),armor.HitPoints(p.Level+1,p.Stars))?"":armor.HitPoints(p.Level+1,p.Stars).ToString("0.##")),"Armor only previews HP when it changes.");
                        game.UI.ClosePopup();Debug.Log("EQUIPMENT_UPGRADE_PREVIEW_PASS: summary hidden, next-level calculation, green mesh colors, fixed stats, upgrade refresh and armor preview.");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {EditorApplication.update-=Tick;saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previousOptions;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);}
    }
}
