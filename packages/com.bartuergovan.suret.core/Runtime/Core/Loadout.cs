using System;
using System.Collections;
using System.Collections.Generic;

namespace Suret.Core
{
    public enum Road { Tank, Fighter, Caster }

    /// <summary>One worn item: which one, how rare, the element it carries (or none) and what was paid for it.</summary>
    public sealed class GearPiece
    {
        public GearPiece(string id, int rarity, string? element = null, double paid = 0)
        {
            Id = id;
            Rarity = rarity;
            Element = element;
            Paid = paid;
        }

        public string Id { get; }
        public int Rarity { get; internal set; }
        public string? Element { get; internal set; }
        public double Paid { get; internal set; }
    }

    /// <summary>
    /// What is worn, in the order it was put on. A plain Dictionary does not promise an order once something was taken off,
    /// and here the order matters: it decides which element strikes first, and so which dice are thrown first.
    /// </summary>
    public sealed class WornGear : IEnumerable<KeyValuePair<string, GearPiece>>
    {
        private readonly List<KeyValuePair<string, GearPiece>> _worn = new List<KeyValuePair<string, GearPiece>>();

        public int Count => _worn.Count;

        public IEnumerable<GearPiece> Values
        {
            get { foreach (var pair in _worn) yield return pair.Value; }
        }

        public GearPiece? At(string slot)
        {
            var place = Find(slot);
            return place < 0 ? null : _worn[place].Value;
        }

        public GearPiece this[string slot]
        {
            get => At(slot) ?? throw new KeyNotFoundException(slot);
            set
            {
                var pair = new KeyValuePair<string, GearPiece>(slot, value);
                var place = Find(slot);
                if (place < 0) _worn.Add(pair);
                else _worn[place] = pair;
            }
        }

        public void Add(string slot, GearPiece piece) => this[slot] = piece;
        public bool Has(string slot) => Find(slot) >= 0;
        public void Remove(string slot) => _worn.RemoveAll(pair => pair.Key == slot);
        public IEnumerator<KeyValuePair<string, GearPiece>> GetEnumerator() => _worn.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private int Find(string slot) => _worn.FindIndex(pair => pair.Key == slot);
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
        /// <summary>An element worked into the weapon. Weapons born with one keep their own.</summary>
        public string? WeaponElement { get; set; }
        /// <summary>Gold in the weapon: its price and all work done on it.</summary>
        public double WeaponPaid { get; set; }
        public int WorksDone { get; set; }
        public WeaponDef Weapon => _rules.Weapons[WeaponId];
        public RarityDef WeaponRarityDef => _rules.Rarities[WeaponRarity];
        /// <summary>Work done on the weapon in the shop, in percent: dmg, rate, area, crit.</summary>
        public Dictionary<string, double> WeaponWork { get; } = new Dictionary<string, double>();

        /// <summary>Slot name to worn item. The key is the slot, so a slot can never hold two things.</summary>
        public WornGear Gear { get; } = new WornGear();
        /// <summary>What the road gave or took for good: gifts, curses, risks.</summary>
        public Mods Blessings { get; } = new Mods();
        public Dictionary<string, int> TreeRanks { get; } = new Dictionary<string, int>();
        public string? RuneId { get; set; }
        public int RuneRarity { get; set; }

        public Mods Mods { get; private set; } = new Mods();
        public IReadOnlyDictionary<string, int> Elements => _elements;
        public IReadOnlyDictionary<string, int> Sets => _sets;
        /// <summary>The road most items lean to, once there are three of them.</summary>
        public Road? Lead { get; private set; }

        /// <summary>The road chosen in the tree, 0 to 2. It brings the second skill.</summary>
        public int? Path { get; private set; }

        public int CountOf(Road road) => _roads[(int)road];
        public bool Walks(Road road, int pieces) => CountOf(road) >= pieces;
        /// <summary>"cut", "crush"... or "spell:fire" for a weapon of magic.</summary>
        public string Blow => Weapon.Style == "spell" ? "spell:" + (Weapon.InnateElement ?? "dark") : Weapon.Style;
        public double Work(string id) => WeaponWork.TryGetValue(id, out var percent) ? percent / 100 : 0;

        /// <summary>Count everything again. Call it after any change to the weapon, the gear, the tree or the rune.</summary>
        public void Rebuild()
        {
            Mods = new Mods();
            AddTree();
            AddRune();
            Mods.Add(Blessings.All);
            AddGear();
            CountElements();
            CountRoads();
            CountSets();
            AddSetBonuses();
            TurnWastedSwitchesIntoDamage();
        }

        private void AddTree()
        {
            Path = null;
            foreach (var node in _rules.Trees[HeroId])
            {
                TreeRanks.TryGetValue(node.Id, out var ranks);
                if (ranks > 0 && node.Opens != null) Path = node.Opens;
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
            AddElement(WeaponElement ?? Weapon.InnateElement);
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
