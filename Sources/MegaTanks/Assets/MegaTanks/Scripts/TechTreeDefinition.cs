using System;
using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public enum TechStat { HitPoints, Damage, Armor, Accuracy, Evasion }

    [Serializable]
    public sealed class TechNode
    {
        [Tooltip("Permanent save identity. Preserve existing IDs when rearranging the tree.")]
        public string id;
        [Min(1)] public int requiredLevel = 1;
        [Tooltip("-1 uses 250 x (required level - 1). Nonnegative values override the price.")]
        public int partsCost = -1;
        public TechStat stat;
        [Min(0)] public float amount = 1;
        public bool milestone;
        public int Cost => partsCost == -1
            ? (requiredLevel > 0 && requiredLevel - 1 <= int.MaxValue / 250 ? (requiredLevel - 1) * 250 : -1)
            : partsCost >= 0 ? partsCost : -1;
        public string StatName => stat == TechStat.HitPoints ? "HP" : stat == TechStat.Damage ? "DAMAGE" : stat.ToString().ToUpperInvariant();
        public string Reward => "+" + amount.ToString("0.##") + (stat == TechStat.HitPoints || stat == TechStat.Armor ? " " : "% ") + StatName;
    }

    [CreateAssetMenu(menuName = "MegaTanks/Progression/Tech Tree")]
    public sealed class TechTreeDefinition : ScriptableObject
    {
        [Tooltip("Existing rewards retain their identities. HP and damage form independent branches; milestones attach to the preceding branch tier.")]
        public List<TechNode> nodes = new List<TechNode>();

        public bool RequiresAny(int index) => nodes[index].stat == TechStat.Evasion;

        // Resolve by level rather than list position so rearranging presentation never changes save identities.
        public int[] Prerequisites(int index)
        {
            var node = nodes[index];
            if (node.stat == TechStat.Evasion)
            {
                int hp = Previous(index, TechStat.HitPoints), damage = Previous(index, TechStat.Damage);
                if (hp < 0) return damage < 0 ? Array.Empty<int>() : new[] { damage };
                return damage < 0 ? new[] { hp } : new[] { hp, damage };
            }
            var stat = node.stat == TechStat.Armor ? TechStat.HitPoints
                : node.stat == TechStat.Accuracy ? TechStat.Damage : node.stat;
            int previous = Previous(index, stat);
            return previous < 0 ? Array.Empty<int>() : new[] { previous };
        }

        int Previous(int index, TechStat stat)
        {
            int result = -1;
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].stat == stat && nodes[i].requiredLevel < nodes[index].requiredLevel
                    && (result < 0 || nodes[i].requiredLevel > nodes[result].requiredLevel)) result = i;
            return result;
        }

        public void Validate()
        {
            if (nodes == null || nodes.Count == 0) throw new InvalidOperationException("Tech tree needs at least one node.");
            var ids = new HashSet<string>();
            foreach (var node in nodes)
                if (node == null || string.IsNullOrWhiteSpace(node.id) || !ids.Add(node.id)
                    || node.requiredLevel < 1 || node.Cost < 0 || !Enum.IsDefined(typeof(TechStat), node.stat)
                    || float.IsNaN(node.amount) || float.IsInfinity(node.amount) || node.amount <= 0)
                    throw new InvalidOperationException("Tech nodes need unique IDs, valid levels, nonnegative costs and finite positive rewards.");
        }

        public void SetTestDefaults(int count = 100)
        {
            nodes.Clear();
            int regular = 0;
            for (int level = 1; level <= count; level++)
            {
                bool special = level % 10 == 0;
                TechStat stat = special ? new[] { TechStat.Armor, TechStat.Accuracy, TechStat.Evasion }[(level / 10 - 1) % 3]
                    : regular++ % 2 == 0 ? TechStat.HitPoints : TechStat.Damage;
                nodes.Add(new TechNode { id = "tech-" + level.ToString("000"), requiredLevel = level,
                    stat = stat, amount = stat == TechStat.HitPoints ? 10 : 1, milestone = special });
            }
        }
    }
}
