using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>
    /// Everything that makes a hero stronger speaks through one list of named numbers: "dmg" 0.12, "armor" 2.
    /// Items, sets, runes and the skill tree only add to this list, so a new item never needs new code.
    /// </summary>
    public sealed class Mods
    {
        private readonly Dictionary<string, double> _values = new Dictionary<string, double>();

        public double this[string key] => _values.TryGetValue(key, out var value) ? value : 0;

        public bool Has(string key) => this[key] != 0;

        public IReadOnlyDictionary<string, double> All => _values;

        public void Add(string key, double amount) => _values[key] = this[key] + amount;

        public void Add(IReadOnlyDictionary<string, double> mods, double scale = 1)
        {
            foreach (var pair in mods) Add(pair.Key, pair.Value * scale);
        }
    }
}
