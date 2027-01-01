using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>Everything that outlives a climb. One of these is written to the disk.</summary>
    public sealed class Saves
    {
        public Dictionary<string, HeroRecord> Heroes { get; set; } = new Dictionary<string, HeroRecord>();
        /// <summary>Runes that were won, and how rare each is.</summary>
        public Dictionary<string, int> Runes { get; set; } = new Dictionary<string, int>();
        /// <summary>The rune that is carried.</summary>
        public string? Rune { get; set; }
        public int BestRound { get; set; }
        /// <summary>How loud, 0 to 1.</summary>
        public double Sound { get; set; } = 1;
        public double Music { get; set; } = 1;
        public string LastHero { get; set; } = "knight";
        /// <summary>A climb that was left and can be gone on with.</summary>
        public ClimbRecord? Run { get; set; }

        public HeroRecord Of(string heroId)
        {
            if (!Heroes.TryGetValue(heroId, out var record)) Heroes.Add(heroId, record = new HeroRecord());
            return record;
        }

        /// <summary>A hero as he stands at the foot of the mountain: his tree, his rune, his first weapon.</summary>
        public Loadout Equip(Rules rules, string heroId)
        {
            var loadout = new Loadout(rules, heroId);
            foreach (var rank in Of(heroId).Ranks) loadout.TreeRanks.Add(rank.Key, rank.Value);
            if (Rune != null && Runes.TryGetValue(Rune, out var rarity))
            {
                loadout.RuneId = Rune;
                loadout.RuneRarity = rarity;
            }
            loadout.Rebuild();
            return loadout;
        }

        /// <summary>The climb is over, won or lost. Its souls go to the hero, and whoever took the summit brings a rune down.</summary>
        public Reward Close(Rules rules, Climb climb)
        {
            Run = null;
            if (climb.Round > BestRound) BestRound = climb.Round;
            var tree = new SoulTree(rules, climb.Loadout.HeroId, Of(climb.Loadout.HeroId));
            var reward = new Reward();
            if (climb.Phase == ClimbPhase.Won) DrawRune(rules, climb.Rng, tree, reward);
            reward.Souls = tree.Gain(climb.SoulsEarned);
            return reward;
        }

        private void DrawRune(Rules rules, Rng rng, SoulTree tree, Reward reward)
        {
            reward.Rune = new List<string>(rules.Runes.Keys)[rng.Below(rules.Runes.Count)];
            var luck = rng.Next();
            reward.RuneRarity = luck < .5 ? 0 : luck < .82 ? 1 : luck < .96 ? 2 : 3;
            if (Runes.TryGetValue(reward.Rune, out var mine) && mine >= reward.RuneRarity) reward.SoulsForRune = tree.Gain(10 + reward.RuneRarity * 10);   // he has a better one
            else Runes[reward.Rune] = reward.RuneRarity;
        }
    }

    /// <summary>What a finished climb brought down the mountain.</summary>
    public sealed class Reward
    {
        /// <summary>Souls the hero could take.</summary>
        public int Souls;
        /// <summary>Only from the summit.</summary>
        public string? Rune;
        public int RuneRarity;
        /// <summary>He had this rune already, at least as good: it broke into souls instead.</summary>
        public int SoulsForRune;
    }

    public sealed class GearRecord
    {
        public string Slot { get; set; } = "";
        public string Id { get; set; } = "";
        public int Rarity { get; set; }
        public string? Element { get; set; }
        public double Paid { get; set; }
    }

    public sealed class CardRecord
    {
        public CardKind Kind { get; set; }
        public string Id { get; set; } = "";
        public int Rarity { get; set; }
        public double Price { get; set; }
        public string? Element { get; set; }
        public double Percent { get; set; }
        public bool Treat { get; set; }
        public bool Locked { get; set; }
    }

    /// <summary>
    /// A climb on paper. It holds the state of the dice too, so a climb that was left and one that was not go on the same way.
    /// Written between two fights only: a fight that was left begins again.
    /// </summary>
    public sealed class ClimbRecord
    {
        public string HeroId { get; set; } = "";
        public uint Dice { get; set; }
        public int Round { get; set; }
        public bool Resting { get; set; }
        public double Gold { get; set; }
        public double LooseGold { get; set; }
        public int Souls { get; set; }
        public int Kills { get; set; }
        public RoadChoice Road { get; set; } = new RoadChoice();
        public List<RoadChoice> Roads { get; set; } = new List<RoadChoice>();
        public string? Penalty { get; set; }
        public string? NextPenalty { get; set; }
        public List<string>? Ambush { get; set; }
        public string GateBoss { get; set; } = "";
        /// <summary>Null in a climb that was left before the summit could be reached. Then it is drawn again.</summary>
        public string? SummitBoss { get; set; }
        public List<string> Felled { get; set; } = new List<string>();
        public List<int> EncountersAt { get; set; } = new List<int>();
        public List<string> TalkedTo { get; set; } = new List<string>();
        public string? Encounter { get; set; }
        public bool SmithIsComing { get; set; }
        public bool TreatIsComing { get; set; }
        public int Rerolls { get; set; }
        public List<string> Risks { get; set; } = new List<string>();
        public List<CardRecord?> Shop { get; set; } = new List<CardRecord?>();
        public List<string>? SmithOffer { get; set; }
        public int SmithJobs { get; set; }
        /// <summary>The task of the last round, for the page that tells how it went.</summary>
        public bool GoalDone { get; set; }

        public string Weapon { get; set; } = "";
        public int WeaponRarity { get; set; }
        public string? WeaponElement { get; set; }
        public double WeaponPaid { get; set; }
        public int WorksDone { get; set; }
        public Dictionary<string, double> WeaponWork { get; set; } = new Dictionary<string, double>();
        public List<GearRecord> Gear { get; set; } = new List<GearRecord>();
        public Dictionary<string, double> Blessings { get; set; } = new Dictionary<string, double>();
        public Dictionary<string, int> Tree { get; set; } = new Dictionary<string, int>();
        public string? Rune { get; set; }
        public int RuneRarity { get; set; }
        public List<double> Body { get; set; } = new List<double>();
    }
}
