using System;
using System.Collections.Generic;

namespace Suret.Core
{
    public enum Road { Tank, Fighter, Caster }

    /// <summary>One worn item: which one, how rare, and the element it rolled (or none).</summary>
    public sealed class GearPiece
    {
        public GearPiece(string id, int rarity, string? element = null)
        {
            Id = id;
            Rarity = rarity;
            Element = element;
        }

        public string Id { get; }
        public int Rarity { get; }
        public string? Element { get; }
    }

    /// <summary>
    /// What the hero brings to a fight: weapon, worn items, skill tree and rune.
    /// The totals are never patched when something changes. They are counted again from nothing (<see cref="Rebuild"/>),
    /// so buying and selling can never leave a leftover number behind.
    /// </summary>
    public sealed class Loadout
    {
        private const int MaxElementLevel = 3;
        private const int PiecesForLead = 3;
        private const double DamagePerWastedSwitch = 0.12;

        private readonly Rules _rules;
        private readonly int[] _roads = new int[3];
        private readonly Dictionary<string, int> _elements = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _sets = new Dictionary<string, int>();

        public Loadout(Rules rules, string heroId)
        {
            _rules = rules;
            HeroId = heroId;
            Hero = rules.Heroes[heroId];
            WeaponId = Hero.Weapons[0];
            Rebuild();
        }

        public string HeroId { get; }
        public HeroDef Hero { get; }

        public string WeaponId { get; set; }
        public int WeaponRarity { get; set; }
        public WeaponDef Weapon => _rules.Weapons[WeaponId];
        public RarityDef WeaponRarityDef => _rules.Rarities[WeaponRarity];
        /// <summary>Work done on the weapon in the shop, in percent: dmg, rate, area, crit.</summary>
        public Dictionary<string, double> WeaponWork { get; } = new Dictionary<string, double>();

        /// <summary>Slot name to worn item. The key is the slot, so a slot can never hold two things.</summary>
        public Dictionary<string, GearPiece> Gear { get; } = new Dictionary<string, GearPiece>();
        public Dictionary<string, int> TreeRanks { get; } = new Dictionary<string, int>();
        public string? RuneId { get; set; }
        public int RuneRarity { get; set; }

        public Mods Mods { get; private set; } = new Mods();
        public IReadOnlyDictionary<string, int> Elements => _elements;
        public IReadOnlyDictionary<string, int> Sets => _sets;
        /// <summary>The road most items lean to, once there are three of them.</summary>
        public Road? Lead { get; private set; }

        public int CountOf(Road road) => _roads[(int)road];
        public bool Walks(Road road, int pieces) => CountOf(road) >= pieces;
        public double Work(string id) => WeaponWork.TryGetValue(id, out var percent) ? percent / 100 : 0;

        /// <summary>Count everything again. Call it after any change to the weapon, the gear, the tree or the rune.</summary>
        public void Rebuild()
        {
            Mods = new Mods();
            AddTree();
            AddRune();
            AddGear();
            CountElements();
            CountRoads();
            CountSets();
            AddSetBonuses();
            TurnWastedSwitchesIntoDamage();
        }

        private void AddTree()
        {
            foreach (var node in _rules.Trees[HeroId])
            {
                TreeRanks.TryGetValue(node.Id, out var ranks);
                for (var i = 0; i < ranks; i++) Mods.Add(node.Mods);
            }
        }

        private void AddRune()
        {
            if (RuneId != null) Mods.Add(_rules.Runes[RuneId].Mods, _rules.Rarities[RuneRarity].ItemPower);
        }

        private void AddGear()
        {
            foreach (var piece in Gear.Values)
            {
                var item = _rules.Item(piece.Id);
                Mods.Add(item.Mods, item.FixedRarity == null ? _rules.Rarities[piece.Rarity].ItemPower : 1);
            }
        }

        private void CountElements()
        {
            _elements.Clear();
            AddElement(Weapon.InnateElement);
            foreach (var piece in Gear.Values) AddElement(piece.Element);
        }

        private void AddElement(string? element)
        {
            if (element == null) return;
            _elements.TryGetValue(element, out var level);
            _elements[element] = Math.Min(MaxElementLevel, level + 1);
        }

        private void CountRoads()
        {
            Array.Clear(_roads, 0, _roads.Length);
            foreach (var piece in Gear.Values)
                switch (_rules.Item(piece.Id).Road)
                {
                    case "tank": _roads[(int)Road.Tank]++; break;
                    case "fighter": _roads[(int)Road.Fighter]++; break;
                    case "caster": _roads[(int)Road.Caster]++; break;
                }

            var best = 0;
            for (var i = 1; i < _roads.Length; i++) if (_roads[i] > _roads[best]) best = i;
            Lead = _roads[best] >= PiecesForLead ? (Road?)best : null;
        }

        private void CountSets()
        {
            _sets.Clear();
            foreach (var piece in Gear.Values)
            {
                var set = _rules.Item(piece.Id).Set;
                if (set == null) continue;
                _sets.TryGetValue(set, out var worn);
                _sets[set] = worn + 1;
            }
        }

        private void AddSetBonuses()
        {
            foreach (var worn in _sets)
                foreach (var step in _rules.Sets[worn.Key].Steps)
                    if (worn.Value >= step.Pieces) Mods.Add(step.Mods);
        }

        /// <summary>
        /// "Your steps leave fire" twice is still one fire. Instead of losing the second copy, the hero hits harder.
        /// </summary>
        private void TurnWastedSwitchesIntoDamage()
        {
            var extra = 0.0;
            foreach (var mod in Mods.All)
                if (mod.Value > 1 && _rules.Switches.Contains(mod.Key)) extra += DamagePerWastedSwitch * (mod.Value - 1);
            if (extra > 0) Mods.Add("dmg", extra);
        }
    }
}
