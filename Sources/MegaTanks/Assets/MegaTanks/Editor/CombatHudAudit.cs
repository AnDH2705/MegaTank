using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks.Editor
{
    public static class CombatHudAudit
    {
        static StageRewardSaveScope saves;
        static double since;
        static int phase;
        static float before;
        static float eventX;
        static bool errors;
        public static void Run()
        {
            CombatHudSetup.Apply();saves=new StageRewardSaveScope();
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=State;EditorApplication.isPlaying=true;
        }
        static void State(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            Application.logMessageReceived+=Log;since=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static void Advance(BattleGame game,float seconds) => typeof(StageProgression).GetMethod("Advance",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game.Stage,new object[]{seconds});
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup-since<.6)return;since=EditorApplication.timeSinceStartup;
            try
            {
                var game=BattleGame.Instance;var hud=game.UI.GetComponent<UICanvasLayout>().View(UIScreen.BattleHUD);
                var art=hud.GetComponent<CombatHudPresentation>();
                switch(phase++)
                {
                    case 0:
                        var stage=UnityEngine.Object.Instantiate(game.Stage.Definition);stage.rounds=3;stage.hardBattleWeight=0;
                        game.SelectStage(stage);game.StartBattle();game.SetStance(TankStance.Defensive);StageProgressionAudit.DisableWeapons(game);break;
                    case 1:
                        Require(art!=null&&hud.transform.Find("Stage horizon/Upcoming stops").GetComponent<RectMask2D>()!=null,"Upcoming stops must clip at horizon edges.");
                        var hp=hud.Get<RectTransform>("Hull Anchor");
                        Require(hp.anchoredPosition.x==30 && hp.anchoredPosition.y < -900 && hp.rect.width<650,"Compact HP stays at lower left.");
                        var fill=hud.Get<RectTransform>("Hull Anchor/Hull Bar");
                        var label=hud.Get<RectTransform>("Hull Anchor/Hull");
                        Require(fill.rect.height>=32 && fill.anchoredPosition==label.anchoredPosition && fill.sizeDelta==label.sizeDelta,"HP numbers sit inside the fill.");
                        Require(hud.Get<Text>("cannon Value").text==game.MainGun.Ammo+" / "+game.MainGun.ReserveCapacity,"Cannon reserve is bound to live ammo.");
                        foreach(var key in new[]{"cannon","mg","mortar"})
                        {
                            var ammo=hud.Get<RectTransform>(key+" Value");
                            Require(ammo.anchoredPosition.y<=hp.anchoredPosition.y-hp.rect.height && ammo.anchoredPosition.x+ammo.rect.width<=hp.anchoredPosition.x+hp.rect.width+10,"Ammo below HP "+key);
                        }
                        Require(hud.transform.Find("Hull Anchor/HP plate").GetComponent<CanvasRenderer>()!=null,"HP plate has a renderer.");
                        Require(hud.Get<Text>("Hull Anchor/Hull").color==Color.white,"HP value remains readable.");
                        Require(!hud.Get<Text>("scraps Value").gameObject.activeInHierarchy,"Legacy scrap amount is hidden.");
                        Require(!hud.transform.Find("Stage horizon/Upcoming stops/Stop 4").gameObject.activeSelf,"Distant boss stays outside upcoming window.");
                        VerifyHealthBar(hud);
                        ItemProgressionAudit.Capture(game,"CombatHUD-Battle");
                        StageProgressionAudit.ClearWave(game,false);Advance(game,.01f);
                        before=game.Stage.HudPosition;art.Refresh(game);eventX=((RectTransform)hud.transform.Find("Stage horizon/Upcoming stops/Stop 1")).anchoredPosition.x;break;
                    case 2:
                        Advance(game,.2f);
                        Require(game.Stage.HudPosition>before,"Stage indicator moves with camp approach.");
                        art.Refresh(game);Require(((RectTransform)hud.transform.Find("Stage horizon/Upcoming stops/Stop 1")).anchoredPosition.x<eventX,"Event icons traverse left as the tank travels.");
                        StageProgressionAudit.OpenCampRewards(game);if(game.Rewards.Mode==IntermissionMode.Shop)game.Rewards.LeaveShop();else game.Rewards.ChooseReward(0);
                        Advance(game,.5f);Require(game.Stage.HudPosition>=1.5f,"Departure advances past event.");
                        Advance(game,1f);StageProgressionAudit.DisableWeapons(game);break;
                    case 3:
                        Require(game.Stage.Current.round==1,"HUD changes do not alter encounter flow.");
                        Require(hud.transform.Find("Stage horizon/Upcoming stops/Stop 3/Caption").GetComponent<Text>().text=="BOSS","Boss appears in the final upcoming section.");
                        ItemProgressionAudit.Capture(game,"CombatHUD-BossAhead");
                        ItemProgressionAudit.Press(hud.Get<Button>("Pause"));break;
                    case 4:
                        Require(game.Paused,"Pause button retains behavior.");game.SetPaused(false);
                        StageProgressionAudit.ClearWave(game);game.Rewards.LeaveShop();Advance(game,1f);StageProgressionAudit.DisableWeapons(game);break;
                    case 5:
                        Require(game.Stage.Current.EncounterType==StageNodeType.Boss,"Final boss remains final encounter.");
                        ItemProgressionAudit.Capture(game,"CombatHUD-Boss");
                        StageProgressionAudit.ClearWave(game);Require(game.Stage.Mode==StageMode.Victory,"Boss clear still wins stage.");game.ReturnHome();
                        Require(!errors,"No runtime errors.");Debug.Log("COMBAT_HUD_PASS: clipped upcoming stops, approach/departure movement, live ammo, fixed HP, pause and boss victory.");Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        // Checks generated geometry, because fillAmount alone still changes when a sprite-less Image draws full width.
        internal static void VerifyHealthBar(UIView hud)
        {
            var bar=hud.Get<Image>("Hull Anchor/Hull Bar");
            Require(bar.sprite!=null,"HP fill must retain its flat sprite.");
            Require(bar.type==Image.Type.Filled&&bar.fillMethod==Image.FillMethod.Horizontal&&bar.fillOrigin==0,"HP fills from left to right.");
            var populate=typeof(Image).GetMethod("OnPopulateMesh",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic,null,new[]{typeof(VertexHelper)},null);
            float original=bar.fillAmount;
            var mesh=new Mesh();
            try
            {
                foreach(float fraction in new[]{1f,102f/176f,.25f,0f})
                {
                    bar.fillAmount=fraction;
                    using(var vertices=new VertexHelper())
                    {
                        populate.Invoke(bar,new object[]{vertices});vertices.FillMesh(mesh);
                    }
                    mesh.RecalculateBounds();
                    float expected=bar.rectTransform.rect.width*fraction;
                    Require(fraction==0?mesh.vertexCount==0:Mathf.Abs(mesh.bounds.size.x-expected)<.01f,"Rendered HP width must match remaining HP at "+fraction);
                    Debug.Log("HP_BAR_GEOMETRY: fraction="+fraction+" width="+mesh.bounds.size.x+" expected="+expected);
                }
            }
            finally{bar.fillAmount=original;UnityEngine.Object.DestroyImmediate(mesh);}
        }
        public static void RunHealthBarRendering()
        {
            var root=PrefabUtility.LoadPrefabContents("Assets/MegaTanks/Prefabs/UI/BattleHUD.prefab");
            try
            {
                var hud=root.GetComponent<UIView>();
                root.GetComponent<CombatHudPresentation>().Build(hud,
                    AssetDatabase.LoadAssetAtPath<CanvasUISkin>("Assets/MegaTanks/Data/UI/LayerLabSkin.asset"),
                    AssetDatabase.LoadAssetAtPath<RouteUISkin>("Assets/MegaTanks/Data/UI/RadarRouteSkin.asset"));
                VerifyHealthBar(hud);
                Debug.Log("HP_BAR_RENDERING_PASS: full, 102/176, critical and empty HP draw the correct widths.");
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        static void Finish(int code)
        {EditorApplication.update-=Tick;saves?.Dispose();EditorSettings.enterPlayModeOptionsEnabled=false;EditorApplication.Exit(code);}
    }
}
