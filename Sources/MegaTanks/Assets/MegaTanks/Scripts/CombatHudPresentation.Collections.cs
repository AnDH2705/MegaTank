using System;
using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class CombatHudPresentation
    {
        sealed class ResourceGain
        {
            public int amount;
            public bool arrived;
            public float elapsed;
            public double Hidden => amount * (double)(1 - Mathf.SmoothStep(0, 1, elapsed / .5f));
        }

        readonly Dictionary<string,List<ResourceGain>> resourceGains = new();
        int resourceRun = -1;

        void CheckResourceRun(BattleGame game)
        {
            if(resourceRun==game.RunId && game.Deployed)return;
            resourceRun=game.RunId;
            resourceGains.Clear();
        }

        internal void AnimateResourceGain(BattleGame game,string key,int amount,ScrapCollectionEffect flight)
        {
            CheckResourceRun(game);
            if(flight==null || amount<=0)return;
            if(!resourceGains.TryGetValue(key,out var gains))resourceGains[key]=gains=new();
            var gain=new ResourceGain{amount=amount};
            gains.Add(gain);
            flight.WhenCollected(()=>gain.arrived=true,()=>gain.amount=0);
        }

        internal void TickResourceGains(BattleGame game,float delta)
        {
            CheckResourceRun(game);
            if(game.Paused)return;
            foreach(var gains in resourceGains.Values)
            {
                foreach(var gain in gains)if(gain.arrived)gain.elapsed+=Mathf.Max(0,delta);
                gains.RemoveAll(gain=>gain.amount==0 || gain.elapsed>=.5f);
            }
        }

        internal int PresentedResource(BattleGame game,string key,int actual)
        {
            CheckResourceRun(game);
            double hidden=0;
            if(resourceGains.TryGetValue(key,out var gains))
                foreach(var gain in gains)hidden+=gain.Hidden;
            // Keep later spending/firing visible while unrevealed rewards count up.
            return (int)Math.Max(0,actual-Math.Min(int.MaxValue,Math.Ceiling(hidden)));
        }
    }
}
