using System;
using System.Collections.Generic;
using System.Linq;

namespace MegaTanks
{
    public enum UnitRarity { Rare, Epic, Legendary }

    // No Unity or persistence dependency: deterministic rules for on-device rolls.
    [Serializable] public sealed class GachaOutcome
    {
        public UnitRarity rarity;
        public bool unit;
        public int weight;
    }
    [Serializable] public sealed class GachaUnit
    {
        public string id, classId;
        public UnitRarity rarity;
    }
    [Serializable] public sealed class GachaBanner
    {
        public string id, gachaId;
        public string[] classes;
        public GachaUnit[] units;
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(gachaId) || classes == null || classes.Length == 0 ||
                classes.Any(string.IsNullOrWhiteSpace) || classes.Distinct().Count() != classes.Length || units == null || units.Length == 0 ||
                units.Any(u => u == null || string.IsNullOrWhiteSpace(u.id) || !classes.Contains(u.classId) || !Enum.IsDefined(typeof(UnitRarity), u.rarity)) ||
                units.Select(u => u.id).Distinct().Count() != units.Length)
                throw new ArgumentException("Invalid gacha banner.");
        }
    }
    [Serializable] public sealed class GachaConfig
    {
        public GachaOutcome[] baseTable;
        public int unitPity, legendaryPity, singleCost, multiCost, duplicateFragments, fragmentAmount, unlockFragments;
        public int[] unitPityWeights;
        public int[] wishlistChances;
        public GachaBanner[] banners;
        public void Validate()
        {
            if (baseTable == null || baseTable.Length != 6 || baseTable.Any(o => o == null || o.weight < 0 || !Enum.IsDefined(typeof(UnitRarity), o.rarity)) ||
                baseTable.Sum(o => (long)o.weight) != 100 || baseTable.Select(o => o.rarity + ":" + o.unit).Distinct().Count() != 6)
                throw new ArgumentException("Gacha base weights must contain all six outcomes and sum to 100.");
            if (unitPity < 1 || legendaryPity < unitPity || singleCost < 1 || multiCost < 1 || duplicateFragments < 1 || fragmentAmount < 1 || unlockFragments < 1 ||
                unitPityWeights == null || unitPityWeights.Length != 2 || unitPityWeights.Any(w => w < 0) || unitPityWeights.Sum(w => (long)w) != 100 ||
                wishlistChances == null || wishlistChances.Length != 5 || wishlistChances.Any(c => c < 0 || c > 100) || wishlistChances[4] != 100 ||
                !wishlistChances.SequenceEqual(wishlistChances.OrderBy(c => c))) throw new ArgumentException("Invalid gacha rules.");
            if (banners == null || banners.Length == 0 || banners.Any(b => b == null) || banners.Select(b => b.id).Distinct().Count() != banners.Length)
                throw new ArgumentException("Invalid gacha banners.");
            foreach (var banner in banners)
            {
                banner.Validate();
                if (!baseTable.Any(o => o.weight > 0 && banner.units.Any(u => u.rarity == o.rarity)))
                    throw new ArgumentException("Banner has no positive eligible base outcomes.");
            }
        }
    }
    [Serializable] public sealed class GachaWish { public string classId, unitId; }
    [Serializable] public sealed class GachaState
    {
        public string gachaId;
        public int rollsSinceUnit, rollsSinceLegendary, wishlistLevel;
        public long rollIndex;
        public List<GachaWish> wishlist = new List<GachaWish>();
        public GachaState Copy() => new GachaState {
            gachaId = gachaId, rollsSinceUnit = rollsSinceUnit, rollsSinceLegendary = rollsSinceLegendary,
            wishlistLevel = wishlistLevel, rollIndex = rollIndex,
            wishlist = wishlist.Select(w => new GachaWish { classId = w.classId, unitId = w.unitId }).ToList()
        };
    }
    public interface IGachaRandom { double Next(); }
    public sealed class SeededGachaRandom : IGachaRandom
    {
        readonly Random random;
        public SeededGachaRandom(int seed) { random = new Random(seed); }
        public double Next() => random.NextDouble();
    }
    [Serializable] public sealed class GachaResult
    {
        public string unitId;
        public UnitRarity rarity;
        public bool unit, duplicate;
        public int fragments;
        public GachaState before, after;
    }
    public sealed class GachaRules
    {
        readonly GachaConfig config;
        readonly IGachaRandom random;
        public GachaRules(GachaConfig config, IGachaRandom random)
        {
            config.Validate(); this.config = config; this.random = random ?? throw new ArgumentNullException(nameof(random));
        }
        double Next()
        {
            double value = random.Next();
            if (double.IsNaN(value) || value < 0 || value >= 1) throw new InvalidOperationException("RNG must return [0,1).");
            return value;
        }
        T Uniform<T>(T[] pool) => pool[(int)(Next() * pool.Length)];
        T Weighted<T>(T[] pool, Func<T,int> weight)
        {
            int total = pool.Sum(weight);
            if (total <= 0) throw new InvalidOperationException("No eligible weighted outcomes.");
            double value = Next() * total;
            foreach (var entry in pool) { value -= weight(entry); if (value < 0) return entry; }
            return pool[pool.Length - 1];
        }
        public void Reconcile(GachaState state, GachaBanner banner)
        {
            banner.Validate();
            if (state.gachaId != banner.gachaId) throw new ArgumentException("State belongs to a different gacha.");
            state.rollsSinceUnit = Math.Max(0, Math.Min(config.unitPity - 1, state.rollsSinceUnit));
            state.rollsSinceLegendary = Math.Max(0, Math.Min(config.legendaryPity - 1, state.rollsSinceLegendary));
            state.wishlistLevel = Math.Max(0, Math.Min(config.wishlistChances.Length - 1, state.wishlistLevel));
            state.wishlist = (state.wishlist ?? new List<GachaWish>()).Where(w => w != null && banner.classes.Contains(w.classId) &&
                banner.units.Any(u => u.id == w.unitId && u.classId == w.classId && u.rarity == UnitRarity.Legendary))
                .GroupBy(w => w.classId).Select(g => g.First()).ToList();
        }
        public string[] MissingClasses(GachaState state, GachaBanner banner) => banner.classes.Where(c =>
            !state.wishlist.Any(w => w.classId == c && banner.units.Any(u => u.id == w.unitId && u.classId == c && u.rarity == UnitRarity.Legendary))).ToArray();
        public void SetWish(GachaState state, GachaBanner banner, string classId, string unitId)
        {
            Reconcile(state, banner);
            if (!banner.classes.Contains(classId) || (unitId != null && !banner.units.Any(u => u.id == unitId && u.classId == classId && u.rarity == UnitRarity.Legendary)))
                throw new ArgumentException("Wishlist selections must be legendary units of this class in this banner.");
            state.wishlist.RemoveAll(w => w.classId == classId);
            if (unitId != null) state.wishlist.Add(new GachaWish { classId = classId, unitId = unitId });
        }
        public GachaResult Roll(GachaState state, GachaBanner banner)
        {
            Reconcile(state, banner);
            var before = state.Copy();
            bool hasLegendary = banner.units.Any(u => u.rarity == UnitRarity.Legendary);
            GachaOutcome outcome;
            if (hasLegendary && state.rollsSinceLegendary >= config.legendaryPity - 1)
                outcome = new GachaOutcome { unit = true, rarity = UnitRarity.Legendary };
            else if (state.rollsSinceUnit >= config.unitPity - 1)
            {
                var eligible = new[] {
                    new GachaOutcome { unit = true, rarity = UnitRarity.Rare, weight = config.unitPityWeights[0] },
                    new GachaOutcome { unit = true, rarity = UnitRarity.Epic, weight = config.unitPityWeights[1] }
                }.Where(o => banner.units.Any(u => u.rarity == o.rarity) && o.weight > 0).ToArray();
                // A future legendary-only banner still guarantees a unit instead of hanging.
                outcome = eligible.Length > 0 ? Weighted(eligible, o => o.weight) : new GachaOutcome { unit = true, rarity = UnitRarity.Legendary };
            }
            else
            {
                // Conditional sampling is equivalent to rerolling empty pools, without an unbounded loop.
                outcome = Weighted(config.baseTable.Where(o => banner.units.Any(u => u.rarity == o.rarity)).ToArray(), o => o.weight);
            }
            var pool = banner.units.Where(u => u.rarity == outcome.rarity).ToArray();
            GachaUnit selected;
            if (outcome.unit && outcome.rarity == UnitRarity.Legendary && MissingClasses(state, banner).Length == 0)
            {
                var wishes = pool.Where(u => state.wishlist.Any(w => w.unitId == u.id)).ToArray();
                selected = Uniform(Next() * 100 < config.wishlistChances[state.wishlistLevel] ? wishes : pool);
                state.wishlistLevel = wishes.Contains(selected) ? 0 : Math.Min(state.wishlistLevel + 1, config.wishlistChances.Length - 1);
            }
            else selected = Uniform(pool);
            state.rollsSinceUnit = outcome.unit ? 0 : Math.Min(config.unitPity - 1, state.rollsSinceUnit + 1);
            state.rollsSinceLegendary = outcome.unit && outcome.rarity == UnitRarity.Legendary ? 0 : Math.Min(config.legendaryPity - 1, state.rollsSinceLegendary + 1);
            state.rollIndex = checked(state.rollIndex + 1);
            return new GachaResult { unitId = selected.id, rarity = outcome.rarity, unit = outcome.unit,
                fragments = outcome.unit ? 0 : config.fragmentAmount, before = before, after = state.Copy() };
        }
    }
}
