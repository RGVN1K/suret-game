using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>Who comes, from where, and what is special about each of them.</summary>
    public sealed partial class Fight
    {
        private const int MostFoes = 230;
        private const double FirstWarning = .8;

        private double _foesDue;
        private double _attackAt;

        /// <summary>New foes per second. The crowd is thin at the start of a round and three or four times thicker at the end.</summary>
        private double FoesPerSecond() =>
            CrowdScale.At(_rules.CrowdScale.Count, Round) * (.75 + .2 * Round) * (.45 + 1.5 * Time / Length) * Math.Pow(60 / Length, .55);   // a short round is a denser one

        private void SendFoes(double dt)
        {
            if (IsSummit) return;   // up there it is only the two of them
            _foesDue += FoesPerSecond() * (IsBossRound ? CrowdBesideBoss : 1) * dt;
            while (_foesDue >= 1)
            {
                _foesDue--;
                if (_foes.Count + _arrivals.Count >= MostFoes) continue;
                var kind = DrawKind();
                var (x, y) = PlaceAtTheEdge();
                Announce(kind, x, y, FirstWarning);

                // Goblins like company: a third of them bring two friends, paid from the same budget.
                if (kind != "goblin" || _rng.Next() >= .33) continue;
                for (var i = 0; i < 2; i++)
                {
                    _foesDue--;
                    var nearX = x + (_rng.Next() - .5) * 36;
                    var nearY = y + (_rng.Next() - .5) * 36;
                    Announce(kind, nearX, nearY, FirstWarning);
                }
            }
        }

        private string DrawKind()
        {
            var all = 0.0;
            foreach (var entry in _rules.Crowd)
                if (Round >= entry.FromRound) all += entry.WeightAt(_place, Round);
            var left = _rng.Next() * all;
            foreach (var entry in _rules.Crowd)
                if (Round >= entry.FromRound && (left -= entry.WeightAt(_place, Round)) < 0) return entry.Kind;
            return "goblin";
        }

        private (double X, double Y) PlaceAtTheEdge()
        {
            for (var i = 0; i < 12; i++)
            {
                var side = _rng.Below(4);
                var along = _rng.Next();
                var x = side < 2 ? along * Arena.Width : side == 2 ? 10 : Arena.Width - 10;
                var y = side >= 2 ? along * Arena.Height : side == 0 ? 10 : Arena.Height - 10;
                x = Geometry.Clamp(x, 10, Arena.Width - 10);
                y = Geometry.Clamp(y, 10, Arena.Height - 10);
                if (AwayFromHero(x, y) > 85) return (x, y);
            }
            return (Hero.X < Arena.Width / 2 ? Arena.Width - 12 : 12, Arena.Height / 2);
        }

        private Arrival Announce(string kind, double x, double y, double warning)
        {
            var arrival = new Arrival
            {
                Kind = kind,
                X = Geometry.Clamp(x, 10, Arena.Width - 10),
                Y = Geometry.Clamp(y, 10, Arena.Height - 10),
                TimeLeft = warning,
            };
            _arrivals.Add(arrival);
            return arrival;
        }

        /// <summary>One or two planned attacks in a round, so the steady stream is broken by a real scare.</summary>
        private void PlanAttack()
        {
            if (IsBossRound || Time <= _attackAt || Time >= Length - 10) return;
            _attackAt += 21;
            var plans = new List<(string How, string Kind, int Count)> { ("ring", "goblin", 5 + Round) };
            if (Round >= 3) plans.Add(("flank", "wolf", 4 + Round / 4));
            else if (Round >= 2) plans.Add(("side", "wolf", 3 + Round / 2));
            if (Round >= 4) plans.Add(("side", "bomber", 2 + Round / 4));
            if (Round >= 3) plans.Add(("side", "archer", 2 + Round / 4));
            if (Round >= 5) plans.Add(("side", "ram", 2 + Round / 8));
            if (Round >= 6) plans.Add(("squad", "shield", 3));
            var (how, kind, count) = plans[_rng.Below(plans.Count)];

            var (x, y) = PlaceAtTheEdge();
            var fromTheSide = x < 20 || x > Arena.Width - 20;
            for (var i = 0; i < count; i++)
            {
                if (how == "side" || how == "squad")
                {
                    var along = (i - (count - 1) / 2.0) * 24;
                    var comes = Announce(kind, x + (fromTheSide ? 0 : along), y + (fromTheSide ? along : 0), 1.1);
                    if (how == "squad") comes.Rank = i - 1;
                    continue;
                }
                var angle = i * 2 * Math.PI / count;
                var arrival = Announce(kind, Hero.X + Math.Cos(angle) * 150, Hero.Y + Math.Sin(angle) * 130, 1.1);
                if (how != "flank") continue;
                arrival.Flank = angle;
                arrival.RestFor = 1.6 + i * .75;   // they jump one after the other
            }
            if (how == "squad")   // the shields in front, a healer and a shade behind them
            {
                Announce("shaman", x, y, 1.4).Rank = 0;
                Announce("wraith", x, y, 1.6).Rank = 0;
            }
            _happenings.Add(new Happening { Kind = HappeningKind.AttackPlanned, X = x, Y = y, Plan = how, Blow = kind });
        }

        /// <summary>Those the hero angered on the road are already here.</summary>
        private void SpringTheTrap()
        {
            var waiting = _climb.Ambush;
            _climb.Ambush = null;
            if (waiting == null) return;
            for (var i = 0; i < waiting.Count; i++)
            {
                var angle = i * 2 * Math.PI / waiting.Count;
                _arrivals.Add(new Arrival
                {
                    Kind = waiting[i],
                    X = Geometry.Clamp(Arena.Width / 2 + Math.Cos(angle) * 150, 12, Arena.Width - 12),
                    Y = Geometry.Clamp(Arena.Height / 2 + Math.Sin(angle) * 130, 12, Arena.Height - 12),
                    TimeLeft = 1.8,
                });
            }
        }

        private void LetFoesArrive(double dt)
        {
            foreach (var arrival in _arrivals)
            {
                arrival.TimeLeft -= dt;
                if (arrival.TimeLeft <= 0) Spawn(arrival);
            }
            _arrivals.RemoveAll(arrival => arrival.TimeLeft <= 0);
        }

        private void Spawn(Arrival arrival)
        {
            var kind = arrival.Kind;
            var def = _rules.Foes[kind];
            var foe = new FoeBody(kind, def)
            {
                X = arrival.X,
                Y = arrival.Y,
                Radius = def.Radius,
                Prey = arrival.Prey,
                Small = arrival.Small,
                Flank = arrival.Flank,
                Rank = arrival.Rank,
                IsUnder = kind == "digger",
                RestFor = kind == "ram" ? 1.2 : arrival.RestFor,
            };
            double hp = def.Hp, speed = def.Speed, damage = def.Damage;
            var gold = def.Gold;
            if (foe.Small)
            {
                hp *= .35;
                speed *= 1.3;
                gold = 0;
                foe.Radius = 4.5;
            }
            else if (!foe.Prey && foe.Flank == null && foe.Rank == null)
            {
                // From the third round on some of them have a trick of their own.
                var trick = _rng.Next();
                if (kind == "goblin" && Round >= 3 && trick < .12)
                {
                    foe.Splits = true;
                    hp *= 1.5;
                    gold = 2;
                    foe.Radius = 8;
                }
                else if (kind == "wolf" && Round >= 4 && trick < .2) foe.Ghost = true;
                else if (kind == "orc" && Round >= 4 && trick < .35) foe.Rages = true;
            }

            foe.Champion = foe.Prey || Round >= 4 && !foe.IsTotem && !foe.IsBoss && kind != "bomber" && !foe.Small && !foe.Splits && _rng.Next() < .03;
            var armored = Round >= 3 && !foe.IsTotem && !foe.IsBoss ? _rng.Next() : 1;
            var odds = .035 * (Round - 1);
            if (armored < odds) foe.Steel = 30;
            else if (armored < odds * 2) foe.Seal = 30;
            if (foe.Steel > 0 || foe.Seal > 0) gold++;
            if (_climb.Road.Task == "curse")
            {
                speed *= 1.25;
                gold *= 2;
            }
            speed *= 1 + _loadout.Mods["foeSpeed"] + (_climb.Penalty == "fast" ? .15 : 0);
            hp *= 1 + _loadout.Mods["foeHp"];
            if (foe.Champion)
            {
                hp *= 3.5;
                damage *= 1.25;
                foe.Radius *= 1.35;
                gold = gold * 3 + 5;
            }
            foe.MaxHp = foe.Hp = foe.IsBoss ? hp : hp * ((1.15 + .6 * (Round - 1) + .5 * (Round - 1) * (Round - 1)) * CrowdScale.At(_rules.CrowdScale.Health, Round));
            foe.Speed = speed * (1 + .018 * (Round - 1)) * (.9 + _rng.Next() * .2);   // nobody walks in step
            foe.Damage = damage * (1 + .225 * (Round - 1)) * (foe.IsBoss ? 1 : CrowdScale.At(_rules.CrowdScale.Damage, Round));
            foe.Gold = gold;
            if (def.ShootsEvery > 0) foe.ShootIn = def.ShootsEvery * (.5 + _rng.Next() * .5);
            foe.HuntsTheFire = _climb.Road.Task == "guard" && _rng.Next() < .35;
            _foes.Add(foe);
            if (!foe.IsBoss) return;
            foe.ClubIn = ClubEvery;
            Boss = foe;
        }
    }
}
