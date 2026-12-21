using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class BehaviorCardIconAudit
    {
        static StageRewardSaveScope saves;
        static bool oldEnabled;
        static EnterPlayModeOptions oldOptions;
        public static void Run()
        {
            saves=new StageRewardSaveScope();
            oldEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;
            EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered;
            EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;
            EditorApplication.delayCall+=Check;
        }
        static void Check()
        {
            int code=0;
            try
            {
                var game=BattleGame.Instance;
                var stage=UnityEngine.Object.Instantiate(game.Frontend.stages.Last(s=>s!=null));
                stage.playerOnboarding=false;game.SelectStage(stage);game.StartBattle();
                var catalog=AssetDatabase.LoadAssetAtPath<CardCatalog>(CardDataImporter.CatalogPath);
                var cards=catalog.cards.Where(c=>c.effect==CardEffect.WeaponBehavior).ToArray();
                for(int i=0;i<cards.Length;i+=3)
                {
                    var group=cards.Skip(i).Take(3).ToArray();
                    typeof(CardRewardSystem).GetMethod("OpenReward",BindingFlags.Instance|BindingFlags.NonPublic)
                        .Invoke(game.Rewards,new object[]{1,group});
                    game.UI.SendMessage("LateUpdate");
                    var view=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.Rewards);
                    foreach(var label in view.GetComponentsInChildren<PopupBitmapLabel>())label.SendMessage("LateUpdate");
                    for(int j=0;j<group.Length;j++)
                    {
                        var image=view.Get<UnityEngine.UI.Image>("Card "+(group.Length==1?1:j)+"/Artwork");
                        if(!image.gameObject.activeInHierarchy || image.sprite!=group[j].art || image.sprite.name!=group[j].behavior.ToString())
                            throw new Exception("Wrong legendary artwork displayed: "+group[j].title);
                    }
                    ItemProgressionAudit.Capture(game,"Legendary-Cards-"+(i/3+1));
                }
                Debug.Log("LEGENDARY_CARD_PREVIEW_OK: all ten new icons displayed on actual reward cards.");
            }
            catch(Exception e){Debug.LogException(e);code=1;}
            finally
            {
                saves.Dispose();EditorSettings.enterPlayModeOptionsEnabled=oldEnabled;EditorSettings.enterPlayModeOptions=oldOptions;
                EditorApplication.Exit(code);
            }
        }
    }
}
