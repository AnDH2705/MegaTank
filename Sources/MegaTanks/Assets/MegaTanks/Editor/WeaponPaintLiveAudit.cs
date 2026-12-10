using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class WeaponPaintLiveAudit
    {
        const string Output = "Checks/WeaponPaintLive/";
        static int step;
        static double next, deadline;
        static bool errors;
        static bool priorOptions;
        static EnterPlayModeOptions options;
        static TankDefinition[] tanks;
        static GunDefinition cannon, mg;
        static MortarDefinition mortar;
        static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }

        public static void Run()
        {
            Require(Application.productName == "MegaTanks-PaintValidation", "Run only in the isolated paint-validation project to protect player saves.");
            Directory.CreateDirectory(Output);
            File.WriteAllText(Output+"Result.txt", "RUNNING");
            PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey,"{\"version\":2,\"totalAccountExperience\":13050}");
            PlayerPrefs.SetString(BattleGame.SelectedTankSaveKey,"tank.medium");
            foreach (string slot in new[] { "Cannon", "MachineGun", "Mortar" }) PlayerPrefs.DeleteKey("MegaTanks.Equipment."+slot);
            cannon = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/Cannon.asset");
            mg = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/MegaTanks/Data/Weapons/MachineGun.asset");
            mortar = AssetDatabase.LoadAssetAtPath<MortarDefinition>("Assets/MegaTanks/Data/Weapons/Mortar.asset");
            tanks = new[] { "PlayerTank", "HeavyTank" }.Select(n => AssetDatabase.LoadAssetAtPath<TankDefinition>("Assets/MegaTanks/Data/Tanks/"+n+".asset")).ToArray();
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            priorOptions=EditorSettings.enterPlayModeOptionsEnabled; options=EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled=true; EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged += Entered;
            EditorApplication.isPlaying=true;
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;
            step=0; errors=false; deadline=EditorApplication.timeSinceStartup+60;
            next=EditorApplication.timeSinceStartup+1;
            Application.logMessageReceived+=Log; EditorApplication.update+=Tick;
        }
        static void Log(string message,string trace,LogType type)
        {
            if(type!=LogType.Error&&type!=LogType.Exception)return;
            errors=true; File.AppendAllText(Output+"Errors.txt",message+"\n"+trace+"\n");
        }
        static void Check(TankArtwork art, bool heavy, bool portrait)
        {
            Require(art!=null,"Tank artwork exists");
            Require(art.PaintPalette!=null && art.PaintPalette.name==(heavy?"Blue":"Green"),"Tank owns the correct palette");
            var paints=art.GetComponentsInChildren<WeaponPaintMask>(true);
            Require(paints.Length==(heavy?2:3),"Approved weapon masks are present");
            foreach(var paint in paints)
            {
                var renderer=paint.GetComponent<SpriteRenderer>(); var block=new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
                Require(paint.enabled,"Paint remains enabled in "+(portrait?"Garage":"world")+": "+paint.name);
                if(!renderer.gameObject.activeInHierarchy)
                {
                    Require(renderer.sharedMaterial==paint.unpaintedMaterial,"Hidden parts restore their original material until re-enabled");
                    continue;
                }
                Require(renderer.sharedMaterial==paint.paintMaterial,"Paint material remains bound");
                Require(block.GetTexture("_PaintMask")==paint.mask,"Explicit mask remains bound");
                Require(block.GetColor("_PaintMidtone")==art.PaintPalette.midtone,"Weapon inherits tank palette");
            }
            if(portrait) foreach(var behaviour in art.GetComponentsInChildren<MonoBehaviour>(true))
                if(!(behaviour is WeaponPaintMask))Require(!behaviour.enabled,"Portrait gameplay and animation remain frozen");
            if(heavy) Require(art.GetComponentsInChildren<SpriteRenderer>(true).Single(r=>r.name=="06_main_cannon_barrel").GetComponent<WeaponPaintMask>()==null,"Handmade heavy cannon remains fixed blue");
        }
        static void Portrait(BattleGame game,string name)
        {
            var image=game.UI.CaptureEquipmentTank(game.TankProfile);
            Require(image!=null,"Garage produces a tank portrait");
            var portrait=(GameObject)typeof(CanvasGameUI).GetField("portraitTank",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game.UI);
            Check(portrait.GetComponent<TankArtwork>(),game.TankProfile==tanks[1],true);
            File.WriteAllBytes(Output+name+"-Garage.png",image.EncodeToPNG()); Object.Destroy(image);
        }
        static void World(BattleGame game,string name)
        {
            var camera=game.TankCamera; var target=RenderTexture.GetTemporary(1920,1080,24);
            var previous=camera.targetTexture; var active=RenderTexture.active;
            try
            {
                camera.targetTexture=target; camera.Render(); RenderTexture.active=target;
                var image=new Texture2D(1920,1080,TextureFormat.RGBA32,false);
                image.ReadPixels(new Rect(0,0,1920,1080),0,0); image.Apply();
                File.WriteAllBytes(Output+name+"-World.png",image.EncodeToPNG()); Object.Destroy(image);
            }
            finally { camera.targetTexture=previous; RenderTexture.active=active; RenderTexture.ReleaseTemporary(target); }
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            next=EditorApplication.timeSinceStartup+.5;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Live paint audit timed out");
                var game=BattleGame.Instance; Require(game!=null&&game.UI!=null,"Main game initialized");
                switch(step++)
                {
                    case 0:
                        game.Unlocks.TryUnlock(tanks[1]);
                        Require(game.SelectTank(tanks[0]),"Select medium tank");
                        Require(game.Equipment.Equip(cannon,EquipmentType.Cannon)&&game.Equipment.Equip(mg,EquipmentType.MachineGun)&&game.Equipment.Equip(mortar,EquipmentType.Mortar),"Equip approved stock weapons");
                        game.UI.OpenEquipment(); game.UI.RefreshEquipmentArtwork(); break;
                    case 1:
                        Check(game.Artwork,false,false); Portrait(game,"Medium"); World(game,"Medium");
                        Require(game.SelectTank(tanks[1]),"Switch to heavy tank"); game.UI.RefreshEquipmentArtwork(); break;
                    case 2:
                        Check(game.Artwork,true,false); Portrait(game,"Heavy"); World(game,"Heavy");
                        foreach(var type in new[] {EquipmentType.Cannon,EquipmentType.MachineGun,EquipmentType.Mortar})
                        {
                            var alternative=game.Frontend.inventory.FirstOrDefault(i=>i!=null&&i.Type==type&&i!=cannon&&i!=mg&&i!=mortar);
                            if(alternative==null)continue;
                            game.Unlocks.TryUnlock(alternative); Require(game.Equipment.Equip(alternative,type),"Equip alternate weapon"); game.UI.RefreshEquipmentArtwork();
                        }
                        Require(game.Equipment.Equip(cannon,EquipmentType.Cannon)&&game.Equipment.Equip(mg,EquipmentType.MachineGun)&&game.Equipment.Equip(mortar,EquipmentType.Mortar),"Restore approved stock weapons");
                        game.UI.RefreshEquipmentArtwork(); break;
                    case 3:
                        Check(game.Artwork,true,false); Portrait(game,"Heavy-Reequipped");
                        game.StartBattle(); Require(game.Deployed,"Battle entry succeeds"); break;
                    case 4:
                        Check(game.Artwork,true,false); World(game,"Heavy-Battle");
                        game.ReturnHome(); Require(!game.Deployed,"Return Home succeeds");
                        Check(game.Artwork,true,false);
                        Require(game.SelectTank(tanks[0]),"Switch back to medium"); game.UI.RefreshEquipmentArtwork(); break;
                    case 5:
                        Check(game.Artwork,false,false); Portrait(game,"Medium-Restored");
                        Require(!errors,"No runtime errors"); Finish(true); break;
                }
            }
            catch(Exception e) { File.AppendAllText(Output+"Errors.txt",e+"\n"); Debug.LogException(e); Finish(false); }
        }
        static void Finish(bool success)
        {
            EditorApplication.update-=Tick; Application.logMessageReceived-=Log;
            EditorSettings.enterPlayModeOptionsEnabled=priorOptions; EditorSettings.enterPlayModeOptions=options;
            File.WriteAllText(Output+"Result.txt",success?"PASS: main scene initialization; green medium and blue heavy world/ Garage paint; frozen portrait animation; fixed blue heavy cannon; alternate weapon swaps and stock restoration; battle entry; return Home; medium restoration; no runtime errors. Isolated product profile only.":"FAIL: see Errors.txt");
            Debug.Log(success?"WEAPON_PAINT_LIVE_OK":"WEAPON_PAINT_LIVE_FAILED");
            if(Application.isBatchMode)EditorApplication.Exit(success?0:1); else EditorApplication.isPlaying=false;
        }
    }
}
