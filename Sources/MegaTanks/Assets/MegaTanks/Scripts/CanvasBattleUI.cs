using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    public sealed partial class CanvasGameUI
    {
        readonly List<UIView> damagePool=new List<UIView>();
        UIView campCards;
        CombatHudPresentation hudPresentation;
        Text mortarTitle;
        (bool deployed, StageMode mode, bool? paid, bool paused, bool defeated, IntermissionMode rewards,
            int scraps, int? node, bool freeClaimed, bool paidPurchased, CardOffer[] offers, int purchases, int buyableOffers)? screenState;
        (int round, int rounds, int level, int enemies)? roundDisplay;
        (StageMode mode, string camp, bool rewards, string message, StageNodeType? encounter, int wave, int waves)? encounterDisplay;
        int? displayedScore, displayedScraps;
        (int current, int maximum)? hullDisplay;
        readonly UIScreen[] encounterScreens={UIScreen.Pause,UIScreen.Defeat,UIScreen.Victory,UIScreen.Rewards,UIScreen.Shop,UIScreen.Service,UIScreen.Reveal,UIScreen.WaveBreak,UIScreen.Route};
        void BindHud()
        {
            var v=View(UIScreen.BattleHUD);v.Get<BattlefieldPanInput>("Battlefield Pan Surface").cameraPan=game.CameraPan;
            Click(v,"Pause",()=>game.SetPaused(!game.Paused));
            mgCounter=new AmmoCounter(v,"mg",CrewRole.SubGunner);
            cannonCounter=new AmmoCounter(v,"cannon",CrewRole.Gunner);
            mortarCounter=new AmmoCounter(v,"mortar",CrewRole.WeaponSpecialist);
            mortarTitle=v.Get<Text>("mortar Title");
            hudPresentation=v.GetComponent<CombatHudPresentation>();
            if(hudPresentation!=null)hudPresentation.Build(v,skin,routeSkin);
        }
        void UpdateHud()
        {
            hudPresentation?.TickResourceGains(game,Time.unscaledDeltaTime);
            var v=View(UIScreen.BattleHUD);
            Counter(mgCounter, game.MachineGun.Ammo, game.MachineGun.ReserveCapacity);
            Counter(cannonCounter, game.MainGun.Ammo, game.MainGun.ReserveCapacity);
            Counter(mortarCounter, game.Mortar.Ammo, game.Mortar.Stats.reserveCapacity);
            var special = game.Mortar.MissileDefinition;
            mortarTitle.text = special == null ? "MORTAR SHELLS" : special.stats.fireMode switch
            {
                GunFireMode.IncendiaryRocket => "INCENDIARY ROCKETS",
                GunFireMode.Thunderstorm => "STORM BEACONS",
                _ => special.stats.preferredTarget == EnemyKind.Ground ? "AT MISSILES" : "AA MISSILES"
            };
            if(hudPresentation!=null){hudPresentation.Refresh(game);return;}

            var stage=game.Stage;
            var round=(round:(stage.Current?.round??0)+1, rounds:game.OnboardingActive ? stage.Definition.OnboardingRounds : stage.Definition.rounds,
                level:game.TankLevel, enemies:game.EnemyCount);
            if(roundDisplay!=round){roundDisplay=round;Text(v,"Round",$"ROUND {round.round} / {round.rounds}    TANK LV {round.level}    {round.enemies} HOSTILES");}
            var encounter=(mode:stage.Mode, camp:stage.CampName, rewards:game.Rewards.IsOpen, message:stage.EventMessage,
                type:stage.Current?.EncounterType, wave:stage.EncounterWave, waves:stage.EncounterWaves);
            if(encounterDisplay!=encounter)
            {
                encounterDisplay=encounter;
                Text(v,"Encounter",encounter.mode==StageMode.ApproachingEvent ? "APPROACHING "+encounter.camp
                    : encounter.rewards ? encounter.camp
                    : encounter.mode==StageMode.ResolvingEvent ? encounter.message
                    : encounter.mode==StageMode.Advancing ? "ADVANCING"
                    : encounter.type.HasValue ? $"{StageNodeIcons.Name(encounter.type.Value).ToUpperInvariant()} / WAVE {encounter.wave} OF {encounter.waves}" : "");
            }
            if(displayedScore!=game.Score){displayedScore=game.Score;Text(v,"Score",game.Score.ToString("000000")+" PTS");}
            if(displayedScraps!=game.Rewards.Scraps){displayedScraps=game.Rewards.Scraps;Text(v,"scraps Value",game.Rewards.Scraps.ToString("N0"));}
            var hull=(current:Mathf.CeilToInt(game.Hull), maximum:Mathf.CeilToInt(game.MaxHull));
            if(hullDisplay!=hull){hullDisplay=hull;Text(v,"Hull Anchor/Hull",$"HULL  {hull.current} / {hull.maximum}");}
            var bar=v.Get<Image>("Hull Anchor/Hull Bar");bar.fillAmount=game.MaxHull>0?Mathf.Clamp01(game.Hull/game.MaxHull):0;
            bar.color=bar.fillAmount<=.3f?layout.criticalHull:bar.fillAmount<=.6f?layout.hurtHull:layout.healthyHull;
            float tankBottom=game.Artwork.transform.position.y-102f/180*game.Artwork.transform.lossyScale.y;
            var at=ScreenPoint(game.TankCamera.WorldToScreenPoint(new Vector3(game.Artwork.transform.position.x+layout.hullOffset.x,tankBottom+layout.hullOffset.y,0)));
            var anchor=v.Get<RectTransform>("Hull Anchor");anchor.anchoredPosition=new Vector2(at.x,-at.y);
            var p=game.TankCamera.WorldToViewportPoint(game.Artwork.transform.position);anchor.gameObject.SetActive(p.z>0&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1);
        }
        void Counter(AmmoCounter counter, int amount, int capacity)
        {
            int actual=amount;
            string key=counter.Role==CrewRole.Gunner?"cannon":counter.Role==CrewRole.SubGunner?"mg":"mortar";
            if(hudPresentation!=null)amount=hudPresentation.PresentedResource(game,key,amount);
            bool open = game.IsWeaponSlotOpen(counter.Role);
            bool manned = open && game.IsWeaponManned(counter.Role);
            var state=(open,manned,amount,capacity);
            if(counter.Displayed!=state)
            {
                counter.Displayed=state;
                counter.Value.text=!open ? "-" : $"{amount} / {capacity}";
                if(hudPresentation!=null)counter.Value.color=!open||amount<=0 ? new Color(.6f,.62f,.64f)
                    : capacity>0&&amount/(float)capacity<=.2f ? CombatHudPresentation.Gold : Color.white;
                counter.Bar.fillAmount=open&&capacity>0 ? Mathf.Clamp01((float)amount/capacity) : 0;
                counter.Bar.color=!open ? Color.gray : amount<=0 ? layout.criticalHull
                    : capacity>0&&amount/(float)capacity<=.2f ? layout.hurtHull : layout.healthyHull;
            }
            if(manned)UpdateAmmoWarning(counter,actual,capacity);
            else
            {
                counter.Status.text=open ? "UNMANNED" : "LOCKED";
                counter.Status.color=layout.hurtHull;
                counter.Alert.SetActive(false);
            }
        }
        Vector2 ScreenPoint(Vector3 p){RectTransformUtility.ScreenPointToLocalPointInRectangle(root,p,null,out var local);return new Vector2(local.x+960,540-local.y);}
        void LateUpdate()
        {
            if(game==null)return;if(lastSafe!=Screen.safeArea||lastSize!=new Vector2(Screen.width,Screen.height))FitSafeArea();
            if(Time.unscaledTime>=audioSaveAt)SaveAudioAdjustments();
            if(Input.GetKeyDown(KeyCode.Escape)){if(popup!="")ClosePopup();else if(game.Deployed)game.SetPaused(!game.Paused);}
            Refresh();if(game.Deployed){UpdateHud();UpdateDamage();}
            else hudPresentation?.RefreshHomeUpgradeReveal(game);
            RefreshHomeGuides();
        }
        void Refresh()
        {
            View(UIScreen.Home).gameObject.SetActive(!game.Deployed);View(UIScreen.BattleHUD).gameObject.SetActive(game.Deployed);
            layout.damageLayer.gameObject.SetActive(game.Deployed&&game.Stage.Mode==StageMode.Combat&&!game.Rewards.IsOpen);
            var stage=game.Stage;
            var offers=game.Rewards.Offers;
            int purchases=0;
            if(game.Rewards.IsOpen)foreach(var offer in offers)if(offer.purchased)purchases++;
            int buyableOffers=0;
            if(game.Rewards.Mode==IntermissionMode.Shop)
                for(int i=0;i<offers.Length;i++)if(game.Rewards.CanBuy(i))buyableOffers|=1<<i;
            var state=game.Deployed
                ? (true,stage.Mode,game.StageRewards.LastReceipt?.paid,game.Paused,game.Hull<=0,game.Rewards.Mode,
                    game.Rewards.IsOpen||stage.Mode==StageMode.Service||stage.Mode==StageMode.Map ? game.Rewards.Scraps : 0,
                    stage.Current?.id,stage.FreeClaimed,stage.PaidPurchased,offers,purchases,buyableOffers)
                : default;
            if(screenState==state)return;screenState=state;foreach(var s in encounterScreens)View(s).gameObject.SetActive(false);
            if(campCards!=null)campCards.gameObject.SetActive(false);
            if (!game.Deployed)
            {
                RefreshHomeAccount();
                return;
            }
            if(game.Rewards.IsOpen){DrawRewards();return;}
            if(game.Hull<=0){Result(UIScreen.Defeat,DefeatSummary());return;}
            if(game.Paused)
            {
                var v=Show(UIScreen.Pause);Click(v,"Resume",()=>game.SetPaused(false));Click(v,"Battle Settings",()=>OpenPopup("Settings"));Click(v,"Return Home",ConfirmHome);return;
            }
            switch(game.Stage.Mode)
            {
                case StageMode.Map:DrawMap();break;
                case StageMode.Service:DrawService();break;
                case StageMode.Reveal:var v=Show(UIScreen.Reveal);Text(v,"Reveal Type",StageNodeIcons.Name(game.Stage.Current.EncounterType).ToUpperInvariant());Click(v,"Enter Node",()=>game.Stage.ContinueReveal());break;
                case StageMode.Victory:Result(UIScreen.Victory,game.Stage.Definition.stageName+" cleared.\n"+game.Score+" POINTS / "+game.Wave+" WAVES");break;
            }
        }
        UIView Show(UIScreen screen){var v=View(screen);v.gameObject.SetActive(true);return v;}
        void Result(UIScreen screen,string detail)
        {
            var v=Show(screen);Text(v,"Result Detail",detail);
            bool returnHomeOnly = screen == UIScreen.Victory && (game.Stage.Definition.playerOnboarding || RequiresHomeTutorialAfterVictory);
            Active(v,"Play Again",!returnHomeOnly);
            v.Get<Button>("Play Again").interactable=!returnHomeOnly;
            Click(v,"Play Again",()=>{if(!returnHomeOnly)game.StartBattle();});
            Click(v,"Result Home",()=>game.ReturnHome());
            if(screen==UIScreen.Victory)DrawStageCompletionRewards();
            if(screen==UIScreen.Defeat){Active(v,"Result Garage",GarageAndCrewUnlocked);Click(v,"Result Garage",()=>{game.ReturnHome();screenState=null;Refresh();OpenEquipment();});}
        }
        void DrawRewards()
        {
            bool shop=game.Rewards.Mode==IntermissionMode.Shop;
            bool service=game.Stage.Mode==StageMode.Event;
            var v=service?ShowCampCards():Show(shop?UIScreen.Shop:UIScreen.Rewards);
            Text(v,"Screen Title",shop?"VENDOR TENT":service?game.Stage.CampType.ToString().ToUpperInvariant()+" TENT":"UPGRADE TENT");
            if(!service)Text(v,"Reward Caption",shop?game.Rewards.Scraps+" SCRAPS":game.OnboardingActive?"Increase your main gun damage for the next battle.":"Choose one card to continue.");
            var offers=game.Rewards.Offers;
            if (!shop && !service)
                for (int i = 0; i < 3; i++) Active(v, "Card " + i, offers.Length == 1 ? i == 1 : i < offers.Length);
            for(int i=0;i<offers.Length;i++)
            {
                int index=i;var offer=offers[i];BindCard(v,"Card "+(offers.Length == 1 ? 1 : i),offer.card,offer.purchased?"PURCHASED":shop?"BUY / "+offer.card.price+" SCRAPS":offers.Length == 1 ? "TAKE UPGRADE" : "TAKE CARD",()=>{if(shop)game.Rewards.Buy(index);else game.Rewards.ChooseReward(index);},!offer.purchased&&(!shop||game.Rewards.CanBuy(index)));
            }
            if(shop)Click(v,"Leave Shop",()=>game.Rewards.LeaveShop());
        }
        UIView ShowCampCards()
        {
            if(campCards==null)
            {
                var prefab=Resources.Load<GameObject>("Events/CampEvent");
                if(prefab==null)throw new InvalidOperationException("The field camp needs its event panel.");
                campCards=Instantiate(prefab,View(UIScreen.Rewards).transform.parent,false).GetComponent<UIView>();
                campCards.name="Camp Event";
                PopupVisualStyle.Apply(campCards);
                CanvasButtonFeedback.RegisterControls(campCards.transform);
            }
            campCards.gameObject.SetActive(true);
            return campCards;
        }
        void BindCard(UIView v,string key,CardDefinition card,string action,Action click,bool enabled)
        {
            v.Get<Image>(key).color=CardRewardSystem.RarityColor(card.rarity);
            var image=v.Get<Image>(key+"/Artwork");image.sprite=card.art;image.gameObject.SetActive(card.art!=null);
            Text(v,key+"/Title",card.title);Text(v,key+"/Effect",action=="PURCHASED"||action=="CLAIMED"?card.EffectText+"\nAPPLIED":CardPreview(card));Text(v,key+"/Action/Label",action);
            Click(v,key+"/Action",()=>
            {
                var origin=v.Get<RectTransform>(key+"/Artwork");
                Vector3 from=origin.TransformPoint(origin.rect.center);
                int before=game.Rewards.Scraps;
                int mainAmmo=game.MainGun.Ammo,aaAmmo=game.MachineGun.Ammo,specialAmmo=game.Mortar.Ammo;
                click();
                int received=game.Rewards.Scraps-before+(action.StartsWith("BUY /")?card.price:0);
                if(card.effect==CardEffect.Scraps && received>0 && hudPresentation!=null)
                {
                    var flight=ScrapCollectionEffect.Show(game,transform,from,
                        hudPresentation.transform.Find("Battle resources/Scraps icon").GetComponent<RectTransform>(),
                        hudPresentation.partsIcon);
                    hudPresentation.AnimateResourceGain(game,"scraps",received,flight);
                }
                if(card.effect==CardEffect.Resupply && hudPresentation!=null)
                {
                    void Collect(CrewRole role,int gained,string key,Sprite art,string label)
                    {
                        if(gained<=0 || !game.IsWeaponSlotOpen(role))return;
                        var flight=ScrapCollectionEffect.Show(game,transform,from,
                            hudPresentation.transform.Find(key+" Bar") as RectTransform,art,label,true,
                            key=="cannon"?-65:key=="mg"?0:65);
                        hudPresentation.AnimateResourceGain(game,key,gained,flight);
                    }
                    Collect(CrewRole.Gunner,game.MainGun.Ammo-mainAmmo,"cannon",hudPresentation.cannonAmmo,"Main gun ammo");
                    Collect(CrewRole.SubGunner,game.MachineGun.Ammo-aaAmmo,"mg",hudPresentation.mgAmmo,"Anti Air ammo");
                    Collect(CrewRole.WeaponSpecialist,game.Mortar.Ammo-specialAmmo,"mortar",hudPresentation.mortarAmmo,"Special weapon ammo");
                }
            });v.Get<Button>(key+"/Action").interactable=enabled;
        }
        void DrawService()
        {
            var stage=game.Stage;var v=Show(UIScreen.Service);Text(v,"Screen Title",StageNodeIcons.Name(stage.Current.EncounterType).ToUpperInvariant());Text(v,"Scraps",game.Rewards.Scraps+" SCRAPS");
            BindCard(v,"Card 0",stage.FreeServiceCard,stage.FreeClaimed?"CLAIMED":"TAKE FREE CARD",()=>stage.ClaimFreeService(),!stage.FreeClaimed);
            BindCard(v,"Card 1",stage.PaidServiceCard,stage.PaidPurchased?"PURCHASED":"BUY / "+stage.PaidServiceCard.price+" SCRAPS",()=>stage.BuyService(),!stage.PaidPurchased&&game.Rewards.Scraps>=stage.PaidServiceCard.price);
            Click(v,"Leave Service",()=>stage.LeaveService());
        }
        void UpdateDamage()
        {
            int used=0;var camera=game.TankCamera;
            foreach(var number in game.DamageNumbers)
            {
                var p=camera.WorldToViewportPoint(number.Position);if(p.z<0||p.x<0||p.x>1||p.y<0||p.y>1)continue;
                if(used>=damagePool.Count)damagePool.Add(Instantiate(layout.damageNumber,layout.damageLayer,false));
                var view=damagePool[used++];view.gameObject.SetActive(true);var at=ScreenPoint(camera.WorldToScreenPoint(number.Position));
                view.Get<RectTransform>("$root").anchoredPosition=new Vector2(at.x,-at.y);
                var label=view.Get<Text>("Label");label.text=number.DisplayText;var color=number.IsTank?layout.playerDamage:layout.enemyDamage;
                color.a=1-Mathf.SmoothStep(0,1,number.Age/BattleGame.DamageNumberLifetime);label.color=color;
            }
            for(int i=used;i<damagePool.Count;i++)damagePool[i].gameObject.SetActive(false);
        }
    }
}
