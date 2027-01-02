using System;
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
        /// <summary>How far away it points. Only matters for what falls on a spot.</summary>
        public double? AimAt;
        public bool Skill;
        /// <summary>The button of the skill is still down. Only the mage cares.</summary>
        public bool Hold;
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
        /// <summary>How hard it throws those in the way, compared to the charge of the knight.</summary>
        public double Push = 1;
        /// <summary>A blade goes ahead: whoever is hit bleeds.</summary>
        public bool Cuts;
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

        // The sins of the others. Each is a power that pulls its hero into danger.
        /// <summary>Mage: how big the spell in his hand is. 1 is full, and soon after it bursts.</summary>
        public double Brew;
        /// <summary>Ranger: 0 to 1. Grows with every hit on the same prey.</summary>
        public double Focus;
        public FoeBody? Prey;
        /// <summary>Dwarf: gold picked up this round.</summary>
        public double Pack;
        /// <summary>Samurai: 0 to 1. Fills while nobody hits him.</summary>
        public double Sheath;
        /// <summary>Assassin: deaths in a row, and how long the chain still waits for the next.</summary>
        public int Chain;
        public double ChainFor;
        /// <summary>Battlemage: each hand fills the other. When both are past 0.6 they join.</summary>
        public double Steel, Rune;
        public double FlowFor;
        /// <summary>Warlock: harm not paid yet, the most it was, and how long the pact holds.</summary>
        public double Debt, Owed;
        public double PactFor;
        internal double? GhostsIn;
        /// <summary>Barbarian: 0 to 100, then a frenzy.</summary>
        public double Fury;
        public double WildFor;
        internal double ColdFor;
        /// <summary>Paladin: marked foes that still stand.</summary>
        public int Guilty;
        /// <summary>Priest: 0 to 6, for the whole climb.</summary>
        public int Faith;
        /// <summary>Druid: what he sowed, and the petals that turn around him.</summary>
        public readonly List<Bud> Buds = new List<Bud>();
        internal double SowIn = 3;
        public int Petals;
        public double PetalsFor;
        internal double PetalTick, PetalPower;
        /// <summary>Hidden in smoke. Most blows miss him.</summary>
        public double SmokeFor;
        /// <summary>A samurai who slipped away: his next blow is the answer.</summary>
        public bool Riposte;
        /// <summary>The last blow was struck with the blade and not with the spell. Only for weapons with two ways.</summary>
        public bool? Close;
        public double ActAngle;
        internal double Brewed;
        /// <summary>When the last held spell was let go, and how full it was.</summary>
        internal double BigSpellAt = -9, BigSpell;
        /// <summary>0 to 1: dust of false gold. It makes his feet heavy.</summary>
        public double Gilded;
        /// <summary>0 to 1: how deep he stands in the water of the Flood.</summary>
        public double Wading;
        /// <summary>0 to 1: the Last Winter freezes him when it is full.</summary>
        public double Chill;
        internal double RubsAgainAt;
        /// <summary>He cannot move, and for a while after it he hears no second call.</summary>
        public double AwedFor;
        internal double DeafFor;
        /// <summary>Somebody took his weapon away.</summary>
        public double DisarmedFor;
        /// <summary>When the samurai last drew, and how full the sheath was.</summary>
        internal double DrawnAt = -9, Drawn;
        internal double BeatsLeft = 4.5, BeatAt;
        internal double SkillSaved;
        internal double DripIn, PulseIn;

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
            Brew = Focus = Pack = Sheath = Steel = Rune = Debt = Owed = Fury = WildFor = ColdFor = ChainFor = SmokeFor = BeatAt = 0;
            Chain = Guilty = 0;
            Prey = null;
            Buds.Clear();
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
            h.FlowFor, h.PactFor, h.GhostsIn ?? -1, h.Faith, h.SowIn, h.Petals, h.PetalsFor, h.PetalTick, h.PetalPower, h.Riposte ? 1 : 0, h.BeatsLeft, h.SkillSaved, h.DripIn, h.PulseIn,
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
            if (i >= v.Count) return;   // a climb from before the other heroes came
            h.FlowFor = Next(); h.PactFor = Next();
            var ghosts = Next();
            h.GhostsIn = ghosts < 0 ? (double?)null : ghosts;
            h.Faith = (int)Next(); h.SowIn = Next(); h.Petals = (int)Next(); h.PetalsFor = Next(); h.PetalTick = Next(); h.PetalPower = Next();
            h.Riposte = Next() > 0; h.BeatsLeft = Next(); h.SkillSaved = Next(); h.DripIn = Next(); h.PulseIn = Next();
        }
    }

    public sealed partial class FoeBody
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
        /// <summary>It touched the paladin. He hits it harder now.</summary>
        public bool Judged;
        /// <summary>Marked: takes a fifth more.</summary>
        public double MarkFor;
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
        /// <summary>How many moves it has made.</summary>
        public int Turn;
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
        /// <summary>Thrown down by a keeper: it weighs, and it buys nothing.</summary>
        public bool IsFalse;
        /// <summary>Nobody can take it yet.</summary>
        public double HeldFor;
        internal bool InsideArena;
        internal bool Taken;
    }

    public sealed class Chest
    {
        public double X, Y;
        public double TimeLeft;
    }

    /// <summary>A wave goes through foes, an arrow too but harder from afar, a ball bursts, an axe comes back.</summary>
    public enum ShotKind { Wave, Arrow, Ball, Axe }

    /// <summary>A bud of the druid. Ripe after seven seconds, rotten after eleven.</summary>
    public sealed class Bud
    {
        public const double Ripens = 7, Turns = 9.3, Rots = 11;
        public double X, Y, Age;
        public double Ripeness => Math.Min(1, Age / Ripens);
        internal bool Gone;
    }

    /// <summary>A soul that asks the priest for help.</summary>
    public sealed class Plea
    {
        public const double Takes = 1.2;
        public double X, Y, TimeLeft, Lasts;
        /// <summary>Seconds he stood beside it.</summary>
        public double Heard;
    }

    /// <summary>Something thrown. By the hero: goes through foes. By a foe: stops at the hero.</summary>
    /// <summary>What a shot of a boss is made of.</summary>
    public enum ShotLook { Plain, Sound, Quill, Cold, Grit, Violet, Pin, Coin, Sword, Scrap, Knife, Ember, Cotton, Night, Petal, Hatchet }

    public sealed class Shot
    {
        public double X, Y;
        public double SpeedX, SpeedY;
        public double TimeLeft;
        public double Damage;
        /// <summary>A piece of a ring of sound, from the Bell.</summary>
        public bool IsSound => Look == ShotLook.Sound;
        public ShotLook Look;
        /// <summary>How fast it curves, in radians a second.</summary>
        internal double Curve;
        public ShotKind Kind;
        /// <summary>The way of its blow. Null: the way of the weapon.</summary>
        public string? Blow;
        /// <summary>How wide a ball bursts, how big a spinning axe is.</summary>
        public double Radius;
        /// <summary>An axe on its way back to the hand.</summary>
        public bool Returns;
        /// <summary>A hungry skull of the warlock. It turns after its prey.</summary>
        public bool IsSkull;
        internal FoeBody? Hunts;
        internal double TurnsIn;
        /// <summary>Made of ice.</summary>
        public bool Slows;
        /// <summary>The skill that threw it, as in <see cref="Happening.Skill"/>.</summary>
        public string? Skill;
        internal bool Loose;
        internal double FromX, FromY;
        internal double FoesLeft;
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
        internal BossMove(Fight.BossAct act) => Do = act;

        internal readonly Fight.BossAct Do;
        public double Time;
        public bool Begun, Repeated;
        public double X, Y, Angle, Length, DropIn;
        /// <summary>How many of its blows have fallen, and when the next may.</summary>
        public int Count;
        public double NextIn, LastAt = -1;
        public int Side;
        public bool Heavy;
        /// <summary>It came because the hero lured it.</summary>
        public bool Lured;
        /// <summary>Did it touch the hero?</summary>
        public bool Hit;
        /// <summary>When the second half began. Below zero: not yet.</summary>
        public double HalfAt = -1;
        /// <summary>A lesson that is over waits for the other master.</summary>
        internal bool IsOver;
        internal BossMove? Beside;
        internal Hole? Hole;
        internal FoeBody? Foe;
        internal Rot? Rot;
        internal List<WickLamp>? Lamps;
        internal readonly List<(double X, double Y, double At)> Marks = new List<(double X, double Y, double At)>();
    }

    public enum PatchKind { Web, Fire, Spores }

    /// <summary>Something that lies on the ground for a while: a web slows the hero, a fire burns him.</summary>
    public sealed class Patch
    {
        public PatchKind Kind;
        public double X, Y, Radius, TimeLeft;
        /// <summary>A fire that is molten gold.</summary>
        public bool IsGold;
    }

    public enum ZoneKind
    {
        // These hurt whoever stands in them.
        Fire, Poison, Holy, Frost, FelFire, Toxin,
        // These do something else.
        Pillar, Smoke, Mud, Decoy, Keg, Trap, Omen,
    }

    /// <summary>Something the hero left on the ground that goes on fighting for him.</summary>
    public sealed class Zone
    {
        public ZoneKind Kind;
        public double X, Y, Radius, TimeLeft, Damage;
        public double Lasts;
        /// <summary>The skill that laid it, as in <see cref="Happening.Skill"/>.</summary>
        public string? Skill;
        /// <summary>From a skill and not from a weapon. It carries no elements.</summary>
        internal bool Big;
        internal double ActsIn;
    }

    public sealed class LavaPool
    {
        public double X, Y, Radius;
    }

    public enum FallKind
    {
        Rock, Club, Web, Leap, Ember, Dig, Pikes, Bell, Verdict,
        // what the keepers of the other heroes throw
        Quill, Icicle, Maw, Rubble, Mirror, Glass, GlassFoot, Stamp, Gold, GoldFist, Burst,
        Foot, FootOfFire, FootOfIce, FootOfNight, Palm, Smoke, IceShard, Chalk, Call, RuneOfFire, RuneOfIce, Union, Shears, Root, Sky, Swirl, Sentence,
    }

    /// <summary>A circle on the ground where something will fall.</summary>
    public sealed class FallingRock
    {
        public double X, Y, Radius, TimeLeft, Damage;
        public const double Falls = 1;
        public double Lasts = Falls;
        public FallKind Kind;
        internal bool HitsFoes, BreaksStone, LeavesWeb, Burns;
        /// <summary>Whoever stands this close to the middle is not touched.</summary>
        public double Hollow;
        /// <summary>It does not hurt much, but nobody moves for a moment after it.</summary>
        internal bool Awes;
        /// <summary>The boss whose weapon gets stuck here.</summary>
        internal FoeBody? By;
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
        SecondUsed, LineThrown, CameBack, FallsSoon,
        SkillUsed, Dodged, SinFull, SinLost, SinSpent, Joined, PreyChosen, Judged, Verdict, PleaHeard, PleaLost, PleaCame, Bloomed, Cut, Vanished, Howl, LandsHere,
        KeeperBeaten, MirrorHeld, HoleShut, Hushed, Vanishes, PartLost, Disarmed, KinThawed, Frozen, Executed, SealBroken, ScalesTipped,
        LightTaken, Flooded, SoulSaved, LampLit, LampOut, Awed, Tossed,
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
        /// <summary>How wide a line is.</summary>
        public double Width;
        /// <summary>Half the width of a swing, in radians.</summary>
        public double HalfArc;
        public bool Critical;
        /// <summary>Much of the blow was stopped by armor.</summary>
        public bool Held;
        /// <summary>A true blow of the hero, and not a fire that goes on burning.</summary>
        public bool ByHand;
        /// <summary>The element or the way of the blow, for its color.</summary>
        public string? Blow;
        /// <summary>For a planned attack: ring, flank or side. The kind of foe is in <see cref="Blow"/>.</summary>
        public string? Plan;
        public FoeBody? Foe;
        /// <summary>What landed.</summary>
        public FallKind Fall;
        /// <summary>The skill it comes from: the id of a second skill, or the hero for his first one. Null: from something else.</summary>
        public string? Skill;
    }
}
