using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MegaTanks.Editor
{
    // Completing a stage in an editor audit must not spend the player's first-clear eligibility.
    internal sealed class StageRewardSaveScope : IDisposable
    {
        readonly Dictionary<string,string> values=new Dictionary<string,string>();
        readonly HashSet<string> existed=new HashSet<string>();
        public StageRewardSaveScope(params string[] additionalKeys)
        {
            foreach(string key in new[]{PlayerWallet.DefaultSaveKey,PlayerProgression.DefaultSaveKey,StageCompletionRewards.DefaultSaveKey,PlaytestResources.SaveKey,PlaytestResources.ArmorSaveKey,PlayerCrew.DefaultSaveKey,CanvasGameUI.SelectedStageSaveKey,BattleGame.PendingMortarRevealKey,CanvasGameUI.GarageTutorialSaveKey,CanvasGameUI.HomeFeatureSaveKey,LocalGachaService.TutorialSupplyKey,PlayerTech.DefaultSaveKey}.Concat(additionalKeys).Distinct())
            {if(PlayerPrefs.HasKey(key))existed.Add(key);values[key]=PlayerPrefs.GetString(key,"");}
        }
        public void Dispose()
        {
            foreach(var pair in values){if(existed.Contains(pair.Key))PlayerPrefs.SetString(pair.Key,pair.Value);else PlayerPrefs.DeleteKey(pair.Key);}
            PlayerPrefs.Save();
        }
    }
}
