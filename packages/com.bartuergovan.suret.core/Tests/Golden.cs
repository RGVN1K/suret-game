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

        public static List<T> Read<T>(string file) => JsonConvert.DeserializeObject<List<T>>(File.ReadAllText(Path.Combine(Here(), "Golden", file)))!;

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

    internal sealed class FightHands
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double? Aim { get; set; }
        public bool Skill { get; set; }
        public bool Dash { get; set; }
    }

    internal sealed class FightFrame
    {
        public int Step { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Hp { get; set; }
        public int Face { get; set; }
        public double Vigil { get; set; }
        public double Gold { get; set; }
        public int Kills { get; set; }
        public int Foes { get; set; }
        public double FoeX { get; set; }
        public double FoeHp { get; set; }
        public int Coins { get; set; }
    }

    internal sealed class FightCase
    {
        /// <summary>The bot changes its mind every seventh step, so only those are written down.</summary>
        public const int StepsPerInput = 7;

        public int Seed { get; set; }
        public string Way { get; set; } = "";
        public string Weapon { get; set; } = "";
        /// <summary>Extra health of the goblins: 0 is usual, 3 is four times as much.</summary>
        public double Tough { get; set; }
        public int Variant { get; set; }
        public List<FightHands> Inputs { get; set; } = new List<FightHands>();
        public List<FightFrame> Frames { get; set; } = new List<FightFrame>();
        public bool Won { get; set; }
    }
}
