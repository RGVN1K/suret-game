using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>What the player asks for in one step. It does not matter if it came from a keyboard, a finger or a test.</summary>
    public struct FightInput
    {
        /// <summary>Direction to walk. Longer than 1 is cut down to 1.</summary>
        public double X;
        public double Y;
        /// <summary>Where the mouse points, in radians. Null: the hero turns to the nearest foe by himself, and hits a little softer.</summary>
        public double? Aim;
        public bool Skill;
        /// <summary>The second skill, for those who chose a road in the tree.</summary>
        public bool Second;
        public bool Dash;
    }

    public sealed class Dash
    {
        /// <summary>The short step every hero has. False: the hero's own charge.</summary>
        public bool IsStep;
        public double TimeLeft;
        public double SpeedX;
        public double SpeedY;
        public double Damage;
    }

    public sealed class HeroBody
    {
        public double X = Arena.Width / 2, Y = Arena.Height / 2;
        public double Hp;
        /// <summary>A shield of light on top of the health. It breaks first.</summary>
        public double Shell;
        public double AimAngle;
        /// <summary>1 looks right, -1 looks left.</summary>
        public int Face = 1;
        public bool Walking;
        public bool Dead;
        public Dash? Dash;

        // All of these run down to zero and below.
        public double AttackIn;
        public double SkillIn;
        public double StepIn;
        public double BlockIn;
        public double SafeFor;
        public double HurtFor;

        /// <summary>The second skill is ready again when this is zero or below.</summary>
        public double SecondIn;
        /// <summary>A second skill that lasts a while, and how long it still does.</summary>
        public Act Act;
        public double ActFor;
        internal double ActTick, ActDamage;
        public double FrenzyFor;
        /// <summary>The last breath was used. It comes once in a climb.</summary>
        public bool CameBack;

        /// <summary>Attacks so far. The three swings of the sword follow each other.</summary>
        public int Casts;

        /// <summary>Knight: 0 to 1. Grows while he holds his ground, gives damage and armor.</summary>
        public double Vigil;
        public bool HasPost;
        public double PostX, PostY;

        internal double LastX = 1, LastY;
        internal double SkillAsked, DashAsked;
        internal double StillFor, WalkingFor;
        internal int Slashes;
        internal bool CarriesPost;
        internal double VelocityX, VelocityY;
        internal double KillRushFor;
        internal int KillRush;
        internal double UnhurtFor;
        internal double SwallowIn;
        internal double Spin;
        internal double BellIn = 3;
        internal double StingIn, ScorchIn;
        internal double QuakeAgainAt;
        /// <summary>Gold as it was at the last step. Greed counts with this one.</summary>
        internal double Purse;

        /// <summary>A new round. What is not named here, like the rest of a step or the shield, goes on from where it was.</summary>
        internal void StartRound()
        {
            X = Arena.Width / 2;
            Y = Arena.Height / 2;
            QuakeAgainAt = 0;
            Dash = null;
            SafeFor = .5;
            SkillIn = 0;
            SecondIn = 0;
            Act = Act.None;
            Vigil = 0;
            HasPost = false;
            CarriesPost = false;
            AttackIn = .3;
            Dead = false;
            Shell = 0;
        }
    }

    /// <summary>What goes on from round to round inside a body, in a fixed order, for a saved climb.</summary>
    internal static class BodyRecord
    {
        public static double[] Write(this HeroBody h) => new[]
        {
            h.X, h.Y, h.Hp, h.Shell, h.AimAngle, h.Face, h.AttackIn, h.SkillIn, h.StepIn, h.BlockIn, h.SafeFor, h.HurtFor, h.Casts, h.Vigil,
            h.LastX, h.LastY, h.SkillAsked, h.DashAsked, h.StillFor, h.WalkingFor, h.Slashes, h.VelocityX, h.VelocityY, h.KillRushFor, h.KillRush,
            h.UnhurtFor, h.SwallowIn, h.Spin, h.BellIn, h.StingIn, h.ScorchIn, h.QuakeAgainAt, h.Purse, h.SecondIn, h.FrenzyFor, h.CameBack ? 1 : 0,
        };

        public static void Read(this HeroBody h, IReadOnlyList<double> v)
        {
            var i = 0;
            double Next() => i < v.Count ? v[i++] : 0;
            h.X = Next(); h.Y = Next(); h.Hp = Next(); h.Shell = Next(); h.AimAngle = Next(); h.Face = (int)Next();
            h.AttackIn = Next(); h.SkillIn = Next(); h.StepIn = Next(); h.BlockIn = Next(); h.SafeFor = Next(); h.HurtFor = Next(); h.Casts = (int)Next(); h.Vigil = Next();
            h.LastX = Next(); h.LastY = Next(); h.SkillAsked = Next(); h.DashAsked = Next(); h.StillFor = Next(); h.WalkingFor = Next(); h.Slashes = (int)Next();
            h.VelocityX = Next(); h.VelocityY = Next(); h.KillRushFor = Next(); h.KillRush = (int)Next();
            h.UnhurtFor = Next(); h.SwallowIn = Next(); h.Spin = Next(); h.BellIn = Next(); h.StingIn = Next(); h.ScorchIn = Next(); h.QuakeAgainAt = Next();
            h.Purse = Next(); h.SecondIn = Next(); h.FrenzyFor = Next(); h.CameBack = Next() > 0;
        }
    }

    public sealed class FoeBody
    {
        internal FoeBody(string kind, FoeDef def)
        {
            Kind = kind;
            Def = def;
        }

        public string Kind { get; }
        public FoeDef Def { get; }
        public double X, Y;
        public double Radius;
        public double Hp, MaxHp;
        public double Speed;
        public double Damage;
        public int Gold;

        // What makes this one different from the others of its kind.
        /// <summary>Bigger and much stronger, pays well.</summary>
        public bool Champion;
        /// <summary>One of the three wanted in a hunt.</summary>
        public bool Prey;
        public bool Small;
        /// <summary>A fat goblin that bursts into two small ones.</summary>
        public bool Splits;
        /// <summary>A wolf of which only the eyes are seen.</summary>
        public bool Ghost;
        /// <summary>An orc that runs once it is badly wounded.</summary>
        public bool Rages;
        /// <summary>Percent of steel and of magic it stops on top of its own guard.</summary>
        public double Steel, Seal;
        internal bool HuntsTheFire;
        /// <summary>Wolves of a ring keep this place around the hero until their turn comes.</summary>
        internal double? Flank;
        /// <summary>Its place in a squad: -1, 0 and 1 for the shields in front, 0 for those who hide behind them.</summary>
        internal int? Rank;

        // What it is doing.
        /// <summary>A digger under the ground. Nobody can hit it there, and it can hit nobody.</summary>
        public bool IsUnder;
        /// <summary>A digger that breaks through the ground within a moment.</summary>
        public double RisesFor;
        internal double StaysUpFor;
        /// <summary>A shaman: when it heals again.</summary>
        internal double CastIn = 2;
        /// <summary>Stands still before a jump, a charge or an explosion.</summary>
        public double WaitFor;
        public double RushFor;
        public double DrawFor;
        public double FuseFor;
        public double EatFor;
        public double ShootIn;
        public int Meals;
        internal bool Jumps;
        internal double RestFor;
        internal double? NockIn;
        internal double RushX, RushY;
        internal double? ChargeX, ChargeY;
        internal Meal? Smells;
        internal double GnawIn;
        internal double CallIn = 2;

        // What the hero did to it.
        public double StunFor;
        public double FrozenFor;
        public double SlowFor;
        public double BurnFor;
        public double BleedFor;
        public double VenomFor;
        public double WetFor;
        public double GlowFor;
        internal double BurnDamage, BurnTick;
        internal double BleedDamage, BleedLeft, SoreTick;
        internal double VenomPower, WetPower, GlowPower;
        /// <summary>Armor broken off by crushing blows.</summary>
        internal double Dent;
        internal double NumbAgainAt, ReactAgainAt;
        internal double FlailAgainAt, SkullAgainAt;

        /// <summary>Speed it was thrown with. Fades quickly.</summary>
        internal double PushX, PushY;
        internal int DashThatHit;

        // Only for a boss.
        public BossPose Pose;
        /// <summary>Grows as it is wounded. The gate has one step, the summit two: faster, and with one more trick each time.</summary>
        public int Phase;
        /// <summary>Its weak spot is open while this is above zero.</summary>
        public double OpenFor;
        internal BossMove? Move;
        internal double NextMoveIn = 1.6;
        internal int Turn;
        internal double ClubIn;
        internal bool Flies;
        /// <summary>The Black Sentry swears to a spot, as the knight does. Pushed out of it, he has nothing left to hold.</summary>
        public bool HasPost;
        public double PostX, PostY;
        /// <summary>0 to 1. The longer he stands there, the less harm he takes.</summary>
        public double Oath;
        internal double SwearsIn = 1;
        /// <summary>Where the Bell lies after it was thrown.</summary>
        public bool BellIsDown;
        public double BellX, BellY;
        internal double FlyX, FlyY;
        internal void Fly(double x, double y)
        {
            Flies = true;
            FlyX = x;
            FlyY = y;
        }

        /// <summary>A shield bearer: where its shield looks, in radians.</summary>
        public double LooksAt;
        /// <summary>A gargoyle is stone while the hero looks at it.</summary>
        public bool IsStone;
        internal double SeenFor;
        internal double ScorchIn;

        public bool IsBoss => Def.Boss;
        public bool IsTotem => Kind == "totem";
        public bool Alive => Hp > 0;
    }

    /// <summary>A dead foe that a ghoul has smelled.</summary>
    internal sealed class Meal
    {
        public double X, Y, TimeLeft;
    }

    /// <summary>A place on the ground where a foe is about to appear. The player sees it first.</summary>
    public sealed class Arrival
    {
        public string Kind = "";
        public double X, Y;
        public double TimeLeft;
        internal bool Prey, Small;
        internal double? Flank;
        internal int? Rank;
        internal double RestFor;
    }

    public sealed class Coin
    {
        public double X, Y;
        public int Value;
        internal bool InsideArena;
        internal bool Taken;
    }

    public sealed class Chest
    {
        public double X, Y;
        public double TimeLeft;
    }

    /// <summary>Something thrown. By the hero: goes through foes. By a foe: stops at the hero.</summary>
    public sealed class Shot
    {
        public double X, Y;
        public double SpeedX, SpeedY;
        public double TimeLeft;
        public double Damage;
        /// <summary>A piece of a ring of sound, from the Bell.</summary>
        public bool IsSound;
        internal int FoesLeft;
        internal readonly List<FoeBody> Seen = new List<FoeBody>();
    }

    /// <summary>A line on the ground that shows where an arrow or a charge will go.</summary>
    public sealed class WarningLine
    {
        public double X, Y, Angle, Length, Width;
        public double TimeLeft, Lasts;
        /// <summary>0 for a charge: there the foe itself does the harm.</summary>
        public double Damage;
        internal FoeBody? By;
        /// <summary>What strikes there: arrow, spear, pike, bell or vow.</summary>
        public string What = "arrow";
    }

    public enum BossPose { Walk, Warn, Strike, Open, Bare }

    /// <summary>What a boss is in the middle of.</summary>
    internal sealed class BossMove
    {
        public string Name = "";
        public double Time;
        public bool Begun, Repeated;
        public double X, Y, Angle, Length, DropIn;
        /// <summary>How many of its blows have fallen, and when the next may.</summary>
        public int Count;
        public double NextIn, LastAt = -1;
        public int Side;
        public bool Heavy;
    }

    public enum PatchKind { Web, Fire }

    /// <summary>Something that lies on the ground for a while: a web slows the hero, a fire burns him.</summary>
    public sealed class Patch
    {
        public PatchKind Kind;
        public double X, Y, Radius, TimeLeft;
    }

    public enum ZoneKind { Fire, Pillar }

    /// <summary>Something the hero left on the ground that goes on fighting for him.</summary>
    public sealed class Zone
    {
        public ZoneKind Kind;
        public double X, Y, Radius, TimeLeft, Damage;
        internal double ActsIn;
    }

    public sealed class LavaPool
    {
        public double X, Y, Radius;
    }

    public enum FallKind { Rock, Club, Web, Leap, Ember, Dig, Pikes, Bell, Verdict }

    /// <summary>A circle on the ground where something will fall.</summary>
    public sealed class FallingRock
    {
        public double X, Y, Radius, TimeLeft, Damage;
        public const double Falls = 1;
        public double Lasts = Falls;
        public FallKind Kind;
        internal bool HitsFoes, BreaksStone, LeavesWeb, Burns;
        /// <summary>The boss whose weapon gets stuck here.</summary>
        internal FoeBody? By;
    }

    public sealed class Mud
    {
        public double X, Y, Radius, TimeLeft;
    }

    /// <summary>A ball or a skull that circles the hero.</summary>
    public struct Orb
    {
        public double X, Y, Size;
        public bool Skull;
    }

    public enum FightPhase { Fighting, Won, Lost }

    public enum HappeningKind
    {
        Swing, FoeHit, FoeDied, Blocked, HeroHurt, HeroDied, DashStarted, WatchFull, WatchLost,
        AttackPlanned, ChestAppeared, ChestGold, ChestHealing, ChestLightning, CoinTaken,
        Blast, Bolt, LineFired, RockLanded, Healed, Fed, Enraged, StoneLit, GoalDone, FireWentOut,
        SecondUsed, LineThrown, CameBack,
        BossCalled, BossEnraged, WeakSpotOpen, WallHit, BellRang, OathBroken, CircleCloses, HealedFoes,
    }

    /// <summary>
    /// Something the screen and the speakers may want to show. The rules only say that it happened;
    /// they never ask whether anybody drew it.
    /// </summary>
    public struct Happening
    {
        public HappeningKind Kind;
        public double X, Y;
        /// <summary>Where a bolt ends.</summary>
        public double ToX, ToY;
        public double Angle;
        /// <summary>Damage for a hit, reach for a swing, radius for a blast.</summary>
        public double Value;
        /// <summary>Half the width of a swing, in radians.</summary>
        public double HalfArc;
        public bool Critical;
        /// <summary>Much of the blow was stopped by armor.</summary>
        public bool Held;
        /// <summary>The element or the way of the blow, for its color.</summary>
        public string? Blow;
        /// <summary>For a planned attack: ring, flank or side. The kind of foe is in <see cref="Blow"/>.</summary>
        public string? Plan;
        public FoeBody? Foe;
        /// <summary>What landed.</summary>
        public FallKind Fall;
    }
}
