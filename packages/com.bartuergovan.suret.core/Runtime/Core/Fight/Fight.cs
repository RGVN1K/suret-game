using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>
    /// One round of the climb. Call <see cref="Step"/> sixty times a second. The same seed and the same input always play
    /// the same fight, which is why nothing in here asks for the time, the frame or a random number of its own.
    /// </summary>
    public sealed partial class Fight
    {
        public const double StepTime = 1 / 60.0;

        private readonly Climb _climb;
        private readonly Rules _rules;
        private readonly Loadout _loadout;
        private readonly Condition _condition = new Condition();
        private readonly Rng _rng;
        private readonly FoeList _foes = new FoeList();
        private readonly List<Arrival> _arrivals = new List<Arrival>();
        private readonly List<Coin> _coins = new List<Coin>();
        private readonly List<Happening> _happenings = new List<Happening>();
        private readonly Crowd _crowd = new Crowd();
        private readonly PlaceDef _place;
        private readonly SkillDef? _second;

        internal Fight(Climb climb)
        {
            _climb = climb;
            _rules = climb.Rules;
            _loadout = climb.Loadout;
            _rng = climb.Rng;
            _second = _loadout.Path is int path ? _rules.Paths[_loadout.HeroId][path].Second : null;
            _place = _rules.Places[climb.Road.Place];
            Hero = climb.Hero;

            SpringTheTrap();
            if (climb.BossAt(Round) is string boss) Arena = new Arena(_rules.Boss(boss).Arena);
            else
            {
                var maps = _rules.Arenas[climb.Road.Place];
                climb.Road.Variant ??= _rng.Below(maps.Count);
                Arena = new Arena(maps[climb.Road.Variant.Value]);
            }
            _chestAt = IsBossRound ? double.MaxValue : (9 + _rng.Next() * 8) * Length / 60;   // no gifts in front of a boss
            _attackAt = 22 * Length / 60;
            Goal = SetGoal();
            Now = CurrentStats();
        }

        public int Round => _climb.Round;
        /// <summary>How long the round lasts, in seconds.</summary>
        public double Length => _climb.RoundLength;
        public double Time { get; private set; }
        public FightPhase Phase { get; private set; }
        public Climb Climb => _climb;
        public Arena Arena { get; }
        public Goal Goal { get; }
        public HeroBody Hero { get; }
        /// <summary>The hero's numbers as they were at the start of this step.</summary>
        public Stats Now { get; private set; }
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

            WorkOnGoal(dt);
            LetThePlaceAct(dt);
            PlanAttack();
            PlaceChest(dt);
            MoveHero(input, dt);
            SendFoes(dt);
            LetTheGroundBite(dt);
            FireLines(dt);
            LetTheSummitAct(dt);
            CallTheBoss();
            LetFoesArrive(dt);
            MoveFoes(dt);
            TendZones(dt);
            StrikeLater(dt);
            DropRocks(dt);
            FlyShots(dt);

            _foes.RemoveAll(foe => !foe.Alive);
            if (_crushed.Count > 0) Arena.Solids.RemoveAll(_crushed.Contains);
            if (Hero.Dead)
            {
                Phase = FightPhase.Lost;
                _climb.Phase = ClimbPhase.Lost;
            }
            else if (IsSummit ? Boss != null && !Boss.Alive || Time >= Length && Boss == null : Time >= Length) Win();
        }

        private void Win()
        {
            Phase = FightPhase.Won;
            _climb.Rest(this);
            _coins.Clear();
            _foes.Clear();
            _arrivals.Clear();
            _shots.Clear();
            _foeShots.Clear();
            _rocks.Clear();
            _lines.Clear();
            _patches.Clear();
            _footprints.Clear();
            _holes.Clear();
            _kin.Clear();
            _blackGrounds.Clear();
            _lost.Clear();
            _lamps.Clear();
            _rots.Clear();
            Grace = null;
            Boat = null;
            _zones.Clear();
            _pleas.Clear();
        }

        private Stats CurrentStats()
        {
            _condition.Hp = Hero.Hp;
            _condition.Level = Round;
            _condition.Vigil = Hero.Vigil;
            _condition.StillFor = Hero.StillFor;
            _condition.WalkingFor = Hero.WalkingFor;
            _condition.KillRushTime = Hero.KillRushFor;
            _condition.KillRush = Hero.KillRush;
            _condition.Purse = Hero.Purse;
            _condition.Act = Hero.Act;
            _condition.FrenzyTime = Hero.FrenzyFor;
            _condition.Brew = Hero.Brew;
            _condition.Pack = Hero.Pack;
            _condition.Gilded = Hero.Gilded;
            _condition.Wading = Hero.Wading;
            _condition.Chain = Hero.Chain;
            _condition.FlowTime = Hero.FlowFor;
            _condition.Debt = Hero.Debt;
            _condition.PactTime = Hero.PactFor;
            _condition.Fury = Hero.Fury;
            _condition.WildTime = Hero.WildFor;
            _condition.Guilty = Hero.Guilty;
            _condition.Faith = Hero.Faith;
            return Stats.Of(_loadout, _condition);
        }

        private void Say(HappeningKind kind, double x, double y, double value = 0, double angle = 0, string? blow = null) =>
            _happenings.Add(new Happening { Kind = kind, X = x, Y = y, Value = value, Angle = angle, Blow = blow });

        private double AwayFromHero(double x, double y) => Geometry.Distance(x, y, Hero.X, Hero.Y);
        private double AngleFromHero(FoeBody foe) => Geometry.Angle(Hero.X, Hero.Y, foe.X, foe.Y);

        /// <summary>Everyone alive who is touched by a circle.</summary>
        private List<FoeBody> FoesNear(double x, double y, double radius) =>
            _foes.FindAll(foe => foe.Alive && !foe.IsUnder && Geometry.Distance(foe.X, foe.Y, x, y) < radius + foe.Radius);
    }
}
