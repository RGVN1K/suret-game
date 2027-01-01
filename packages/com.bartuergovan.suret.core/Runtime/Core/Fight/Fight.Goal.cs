using System;
using System.Collections.Generic;

namespace Suret.Core
{
    public sealed class RuneStone
    {
        public double X, Y;
        /// <summary>Seconds the hero stood beside it. Four light it for good.</summary>
        public double Charge;
        public bool Lit => Charge >= Goal.StoneTakes;
    }

    /// <summary>What the road asked for, and how far it is done.</summary>
    public sealed class Goal
    {
        public const double StoneTakes = 4;
        public const int Needed = 3;

        /// <summary>survive, hunt, stones, guard, totems or curse.</summary>
        public string Task { get; internal set; } = "survive";
        public bool Done { get; internal set; }
        public int Have { get; internal set; }
        public List<RuneStone> Stones { get; } = new List<RuneStone>();

        // The holy fire of "guard".
        public double X, Y;
        public double Hp { get; internal set; }
        public double MaxHp { get; internal set; }
        public double HurtFor { get; internal set; }

        /// <summary>When the next prey of a hunt shows up.</summary>
        internal Queue<double> PreyAt { get; } = new Queue<double>();
    }

    public sealed partial class Fight
    {
        private double _placeActsIn = 4;
        private double _denIn = 5;

        private Goal SetGoal()
        {
            var goal = new Goal { Task = _climb.Road.Task };
            // Stones and totems keep away from houses, from the middle where the hero starts, and from each other.
            var taken = new List<Solid>();
            foreach (var solid in Arena.Def.Solids) taken.Add(new Solid { X = solid.X, Y = solid.Y, Radius = solid.Radius - 8 });
            taken.Add(new Solid { X = Arena.Width / 2, Y = Arena.Height / 2, Radius = 45 });
            taken.Add(new Solid { X = Hero.X, Y = Hero.Y, Radius = 30 });

            var spots = goal.Task == "stones" || goal.Task == "totems" ? FindSpots(taken) : new List<Solid>();
            if (goal.Task == "hunt")
                foreach (var part in new[] { .1, .33, .55 }) goal.PreyAt.Enqueue(part * Length);
            if (goal.Task == "guard")
            {
                goal.Hp = goal.MaxHp = 260 + 170 * Round;
                goal.X = Arena.Width / 2;
                goal.Y = Arena.Height / 2 - 34;
                Arena.MoveToFree(ref goal.X, ref goal.Y, 30);
            }
            Arena.MoveToFree(ref Hero.X, ref Hero.Y, 12);

            foreach (var spot in spots)
            {
                if (goal.Task == "totems")
                {
                    Spawn(new Arrival { Kind = "totem", X = spot.X, Y = spot.Y });
                    continue;
                }
                goal.Stones.Add(new RuneStone { X = spot.X, Y = spot.Y });
                Arena.Solids.Add(new Solid { X = spot.X, Y = spot.Y, Radius = 9 });
            }
            return goal;
        }

        private List<Solid> FindSpots(List<Solid> taken)
        {
            const double size = 13;
            var spots = new List<Solid>();
            for (var i = 0; i < Goal.Needed * 14 && spots.Count < Goal.Needed; i++)
            {
                var spot = new Solid { X = 50 + _rng.Next() * (Arena.Width - 100), Y = 56 + _rng.Next() * (Arena.Height - 104), Radius = size };
                _rng.Next();   // the web game also draws a size, although here every size is the same
                if (taken.Exists(other => Geometry.Distance(other.X, other.Y, spot.X, spot.Y) <= other.Radius + size + 26)) continue;
                if (Arena.IsWaterAt(spot.X, spot.Y) || Arena.IsHotAt(spot.X, spot.Y)) continue;
                taken.Add(spot);
                spots.Add(spot);
            }
            return spots;
        }

        internal void FinishGoal()
        {
            if (Goal.Done) return;
            Goal.Done = true;
            _climb.GiveGift();
            Say(HappeningKind.GoalDone, Hero.X, Hero.Y);
        }

        private void CountTowardsGoal(string task)
        {
            if (Goal.Task == task && ++Goal.Have >= Goal.Needed) FinishGoal();
        }

        private void WorkOnGoal(double dt)
        {
            if (Goal.Task == "hunt" && Goal.PreyAt.Count > 0 && Time > Goal.PreyAt.Peek())
            {
                Goal.PreyAt.Dequeue();
                var (x, y) = PlaceAtTheEdge();
                var kind = Round < 3 ? "wolf" : new[] { "orc", "wolf", "shield" }[_rng.Below(Round >= 5 ? 3 : 2)];
                _arrivals.Add(new Arrival { Kind = kind, X = x, Y = y, TimeLeft = FirstWarning, Prey = true });
            }
            foreach (var stone in Goal.Stones) LightStone(stone, dt);
            if (Goal.Task == "guard" && Goal.Hp > 0) LetFoesGnaw(dt);
        }

        private void LightStone(RuneStone stone, double dt)
        {
            if (stone.Lit) return;
            if (AwayFromHero(stone.X, stone.Y) >= 32)
            {
                stone.Charge = Math.Max(0, stone.Charge - dt * .5);
                return;
            }
            stone.Charge += dt;
            if (!stone.Lit) return;
            Say(HappeningKind.StoneLit, stone.X, stone.Y);
            foreach (var foe in _foes)
                if (!foe.IsUnder && Geometry.Distance(foe.X, foe.Y, stone.X, stone.Y) < 70)
                    HitFoe(foe, 20 + 10 * Round, 120, Geometry.Angle(stone.X, stone.Y, foe.X, foe.Y));
            CountTowardsGoal("stones");
        }

        private void LetFoesGnaw(double dt)
        {
            foreach (var foe in _foes)
            {
                if (foe.IsTotem || foe.IsUnder || Geometry.Distance(foe.X, foe.Y, Goal.X, Goal.Y) >= foe.Radius + 16 || (foe.GnawIn -= dt) > 0) continue;
                foe.GnawIn = .6;
                Goal.Hp -= foe.Damage * .4;
                Goal.HurtFor = .15;
            }
            Goal.HurtFor -= dt;
            if (Goal.Hp <= 0) Say(HappeningKind.FireWentOut, Goal.X, Goal.Y);
        }

        /// <summary>What the place itself does: dens, falling rocks, the wind of the glacier, the old circles.</summary>
        private void LetThePlaceAct(double dt)
        {
            _placeActsIn -= dt;
            OpenTheDen(dt);
            if (Arena.Def.Ring != null && Arena.Def.Ring.Holds(Hero.X, Hero.Y))
            {
                Hero.SkillIn -= dt * .4;
                Hero.SecondIn -= dt * .4;
            }
            switch (_climb.Road.Place)
            {
                case "mine" when _placeActsIn <= 0:
                    _placeActsIn = 3.2;
                    AimRock(90, 70);     // one close to the hero
                    AimRock(300, 200);   // and one anywhere around
                    break;
                case "ash" when _placeActsIn <= 0:
                    _placeActsIn = 1.5;
                    var x = 30 + _rng.Next() * (Arena.Width - 60);
                    var y = 30 + _rng.Next() * (Arena.Height - 60);
                    Threaten(x, y, 23, .95, 9 + 1.5 * Round, FallKind.Ember, ember => ember.HitsFoes = ember.Burns = true);
                    break;
                case "glacier" when Hero.Dash == null:
                    Hero.X = Geometry.Clamp(Hero.X + Math.Sin(Time * .5) * 16 * dt, 10, Arena.Width - 10);
                    break;
            }
        }

        private void AimRock(double spreadX, double spreadY)
        {
            var x = Geometry.Clamp(Hero.X + (_rng.Next() - .5) * spreadX, 20, Arena.Width - 20);
            var y = Geometry.Clamp(Hero.Y + (_rng.Next() - .5) * spreadY, 20, Arena.Height - 20);
            _rocks.Add(new FallingRock { X = x, Y = y, Radius = 25, TimeLeft = FallingRock.Falls, Damage = 10 + 1.5 * Round, HitsFoes = true });
        }

        private void OpenTheDen(double dt)
        {
            var den = Arena.Def.Den;
            if (den == null || (_denIn -= dt) > 0 || Time >= Length - 6) return;
            _denIn = den.Every;
            for (var i = 0; i < den.Count + (Round > 5 ? 1 : 0); i++)
                _arrivals.Add(new Arrival
                {
                    Kind = den.Kind,
                    X = Geometry.Clamp(den.X + (i - (den.Count - 1) / 2.0) * 24, 12, Arena.Width - 12),
                    Y = den.Y,
                    TimeLeft = .9 + i * .15,
                });
        }
    }
}
