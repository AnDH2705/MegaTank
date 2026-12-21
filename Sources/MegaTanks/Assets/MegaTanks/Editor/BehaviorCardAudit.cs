using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class BehaviorCardAudit
    {
        static StageRewardSaveScope saves;
        static bool oldEnabled;
        static EnterPlayModeOptions oldOptions;
        public static void Run()
        {
            saves=new StageRewardSaveScope(); oldEnabled=EditorSettings.enterPlayModeOptionsEnabled; oldOptions=EditorSettings.enterPlayModeOptions;
            PlayerPrefs.SetString(CanvasGameUI.GarageTutorialSaveKey,"{\"step\":4}");
            EditorSceneManager.OpenScene(MegaTanksSetup.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled=true; EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Entered; EditorApplication.isPlaying=true;
        }
        static void Require(bool condition,string message) { if(!condition) throw new Exception(message); }
        static void CheckVendor(BattleGame game, bool route)
        {
            if(route)game.Rewards.OpenRouteShop();else game.Rewards.OpenForWave(5);
            var offers=game.Rewards.Offers;
            Require(offers.Length==8 && offers.Last().card.rarity==CardRarity.Legendary,"Vendor final slot must be legendary");
            Require(offers.All(o=>o.card.Eligible),"Vendor offered an incompatible or already owned behavior");
            Require(offers.Select(o=>o.card.id).Distinct().Count()==8,"Duplicate vendor cards");
            if(route)Require(offers[0].card.effect==CardEffect.Repair && offers[1].card.effect==CardEffect.Resupply,"Vendor service slots changed");
            game.Rewards.LeaveShop();
        }
        static void Entered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=Entered;
            EditorApplication.delayCall+=Check;
        }
        static void TestPenetration(BattleGame game, WeaponDefinition cannon, CardDefinition[] cards)
        {
            var stage=UnityEngine.Object.Instantiate(game.Frontend.stages.Last(s=>s!=null)); stage.playerOnboarding=false;
            game.SelectStage(stage);game.StartBattle();
            typeof(AutoTurret).GetField("<Definition>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game.MainGun,cannon);
            Require(game.Running,"Combat fixture must be running");
            foreach(var other in UnityEngine.Object.FindObjectsOfType<EnemyEntity>()) { other.enabled=false; if(other.Weapon!=null)other.Weapon.enabled=false; other.transform.position+=Vector3.left*1000; }
            var spawn=typeof(BattleGame).GetMethod("SpawnEnemy",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(EnemyDefinition),typeof(Vector2),typeof(int),typeof(CommandoArtwork)},null);
            var definition=game.EnemyDatabase.Definitions.First(d=>d.kind==EnemyKind.Ground&&!d.melee).Copy();
            definition.baseHealth=2000;definition.armor=definition.evasion=0;definition.artworkPrefab=null;definition.commandoPrefab=null;
            var victims=new EnemyEntity[3];
            for(int i=0;i<3;i++)
            {
                victims[i]=(EnemyEntity)spawn.Invoke(game,new object[]{definition,new Vector2(20+i*4,BattleGame.GroundHeight+1),0,null});
                victims[i].enabled=false;victims[i].Weapon.enabled=false;
            }
            game.ApplyCardEffect(cards.First(c=>c.behavior==CardBehavior.Overpenetration));
            var shell=new GameObject("Penetration test").AddComponent<Projectile2D>();
            shell.Initialize(new Vector2(16,BattleGame.GroundHeight+1),Vector2.right,50,100,Color.white,true,30,0,ProjectileTeam.Player,inheritCannonArt:false,combatStats:new GunStats{accuracy=100});
            shell.ConfigureBehaviorCards(cannon);
            var tick=typeof(Projectile2D).GetMethod("Tick",BindingFlags.Instance|BindingFlags.NonPublic);
            tick.Invoke(shell,new object[]{.3f});
            Require(victims.All(v=>v.Health<2000),"Penetration health results: "+string.Join(",",victims.Select(v=>v.Health.ToString())));
            Require(victims[0].Health<victims[1].Health&&victims[1].Health<victims[2].Health,"Penetration damage must fall per hit");
            game.ReturnHome();UnityEngine.Object.Destroy(stage);
        }
        static void Check()
        {
            int exit=0;
            try
            {
                var game=BattleGame.Instance;
                var catalog=AssetDatabase.LoadAssetAtPath<CardCatalog>(CardDataImporter.CatalogPath);
                var behaviors=catalog.cards.Where(c=>c.effect==CardEffect.WeaponBehavior).ToArray();
                var field=typeof(AutoTurret).GetField("<Definition>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic);
                var old=game.MainGun.Definition;
                var weapons=AssetDatabase.FindAssets("t:WeaponDefinition",new[]{"Assets/MegaTanks/Data/Weapons"}).Select(g=>AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
                foreach(var weapon in weapons.OfType<GunDefinition>())
                {
                    game.Rewards.ResetRun();field.SetValue(game.MainGun,weapon);
                    foreach(var card in behaviors)
                    {
                        // Other actually equipped slots may also make a card eligible.
                        bool compatible=card.compatibleWeapons.Contains(weapon)
                            || (game.IsWeaponSlotOpen(CrewRole.SubGunner)&&card.compatibleWeapons.Contains(game.MachineGun.Definition))
                            || (game.IsWeaponSlotOpen(CrewRole.WeaponSpecialist)&&card.compatibleWeapons.Contains(game.Mortar.IsMissile?(WeaponDefinition)game.Mortar.MissileDefinition:game.Mortar.Definition));
                        Require(card.Eligible==compatible,"Eligibility mismatch for "+card.title+" / "+weapon.name);
                    }
                    for(int i=0;i<100;i++)
                    {
                        foreach(var offer in catalog.RollUniqueCards(8)) Require(offer.Eligible,"Ineligible offer");
                        CheckVendor(game,true);CheckVendor(game,false);
                    }
                }
                var cannon=weapons.First(w=>w.name=="Cannon");field.SetValue(game.MainGun,cannon);game.Rewards.ResetRun();
                var ricochet=behaviors.First(c=>c.behavior==CardBehavior.Ricochet);
                game.ApplyCardEffect(ricochet);
                Require(game.HasBehavior(cannon,CardBehavior.Ricochet)&&!ricochet.Eligible,"Apply and duplicate exclusion");
                CheckVendor(game,true);CheckVendor(game,false);
                var shell=new GameObject("Behavior audit shell").AddComponent<Projectile2D>();
                shell.ConfigureBehaviorCards(cannon);
                var cardMethod=typeof(Projectile2D).GetMethod("Card",BindingFlags.Instance|BindingFlags.NonPublic);
                Require((bool)cardMethod.Invoke(shell,new object[]{CardBehavior.Ricochet}),"Projectile snapshot missing");
                UnityEngine.Object.Destroy(shell.gameObject);
                game.Rewards.ResetRun();Require(!game.HasBehavior(cannon,CardBehavior.Ricochet)&&ricochet.Eligible,"Run reset");
                TestPenetration(game, cannon, behaviors);
                field.SetValue(game.MainGun,old);
                Debug.Log("BEHAVIOR_CARD_AUDIT_OK: all weapon offer combinations, 100 rolls and both vendor paths per weapon, guaranteed final legendary, service slots, unique eligible offers, duplicate exclusion, projectile snapshot and run reset.");
            }
            catch(Exception e) { Debug.LogException(e); exit=1; }
            finally
            {
                saves.Dispose(); EditorSettings.enterPlayModeOptionsEnabled=oldEnabled;EditorSettings.enterPlayModeOptions=oldOptions;
                EditorApplication.Exit(exit);
            }
        }
    }
}
