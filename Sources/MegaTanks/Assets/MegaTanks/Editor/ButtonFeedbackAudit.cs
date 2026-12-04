using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace MegaTanks.Editor
{
    public static class ButtonFeedbackAudit
    {
        static StageRewardSaveScope saves;static double next;static int phase;static bool previous;static EnterPlayModeOptions options;
        static Button play;static Vector2 original;
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        public static void Run()
        {
            saves=new StageRewardSaveScope();previous=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;next=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;}
        static PointerEventData Pointer()=>new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.4;
            try
            {
                var game=BattleGame.Instance;var layout=game.UI.GetComponent<UICanvasLayout>();
                switch(phase++)
                {
                    case 0:
                        play=layout.View(UIScreen.Home).Get<Button>("Play");original=((RectTransform)play.transform).anchoredPosition;
                        Require(play.GetComponent<ButtonClickFeedback>()!=null,"Home buttons have feedback.");
                        ExecuteEvents.Execute(play.gameObject,Pointer(),ExecuteEvents.pointerEnterHandler);break;
                    case 1:
                        Require(play.GetComponent<ButtonClickFeedback>().Highlight>.95f,"Hover brightens button.");
                        ItemProgressionAudit.Capture(game,"Buttons-Home-Hover");ExecuteEvents.Execute(play.gameObject,Pointer(),ExecuteEvents.pointerDownHandler);break;
                    case 2:
                        Require(play.GetComponent<ButtonClickFeedback>().Press>.95f,"Pointer down depresses button.");
                        Require(((RectTransform)play.transform).anchoredPosition==original&&!game.Deployed,"Press keeps hit box stable and does not trigger action.");
                        ItemProgressionAudit.Capture(game,"Buttons-Home-Pressed");ExecuteEvents.Execute(play.gameObject,Pointer(),ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(play.gameObject,Pointer(),ExecuteEvents.pointerExitHandler);break;
                    case 3:
                        Require(play.GetComponent<ButtonClickFeedback>().Press<.01f,"Release restores raised face.");game.UI.OpenEquipment();break;
                    case 4:
                        var upgrade=layout.View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>().UpgradeButton;upgrade.interactable=false;
                        Require(upgrade.GetComponent<ButtonClickFeedback>()!=null,"Equipment actions have feedback.");ExecuteEvents.Execute(upgrade.gameObject,Pointer(),ExecuteEvents.pointerDownHandler);break;
                    case 5:
                        var disabled=layout.View(UIScreen.Equipment).GetComponent<EquipmentHtmlScreen>().UpgradeButton.GetComponent<ButtonClickFeedback>();
                        Require(disabled.Disabled&&disabled.Press==0,"Disabled actions stay flat and cannot depress.");
                        ItemProgressionAudit.Capture(game,"Buttons-Equipment-Disabled");game.UI.ClosePopup();ItemProgressionAudit.Press(play);break;
                    case 6:
                        Require(game.Deployed,"Original Play action still works through pointer raycast.");game.SetPaused(true);break;
                    case 7:
                        var resume=layout.View(UIScreen.Pause).Get<Button>("Resume");ExecuteEvents.Execute(resume.gameObject,Pointer(),ExecuteEvents.pointerEnterHandler);ExecuteEvents.Execute(resume.gameObject,Pointer(),ExecuteEvents.pointerDownHandler);break;
                    case 8:
                        ItemProgressionAudit.Capture(game,"Buttons-Pause-Pressed");var button=layout.View(UIScreen.Pause).Get<Button>("Resume");ExecuteEvents.Execute(button.gameObject,Pointer(),ExecuteEvents.pointerUpHandler);
                        ItemProgressionAudit.Press(button);Require(!game.Paused,"Resume retains callback while game time is paused.");game.ReturnHome();
                        Debug.Log("BUTTON_FEEDBACK_PASS: hover, press, release, stable hit boxes, disabled equipment actions, Play and paused-time Resume.");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        static void Finish(int code)
        {EditorApplication.update-=Tick;saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=previous;EditorSettings.enterPlayModeOptions=options;EditorApplication.Exit(code);}
    }
}
