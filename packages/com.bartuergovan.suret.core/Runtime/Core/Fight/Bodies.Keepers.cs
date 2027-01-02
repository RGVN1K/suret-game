using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>What only the keepers of the summit carry with them. Each of them uses a few of these.</summary>
    public sealed partial class FoeBody
    {
        /// <summary>Where the hero stands, seen from it.</summary>
        internal double ToHero;

        /// <summary>The Arrow Eater: shafts that stick in its back.</summary>
        public double Stuck;
        /// <summary>The Mist Stag: only its tracks are seen.</summary>
        public bool IsVeiled;
        /// <summary>The Mirror Monk holds its mirror towards <see cref="LooksAt"/>.</summary>
        internal double EchoAgainAt;
        /// <summary>The Husher: when it can be fooled again.</summary>
        internal double FooledFor;
        /// <summary>The Glass Giant: 0 to 1, then it breaks open.</summary>
        public double Crack;
        /// <summary>The Taxman: what he picked up. It protects him.</summary>
        public readonly List<Coin> Bag = new List<Coin>();
        internal bool HasDug;
        /// <summary>A piece that walks back into its keeper.</summary>
        public bool IsGoingHome => !IsBoss && Flies;
        /// <summary>It is drawing the hero in right now.</summary>
        public bool IsPulling;
        /// <summary>It is in the middle of a move.</summary>
        public bool IsBusy => Move != null;
        /// <summary>How much of its walk it keeps during a move.</summary>
        internal double Stride;

        // ---- samurai
        /// <summary>Thousand Arms: how many are left.</summary>
        public int Arms = 8;
        internal double Hewn, CutAt;
        /// <summary>The Paper Dragon: which of its three shapes it is folded into, and how far the page has given, 0 to 1.</summary>
        public int Shape;
        public double Crease;

        // ---- assassin
        /// <summary>The Masked Ball: it dances among its guests.</summary>
        public bool IsHidden;
        /// <summary>It has just thrown its knives.</summary>
        public double ShowsFor;
        internal int Place;
        /// <summary>The Lonely Giant: how loose its next piece is, and how many were taken from it.</summary>
        internal double Loose;
        public int Lost;
        /// <summary>How long a piece has been away from its keeper.</summary>
        public double Age;

        // ---- battlemage
        /// <summary>The Two Masters: false, the sword stands in front. True, the book.</summary>
        public bool IsSage;
        public bool StandsWithOther;
        internal bool CalledOther;
        /// <summary>The Empty Hands: 0 to 1, how high each hand is raised.</summary>
        public double PalmNear, PalmFar;
        internal double LearnsAgainAt, PaidAgainAt;
        /// <summary>The Old Client: 0 to 1. When both are past 0.6 he joins them.</summary>
        public double SteelSide, RuneSide;

        // ---- warlock
        /// <summary>The Unpaid Shade: 0 to 1, how much it has grown, and what the others owe it.</summary>
        public double Fat;
        internal double Tab, MostOwed, WaitsToShrink;
        internal double? SawHealth;

        // ---- barbarian
        /// <summary>The Frozen Tribe: how many of them the hero has woken.</summary>
        public int Woken;
        /// <summary>The Last Winter: 0 to 1, then it opens.</summary>
        public double Melted;
        /// <summary>The Red Self: 0 to 1, then it rages.</summary>
        public double Wrath;
        public double RagesFor;
        internal bool SawRage;

        // ---- paladin
        /// <summary>The Hangman marked this one. Whoever kills it first keeps the axe in the stone.</summary>
        public bool IsDoomed;
        /// <summary>0 to 1: the more he executed, the harder he strikes.</summary>
        public double Due;
        /// <summary>Blind Justice: 0 to 1, how well she hears him, and how heavy his silence is.</summary>
        public double Ear, Scale;
        internal (double X, double Y)? Heard;
        internal double? StrikesIn;
        internal bool StruckTrue;
        internal double MissesAgainAt;

        // ---- priest
        /// <summary>The Waiter: the light protects him.</summary>
        public bool IsWarded = true;
        public int Taken;
        internal double LightIn = 2;
        /// <summary>The Flood: 0 to 1, how high the water stands, and how many were saved in a row.</summary>
        public double Water = .2;
        public int Saved;
        internal double CriesIn = 1.5;
        internal bool LampsGoOut;
        /// <summary>A lamp shines on it and slows it down.</summary>
        internal double LampFor;

        // ---- druid
        /// <summary>The Sewn Forest: the parts that are still on it. 1 wolf, 2 bear, 4 owl.</summary>
        public int Parts = 7;
        /// <summary>0 to 1: how far the part it strikes with has given.</summary>
        public double Torn;
        /// <summary>A torn off piece: which of them it is.</summary>
        public int Part { get; internal set; }
        /// <summary>The Enemy of Rot: 0 to 1, how dirty it is.</summary>
        public double Taint;
        internal double SowsIn = .6;
        /// <summary>The Chained Autumn: its pegs stand.</summary>
        public bool IsChained;
        internal double ChainBitesIn;
    }

    /// <summary>A track of the stag. Once it is wounded there is a second set, and one of the two lies.</summary>
    public sealed class Footprint
    {
        public double X, Y, Angle, TimeLeft;
    }

    /// <summary>A way in and out for the Mole King. Stand on it for a moment and it is gone.</summary>
    public sealed class Hole
    {
        public double X, Y;
        /// <summary>How long the hero has been standing on it.</summary>
        public double Pressed;
        public bool IsShut;
    }
}
