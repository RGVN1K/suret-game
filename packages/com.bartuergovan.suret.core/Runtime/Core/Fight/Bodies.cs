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
        public double X, Y;
        public double Hp;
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
        /// <summary>Speed it was thrown with. Fades quickly.</summary>
        internal double PushX, PushY;
        internal int DashThatHit;
    }

    /// <summary>A place on the ground where a foe is about to appear. The player sees it first.</summary>
    public sealed class Arrival
    {
        public string Kind = "";
        public double X, Y;
        public double TimeLeft;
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

    public enum FightPhase { Fighting, Won, Lost }

    public enum HappeningKind { Swing, FoeHit, FoeDied, Blocked, HeroHurt, HeroDied, DashStarted, WatchFull, WatchLost, Surrounded, ChestAppeared, ChestGold, ChestHealing, ChestLightning, CoinTaken }

    /// <summary>
    /// Something the screen and the speakers may want to show. The rules only say that it happened;
    /// they never ask whether anybody drew it.
    /// </summary>
    public struct Happening
    {
        public HappeningKind Kind;
        public double X, Y;
        public double Angle;
        /// <summary>Damage for a hit, reach for a swing.</summary>
        public double Value;
        /// <summary>Half the width of a swing, in radians.</summary>
        public double HalfArc;
        public bool Critical;
        public FoeBody? Foe;
    }
}
