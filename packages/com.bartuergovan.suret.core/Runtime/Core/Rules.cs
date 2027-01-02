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
        /// <summary>Chance to slip away from a blow, 0 to 1.</summary>
        public double Dodge { get; set; }
        /// <summary>plate, leather or cloth. Some items can only be worn by one family.</summary>
        public string Family { get; set; } = "";
        public List<string> Weapons { get; set; } = new List<string>();
        public LocalizedText Text { get; set; } = new LocalizedText();
        /// <summary>Health, defense, speed, damage and mastery, each from 1 to 5.</summary>
        public List<int> Meters { get; set; } = new List<int>();
        public LocalizedText Essence { get; set; } = new LocalizedText();
        public NamedText Sin { get; set; } = new NamedText();
        public NamedText Skill { get; set; } = new NamedText();
        public StepDef Step { get; set; } = new StepDef();
    }

    /// <summary>The short dash of a hero. Everybody has one, and no two are alike.</summary>
    public sealed class StepDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Text { get; set; } = new LocalizedText();
        public double Length { get; set; }
        public double Lasts { get; set; }
        public double Rests { get; set; }
        /// <summary>How hard it throws those in the way. 0: it goes past them.</summary>
        public double Push { get; set; }
        /// <summary>How it looks: lean, blink, hop, roll, slide, smoke, sink, pounce or float.</summary>
        public string Look { get; set; } = "";
        public string Color { get; set; } = "";
    }

    public sealed class WeaponDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Style { get; set; } = "";
        public double Damage { get; set; }
        public double Cooldown { get; set; }
        public double Range { get; set; }
        /// <summary>How the blow travels: sweep, bolt, orbit, ball, arrow, axe, smash, pool, beam, mine, nova, rift or dual. Each has its own method in Fight.Weapons.</summary>
        public string How { get; set; } = "";
        /// <summary>Width of a sweep in degrees.</summary>
        public double Arc { get; set; }
        /// <summary>How hard it throws foes back. 0 means the usual push.</summary>
        public double Push { get; set; }
        /// <summary>Radius of the ball of a flail.</summary>
        public double Size { get; set; }
        /// <summary>How many foes a bolt visits.</summary>
        public int Jumps { get; set; }
        /// <summary>A bolt made of metal and not of magic.</summary>
        public bool Metal { get; set; }
        /// <summary>How many more foes a thrust goes through.</summary>
        public int Pierces { get; set; }
        /// <summary>How wide it bursts: a ball, a trap, a pool on the ground.</summary>
        public double Radius { get; set; }
        /// <summary>How many foes an arrow goes through, and how many fly at once.</summary>
        public int ArrowPierces { get; set; }
        public int Arrows { get; set; }
        /// <summary>Half the width of a beam.</summary>
        public double Wide { get; set; }
        public bool Ice { get; set; }
        /// <summary>A heavy ball that flies slowly.</summary>
        public bool Slow { get; set; }
        public double Stun { get; set; }
        /// <summary>Share of the damage that comes back as health.</summary>
        public double Drain { get; set; }
        /// <summary>A pool that also heals.</summary>
        public bool Holy { get; set; }
        /// <summary>A weapon with two ways to fight: up to here it is a blade, further away a spell. 0: it has one way.</summary>
        public double Near { get; set; }
        public LocalizedText Text { get; set; } = new LocalizedText();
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
        /// <summary>What it does, in words. One for each rarity, or only one if the rarity is fixed.</summary>
        public List<LocalizedText> Text { get; set; } = new List<LocalizedText>();

        public LocalizedText TextAt(int rarity) => Text[FixedRarity == null ? rarity : 0];

        /// <summary>Rings and trinkets have two places, everything else one.</summary>
        public IReadOnlyList<string> Places => Slot == "ring" || Slot == "trinket" ? new[] { Slot + "1", Slot + "2" } : new[] { Slot };

        public bool CanBeWornBy(string heroId, HeroDef hero) =>
            (Hero == null || Hero == heroId) && (Family == null || Family == hero.Family);
    }

    public sealed class SetStep
    {
        public int Pieces { get; set; }
        public Dictionary<string, double> Mods { get; set; } = new Dictionary<string, double>();
        public LocalizedText Text { get; set; } = new LocalizedText();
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
        /// <summary>The first step of a road: which of the three. Null for all others.</summary>
        public int? Opens { get; set; }
        public LocalizedText Text { get; set; } = new LocalizedText();
        public List<int> Cost { get; set; } = new List<int>();
        public Dictionary<string, double> Mods { get; set; } = new Dictionary<string, double>();
    }

    /// <summary>A road through the tree, with the second skill it teaches.</summary>
    public sealed class PathDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Text { get; set; } = new LocalizedText();
        /// <summary>tank, fighter or caster.</summary>
        public string Road { get; set; } = "";
        public SkillDef Second { get; set; } = new SkillDef();
    }

    public sealed class SkillDef
    {
        public string Id { get; set; } = "";
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Text { get; set; } = new LocalizedText();
        public double Cooldown { get; set; }
    }

    public sealed class FoeDef
    {
        public double Hp { get; set; }
        public double Speed { get; set; }
        public double Damage { get; set; }
        public double Radius { get; set; }
        public int Gold { get; set; }
        /// <summary>Seconds between two shots. 0: it does not shoot.</summary>
        public double ShootsEvery { get; set; }
        public bool Boss { get; set; }
        /// <summary>Percent of a kind of damage it shrugs off. Below zero it takes more.</summary>
        public Dictionary<string, double> Guard { get; set; } = new Dictionary<string, double>();
    }

    public sealed class Solid
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Radius { get; set; }
    }

    /// <summary>A house or a fence: a rectangle cut from the prop sheet, and the line on the ground it stands on.</summary>
    public sealed class PropDef
    {
        public int SheetX { get; set; }
        public int SheetY { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Ground { get; set; }
    }

    /// <summary>A door or a burrow that foes come out of, again and again.</summary>
    public sealed class DenDef
    {
        public double X { get; set; }
        public double Y { get; set; }
        public string Kind { get; set; } = "";
        public int Count { get; set; }
        public double Every { get; set; }
    }

    public sealed class ArenaDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Tip { get; set; } = new LocalizedText();
        public List<Solid> Solids { get; set; } = new List<Solid>();
        public List<PropDef> Props { get; set; } = new List<PropDef>();
        /// <summary>Left, top, right and bottom edge the hero cannot cross.</summary>
        public List<double> Pad { get; set; } = new List<double>();
        /// <summary>One bit for every 4x4 pixels, in base64. On the path the hero is faster, in water slower.</summary>
        public string? Path { get; set; }
        public string? Wet { get; set; }
        /// <summary>Lava that belongs to the place.</summary>
        public string? Hot { get; set; }
        public DenDef? Den { get; set; }
        public RingDef? Ring { get; set; }
        /// <summary>What drifts through the air, only for the picture.</summary>
        public List<string> LeafColors { get; set; } = new List<string>();
        public int Leaves { get; set; }
    }

    /// <summary>An old circle on the ground. Inside it the skill comes back sooner.</summary>
    public sealed class RingDef
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        public bool Holds(double x, double y) => Geometry.Length((x - X) / Width, (y + 10 - Y) / Height) < 1;
    }

    /// <summary>
    /// How thick the crowd is, compared to the first version of the game. Fewer foes are easier to read on the screen,
    /// so each one is tougher, hits a little harder and leaves more gold, and a round asks for about the same work as before.
    /// </summary>
    public sealed class CrowdScale
    {
        public double Count { get; set; } = 1;
        public double Health { get; set; } = 1;
        public double Damage { get; set; } = 1;
        public double Gold { get; set; } = 1;

        /// <summary>The first two rounds were never crowded, so they only go half the way.</summary>
        public static double At(double scale, int round) => round < 3 ? (1 + scale) / 2 : scale;
    }

    public sealed class CrowdEntry
    {
        public string Kind { get; set; } = "";
        public int FromRound { get; set; }
        public double Base { get; set; }
        public double Growth { get; set; }

        /// <summary>How often this kind comes to a place, compared to the others.</summary>
        public double WeightAt(PlaceDef place, int round) => (Base + Growth * round) * (place.Likes.TryGetValue(Kind, out var likes) ? likes : 1);
    }

    public sealed class PlaceDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Danger { get; set; } = new LocalizedText();
        public LocalizedText Story { get; set; } = new LocalizedText();
        /// <summary>How many times more often a kind of foe comes here. Not listed: as often as anywhere.</summary>
        public Dictionary<string, double> Likes { get; set; } = new Dictionary<string, double>();
    }

    public sealed class FarewellDef
    {
        public int FromRound { get; set; }
        public LocalizedText Text { get; set; } = new LocalizedText();
    }

    /// <summary>One of those who hold the gate or the summit.</summary>
    public sealed class BossDef
    {
        public string Id { get; set; } = "";
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Tip { get; set; } = new LocalizedText();
        public LocalizedText Place { get; set; } = new LocalizedText();
        public LocalizedText Story { get; set; } = new LocalizedText();
        /// <summary>What is told when it falls. Only the keepers of the summit have one.</summary>
        public LocalizedText? Epitaph { get; set; }
        /// <summary>What is said when it is wounded, once for each step.</summary>
        public List<LocalizedText> Rage { get; set; } = new List<LocalizedText>();
        /// <summary>What is said when the hero did the one thing it cannot bear.</summary>
        public LocalizedText? Beaten { get; set; }
        public ArenaDef Arena { get; set; } = new ArenaDef();
    }

    public sealed class ElementDef
    {
        public string Id { get; set; } = "";
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Color { get; set; } = "";
        /// <summary>Strength at level 1, 2 and 3. What it means depends on the element.</summary>
        public List<double> Power { get; set; } = new List<double>();
        public List<LocalizedText> Text { get; set; } = new List<LocalizedText>();
    }

    public sealed class RiskDef
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public Dictionary<string, double> Gift { get; set; } = new Dictionary<string, double>();
        public Dictionary<string, double> Curse { get; set; } = new Dictionary<string, double>();
        public LocalizedText GiftText { get; set; } = new LocalizedText();
        public LocalizedText CurseText { get; set; } = new LocalizedText();
    }

    public sealed class NamedText
    {
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Text { get; set; } = new LocalizedText();
    }

    /// <summary>Somebody on the road, and the three things one can answer. What an answer brings is in <see cref="Encounters"/>.</summary>
    public sealed class TalkDef
    {
        public string Id { get; set; } = "";
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Text { get; set; } = new LocalizedText();
        public List<LocalizedText> Answers { get; set; } = new List<LocalizedText>();
    }

    public sealed class Rules
    {
        public Dictionary<string, HeroDef> Heroes { get; set; } = new Dictionary<string, HeroDef>();
        public Dictionary<string, WeaponDef> Weapons { get; set; } = new Dictionary<string, WeaponDef>();
        public Dictionary<string, FoeDef> Foes { get; set; } = new Dictionary<string, FoeDef>();
        /// <summary>Short words in the middle of a fight, by what happened.</summary>
        public Dictionary<string, LocalizedText> Notes { get; set; } = new Dictionary<string, LocalizedText>();
        /// <summary>Place name to its painted maps. A round picks one of them.</summary>
        public Dictionary<string, List<ArenaDef>> Arenas { get; set; } = new Dictionary<string, List<ArenaDef>>();
        public List<CrowdEntry> Crowd { get; set; } = new List<CrowdEntry>();
        public CrowdScale CrowdScale { get; set; } = new CrowdScale();
        /// <summary>Seconds of each round, the first one first.</summary>
        public List<double> RoundLengths { get; set; } = new List<double>();
        /// <summary>Places that can come at each stop, the first one first.</summary>
        public List<List<string>> Roads { get; set; } = new List<List<string>>();
        public Dictionary<string, PlaceDef> Places { get; set; } = new Dictionary<string, PlaceDef>();
        public List<BossDef> Bosses { get; set; } = new List<BossDef>();
        /// <summary>Who can hold the gate, for every hero the same.</summary>
        public List<string> GateBosses { get; set; } = new List<string>();
        /// <summary>Each hero has keepers of his own. One of them waits on the summit.</summary>
        public Dictionary<string, List<string>> SummitBosses { get; set; } = new Dictionary<string, List<string>>();
        public List<ElementDef> Elements { get; set; } = new List<ElementDef>();
        /// <summary>Chance that a weapon or a ring carries an element, by rarity.</summary>
        public List<double> WeaponElementOdds { get; set; } = new List<double>();
        public List<double> RingElementOdds { get; set; } = new List<double>();
        public Dictionary<string, RiskDef> Risks { get; set; } = new Dictionary<string, RiskDef>();
        public Dictionary<string, NamedText> Tasks { get; set; } = new Dictionary<string, NamedText>();
        public Dictionary<string, NamedText> Penalties { get; set; } = new Dictionary<string, NamedText>();
        public List<TalkDef> Talks { get; set; } = new List<TalkDef>();
        public List<RarityDef> Rarities { get; set; } = new List<RarityDef>();
        public List<UpgradeDef> Upgrades { get; set; } = new List<UpgradeDef>();
        public Dictionary<string, RuneDef> Runes { get; set; } = new Dictionary<string, RuneDef>();
        public List<string> Slots { get; set; } = new List<string>();
        public List<ItemDef> Items { get; set; } = new List<ItemDef>();
        public Dictionary<string, SetDef> Sets { get; set; } = new Dictionary<string, SetDef>();
        public Dictionary<string, List<PathDef>> Paths { get; set; } = new Dictionary<string, List<PathDef>>();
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

        /// <summary>What is told when a climb is lost, by how high it came. The highest that fits counts.</summary>
        public List<FarewellDef> Farewells { get; set; } = new List<FarewellDef>();
        public LocalizedText FarewellAt(int round) => Farewells.FindLast(farewell => round >= farewell.FromRound)!.Text;

        public BossDef Boss(string id) => Bosses.Find(boss => boss.Id == id) ?? throw new KeyNotFoundException(id);
        public ElementDef Element(string id) => Elements.Find(element => element.Id == id) ?? throw new KeyNotFoundException(id);
    }
}
