using System.Collections.Generic;

namespace Suret.Core
{
    // The tables of the game as they come from suret-rules.json. They are filled once and only read afterwards.

    public sealed class LocalizedText
    {
        public string En { get; set; } = "";
        public string Tr { get; set; } = "";
    }

    public sealed class HeroDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public double Hp { get; set; }
        public double Speed { get; set; }
        public double SkillCooldown { get; set; }
        public double Armor { get; set; }
        /// <summary>Balance knob: evens out heroes whose weapons are stronger or weaker by nature.</summary>
        public double DamageScale { get; set; }
        /// <summary>plate, leather or cloth. Some items can only be worn by one family.</summary>
        public string Family { get; set; } = "";
        public List<string> Weapons { get; set; } = new List<string>();
    }

    public sealed class WeaponDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Style { get; set; } = "";
        public double Damage { get; set; }
        public double Cooldown { get; set; }
        public double Range { get; set; }
        public bool TwoHanded { get; set; }
        /// <summary>Spells and dual weapons carry an element of their own; the rest are null.</summary>
        public string? InnateElement { get; set; }
    }

    public sealed class RarityDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public double WeaponPower { get; set; }
        public double ItemPower { get; set; }
        public double Price { get; set; }
    }

    public sealed class UpgradeDef
    {
        public string Id { get; set; } = "";
        public LocalizedText Name { get; set; } = new LocalizedText();
        public double Amount { get; set; }
        public double Price { get; set; }
    }

    public sealed class RuneDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public Dictionary<string, double> Mods { get; set; } = new Dictionary<string, double>();
    }

    public sealed class ItemDef
    {
        public string Id { get; set; } = "";
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>head, chest, ring... A ring fits both ring1 and ring2.</summary>
        public string Slot { get; set; } = "";
        public string Element { get; set; } = "";
        public double Price { get; set; }
        /// <summary>Set for items that exist in one rarity only. Their numbers are never scaled.</summary>
        public int? FixedRarity { get; set; }
        public string? Hero { get; set; }
        public string? Family { get; set; }
        public string? Set { get; set; }
        /// <summary>tank, fighter or caster: which way this item leans.</summary>
        public string? Road { get; set; }
        public Dictionary<string, double> Mods { get; set; } = new Dictionary<string, double>();

        public bool CanBeWornBy(string heroId, HeroDef hero) =>
            (Hero == null || Hero == heroId) && (Family == null || Family == hero.Family);
    }

    public sealed class SetStep
    {
        public int Pieces { get; set; }
        public Dictionary<string, double> Mods { get; set; } = new Dictionary<string, double>();
    }

    public sealed class SetDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public List<SetStep> Steps { get; set; } = new List<SetStep>();
    }

    public sealed class TreeNode
    {
        public string Id { get; set; } = "";
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Branch { get; set; } = "";
        public List<string> Needs { get; set; } = new List<string>();
        public string? Excludes { get; set; }
        public List<int> Cost { get; set; } = new List<int>();
        public Dictionary<string, double> Mods { get; set; } = new Dictionary<string, double>();
    }

    public sealed class Rules
    {
        public Dictionary<string, HeroDef> Heroes { get; set; } = new Dictionary<string, HeroDef>();
        public Dictionary<string, WeaponDef> Weapons { get; set; } = new Dictionary<string, WeaponDef>();
        public List<RarityDef> Rarities { get; set; } = new List<RarityDef>();
        public List<UpgradeDef> Upgrades { get; set; } = new List<UpgradeDef>();
        public Dictionary<string, RuneDef> Runes { get; set; } = new Dictionary<string, RuneDef>();
        public List<string> Slots { get; set; } = new List<string>();
        public List<ItemDef> Items { get; set; } = new List<ItemDef>();
        public Dictionary<string, SetDef> Sets { get; set; } = new Dictionary<string, SetDef>();
        public Dictionary<string, List<TreeNode>> Trees { get; set; } = new Dictionary<string, List<TreeNode>>();
        /// <summary>Powers that are either on or off, so owning them twice needs a rule of its own.</summary>
        public HashSet<string> Switches { get; set; } = new HashSet<string>();

        private Dictionary<string, ItemDef>? _itemsById;

        public ItemDef Item(string id)
        {
            if (_itemsById == null)
            {
                var index = new Dictionary<string, ItemDef>();
                foreach (var item in Items) index.Add(item.Id, item);
                _itemsById = index;
            }
            return _itemsById[id];
        }
    }
}
