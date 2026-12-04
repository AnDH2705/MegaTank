using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MegaTanks
{
    [Serializable]
    public struct CurrencyRewards
    {
        public int parts, petFood, gems;
        public CurrencyRewards(int parts, int petFood, int gems = 0) { this.parts=parts;this.petFood=petFood;this.gems=gems; }
        public bool Valid => parts >= 0 && petFood >= 0 && gems >= 0;
        public static CurrencyRewards operator +(CurrencyRewards a,CurrencyRewards b) =>
            new CurrencyRewards(checked(a.parts+b.parts),checked(a.petFood+b.petFood),checked(a.gems+b.gems));
    }
    public readonly struct PlayerAccountProgress
    {
        public int Level { get; }
        public long ExperienceIntoLevel { get; }
        public long ExperienceRequired => 100L + 25L * (Level - 1);

        public PlayerAccountProgress(long totalExperience)
        {
            int low = 1, high = int.MaxValue;
            while (low < high)
            {
                int middle = low + (high - low + 1) / 2;
                if (ExperienceBeforeLevel(middle) <= totalExperience) low = middle;
                else high = middle - 1;
            }
            Level = low;
            ExperienceIntoLevel = Math.Max(0, totalExperience) - (long)ExperienceBeforeLevel(Level);
        }

        // Sum the costs of all preceding levels. Decimal keeps the search exact even above long.MaxValue.
        internal static long MinimumExperienceForLevel(int level) =>
            (long)Math.Min(long.MaxValue, ExperienceBeforeLevel(Math.Max(1, level)));

        static decimal ExperienceBeforeLevel(int level)
        {
            long preceding = level - 1L;
            return 100m * preceding + 25m * preceding * (preceding - 1) / 2;
        }
    }

    [Serializable]
    public sealed class CrewRescueReward
    {
        public string memberId, displayName;
        public bool recruited;
        public int fragments;
    }

    [Serializable]
    public sealed class StageRewardReceipt
    {
        public string id;
        public int stageNumber;
        public bool firstClear, paid;
        public long accountExperience;
        public CurrencyRewards repeat, bonus;
        public List<CrewRescueReward> crew = new List<CrewRescueReward>();
        public CurrencyRewards Total => repeat + bonus;
    }
    // Saved entitlements and first-clear flags are independent of transient run cards/scraps.
    public sealed class StageCompletionRewards : IDisposable
    {
        public const string DefaultSaveKey="MegaTanks.StageCompletionRewards";
        [Serializable] sealed class SaveData
        {
            public int version=2;
            public long totalAccountExperience;
            public List<int> clearedStages=new List<int>();
            public List<StageRewardReceipt> pending=new List<StageRewardReceipt>();
        }
        readonly HashSet<int> cleared=new HashSet<int>();
        readonly List<StageRewardReceipt> pending=new List<StageRewardReceipt>();
        readonly PlayerWallet wallet;readonly string saveKey;
        readonly PlayerCrew crew;
        readonly PlayerProgression progression;
        readonly List<(CrewDefinition member, bool fled)> rescues = new List<(CrewDefinition, bool)>();
        int currentStage;
        long firstAccountExperience;
        int rescueUnlockLevel;
        CurrencyRewards repeat,bonus;
        bool active,collecting;
        public StageRewardReceipt LastReceipt { get; private set; }
        public long TotalAccountExperience { get; private set; }
        public PlayerAccountProgress AccountProgress => new PlayerAccountProgress(TotalAccountExperience);
        public bool HasCleared(int stageNumber)=>cleared.Contains(stageNumber);
        public int PendingCount=>pending.Count;
        public StageCompletionRewards(PlayerWallet wallet,string preferenceKey=DefaultSaveKey, PlayerCrew crew=null, PlayerProgression progression=null)
        {
            this.wallet=wallet??throw new ArgumentNullException(nameof(wallet));
            this.crew = crew;
            this.progression = progression;
            if(string.IsNullOrWhiteSpace(preferenceKey))throw new ArgumentException("A save key is required.");
            saveKey=preferenceKey;SaveData data=null;
            try{data=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey,"{}"));}catch(ArgumentException){}
            TotalAccountExperience = Math.Max(0, data?.totalAccountExperience ?? 0);
            foreach(int number in data?.clearedStages??new List<int>())if(number>0)cleared.Add(number);
            var ids=new HashSet<string>();
            foreach(var receipt in data?.pending??new List<StageRewardReceipt>())
                if(receipt!=null&&!receipt.paid&&receipt.stageNumber>0&&!string.IsNullOrWhiteSpace(receipt.id)&&receipt.repeat.Valid&&receipt.bonus.Valid&&ids.Add(receipt.id))
                {pending.Add(receipt);cleared.Add(receipt.stageNumber);}
            wallet.Changed+=CollectPending;CollectPending();
        }
        public void BeginRun(StageDefinition stage)
        {
            if(stage==null)throw new ArgumentNullException(nameof(stage));
            currentStage=Math.Max(1,stage.stageNumber);
            repeat=stage.RepeatCompletionRewards;bonus=stage.FirstCompletionRewards;
            firstAccountExperience = stage.FirstCompletionAccountExperience;
            rescues.Clear();
            rescueUnlockLevel = 1;
            LastReceipt=null;active=true;
        }
        internal void SaveOnboardingCrew(CrewDefinition[] members, CrewDefinition recruit)
        {
            foreach (var member in members)
                if (crew.IsCatalogMember(member))
                {
                    crew.UnlockRescuedMember(member);
                    crew.AssignPending(member);
                }
            if (!LastReceipt.crew.Exists(item => item.memberId == recruit.id))
                LastReceipt.crew.Add(new CrewRescueReward { memberId = recruit.id, displayName = recruit.displayName, recruited = true });
        }

        internal void RecordRescue(CrewDefinition member, bool fled, int minimumAccountLevel = 1)
        {
            if (active && LastReceipt == null && crew != null && crew.IsCatalogMember(member))
            {
                rescues.Add((member, fled));
                rescueUnlockLevel = Math.Max(rescueUnlockLevel, minimumAccountLevel);
            }
        }

        void GrantRescues(StageRewardReceipt receipt)
        {
            foreach (var (member, fled) in rescues)
            {
                bool recruited = !crew.IsAvailable(member);
                if (recruited) crew.UnlockRescuedMember(member);
                if (!fled) crew.AssignPending(member);
                if (!fled && !recruited) continue;

                int fragments = !recruited && progression != null && progression.AddFragmentsToPendingSave(member, 1) ? 1 : 0;
                receipt.crew.Add(new CrewRescueReward
                {
                    memberId = member.id,
                    displayName = member.displayName,
                    recruited = recruited,
                    fragments = fragments
                });
            }
        }

        public StageRewardReceipt CompleteRun(Action beforeSave = null)
        {
            if(!active||LastReceipt!=null)return LastReceipt;
            bool first=cleared.Add(currentStage);
            long earnedExperience = first ? Math.Min(firstAccountExperience, long.MaxValue - TotalAccountExperience) : 0;
            // A rescued introductory crew member must remain usable after temporary levels expire.
            long rescueExperience = Math.Max(0, PlayerAccountProgress.MinimumExperienceForLevel(rescueUnlockLevel) - TotalAccountExperience);
            earnedExperience = Math.Max(earnedExperience, rescueExperience);
            TotalAccountExperience += earnedExperience;
            LastReceipt=new StageRewardReceipt{id=Guid.NewGuid().ToString("N"),stageNumber=currentStage,firstClear=first,repeat=repeat,bonus=first?bonus:default,accountExperience=earnedExperience};
            GrantRescues(LastReceipt);
            beforeSave?.Invoke();
            pending.Add(LastReceipt);
            // Save XP, the clear flag and the currency entitlement together before attempting wallet payment.
            SavePending();PlayerPrefs.Save();CollectPending();return LastReceipt;
        }
        public void EndRun(){active=false;rescues.Clear();}
        public void CollectPending()
        {
            if(collecting)return;collecting=true;
            try
            {
                foreach(var receipt in pending.ToArray())
                    wallet.TryCreditRewards(receipt.Total,()=>{
                        receipt.paid=true;pending.Remove(receipt);SavePending();
                    });
            }
            finally{collecting=false;}
        }
        void SavePending()=>PlayerPrefs.SetString(saveKey,JsonUtility.ToJson(new SaveData{totalAccountExperience=TotalAccountExperience,clearedStages=cleared.OrderBy(n=>n).ToList(),pending=pending.ToList()}));
        public void Dispose()=>wallet.Changed-=CollectPending;
    }
}
