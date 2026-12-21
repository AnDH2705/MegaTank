using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class GachaAudit
    {
        static readonly string[] Keys={PlayerWallet.DefaultSaveKey,PlayerProgression.DefaultSaveKey,PlayerCrew.DefaultSaveKey,PlayerUnlocks.SaveKey,LocalGachaService.SaveKey,LocalGachaTransaction.JournalKey,StageCompletionRewards.DefaultSaveKey};
        static StageRewardSaveScope scope;
        static bool oldOptions, errors;static EnterPlayModeOptions options;static int phase;static double since;
        static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        static void Reset(){foreach(var key in Keys)PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
        sealed class Models:IDisposable
        {
            public PlayerWallet wallet;public PlayerProgression progression;public PlayerCrew crew;public PlayerUnlocks unlocks;public StageCompletionRewards rewards;public LocalGachaService service;
            public Models(FrontendCatalog catalog,GachaConfig config,IGachaRandom random)
            {
                wallet=new PlayerWallet();crew=new PlayerCrew(catalog.crew);progression=new PlayerProgression(catalog,wallet);
                rewards=new StageCompletionRewards(wallet,crew:crew,progression:progression);
                var loadout=AssetDatabase.LoadAssetAtPath<WeaponLoadout>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:WeaponLoadout",new[]{"Assets/MegaTanks/Data"})[0]));
                unlocks=new PlayerUnlocks(rewards,loadout,catalog,()=>catalog.tanks[0]);crew.Availability=unlocks.IsUnlocked;
                progression.IsAvailable=item=>item is CrewDefinition member?crew.IsAvailable(member):unlocks.IsUnlocked(item);
                service=new LocalGachaService(config,catalog,wallet,progression,unlocks,crew,random);
            }
            public void Dispose(){rewards.Dispose();}
        }
        static void ModelChecks()
        {
            GachaRuleChecks.Run();
            var real=AssetDatabase.LoadAssetAtPath<FrontendCatalog>("Assets/MegaTanks/Data/UI/Frontend.asset");
            var liveConfig=JsonUtility.FromJson<GachaConfig>(Resources.Load<TextAsset>("GachaConfig").text);liveConfig.Validate();
            Check(real.inventory.All(i=>liveConfig.banners.First(b=>b.gachaId=="equipment").units.Any(u=>u.id==LocalGachaService.UnitId(i)&&u.rarity==i.rarity)),"Every equipment banner rarity matches its definition");
            Check(liveConfig.banners.First(b=>b.gachaId=="equipment").units.Length==real.inventory.Length,"Every equipment is in the banner");
            var realCrew=liveConfig.banners.First(b=>b.gachaId=="crew").units;
            Check(realCrew.Length==real.crew.members.Length&&real.crew.members.All(member=>realCrew.Any(unit=>
                unit.id==LocalGachaService.UnitId(member)&&unit.rarity==member.rarity&&unit.classId==member.role.ToString())),
                "Crew banner roles and rarities match their definitions");
            Reset();
            using(var actual=new Models(real,liveConfig,new GachaRuleChecks.Scripted(.95,0,.99,0)))
            {
                var flint=real.crew.members.Single(member=>member.id=="flint");
                var sable=real.crew.members.Single(member=>member.id=="sable");
                Check(!actual.crew.IsAvailable(flint)&&!actual.crew.IsAvailable(sable),"New variants start unowned");
                actual.wallet.TryAdd(CurrencyType.Gems,400);
                Check(actual.service.TryRoll("crew",1,out var epicRoll)&&epicRoll[0].unit&&epicRoll[0].unitId=="crew:flint"
                    &&actual.crew.Equip(flint,(int)flint.role),"An Epic unit roll recruits the correct variant");
                Check(!actual.crew.IsAvailable(sable),"Recruiting Flint does not unlock Sable");
                Check(actual.service.TryRoll("crew",1,out var legendaryRoll)&&legendaryRoll[0].unit&&legendaryRoll[0].unitId=="crew:sable"
                    &&actual.crew.Equip(sable,(int)sable.role),"A Legendary unit roll recruits the correct variant");
                var restored=new PlayerCrew(real.crew);
                Check(restored.IsAvailable(flint)&&restored.IsAvailable(sable)&&restored.Get(CrewRole.Gunner)==sable,
                    "Both variants stay recruited and the active choice survives reload");
            }
            var gun=ScriptableObject.CreateInstance<GunDefinition>();gun.id="gacha-audit-rare";gun.displayName="Temporary Rare";
            var epic=ScriptableObject.CreateInstance<GunDefinition>();epic.id="gacha-audit-epic";epic.rarity=UnitRarity.Epic;
            var legendary=ScriptableObject.CreateInstance<GunDefinition>();legendary.id="gacha-audit-legendary";legendary.rarity=UnitRarity.Legendary;
            var member=ScriptableObject.CreateInstance<CrewDefinition>();member.id="gacha-audit-crew";member.role=CrewRole.Commando;member.requiresRescue=true;
            var crewCatalog=Object.Instantiate(real.crew);crewCatalog.members=real.crew.members.Concat(new[]{member}).ToArray();
            var catalog=Object.Instantiate(real);catalog.inventory=real.inventory.Concat(new EquipmentDefinition[]{gun,epic,legendary}).ToArray();catalog.crew=crewCatalog;
            var config=JsonUtility.FromJson<GachaConfig>(JsonUtility.ToJson(liveConfig));
            config.banners=new[]{new GachaBanner{id="equipment-test",gachaId="equipment",classes=new[]{"MachineGun"},units=new[]{new GachaUnit{id=LocalGachaService.UnitId(gun),classId="MachineGun",rarity=UnitRarity.Rare}}},
                new GachaBanner{id="crew-test",gachaId="crew",classes=new[]{"Commando"},units=new[]{new GachaUnit{id=LocalGachaService.UnitId(member),classId="Commando",rarity=UnitRarity.Rare}}}};
            try
            {
                Reset();using(var m=new Models(catalog,config,new GachaRuleChecks.Scripted(.99,0)))
                {
                    string before=PlayerPrefs.GetString(LocalGachaService.SaveKey,"");
                    Check(!m.service.TryRoll("equipment",10,out _)&&m.wallet.Gems==0&&PlayerPrefs.GetString(LocalGachaService.SaveKey,"")==before,"Insufficient gems changes nothing");
                    m.wallet.TryAdd(CurrencyType.Gems,10000);int events=0;m.wallet.Changed+=()=>{events++;Check(m.progression.Get(gun).Fragments==180&&m.unlocks.IsUnlocked(gun),"Events only observe committed multi results");};
                    Check(m.service.TryRoll("equipment",10,out var results)&&results.Length==10&&m.wallet.Gems==8200,"x10 deducts 1800 once");
                    Check(events==1&&results[0].unit&&!results[0].duplicate&&results.Skip(1).All(r=>r.duplicate&&r.fragments==20)&&m.progression.Get(gun).Fragments==180,"In-batch duplicate conversion grants 20");
                    Check(m.service.State("crew").rollIndex==0&&m.service.State("equipment").rollIndex==10,"Separate gacha state");
                }
                using(var m=new Models(catalog,config,new GachaRuleChecks.Scripted(.99,0)))
                {
                    Check(m.wallet.Gems==8200&&m.unlocks.IsUnlocked(gun)&&m.progression.Get(gun).Fragments==180&&m.service.State("equipment").rollIndex==10,"Restart retains balances ownership fragments and pity");
                    Check(m.service.TryRoll("crew",1,out var r)&&!r[0].duplicate&&m.crew.IsAvailable(member)&&m.unlocks.IsUnlocked(member)&&m.wallet.Gems==8000,"Full crew reward unlocks rescue and level gates");
                    Check(m.service.TryRoll("crew",1,out r)&&r[0].duplicate&&m.progression.Get(member).Fragments==20&&m.wallet.Gems==7800,"Crew duplicates and single cost");
                    Check(!m.service.TryUnlock(member)&&m.progression.Get(member).Fragments==20,"Owned units never spend fragments on unlock");
                }
                Reset();using(var m=new Models(catalog,config,new GachaRuleChecks.Scripted(0)))
                {
                    m.progression.TryGrantFragments(gun,19);Check(!m.service.TryUnlock(gun),"19 fragments cannot unlock");
                    m.progression.TryGrantFragments(gun,6);Check(m.service.TryUnlock(gun)&&m.unlocks.IsUnlocked(gun)&&m.progression.Get(gun).Fragments==5,"Unlock consumes 20 and retains excess");
                    m.progression.TryGrantFragments(member,20);Check(m.service.TryUnlock(member)&&m.crew.IsAvailable(member)&&m.progression.Get(member).Fragments==0,"Crew fragment unlock persists ownership");
                    Check(m.progression.TryGrantFragments(epic,20)&&m.service.TryUnlock(epic)&&m.progression.Get(epic).Fragments==0,"Epic unlock cost remains 20");
                    Check(m.progression.TryGrantFragments(legendary,20)&&m.service.TryUnlock(legendary)&&m.progression.Get(legendary).Fragments==0,"Legendary unlock cost remains 20");
                }
                Reset();using(var m=new Models(catalog,config,new GachaRuleChecks.Scripted(0)))
                {
                    m.wallet.TryAdd(CurrencyType.Gems,1800);m.progression.TryGrantFragments(gun,int.MaxValue);
                    string p=PlayerPrefs.GetString(PlayerProgression.DefaultSaveKey);bool failed=false;
                    try{m.service.TryRoll("equipment",10,out _);}catch(InvalidOperationException){failed=true;}
                    Check(failed&&m.wallet.Gems==1800&&m.service.State("equipment").rollIndex==0&&PlayerPrefs.GetString(PlayerProgression.DefaultSaveKey)==p&&!PlayerPrefs.HasKey(LocalGachaTransaction.JournalKey),"Invalid reward aborts whole multi before spending");
                }
                Reset();using(var m=new Models(catalog,config,new GachaRuleChecks.Scripted(0)))
                {
                    m.wallet.TryAdd(CurrencyType.Gems,200);
                    PlayerPrefs.SetString(LocalGachaTransaction.JournalKey,"{\"entries\":[{\"key\":\""+PlayerWallet.DefaultSaveKey+"\",\"value\":\"{\\\"parts\\\":0,\\\"petFood\\\":0,\\\"gems\\\":0}\"},{\"key\":\""+PlayerUnlocks.SaveKey+"\",\"value\":\"{\\\"items\\\":[\\\"weapon:"+gun.id+"\\\"]}\"}]}");PlayerPrefs.Save();
                    LocalGachaTransaction.Recover();LocalGachaTransaction.Recover();
                    Check(new PlayerWallet().Gems==0&&!PlayerPrefs.HasKey(LocalGachaTransaction.JournalKey),"Interrupted save replays idempotently");
                }
                Reset();GachaResult[] multiResults;
                using(var m=new Models(catalog,config,new SeededGachaRandom(883)))
                {m.wallet.TryAdd(CurrencyType.Gems,10000);Check(m.service.TryRoll("equipment",10,out multiResults),"Seeded multi purchase");}
                Reset();using(var m=new Models(catalog,config,new SeededGachaRandom(883)))
                {
                    m.wallet.TryAdd(CurrencyType.Gems,10000);
                    for(int i=0;i<10;i++){Check(m.service.TryRoll("equipment",1,out var single),"Seeded single purchase");Check(JsonUtility.ToJson(single[0])==JsonUtility.ToJson(multiResults[i]),"Multi equals ten sequential singles including duplicates and state");}
                    Check(m.wallet.Gems==8000,"Ten single prices are independent of multi discount");
                }
                Debug.Log("GACHA_MODEL_PASS costs duplicates persistence fragment-unlocks atomic-failure recovery");
            }
            finally{Object.DestroyImmediate(catalog);Object.DestroyImmediate(crewCatalog);Object.DestroyImmediate(gun);Object.DestroyImmediate(epic);Object.DestroyImmediate(legendary);Object.DestroyImmediate(member);}
        }
        [MenuItem("MegaTanks/Gacha/Validate Models")]
        public static void ValidateModels()
        {
            using (var saves = new StageRewardSaveScope(PlayerUnlocks.SaveKey, LocalGachaService.SaveKey, LocalGachaTransaction.JournalKey))
                ModelChecks();
        }
        [MenuItem("MegaTanks/Gacha/Run Audit")]
        public static void Run()
        {
            try
            {
                scope=new StageRewardSaveScope(PlayerUnlocks.SaveKey,LocalGachaService.SaveKey,LocalGachaTransaction.JournalKey);
                oldOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
                ModelChecks();Reset();
                new PlayerWallet().TryAdd(CurrencyType.Gems,10000);
                PlayerPrefs.SetString(StageCompletionRewards.DefaultSaveKey,"{\"version\":2,\"totalAccountExperience\":13050,\"clearedStages\":[1,2,3,4,5,6]}");
                PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey,"{\"step\":4}");
                PlayerPrefs.SetString(CanvasGameUI.HomeFeatureSaveKey,"{\"techUnlocked\":true,\"suppliesUnlocked\":true,\"tech\":4,\"supply\":7}");PlayerPrefs.Save();
                EditorSceneManager.OpenScene("Assets/MegaTanks/Scenes/MainBattle.unity");
                oldOptions=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;
                EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
                Application.logMessageReceived+=Log;EditorApplication.playModeStateChanged+=State;EditorApplication.isPlaying=true;
            }
            catch(Exception e){Debug.LogException(e);Finish(1);}
        }
        static void State(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode){phase=0;openingCaptured=false;since=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}}
        static void Log(string m,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)errors=true;}
        static EquipmentDefinition uiEquipment;
        static CrewDefinition uiCrew;
        static int uiEquipmentFragments, uiCrewFragments;
        static bool openingCaptured;
        [Serializable] sealed class RollHistory { public GachaResult[] recentRolls; }

        static void CheckWishlistHidden(GachaScreen screen)
        {
            Check(!screen.wishlistStatus.gameObject.activeInHierarchy
                && screen.wishButtons.All(button => !button.gameObject.activeInHierarchy)
                && screen.pity.gameObject.activeInHierarchy && screen.dropRates.gameObject.activeInHierarchy,
                "Wishlist is hidden, pity is visible, and drop rates are accessible");
        }

        static void CheckRewardCards(GachaScreen screen, int count)
        {
            var history = JsonUtility.FromJson<RollHistory>(PlayerPrefs.GetString(LocalGachaService.SaveKey)).recentRolls;
            for (int i = 0; i < count; i++)
            {
                var result = history[history.Length - count + i];
                Check(screen.unitFrames[i].enabled == result.unit && screen.shardFrames[i].enabled != result.unit
                    && screen.shardBackings[i].enabled != result.unit,
                    "Reward art follows the rolled outcome, including units converted to fragments");
            }
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup-since<1)return;
            since=EditorApplication.timeSinceStartup;
            try
            {
                var game=Object.FindObjectOfType<BattleGame>();var screen=Object.FindObjectOfType<GachaScreen>();
                switch(phase++)
                {
                    case 0:
                        Check(game!=null&&screen!=null,"Game and gacha screen created");ItemProgressionAudit.Press(screen.launcher);Check(screen.IsOpen,"Supplies launcher opens screen");CheckWishlistHidden(screen);Capture("case-home");break;
                    case 1:
                        ItemProgressionAudit.Press(screen.multi);Check(screen.caseReveal.IsOpen&&screen.caseReveal.Playing,"Paid roll starts crate animation");screen.Roll(10);Check(game.Wallet.Gems==8200&&screen.rewardLabels.All(l=>!string.IsNullOrEmpty(l.text)),"x10 UI results");break;
                    case 2:
                        if(screen.caseReveal.Playing){if(!openingCaptured){Capture("case-opening");openingCaptured=true;}phase--;return;}
                        CheckRewardCards(screen, 10);
                        Capture("equipment");ItemProgressionAudit.Press(screen.caseReveal.continueButton);ItemProgressionAudit.Press(screen.crewTab);CheckWishlistHidden(screen);ItemProgressionAudit.Press(screen.single);Check(game.Wallet.Gems==8000,"Crew single UI cost");break;
                    case 3:
                        if(screen.caseReveal.Playing){ItemProgressionAudit.Press(screen.caseReveal.skip);Check(game.Wallet.Gems==8000,"Skip does not buy another reward");phase--;return;}
                        CheckRewardCards(screen, 1);
                        Capture("crew");ItemProgressionAudit.Press(screen.caseReveal.continueButton);ItemProgressionAudit.Press(screen.close);Check(!screen.IsOpen,"Close gacha screen");
                        uiEquipment=game.Frontend.inventory.First(i=>!game.Gacha.IsOwned(i));uiEquipmentFragments=game.Progression.Get(uiEquipment).Fragments;game.Progression.TryGrantFragments(uiEquipment,20);game.UI.OpenEquipment();
                        var equipment=Object.FindObjectOfType<EquipmentHtmlScreen>();
                        int part=uiEquipment.Type==EquipmentType.MachineGun?0:uiEquipment.Type==EquipmentType.Cannon?1:uiEquipment.Type==EquipmentType.Mortar?2:uiEquipment.Type==EquipmentType.Armor?4:6;
                        equipment.SelectPart(part);
                        Check(equipment.VisibleCount==game.Frontend.inventory.Count(i=>i!=null&&i.Type==uiEquipment.Type&&game.Unlocks.IsUnlocked(i))
                            &&equipment.Selected!=uiEquipment,"Garage hides locked equipment with enough fragments to unlock");
                        game.UI.ClosePopup();ItemProgressionAudit.Press(screen.launcher);ItemProgressionAudit.Press(screen.equipmentTab);
                        Check(screen.unlockEquipment.gameObject.activeInHierarchy,"Supplies exposes the equipment fragment unlock");
                        Capture("equipment-unlock");break;
                    case 4:
                        ItemProgressionAudit.Press(screen.unlockEquipment);
                        Check(game.Gacha.IsOwned(uiEquipment)&&game.Progression.Get(uiEquipment).Stars==0&&game.Progression.Get(uiEquipment).Fragments==uiEquipmentFragments,"Equipment UI unlock consumes 20 without star upgrade");
                        ItemProgressionAudit.Press(screen.close);game.UI.OpenEquipment();
                        var equipmentScreen=Object.FindObjectOfType<EquipmentHtmlScreen>();
                        equipmentScreen.SelectPart(uiEquipment.Type==EquipmentType.MachineGun?0:uiEquipment.Type==EquipmentType.Cannon?1:uiEquipment.Type==EquipmentType.Mortar?2:uiEquipment.Type==EquipmentType.Armor?4:6);
                        var owned=game.Frontend.inventory.Where(i=>i!=null&&i.Type==uiEquipment.Type&&game.Unlocks.IsUnlocked(i)).ToArray();
                        equipmentScreen.SelectCandidate(Array.IndexOf(owned,uiEquipment));
                        Check(equipmentScreen.Selected==uiEquipment,"Newly unlocked equipment appears in the Garage");game.UI.ClosePopup();
                        uiCrew=game.Frontend.crew.members.First(m=>!game.Crew.IsAvailable(m));uiCrewFragments=game.Progression.Get(uiCrew).Fragments;game.Progression.TryGrantFragments(uiCrew,20);game.UI.OpenPopup("Crew");
                        var crewScreen=Object.FindObjectOfType<CrewHtmlScreen>();crewScreen.SelectStation(uiCrew.role);crewScreen.SelectCandidate(Array.IndexOf(game.Frontend.crew.members.Where(m=>m.role==uiCrew.role).ToArray(),uiCrew));break;
                    case 5:
                        ItemProgressionAudit.Press(Object.FindObjectOfType<CrewHtmlScreen>().ascend);
                        Check(game.Crew.IsAvailable(uiCrew)&&game.Progression.Get(uiCrew).Stars==0&&game.Progression.Get(uiCrew).Fragments==uiCrewFragments,"Crew UI unlock consumes 20");game.UI.ClosePopup();
                        CheckEditorUnlockAll(game);
                        Check(!errors,"No runtime errors");Debug.Log("GACHA_UI_PASS");Finish(0);break;
                }
            }
            catch(Exception e){Debug.LogException(e);Finish(1);}
        }
        static void CheckEditorUnlockAll(BattleGame game)
        {
            var catalog = game.Frontend;
            int gems = game.Wallet.Gems;
            game.Gacha.UnlockAllForEditor(catalog.tanks);
            var savedUnlocks = new PlayerUnlocks(game.StageRewards, game.StartingLoadout, catalog, () => game.TankProfile);
            var savedCrew = new PlayerCrew(catalog.crew);

            Check(catalog.inventory.Where(item => item != null).All(item =>
                game.Unlocks.IsUnlocked(item) && savedUnlocks.IsUnlocked(item)), "Editor cheat unlocks and saves all equipment");
            Check(catalog.tanks.Where(tank => tank != null).All(tank =>
                game.Unlocks.IsUnlocked(tank) && savedUnlocks.IsUnlocked(tank)), "Editor cheat unlocks and saves all tanks");
            Check(catalog.crew.members.Where(member => member != null).All(member =>
                game.Crew.IsAvailable(member) && savedCrew.IsAvailable(member) && savedUnlocks.IsUnlocked(member)),
                "Editor cheat unlocks and saves all crew");
            Check(game.Wallet.Gems == gems, "Editor cheat does not spend Gems");
            Debug.Log("GACHA_EDITOR_UNLOCK_ALL_PASS");
        }

        static void Capture(string name)
        {
            Directory.CreateDirectory("Checks/Gacha");var game=Object.FindObjectOfType<BattleGame>();
            var canvas=game.UI.GetComponent<Canvas>();var camera=game.TankCamera;var target=RenderTexture.GetTemporary(1920,1080,24);
            var previous=camera.targetTexture;var active=RenderTexture.active;var mode=canvas.renderMode;var world=canvas.worldCamera;float plane=canvas.planeDistance;
            var safe=game.UI.GetComponent<UICanvasLayout>().safeArea;var scale=safe.localScale;var position=safe.anchoredPosition;
            try
            {
                camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                safe.localScale=Vector3.one;safe.anchoredPosition=Vector2.zero;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
                File.WriteAllBytes("Checks/Gacha/"+name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
            }
            finally{camera.targetTexture=previous;RenderTexture.active=active;canvas.renderMode=mode;canvas.worldCamera=world;canvas.planeDistance=plane;safe.localScale=scale;safe.anchoredPosition=position;RenderTexture.ReleaseTemporary(target);}
        }
        static void Finish(int code)
        {
            EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=State;Application.logMessageReceived-=Log;
            if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;
            EditorSettings.enterPlayModeOptionsEnabled=oldOptions;EditorSettings.enterPlayModeOptions=options;
            scope?.Dispose();scope=null;EditorApplication.Exit(code);
        }
    }
}
