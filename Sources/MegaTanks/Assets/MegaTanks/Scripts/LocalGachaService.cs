using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks
{
    public interface IGachaService
    {
        GachaState State(string gachaId);
        GachaBanner Banner(string gachaId);
        bool TryRoll(string gachaId, int count, out GachaResult[] results);
        void SetWishlist(string gachaId, string classId, string unitId);
    }
    public sealed class LocalGachaService : IGachaService
    {
        public const string SaveKey = "MegaTanks.Gacha";
        public const string TutorialSupplyKey = "MegaTanks.Supplies.FreeArmorClaimed";
        public bool TutorialSupplyClaimed => PlayerPrefs.GetString(TutorialSupplyKey, "") == "1";
        [Serializable] sealed class Selection { public string gachaId, bannerId; }
        [Serializable] sealed class SaveData
        {
            public List<GachaState> states = new List<GachaState>();
            public List<Selection> banners = new List<Selection>();
            public List<GachaResult> recentRolls = new List<GachaResult>();
        }
        public readonly GachaConfig Config;
        readonly GachaRules rules;
        readonly PlayerWallet wallet;
        readonly PlayerProgression progression;
        readonly PlayerUnlocks unlocks;
        readonly PlayerCrew crew;
        readonly Func<bool> enabled;
        readonly Dictionary<string, Object> definitions = new Dictionary<string, Object>();
        SaveData data;
        bool busy;
        public event Action Changed;
        public LocalGachaService(GachaConfig config, FrontendCatalog catalog, PlayerWallet wallet, PlayerProgression progression,
            PlayerUnlocks unlocks, PlayerCrew crew, IGachaRandom random, Func<bool> purchasesEnabled = null)
        {
            Config = config; rules = new GachaRules(config, random); this.wallet = wallet; this.progression = progression;
            this.unlocks = unlocks; this.crew = crew; enabled = purchasesEnabled ?? (() => true);
            foreach (var item in catalog.inventory) if (item != null) definitions.Add(UnitId(item), item);
            foreach (var member in catalog.crew.members) if (member != null) definitions.Add(UnitId(member), member);
            foreach (var banner in config.banners)
                foreach (var unit in banner.units)
                {
                    if (!definitions.TryGetValue(unit.id, out var definition) || !progression.Supports(definition) ||
                        (definition is CrewDefinition ? "crew" : "equipment") != banner.gachaId ||
                        ClassId(definition) != unit.classId || Rarity(definition) != unit.rarity)
                        throw new ArgumentException("Banner unit does not match catalog: " + unit.id);
                }
            data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey, "{}")) ?? new SaveData();
            data.states = data.states ?? new List<GachaState>(); data.banners = data.banners ?? new List<Selection>();
            data.recentRolls = data.recentRolls ?? new List<GachaResult>();
            foreach (var id in config.banners.Select(b => b.gachaId).Distinct())
            {
                if (data.states.All(s => s.gachaId != id)) data.states.Add(new GachaState { gachaId = id });
                var selection = data.banners.FirstOrDefault(s => s.gachaId == id);
                if (selection == null) { selection = new Selection { gachaId = id }; data.banners.Add(selection); }
                if (!config.banners.Any(b => b.id == selection.bannerId && b.gachaId == id)) selection.bannerId = config.banners.First(b => b.gachaId == id).id;
                rules.Reconcile(MutableState(id), Banner(id));
            }
        }
        public static LocalGachaService Create(FrontendCatalog catalog, PlayerWallet wallet, PlayerProgression progression, PlayerUnlocks unlocks, PlayerCrew crew, Func<bool> enabled)
        {
            var resource = Resources.Load<TextAsset>("GachaConfig");
            if (resource == null) throw new InvalidOperationException("Missing Resources/GachaConfig.json.");
            return new LocalGachaService(JsonUtility.FromJson<GachaConfig>(resource.text), catalog, wallet, progression, unlocks, crew,
                new SeededGachaRandom(Guid.NewGuid().GetHashCode()), enabled);
        }
        public static string UnitId(Object item) => item is CrewDefinition c ? "crew:" + c.id : item is WeaponDefinition w ? "weapon:" + w.id :
            item is ArmorDefinition a ? "armor:" + a.id : item is AccessoryDefinition x ? "accessory:" + x.id : null;
        public static string ClassId(Object item) => item is CrewDefinition c ? c.role.ToString() : ((EquipmentDefinition)item).Type.ToString();
        public static UnitRarity Rarity(Object item) => item is CrewDefinition c ? c.rarity : ((EquipmentDefinition)item).rarity;
        public Object Definition(string id) => definitions[id];
        public bool IsOwned(Object item) => item is CrewDefinition c ? crew.IsAvailable(c) : unlocks.IsUnlocked(item);
        GachaState MutableState(string id) => data.states.First(s => s.gachaId == id);
        public GachaState State(string id) => MutableState(id).Copy();
        public GachaBanner Banner(string id) => Config.banners.First(b => b.id == data.banners.First(s => s.gachaId == id).bannerId && b.gachaId == id);
        public string[] MissingClasses(string id) => rules.MissingClasses(MutableState(id), Banner(id));
        public void SetWishlist(string id, string classId, string unitId)
        {
            if (busy || !enabled()) return;
            var copy = CopyData(); rules.SetWish(copy.states.First(s => s.gachaId == id), Banner(id), classId, unitId);
            SaveOnly(copy);
        }
        public void SetBanner(string id, string bannerId)
        {
            if (busy || !enabled()) return;
            var banner = Config.banners.First(b => b.id == bannerId && b.gachaId == id);
            var copy = CopyData(); copy.banners.First(s => s.gachaId == id).bannerId = bannerId;
            rules.Reconcile(copy.states.First(s => s.gachaId == id), banner); SaveOnly(copy);
        }
        SaveData CopyData() => JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
        void SaveOnly(SaveData copy)
        {
            LocalGachaTransaction.Commit(new[] { LocalGachaTransaction.Write(SaveKey, JsonUtility.ToJson(copy)) });
            data = copy; Changed?.Invoke();
        }
        public bool TryRoll(string id, int count, out GachaResult[] results)
        {
            results = Array.Empty<GachaResult>();
            if (busy || !enabled() || (count != 1 && count != 10)) return false;
            int price = count == 1 ? Config.singleCost : Config.multiCost;
            if (!wallet.CanAfford(CurrencyType.Gems, price)) return false;
            busy = true;
            try
            {
                var copy = CopyData(); var state = copy.states.First(s => s.gachaId == id); var banner = Banner(id);
                var grants = new HashSet<Object>(); var fragments = new Dictionary<Object, int>(); var rolled = new List<GachaResult>();
                for (int i = 0; i < count; i++)
                {
                    var result = rules.Roll(state, banner); var definition = definitions[result.unitId];
                    if (result.unit)
                    {
                        result.duplicate = IsOwned(definition) || grants.Contains(definition);
                        if (result.duplicate) result.fragments = Config.duplicateFragments;
                        else grants.Add(definition);
                    }
                    if (result.fragments > 0) fragments[definition] = checked((fragments.TryGetValue(definition, out var value) ? value : 0) + result.fragments);
                    rolled.Add(result);
                }
                copy.recentRolls.AddRange(rolled);
                if (copy.recentRolls.Count > 100) copy.recentRolls.RemoveRange(0, copy.recentRolls.Count - 100);
                // All output snapshots are validated before the first persistent write.
                var writes = new[] {
                    LocalGachaTransaction.Write(wallet.PreferenceKey, wallet.SnapshotAfterGemSpend(price)),
                    LocalGachaTransaction.Write(progression.PreferenceKey, progression.SnapshotWithFragments(fragments)),
                    LocalGachaTransaction.Write(PlayerUnlocks.SaveKey, unlocks.SnapshotWithUnlocks(grants)),
                    LocalGachaTransaction.Write(crew.PreferenceKey, crew.SnapshotWithUnlocks(grants.OfType<CrewDefinition>())),
                    LocalGachaTransaction.Write(SaveKey, JsonUtility.ToJson(copy))
                };
                LocalGachaTransaction.Commit(writes);
                wallet.ReloadAfterGacha(); progression.ReloadAfterGacha(); unlocks.ReloadAfterGacha(); crew.ReloadAfterGacha(); data = copy;
                results = rolled.ToArray();
                foreach (var result in results) Debug.Log("GACHA_ROLL player=local gacha=" + id + " " + JsonUtility.ToJson(result));
                NotifyChanged(); return true;
            }
            finally { busy = false; }
        }
        public GachaResult TutorialArmorResult()
        {
            var armor = definitions.Values.OfType<ArmorDefinition>().Single(item => item.id == "armor.basic");
            return new GachaResult { unitId = UnitId(armor), rarity = armor.rarity, unit = true };
        }
        public bool TryTutorialSupply(out GachaResult[] results)
        {
            results = Array.Empty<GachaResult>();
            if (busy || !enabled() || TutorialSupplyClaimed) return false;
            busy = true;
            try
            {
                var reward = TutorialArmorResult();
                LocalGachaTransaction.Commit(new[] {
                    LocalGachaTransaction.Write(PlayerUnlocks.SaveKey, unlocks.SnapshotWithUnlocks(new[] { definitions[reward.unitId] })),
                    LocalGachaTransaction.Write(TutorialSupplyKey, "1")
                });
                unlocks.ReloadAfterGacha();
                results = new[] { reward };
                NotifyChanged();
                return true;
            }
            finally { busy = false; }
        }
        public bool CanUnlock(Object item) => item != null && progression.Supports(item) && !IsOwned(item) && progression.Get(item).Fragments >= Config.unlockFragments;
        public bool TryUnlock(Object item)
        {
            if (busy || !enabled() || !CanUnlock(item)) return false;
            busy = true;
            try
            {
                var changes = new Dictionary<Object, int> { { item, -Config.unlockFragments } };
                LocalGachaTransaction.Commit(new[] {
                    LocalGachaTransaction.Write(progression.PreferenceKey, progression.SnapshotWithFragments(changes)),
                    LocalGachaTransaction.Write(PlayerUnlocks.SaveKey, unlocks.SnapshotWithUnlocks(new[] { item })),
                    LocalGachaTransaction.Write(crew.PreferenceKey, crew.SnapshotWithUnlocks(new[] { item }.OfType<CrewDefinition>()))
                });
                progression.ReloadAfterGacha(); unlocks.ReloadAfterGacha(); crew.ReloadAfterGacha(); NotifyChanged(); return true;
            }
            finally { busy = false; }
        }
#if UNITY_EDITOR
        public void UnlockAllForEditor(IEnumerable<TankDefinition> tanks)
        {
            var items = definitions.Values.Concat(tanks.Where(tank => tank != null)).ToArray();
            LocalGachaTransaction.Commit(new[] {
                LocalGachaTransaction.Write(PlayerUnlocks.SaveKey, unlocks.SnapshotWithUnlocks(items)),
                LocalGachaTransaction.Write(crew.PreferenceKey, crew.SnapshotWithUnlocks(items.OfType<CrewDefinition>()))
            });
            unlocks.ReloadAfterGacha();
            crew.ReloadAfterGacha();
            NotifyChanged();
        }
#endif

        void NotifyChanged()
        {
            wallet.NotifyGachaChanged(); progression.NotifyGachaChanged(); crew.NotifyGachaChanged(); Changed?.Invoke();
        }
    }
}
