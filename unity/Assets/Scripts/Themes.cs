using System.Collections.Generic;
using Suret.Core;

namespace Suret.Game
{
    /// <summary>What a blow looks like. Every kind has three colors: deep, plain and bright.</summary>
    public readonly struct Theme
    {
        public readonly string Name;
        public readonly int Deep, Plain, Bright;

        private Theme(string name, int deep, int plain, int bright) => (Name, Deep, Plain, Bright) = (name, deep, plain, bright);

        private static readonly Dictionary<string, Theme> All = new Dictionary<string, Theme>();

        private static void Add(string name, int deep, int plain, int bright) => All.Add(name, new Theme(name, deep, plain, bright));

        static Theme()
        {
            Add("fire", 0xa32a12, 0xf0641e, 0xffd25e);
            Add("ice", 0x2f6fa8, 0x7fd0ff, 0xe8fbff);
            Add("night", 0x3a1d78, 0x9a6cf0, 0xe6d2ff);
            Add("root", 0x3a2a1a, 0xb98a4a, 0xc8e08a);
            Add("web", 0x5a5248, 0xcfc6b4, 0xffffff);
            Add("maw", 0x1a100c, 0xb06a1a, 0xf2b63c);
            Add("stone", 0x5a2a22, 0xe5604a, 0xffd9b0);
            Add("steel", 0x343c4a, 0xa3a9bf, 0xffffff);
            Add("leaf", 0x24481c, 0x7cc04a, 0xe8ffc8);
            Add("memo", 0x1c5a44, 0x9bf2b0, 0xf4fff0);
            Add("call", 0x7a2412, 0xff9a5a, 0xfff0d0);
            Add("wood", 0x3a2412, 0xc89a5e, 0xfff0d0);
            Add("page", 0x7a2a30, 0xe8dfd0, 0xffffff);
            Add("violet", 0x4a3f8a, 0xa890ee, 0xf4f0ff);
            Add("thread", 0x5a1238, 0xff6ab8, 0xffe0f0);
            Add("mirror", 0x2f5f78, 0x9fe0ff, 0xffffff);
            Add("ink", 0x3a2412, 0xd9a032, 0xfff0b8);
            Add("stamp", 0x5a1018, 0xd8404a, 0xffd8c8);
            Add("bone", 0x4a3a2a, 0xe0d0b0, 0xffffff);
            Add("oath", 0x3a0c18, 0xe5405a, 0xffd0d0);
            Add("wind", 0x1c5a5a, 0x5fd6c4, 0xe6fffa);
            Add("bell", 0x5a3414, 0xd89a4a, 0xffe9b0);
            Add("gold", 0x8a5a14, 0xffb02e, 0xfff6d0);
        }

        /// <summary>The colors of a circle where something falls, and the drawing that goes with it. They are not always the same: glass falls like ice, but in violet.</summary>
        public static (Theme Colors, string Drawing) Of(FallKind kind)
        {
            switch (kind)
            {
                case FallKind.Web: return (All["web"], "web");
                case FallKind.Ember: case FallKind.FootOfFire: case FallKind.Chalk: case FallKind.RuneOfFire: return (All["fire"], "fire");
                case FallKind.FootOfIce: case FallKind.RuneOfIce: case FallKind.IceShard: return (All["ice"], "ice");
                case FallKind.Icicle: case FallKind.Mirror: return (All["ice"], "horn");
                case FallKind.Glass: return (All["violet"], "ice");
                case FallKind.GlassFoot: case FallKind.Union: return (All["violet"], "crystal");
                case FallKind.FootOfNight: case FallKind.Smoke: return (All["night"], "night");
                case FallKind.Verdict: case FallKind.Sentence: return (All["oath"], "oath");
                case FallKind.Bell: return (All["bell"], "bell");
                case FallKind.Maw: return (All["maw"], "maw");
                case FallKind.Stamp: return (All["stamp"], "stamp");
                case FallKind.Gold: case FallKind.Sky: return (All["gold"], "gold");
                case FallKind.Palm: return (All["gold"], "palm");
                case FallKind.GoldFist: return (All["gold"], "stone");
                case FallKind.Root: return (All["root"], "root");
                case FallKind.Shears: return (All["steel"], "");
                case FallKind.Swirl: return (All["wind"], "");
                case FallKind.Call: return (All["call"], "call");
                case FallKind.Quill: return (All["stone"], "quill");
                case FallKind.Pikes: return (All["stone"], "pikes");
                case FallKind.Rock: case FallKind.Rubble: return (All["stone"], "rockfall");
                default: return (All["stone"], "stone");
            }
        }

        /// <summary>The colors of a line, by what strikes along it.</summary>
        public static Theme Of(string what)
        {
            switch (what)
            {
                case "tide": case "gale": return All["wind"];
                case "hedge": return All["leaf"];
                case "rage": case "fire": return All["fire"];
                case "verdict": case "stab": case "vow": return All["oath"];
                case "snow": case "charge": case "breath": return All["ice"];
                case "names": return All["memo"];
                case "shade": return All["night"];
                case "blade": case "shield": case "pike": case "spear": return All["steel"];
                case "wood": return All["wood"];
                case "page": return All["page"];
                case "ribbon": case "stitch": case "needle": return All["thread"];
                case "flesh": case "claw": return All["bone"];
                case "mirror": return All["mirror"];
                case "prism": return All["violet"];
                case "ledger": return All["ink"];
                case "bell": return All["bell"];
                case "gaze": case "arrow": return All["gold"];
                default: return All["stone"];
            }
        }

        public static Theme Of(ShotLook look)
        {
            switch (look)
            {
                case ShotLook.Cold: return All["ice"];
                case ShotLook.Violet: return All["violet"];
                case ShotLook.Ember: return All["fire"];
                case ShotLook.Night: return All["night"];
                default: return new Theme("", 0x5b0f16, 0xe5484d, 0xffb0a0);
            }
        }
    }
}
