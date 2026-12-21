using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MegaTanks
{
    // Permanent account upgrades. Wallet and unlock keys are staged before one local save.
    public sealed class PlayerTech
    {
        public const string DefaultSaveKey = "MegaTanks.Tech";
        [Serializable] sealed class SaveData { public int version = 2; public List<string> unlocked = new List<string>(); }
        readonly HashSet<string> unlocked = new HashSet<string>();
        readonly TechTreeDefinition definition;
        readonly PlayerWallet wallet;
        readonly Func<int> accountLevel;
        readonly Func<bool> purchasesEnabled;
        readonly string saveKey;
        public event Action Changed;
        public IReadOnlyList<TechNode> Nodes => definition.nodes;
        public int AccountLevel => Math.Max(1, accountLevel());
        public int UnlockedCount => unlocked.Count;
        public PlayerTech(TechTreeDefinition definition, PlayerWallet wallet, Func<int> accountLevel,
            string preferenceKey = DefaultSaveKey, Func<bool> purchasesEnabled = null)
        {
            this.definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            definition.Validate();
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.accountLevel = accountLevel ?? throw new ArgumentNullException(nameof(accountLevel));
            this.purchasesEnabled = purchasesEnabled;
            if (string.IsNullOrWhiteSpace(preferenceKey)) throw new ArgumentException("A save key is required.");
            saveKey = preferenceKey;
            SaveData data = null;
            try { data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey, "{}")); }
            catch (ArgumentException) { }
            var saved = new HashSet<string>(data?.unlocked ?? new List<string>());
            // Preserve every legitimate purchase from the original straight path.
            if (data != null && data.version < 2)
                foreach (var node in Nodes) { if (!saved.Contains(node.id)) break; unlocked.Add(node.id); }
            else
            {
                // Branch saves can be sparse and reordered. Never grant unknown or disconnected nodes.
                bool changed;
                do
                {
                    changed = false;
                    for (int i = 0; i < Nodes.Count; i++)
                        if (saved.Contains(Nodes[i].id) && !IsUnlocked(i) && HasPrerequisites(i))
                        { unlocked.Add(Nodes[i].id); changed = true; }
                } while (changed);
            }
        }
        public bool IsUnlocked(int index) => index >= 0 && index < Nodes.Count && unlocked.Contains(Nodes[index].id);
        public int[] Prerequisites(int index) => definition.Prerequisites(index);
        public bool RequiresAny(int index) => definition.RequiresAny(index);
        public bool HasPrerequisites(int index)
        {
            var parents = Prerequisites(index);
            return parents.Length == 0 || (RequiresAny(index) ? parents.Any(IsUnlocked) : parents.All(IsUnlocked));
        }
        public string PrerequisiteReason(int index)
        {
            if (HasPrerequisites(index)) return "";
            return "RESEARCH " + string.Join(RequiresAny(index) ? " OR " : " AND ",
                Prerequisites(index).Select(i => Nodes[i].StatName + " LV " + Nodes[i].requiredLevel));
        }
        public string LockReason(int index)
        {
            if (index < 0 || index >= Nodes.Count) return "INVALID TECH";
            if (IsUnlocked(index)) return "UNLOCKED";
            if (purchasesEnabled != null && !purchasesEnabled()) return "RETURN HOME TO UPGRADE";
            if (!HasPrerequisites(index)) return PrerequisiteReason(index);
            if (AccountLevel < Nodes[index].requiredLevel) return "REQUIRES ACCOUNT LEVEL " + Nodes[index].requiredLevel;
            if (!wallet.CanAfford(CurrencyType.Parts, Nodes[index].Cost)) return "NEED " + (Nodes[index].Cost - wallet.Parts).ToString("N0") + " MORE PARTS";
            return "";
        }
        public bool CanUnlock(int index) => LockReason(index) == "";
        public bool TryUnlock(int index)
        {
            if (!CanUnlock(index)) return false;
            var node = Nodes[index];
            Action commit = () =>
            {
                unlocked.Add(node.id);
                PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(new SaveData { unlocked = Nodes.Where(n => unlocked.Contains(n.id)).Select(n => n.id).ToList() }));
            };
            bool result;
            if (node.Cost == 0) { commit(); PlayerPrefs.Save(); result = true; }
            else result = wallet.TrySpendWithCommit(CurrencyType.Parts, node.Cost, commit);
            if (result) Changed?.Invoke();
            return result;
        }
        public float Total(TechStat stat)
        {
            float result = 0;
            foreach (var node in Nodes) if (node.stat == stat && unlocked.Contains(node.id)) result += node.amount;
            return result;
        }
        public void ApplyTank(TankStats stats)
        {
            stats.maxHull += Total(TechStat.HitPoints);
            stats.armor += Total(TechStat.Armor);
            stats.evasion += Total(TechStat.Evasion);
        }
        public void ApplyWeapon(WeaponCombatStats stats)
        {
            stats.damageBonus += Total(TechStat.Damage);
            stats.accuracy += Total(TechStat.Accuracy);
        }
    }
}
