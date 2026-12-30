using System;

namespace Suret.Core
{
    public sealed partial class Fight
    {
        /// <summary>New foes per second. The crowd is thin at the start of a round and three or four times thicker at the end.</summary>
        private double FoesPerSecond() =>
            (.75 + .2 * Round) * (.45 + 1.5 * Time / Length) * Math.Pow(60 / Length, .55);

        private void SendFoes(double dt)
        {
            _foesDue += FoesPerSecond() * dt;
            while (_foesDue >= 1)
            {
                _foesDue--;
                if (_foes.Count + _arrivals.Count >= MostFoes) continue;
                _rng.Next();   // which kind comes: only goblins climb this early, but the draw keeps the dice in step with the web game
                var (x, y) = PlaceAtTheEdge();
                Announce(x, y, FirstWarning);

                // Goblins like company: a third of them bring two friends, paid from the same budget.
                if (_rng.Next() >= .33) continue;
                for (var i = 0; i < 2; i++)
                {
                    _foesDue--;
                    var nearX = x + (_rng.Next() - .5) * 36;
                    var nearY = y + (_rng.Next() - .5) * 36;
                    Announce(nearX, nearY, FirstWarning);
                }
            }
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

        private void Announce(double x, double y, double warning, double margin = 10) =>
            _arrivals.Add(new Arrival
            {
                Kind = "goblin",
                X = Geometry.Clamp(x, margin, Arena.Width - margin),
                Y = Geometry.Clamp(y, margin, Arena.Height - margin),
                TimeLeft = warning,
            });

        /// <summary>One of the villages has a house that goblins come out of.</summary>
        private void OpenTheDen(double dt)
        {
            var den = Arena.Def.Den;
            if (den == null || (_denIn -= dt) > 0 || Time >= Length - 6) return;
            _denIn = den.Every;
            for (var i = 0; i < den.Count; i++)
                _arrivals.Add(new Arrival
                {
                    Kind = "goblin",
                    X = Geometry.Clamp(den.X + (i - (den.Count - 1) / 2.0) * 24, 12, Arena.Width - 12),
                    Y = den.Y,
                    TimeLeft = .9 + i * .15,
                });
        }

        /// <summary>Once in the round a whole ring of goblins closes in, so the steady stream is broken by one real scare.</summary>
        private void Surround()
        {
            if (Time <= _surroundAt || Time >= Length - 10) return;
            _surroundAt = double.PositiveInfinity;
            _rng.Next();   // which attack: the first round knows only this one
            PlaceAtTheEdge();
            const int count = 5 + Round;
            for (var i = 0; i < count; i++)
            {
                var angle = i * 2 * Math.PI / count;
                Announce(Hero.X + Math.Cos(angle) * 150, Hero.Y + Math.Sin(angle) * 130, 1.1);
            }
            Say(HappeningKind.Surrounded, Hero.X, Hero.Y);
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
            var def = _rules.Foes[arrival.Kind];
            _rng.Next();   // a power of its own, from the third round on
            const double grown = 1.15 + .6 * (Round - 1) + .5 * (Round - 1) * (Round - 1);
            var hp = def.Hp * (1 + _loadout.Mods["foeHp"]) * grown;
            _foes.Add(new FoeBody(arrival.Kind, def)
            {
                X = arrival.X,
                Y = arrival.Y,
                Radius = def.Radius,
                Hp = hp,
                MaxHp = hp,
                Speed = def.Speed * (1 + _loadout.Mods["foeSpeed"]) * (.9 + _rng.Next() * .2),   // nobody walks in step
                Damage = def.Damage,
                Gold = def.Gold,
            });
        }

        private void MoveFoes(double dt)
        {
            var hero = Hero;
            var fade = 1 - Math.Min(1, 8 * dt);
            _crowd.Fill(_foes);
            foreach (var foe in _foes)
            {
                if (foe.Hp <= 0) continue;
                var distance = AwayFromHero(foe.X, foe.Y);
                if (distance == 0) distance = 1;
                var toX = (hero.X - foe.X) / distance;
                var toY = (hero.Y - foe.Y) / distance;
                var speed = foe.Speed * (Arena.IsWet(foe.X, foe.Y) ? .68 : 1);

                var (apartX, apartY) = _crowd.PushApart(foe);
                foe.X = Geometry.Clamp(foe.X + (toX * speed + foe.PushX + apartX * 7) * dt, 5, Arena.Width - 5);
                foe.Y = Geometry.Clamp(foe.Y + (toY * speed + foe.PushY + apartY * 7) * dt, 5, Arena.Height - 5);
                if (Arena.PushOut(ref foe.X, ref foe.Y, foe.Radius * .8, out var normalX, out var normalY))
                {
                    var side = normalX * toY - normalY * toX > 0 ? 1 : -1;   // slide around the house on the shorter side
                    foe.X -= normalY * side * speed * dt;
                    foe.Y += normalX * side * speed * dt;
                }
                foe.PushX *= fade;
                foe.PushY *= fade;
                if (AwayFromHero(foe.X, foe.Y) < foe.Radius + 6) HurtHero(foe.Damage);
            }
        }
    }
}
