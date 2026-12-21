using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MegaTanks
{
    public enum StageMode { Inactive, Combat, WaveBreak, Reward, Map, Reveal, Service, Victory, Shop, ApproachingEvent, Event, Advancing, ResolvingEvent }
    public enum TentType { Upgrade, Repair, Resupply, Vendor, RescueCrew, TemporaryLevelUp }
    public sealed class StageProgression : MonoBehaviour
    {
        StageDefinition definition;
        CardCatalog catalog;
        BattleGame game;

        const int BattlesPerShop = 5;
        float waveBreak, eventRemaining;
        float waveEndRemaining = -1;
        System.Random eventRandom;
        StageEvent campEvent;
        CrewDefinition rescueMember;
        bool rescueStartPending;
        int rescueFinalBattleRound = -1;
        internal CrewDefinition RescueMember => rescueMember;
        public string EventMessage { get; private set; }
        public StageDefinition Definition => definition;
        public StageRoute Route { get; private set; }
        public StageNode Current { get; private set; }
        public int CurrentRoundNumber => (Current?.round ?? 0) + 1;
        public int Difficulty => definition.stageDifficulty + CurrentRoundNumber;
        public StageMode Mode { get; private set; }
        public TentType CampType { get; private set; }
        // Presentation only: alternating battle/camp stops, without changing encounter timing.
        public float HudPosition => (Current?.round ?? 0) * 2f +
            (Mode == StageMode.ApproachingEvent ? game.CampApproachProgress :
             Mode == StageMode.Advancing ? 1f + game.CampDepartureProgress :
             Mode == StageMode.Reward || Mode == StageMode.Shop || Mode == StageMode.Event || Mode == StageMode.ResolvingEvent ? 1f : 0f);
        public bool EndsAtCrewRescue => definition.completeAfterRescuing != null;
        public bool IsRescueFinalBattle => Current != null && Current.round == rescueFinalBattleRound;
        public int EncounterWave { get; private set; }
        public int EncounterWaves => Current != null && Current.EncounterType == StageNodeType.HardBattle ? 3 : 1;
        public CardDefinition FreeServiceCard { get; private set; }
        public CardDefinition PaidServiceCard { get; private set; }
        public bool FreeClaimed { get; private set; }
        public bool PaidPurchased { get; private set; }
        public bool HasOverlay => Mode == StageMode.Map || Mode == StageMode.Reveal || Mode == StageMode.Service || Mode == StageMode.Victory || Mode == StageMode.Shop || Mode == StageMode.Event;
        public void Configure(BattleGame battle, StageDefinition data, CardCatalog cards)
        {
            game = battle; definition = data; catalog = cards;

        }
        public void EndRun() { waveEndRemaining = -1; rescueStartPending = false; game.StageRewards?.EndRun(); game.HideCamp(); Mode = StageMode.Inactive; Current = null; }
        public void BeginRun()
        {
            waveEndRemaining = -1;
            rescueFinalBattleRound = -1;
            rescueStartPending = false;
            game.StageRewards.BeginRun(definition);
            game.HideCamp();
            int seed = definition.randomizeSeed ? UnityEngine.Random.Range(0, int.MaxValue) : definition.seed;
            Route = StageRoute.GenerateBattleSequence(definition, seed, game.StageRewards.AccountProgress.Level);
            if (game.OnboardingActive)
            {
                int count = definition.OnboardingRounds;
                if (Route.rounds.Count > count) Route.rounds.RemoveRange(count, Route.rounds.Count - count);
                for (int i = 0; i < count; i++)
                {
                    var node = Route.rounds[i][0];
                    node.type = StageNodeType.Battle;
                    node.next.Clear();
                    if (i < count - 1) node.next.Add(Route.rounds[i + 1][0].id);
                }
            }
            eventRandom = new System.Random(seed ^ 0x52A1);
            EventMessage = null;
            Current = null; FreeServiceCard = PaidServiceCard = null;
            Enter(Route.rounds[0][0]);
        }
        public bool CanSelect(int id) => Mode == StageMode.Map && Current != null && Current.completed && Current.next.Contains(id);
        public bool SelectNode(int id)
        {
            if (!CanSelect(id)) return false;
            Enter(Route.Get(id)); return true;
        }
        void Enter(StageNode node)
        {
            Current = node; node.entered = true;
            FreeClaimed = PaidPurchased = false; FreeServiceCard = PaidServiceCard = null;
            game.ClearEncounterTransient();
            if (node.type == StageNodeType.Random)
            {
                // Boss nodes remain exclusive to the final round; random nodes cannot reveal another random node.
                node.revealedType = (StageNodeType)UnityEngine.Random.Range(0, 4);
                if (node.revealedType == StageNodeType.HardBattle
                    && game.StageRewards.AccountProgress.Level < StageRoute.HardBattleUnlockLevel)
                    node.revealedType = StageNodeType.Battle;
                Mode = StageMode.Reveal;
            }
            else BeginEncounter();
        }
        public bool ContinueReveal()
        {
            if (Mode != StageMode.Reveal) return false;
            BeginEncounter(); return true;
        }
        void BeginEncounter()
        {
            if (Current.EncounterType == StageNodeType.Shop)
            {
                Mode = StageMode.Shop;
                game.Rewards.OpenRouteShop();
                return;
            }
            if (Current.EncounterType == StageNodeType.Supply || Current.EncounterType == StageNodeType.Repair)
            {
                CardEffect effect = Current.EncounterType == StageNodeType.Supply ? CardEffect.Resupply : CardEffect.Repair;
                FreeServiceCard = catalog.cards.First(card => card.effect == effect && card.rarity == CardRarity.Normal);
                PaidServiceCard = RollServiceCard(effect, FreeServiceCard.id);
                Mode = StageMode.Service;
                return;
            }
            EncounterWave = 1; Mode = StageMode.Combat;
            game.BeginStageWave();
        }
        CardDefinition RollServiceCard(CardEffect effect, string excludedId)
        {
            var pools = new List<CardDefinition>[4];
            float[] weights = { .5f, .3f, .15f, .05f };
            float total = 0;
            for (int i = 0; i < pools.Length; i++)
            {
                pools[i] = catalog.cards.Where(card => card.effect == effect && card.id != excludedId && (int)card.rarity == i).ToList();
                if (pools[i].Count > 0) total += weights[i];
            }
            if (total <= 0) throw new InvalidOperationException("A service node requires a distinct paid card for " + effect);
            float roll = UnityEngine.Random.value * total;
            int rarity = 0;
            for (int i = 0; i < pools.Length; i++)
            {
                if (pools[i].Count == 0) continue;
                rarity = i; roll -= weights[i]; if (roll < 0) break;
            }
            return pools[rarity][UnityEngine.Random.Range(0, pools[rarity].Count)];
        }
        public void OnWaveCleared()
        {
            if (Mode != StageMode.Combat || Current == null || !game.Deployed || game.Hull <= 0 || game.EnemyCount > 0) return;
            if (waveEndRemaining < 0) waveEndRemaining = .25f;
        }

        public void TickWaveEnd(float delta)
        {
            if (waveEndRemaining < 0) return;
            if (Mode != StageMode.Combat || !game.Deployed || game.Hull <= 0 || game.EnemyCount > 0)
            { waveEndRemaining = -1; return; }
            if (!game.Running) return;
            waveEndRemaining -= delta;
            if (waveEndRemaining > .00001f) return;
            waveEndRemaining = -1;
            CompleteWave();
        }

        void CompleteWave()
        {
            if(EncounterWave>=EncounterWaves)game.RepairAfterCompletedRound();
            game.ClearWaveEffects();
            if (EncounterWave < EncounterWaves)
            {
                waveBreak = Mathf.Max(.1f, definition.waveBreakSeconds); Mode = StageMode.WaveBreak;
            }
            else if (Current.round == rescueFinalBattleRound || Current.EncounterType == StageNodeType.Boss || (game.OnboardingActive && !EndsAtCrewRescue && CurrentRoundNumber == definition.OnboardingRounds))
            {
                CompleteStage();
            }
            else
            {
                game.ExplainOnboardingBattle();
                campEvent = SelectCampEvent(Current.round);
                CampType = campEvent.type;
                rescueMember = CampType == TentType.RescueCrew ? game.ResolveRescueCrew(campEvent, eventRandom) : null;
                Mode = StageMode.ApproachingEvent;
            }
        }
        void BeginRescueFinalBattle()
        {
            int nextRound = Current.round + 1;
            if (nextRound == Route.rounds.Count)
                Route.rounds.Add(new List<StageNode> {
                    new StageNode { id = Current.id + 1, round = nextRound, height = .5f, type = StageNodeType.Battle }
                });
            var final = Route.rounds[nextRound][0];
            final.type = StageNodeType.Battle;
            final.revealedType = null;
            final.entered = final.completed = false;
            final.next.Clear();
            int remaining = Route.rounds.Count - nextRound - 1;
            if (remaining > 0) Route.rounds.RemoveRange(nextRound + 1, remaining);
            Current.next.Clear();
            Current.next.Add(final.id);
            rescueFinalBattleRound = nextRound;
            BeginAdvance();
        }

        void CompleteStage()
        {
            Current.completed = true;
            game.HideCamp();
            game.ClearEncounterTransient();
            Mode = StageMode.Victory;
            game.StageRewards.CompleteRun(game.CompleteOnboarding);
        }

        internal StageEvent FixedCampAt(int round)
        {
            var camp = definition.eventMode == StageEventMode.Fixed && definition.fixedEvents != null
                && round >= 0 && round < definition.fixedEvents.Length ? definition.fixedEvents[round] : null;
            return camp != null && !definition.AllowsCampEvent(camp.type) ? null : camp;
        }

        internal bool IsScheduledVendor(int round) => FixedCampAt(round)?.type == TentType.Vendor
            || (FixedCampAt(round) == null && (Route.rounds[round + 1][0].type == StageNodeType.Boss || (round + 1) % BattlesPerShop == 0));

        StageEvent SelectCampEvent(int round)
        {
            if (game.OnboardingActive) return game.OnboardingCamp(round);
            if (definition.AllowsCrewRescue && game.IsOliveRescueMission)
                return new StageEvent { type = TentType.RescueCrew, crew = game.ResolveRescueCrew(null, eventRandom) };
            var fixedCamp = FixedCampAt(round);
            if (fixedCamp != null) return fixedCamp;
            if (IsScheduledVendor(round)) return new StageEvent { type = TentType.Vendor };
            if (definition.eventMode == StageEventMode.Random)
            {
                var options = definition.randomEvents?.Where(option => option != null
                    && definition.AllowsCampEvent(option.type)).ToArray();
                if (options?.Length > 0) return options[eventRandom.Next(options.Length)];
            }
            return new StageEvent { type = (TentType)eventRandom.Next((int)TentType.Vendor) };
        }

        public string CampName => CampType switch
        {
            TentType.RescueCrew => "CREW RESCUE",
            TentType.TemporaryLevelUp => "TANK LEVEL UP",
            _ => CampType.ToString().ToUpperInvariant() + " TENT"
        };

        void EnterCamp()
        {
            switch (CampType)
            {
                case TentType.RescueCrew:
                    Mode = StageMode.ResolvingEvent;
                    var member = rescueMember;
                    rescueStartPending = game.OnboardingActive && definition.onboardingLesson == OnboardingLesson.Frontline;
                    if (rescueStartPending)
                    {
                        EventMessage = "OLIVE IS WAITING TO BE RESCUED";
                        game.ShowOnboardingDialogue(CrewRole.Commando, "I'm Olive! I'll hold the frontline and block those melee attackers while you cover me.");
                    }
                    else EventMessage = game.BeginCrewRescue(member);
                    eventRemaining = 1.25f;
                    break;
                case TentType.TemporaryLevelUp:
                    Mode = StageMode.ResolvingEvent;
                    game.BeginTemporaryUpgradeReveal();
                    EventMessage = "TANK LEVEL " + game.TankLevel + " FOR THIS STAGE";
                    eventRemaining = 1.25f;
                    break;
                case TentType.Upgrade:
                    Mode = StageMode.Reward;
                    if (game.OnboardingActive) game.Rewards.OpenOnboardingUpgrade(game.Wave);
                    else game.Rewards.OpenBattleReward(game.Wave);
                    break;
                case TentType.Vendor:
                    Mode = StageMode.Shop;
                    game.Rewards.OpenRouteShop();
                    break;
                default:
                    Mode = StageMode.Event;
                    game.Rewards.OpenServiceReward(game.Wave, CampType == TentType.Repair ? CardEffect.Repair : CardEffect.Resupply);
                    break;
            }
        }

        public void OnRewardChosen()
        {
            if (Mode != StageMode.Reward && Mode != StageMode.Shop && Mode != StageMode.Event) return;
            BeginAdvance();
        }

        void BeginAdvance()
        {
            Current.completed = true;
            game.BeginCampDeparture();
            Mode = StageMode.Advancing;
        }

        internal void Advance(float deltaTime)
        {
            if (deltaTime <= 0 || game.Paused || game.OnboardingDialogueOpen || game.UpgradeRevealOpen) return;
            if (Mode == StageMode.ResolvingEvent)
            {
                if (rescueStartPending)
                {
                    rescueStartPending = false;
                    EventMessage = game.BeginCrewRescue(rescueMember);
                }
                eventRemaining -= deltaTime;
                if (game.AdvanceCrewRescue(deltaTime) && eventRemaining <= 0)
                {
                    if (game.UpgradeRevealOpen) return;
                    if (EndsAtCrewRescue && CampType == TentType.RescueCrew
                        && rescueMember == definition.completeAfterRescuing
                        && game.ActiveCrew(rescueMember.role) == rescueMember)
                    {
                        BeginRescueFinalBattle();
                        return;
                    }
                    if (game.OnboardingActive && definition.onboardingLesson != OnboardingLesson.MachineGun
                        && CampType == TentType.TemporaryLevelUp)
                    {
                        game.HideCamp();
                        campEvent = new StageEvent { type = TentType.RescueCrew, crew = game.OnboardingRecruit };
                        CampType = campEvent.type;
                        rescueMember = game.ResolveRescueCrew(campEvent, eventRandom);
                        Mode = StageMode.ApproachingEvent;
                    }
                    else BeginAdvance();
                }
                return;
            }
            if (Mode == StageMode.ApproachingEvent)
            {
                if (game.ApproachCamp(deltaTime)) EnterCamp();
                return;
            }
            if (Mode != StageMode.Advancing) return;

            if (game.AdvanceBetweenBattles(deltaTime))
            {
                game.HideCamp();
                Enter(Route.rounds[Current.round + 1][0]);
            }
        }
        public bool ClaimFreeService()
        {
            if (Mode != StageMode.Service || FreeClaimed) return false;
            game.ApplyCardEffect(FreeServiceCard); FreeClaimed = true; return true;
        }
        public bool BuyService()
        {
            if (Mode != StageMode.Service || PaidPurchased || !game.Rewards.TrySpendScraps(PaidServiceCard.price)) return false;
            game.ApplyCardEffect(PaidServiceCard); PaidPurchased = true; return true;
        }
        public bool LeaveService()
        {
            if (Mode != StageMode.Service) return false;
            Current.completed = true; Mode = StageMode.Map; return true;
        }
        void Update()
        {
            TickWaveEnd(Time.deltaTime);
            if (Mode != StageMode.WaveBreak || game.Paused || game.Hull <= 0) return;
            waveBreak -= Time.deltaTime;
            if (waveBreak > 0) return;
            EncounterWave++; Mode = StageMode.Combat; game.BeginStageWave();
        }

    }
}
