using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>
    /// One round of the climb: the knight, a burning village and thirty seconds of goblins.
    /// Call <see cref="Step"/> sixty times a second. The same seed and the same input always play the same fight,
    /// which is why nothing in here asks for the time, the frame or a random number of its own.
    /// </summary>
    public sealed partial class Fight
    {
        public const double StepTime = 1 / 60.0;
        private const int Round = 1;
        private const int MostFoes = 230;
        private const double FirstWarning = .8;
        private const double GoldScale = 1.2;

        private readonly Rules _rules;
        private readonly Loadout _loadout;
        private readonly Condition _condition = new Condition();
        private readonly Rng _rng;
        private readonly List<FoeBody> _foes = new List<FoeBody>();
        private readonly List<Arrival> _arrivals = new List<Arrival>();
        private readonly List<Coin> _coins = new List<Coin>();
        private readonly List<SecondCut> _secondCuts = new List<SecondCut>();
        private readonly List<Happening> _happenings = new List<Happening>();
        private readonly Crowd _crowd = new Crowd();

        private double _foesDue;
        private double _surroundAt;
        private double _chestAt;
        private double _denIn = 5;
        private int _dashes;

        public Fight(Rules rules, Loadout loadout, int seed)
        {
            _rules = rules;
            _loadout = loadout;
            _rng = new Rng(seed);

            var maps = rules.Arenas["village"];
            Variant = _rng.Below(maps.Count);
            Arena = new Arena(maps[Variant]);
            _chestAt = (12 + _rng.Next() * 14) * Length / 60;
            _surroundAt = 22 * Length / 60;

            Hero = new HeroBody { X = Arena.Width / 2, Y = Arena.Height / 2 };
            Hero.Hp = Stats.Of(loadout, _condition).MaxHp;
            Now = CurrentStats();
        }

        /// <summary>How long the round lasts, in seconds.</summary>
        public double Length => 30;
        public double Time { get; private set; }
        public FightPhase Phase { get; private set; }
        public int Variant { get; }
        public Arena Arena { get; }
        public HeroBody Hero { get; }
        public Loadout Loadout => _loadout;
        /// <summary>The hero's numbers as they were at the start of this step.</summary>
        public Stats Now { get; private set; }
        public double Gold { get; private set; }
        public int Kills { get; private set; }
        public Chest? Chest { get; private set; }
        public IReadOnlyList<FoeBody> Foes => _foes;
        public IReadOnlyList<Arrival> Arrivals => _arrivals;
        public IReadOnlyList<Coin> Coins => _coins;
        /// <summary>What happened in the last step.</summary>
        public IReadOnlyList<Happening> Happenings => _happenings;

        public void Step(FightInput input)
        {
            _happenings.Clear();
            if (Phase != FightPhase.Fighting) return;
            const double dt = StepTime;
            Time += dt;

            OpenTheDen(dt);
            Surround();
            PlaceChest(dt);
            MoveHero(input, dt);
            TakeCoins(dt);
            SendFoes(dt);
            LetFoesArrive(dt);
            MoveFoes(dt);
            StrikeSecondCuts(dt);

            _foes.RemoveAll(foe => foe.Hp <= 0);
            if (Hero.Dead) Phase = FightPhase.Lost;
            else if (Time >= Length) Win();
        }

        private void Win()
        {
            foreach (var coin in _coins) Gold += coin.Value * GoldScale;   // nobody has to run for the last coins
            _coins.Clear();
            _foes.Clear();
            _arrivals.Clear();
            Gold = Math.Floor(Gold + _loadout.Mods["purse"]);
            Phase = FightPhase.Won;
        }

        private Stats CurrentStats()
        {
            _condition.Hp = Hero.Hp;
            _condition.Level = Round;
            _condition.Vigil = Hero.Vigil;
            _condition.StillFor = Hero.StillFor;
            _condition.WalkingFor = Hero.WalkingFor;
            _condition.Purse = Gold;
            return Stats.Of(_loadout, _condition);
        }

        private void Say(HappeningKind kind, double x, double y, double value = 0, double angle = 0) =>
            _happenings.Add(new Happening { Kind = kind, X = x, Y = y, Value = value, Angle = angle });

        private double AwayFromHero(double x, double y) => Geometry.Distance(x, y, Hero.X, Hero.Y);
    }
}
