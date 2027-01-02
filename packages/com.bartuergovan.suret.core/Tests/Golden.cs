using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Suret.Core;
using Suret.Data;

namespace Suret.Tests
{
    /// <summary>Finds the files next to this one, so the same tests run in Unity and in plain dotnet.</summary>
    internal static class Golden
    {
        public static Rules ReadRules() => RulesJson.Read(File.ReadAllText(Path.Combine(Here(), "..", "Runtime", "Resources", "suret-rules.json")));

        public static byte[] ReadResource(string file) => File.ReadAllBytes(Path.Combine(Here(), "..", "Runtime", "Resources", file));

        public static List<T> Read<T>(string file) => ReadOne<List<T>>(file);

        public static T ReadOne<T>(string file) => JsonConvert.DeserializeObject<T>(File.ReadAllText(Path.Combine(Here(), "Golden", file)))!;

        private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(Path.GetFullPath(path))!;
    }

    internal sealed class RngCase
    {
        public int Seed { get; set; }
        public List<double> Draws { get; set; } = new List<double>();
    }

    internal sealed class GearCase
    {
        public string Id { get; set; } = "";
        public int Rarity { get; set; }
        public string? Element { get; set; }
    }

    internal sealed class ExpectedStats
    {
        public double MaxHp { get; set; }
        public double Speed { get; set; }
        public double Damage { get; set; }
        public double Cooldown { get; set; }
        public double Area { get; set; }
        public double Critical { get; set; }
        public double SkillCooldown { get; set; }
        public double Magnet { get; set; }
    }

    internal sealed class StatsCase
    {
        public string Hero { get; set; } = "";
        public string Weapon { get; set; } = "";
        public int WeaponRarity { get; set; }
        public Dictionary<string, double> Work { get; set; } = new Dictionary<string, double>();
        public Dictionary<string, int> Tree { get; set; } = new Dictionary<string, int>();
        public string? Rune { get; set; }
        public int RuneRarity { get; set; }
        public Dictionary<string, GearCase> Gear { get; set; } = new Dictionary<string, GearCase>();
        public Condition Condition { get; set; } = new Condition();
        public Dictionary<string, double> Mods { get; set; } = new Dictionary<string, double>();
        public Dictionary<string, int> Elements { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> Roads { get; set; } = new Dictionary<string, int>();
        public string? Lead { get; set; }
        public Dictionary<string, int> Sets { get; set; } = new Dictionary<string, int>();
        public ExpectedStats Stats { get; set; } = new ExpectedStats();

        public Loadout Build(Rules rules)
        {
            var loadout = new Loadout(rules, Hero) { WeaponId = Weapon, WeaponRarity = WeaponRarity, RuneId = Rune, RuneRarity = RuneRarity };
            foreach (var work in Work) loadout.WeaponWork.Add(work.Key, work.Value);
            foreach (var rank in Tree) loadout.TreeRanks.Add(rank.Key, rank.Value);
            foreach (var piece in Gear) loadout.Gear.Add(piece.Key, new GearPiece(piece.Value.Id, piece.Value.Rarity, piece.Value.Element));
            loadout.Rebuild();
            return loadout;
        }
    }

    internal sealed class EffectCase
    {
        public string Blow { get; set; } = "";
        public string Place { get; set; } = "";
        public int Round { get; set; }
        public double Effect { get; set; }
    }

    internal sealed class ClimbFrame
    {
        public int Step { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Hp { get; set; }
        public int Face { get; set; }
        /// <summary>How full the sin of the hero is: his watch, his debt, his rage.</summary>
        public double Sin { get; set; }
        public double Shell { get; set; }
        public double Gold { get; set; }
        public int Kills { get; set; }
        public int Foes { get; set; }
        public double FoeX { get; set; }
        public double FoeHp { get; set; }
        public int Coins { get; set; }
        public int Shots { get; set; }
        public bool Done { get; set; }
        public int Have { get; set; }
    }

    internal sealed class ClimbCard
    {
        public string Key { get; set; } = "";
        public int Rarity { get; set; }
        public string? Element { get; set; }
        public double Price { get; set; }
        public double Cost { get; set; }
    }

    internal sealed class ClimbGear
    {
        public string Slot { get; set; } = "";
        public string Id { get; set; } = "";
        public int Rarity { get; set; }
        public string? Element { get; set; }
        public double Paid { get; set; }
    }

    /// <summary>Everything one can see in a shop.</summary>
    internal sealed class ClimbRest
    {
        public double Gold { get; set; }
        public string? Penalty { get; set; }
        public string? Talk { get; set; }
        public List<string>? Smith { get; set; }
        public List<RoadChoice> Roads { get; set; } = new List<RoadChoice>();
        public List<ClimbCard?> Shop { get; set; } = new List<ClimbCard?>();

        // Only at the end of the rest.
        public string? Weapon { get; set; }
        public int WeaponRarity { get; set; }
        public string? Element { get; set; }
        public Dictionary<string, double> Work { get; set; } = new Dictionary<string, double>();
        public List<ClimbGear> Gear { get; set; } = new List<ClimbGear>();
        public Dictionary<string, int> Elements { get; set; } = new Dictionary<string, int>();
        public List<string> Risks { get; set; } = new List<string>();
        public double MaxHp { get; set; }
        public int Souls { get; set; }
    }

    internal sealed class ClimbRound
    {
        /// <summary>The bot changes its mind every seventh step, so only those are written down: x, y, aim, skill, dash.</summary>
        public const int StepsPerInput = 7;

        public int Round { get; set; }
        public List<List<double?>> Inputs { get; set; } = new List<List<double?>>();
        public List<ClimbFrame> Frames { get; set; } = new List<ClimbFrame>();
        /// <summary>What the bot did in the shop, each with its details: "buy 2", "sell head", "go 1".</summary>
        public List<List<string>> Actions { get; set; } = new List<List<string>>();
        public ClimbRest? After { get; set; }
        /// <summary>Gold the bot was handed for shopping.</summary>
        public double Gift { get; set; }
        public ClimbRest? End { get; set; }
    }

    internal sealed class EncounterCases
    {
        public List<PlanCase> Plans { get; set; } = new List<PlanCase>();
        public List<MeetingCase> Meetings { get; set; } = new List<MeetingCase>();
    }

    internal sealed class PlanCase
    {
        public int Seed { get; set; }
        public List<int> At { get; set; } = new List<int>();
    }

    internal sealed class MeetingCase
    {
        public string Talk { get; set; } = "";
        public int Choice { get; set; }
        public int Seed { get; set; }
        public double Start { get; set; }
        public string Weapon { get; set; } = "";
        public int Rarity { get; set; }
        public string Says { get; set; } = "";
        public double Gold { get; set; }
        public int Souls { get; set; }
        public string? Penalty { get; set; }
        public bool Smith { get; set; }
        public bool Treat { get; set; }
        public List<string>? Ambush { get; set; }
        public int WeaponRarity { get; set; }
        public Dictionary<string, double> Blessings { get; set; } = new Dictionary<string, double>();
        public List<string> Gear { get; set; } = new List<string>();
        public List<string> Risks { get; set; } = new List<string>();
        public double Next { get; set; }
    }

    internal sealed class ClimbCase
    {
        public int Seed { get; set; }
        public string Way { get; set; } = "";
        public string Weapon { get; set; } = "";
        public double ExtraHealth { get; set; }
        public string Boss { get; set; } = "";
        public List<int> TalkAt { get; set; } = new List<int>();
        public List<ClimbRound> Rounds { get; set; } = new List<ClimbRound>();
        public bool Lost { get; set; }

        // Only for those that begin above the gate.
        public string? Summit { get; set; }
        public int Start { get; set; }
        public RoadChoice? Road { get; set; }
        public double ExtraDamage { get; set; }
        public bool Won { get; set; }
        public int? Souls { get; set; }
    }

    internal sealed class PowerCase
    {
        public int Seed { get; set; }
        public Dictionary<string, int> Tree { get; set; } = new Dictionary<string, int>();
        public string? Rune { get; set; }
        public int RuneRarity { get; set; }
        public string Weapon { get; set; } = "";
        public double Gold { get; set; }
        public int Rarity { get; set; }
        /// <summary>Null: the first round, where the fight chooses the map.</summary>
        public string? Place { get; set; }
        public int Start { get; set; }
        public double Health { get; set; }
        public ClimbRound Round { get; set; } = new ClimbRound();
        public int Souls { get; set; }
        public bool Revived { get; set; }
    }

    /// <summary>One round of any hero, as he comes from his tree, dressed or not.</summary>
    internal sealed class HeroCase
    {
        public string Hero { get; set; } = "";
        public int Seed { get; set; }
        public string Way { get; set; } = "";
        public Dictionary<string, int> Tree { get; set; } = new Dictionary<string, int>();
        public string Weapon { get; set; } = "";
        public int Rarity { get; set; }
        public double Health { get; set; }
        public List<ClimbGear> Gear { get; set; } = new List<ClimbGear>();
        public string? Place { get; set; }
        public int Start { get; set; }
        public ClimbRound Round { get; set; } = new ClimbRound();
    }

    internal sealed class TreeCase
    {
        public string Hero { get; set; } = "";
        public int Most { get; set; }
        public int Settled { get; set; }
        public List<TreeWalk> Walks { get; set; } = new List<TreeWalk>();
    }

    internal sealed class TreeWalk
    {
        /// <summary>What was done, its details, what the web game said, souls after it.</summary>
        public List<List<string>> Steps { get; set; } = new List<List<string>>();
        public Dictionary<string, int> Ranks { get; set; } = new Dictionary<string, int>();
        public int Held { get; set; }
    }

    /// <summary>One round of the upper half, up to the moment where the web game no longer agrees with itself when the last digit of a sine changes.</summary>
    internal sealed class SlopeCase
    {
        public int Seed { get; set; }
        public string Way { get; set; } = "";
        public string Weapon { get; set; } = "";
        public double Damage { get; set; }
        public int Start { get; set; }
        public RoadChoice Road { get; set; } = new RoadChoice();
        public ClimbRound Round { get; set; } = new ClimbRound();
    }

    internal sealed class SoundCase
    {
        public string Name { get; set; } = "";
        public List<SoundLayer> Layers { get; set; } = new List<SoundLayer>();
        /// <summary>How loud each fiftieth of a second is.</summary>
        public List<double> Loud { get; set; } = new List<double>();
    }

    internal sealed class OutfitCase
    {
        public sealed class Piece
        {
            public string Slot { get; set; } = "";
            public string Id { get; set; } = "";
            public int Rarity { get; set; }
            public string? Element { get; set; }
        }

        public string Hero { get; set; } = "";
        public string Weapon { get; set; } = "";
        public List<Piece> Gear { get; set; } = new List<Piece>();
        public string Pose { get; set; } = "";
        public int Frame { get; set; }
        public int Leg { get; set; }
        public int Pixels { get; set; }
        public uint Hash { get; set; }
    }

    internal sealed class KeeperCase
    {
        public string Hero { get; set; } = "";
        public string Boss { get; set; } = "";
        public int Seed { get; set; }
        public Dictionary<string, int> Tree { get; set; } = new Dictionary<string, int>();
        public string Weapon { get; set; } = "";
        public double Health { get; set; }
        public double Damage { get; set; }
        public ClimbRound Round { get; set; } = new ClimbRound();
    }

    internal sealed class GateCase
    {
        public int Seed { get; set; }
        public string Boss { get; set; } = "";
        public string Weapon { get; set; } = "";
        public double Damage { get; set; }
        public double Leech { get; set; }
        public bool Won { get; set; }
        public ClimbRound Round { get; set; } = new ClimbRound();
    }
}
