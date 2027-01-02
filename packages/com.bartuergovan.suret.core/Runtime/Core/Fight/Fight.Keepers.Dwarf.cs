using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>The dwarf's keepers: one that takes his gold, one that gives him too much of it, and one that lives under him.</summary>
    public sealed partial class Fight
    {
        private const double FalseGoldWeighs = 7, FalseGoldGilds = .07;
        private const int MostInTheBag = 30;

        private readonly List<Hole> _holes = new List<Hole>();

        public IReadOnlyList<Hole> Holes => _holes;

        private void TakeFalseGold(Coin coin)
        {
            Hero.Pack += FalseGoldWeighs;
            Hero.Gilded = Math.Min(1, Hero.Gilded + FalseGoldGilds);
            coin.Taken = true;
            Say(HappeningKind.CoinTaken, coin.X, coin.Y, 1);
        }

        // ---- The Taxman. He grows safe on what lies about. Take it first, or take it out of him.

        private void PocketCoins(FoeBody boss)
        {
            if (boss.OpenFor > 0) return;
            foreach (var coin in _coins)
                if (!coin.Taken && coin.HeldFor <= .9 && Geometry.Distance(coin.X, coin.Y, boss.X, boss.Y) < boss.Radius + 12) Pocket(boss, coin);
        }

        private static void Pocket(FoeBody boss, Coin coin)
        {
            if (boss.Bag.Count >= MostInTheBag) return;
            coin.Taken = true;
            boss.Bag.Add(coin);
        }

        private void ShakeTheBag(FoeBody boss)
        {
            if (boss.Bag.Count == 0 || _rng.Next() >= (boss.OpenFor > 0 ? .9 : .45)) return;
            var coin = boss.Bag[boss.Bag.Count - 1];
            boss.Bag.RemoveAt(boss.Bag.Count - 1);
            coin.X = Geometry.Clamp(boss.X + (_rng.Next() - .5) * 70, 8, Arena.Width - 8);
            coin.Y = Geometry.Clamp(boss.Y + (_rng.Next() - .5) * 60, 8, Arena.Height - 8);
            coin.Taken = false;
            coin.HeldFor = 1.2;
            _coins.Add(coin);
        }

        private MoveEnd Levy(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .5, .2))
                for (var i = -3; i < 4; i++) Throw(ShotLook.Coin, boss.X, boss.Y - 20, AngleToHero(boss) + i * .2, 100 + 8 * (i % 2), 5, 17);
            return move.Time > .2 + count * .5 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Collect(FoeBody boss, BossMove move, double dt)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                for (var i = 0; i < 9 + 3 * boss.Phase; i++)
                {
                    var x = Geometry.Clamp(Hero.X + (_rng.Next() - .5) * 330, 20, Arena.Width - 20);
                    var y = Geometry.Clamp(Hero.Y + (_rng.Next() - .5) * 240, BossTop - 20, Arena.Height - 16);
                    _coins.Add(new Coin { X = x, Y = y, Value = 1, IsFalse = true, HeldFor = .5 });
                }
            }
            boss.Flies = false;
            if (move.Time >= 3) return MoveEnd.Open;
            Coin? next = null;
            var nearest = double.MaxValue;
            foreach (var coin in _coins)
            {
                var away = Geometry.Distance(coin.X, coin.Y, boss.X, boss.Y);
                if (coin.Taken || away >= nearest) continue;
                nearest = away;
                next = coin;
            }
            if (next == null) return MoveEnd.NotYet;
            var toY = Geometry.Clamp(next.Y, BossTop, Arena.Height - 30);
            var speed = 165 + 15 * boss.Phase;
            var angle = Geometry.Angle(boss.X, boss.Y, next.X, toY);
            if (Geometry.Distance(boss.X, boss.Y, next.X, toY) > 5) boss.Fly(Math.Cos(angle) * speed, Math.Sin(angle) * speed);
            else Pocket(boss, next);
            return MoveEnd.NotYet;
        }

        private MoveEnd Stamp(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .42 < .24 ? BossPose.Warn : BossPose.Strike;
            var count = 4 + 2 * boss.Phase;
            if (IsDue(move, count, .42))
            {
                var (x, y) = AheadOfHero(30, 24);
                Threaten(x, y, 38, .88, 28, FallKind.Stamp);
            }
            return move.Time > count * .42 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>He goes through the arena line by line, like through a book. One line next to the hero stays free.</summary>
        private MoveEnd Audit(FoeBody boss, BossMove move, double dt)
        {
            const int rows = 9;
            boss.Pose = BossPose.Warn;
            var count = boss.Phase > 0 ? 2 : 1;
            if (IsDue(move, count, 1.6))
            {
                var mine = (int)Geometry.Clamp(Math.Truncate(Hero.Y / 40), 0, rows - 1);
                var gap = (int)Geometry.Clamp(mine + (_rng.Next() < .5 ? -1 : 1), 0, rows - 1);
                var fromBelow = move.Count % 2 == 0;
                for (var i = 0; i < rows; i++)
                    if (i != gap) Point("ledger", 0, i * 40 + 20, 0, Arena.Width, 36, .95 + .09 * (fromBelow ? rows - 1 - i : i), 27);
            }
            return move.Time > count * 1.6 + .3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        // ---- The Gilded Giant. The more of him you carry, the harder it is to leave.

        private MoveEnd SpillGold(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 11 + 4 * boss.Phase;
            if (Drips(move, dt, .11, count))
            {
                var (x, y) = NearHero(move.Count % 4 != 0 ? 300 : 60);
                Threaten(x, y, 21, .8, 22, FallKind.Gold);
                _coins.Add(new Coin { X = x, Y = y, Value = 1, IsFalse = true, HeldFor = .95 });
            }
            return move.Time > count * .11 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd GoldenFists(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .7 < .45 ? BossPose.Warn : BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .7))
            {
                var (x, y) = AheadOfHero(34, 30);
                Threaten(x, y, 52, .98, 31, FallKind.GoldFist);
            }
            return move.Time > count * .7 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Melt(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var lasts = 2.2 + .4 * boss.Phase;
            if ((move.NextIn -= dt) <= 0 && move.Time < lasts)
            {
                move.NextIn = .26;
                _patches.Add(new Patch { Kind = PatchKind.Fire, X = Hero.X, Y = Hero.Y + 8, Radius = 19, TimeLeft = 4.2, IsGold = true });
            }
            return move.Time > lasts + .2 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Magnet(FoeBody boss, BossMove move, double dt)
        {
            const double lasts = 2.5;
            boss.Pose = BossPose.Warn;
            if (move.Time >= lasts)
            {
                boss.Pose = BossPose.Strike;
                return move.Time > lasts + .15 ? MoveEnd.Open : MoveEnd.NotYet;
            }
            Pull(boss, (24 + 7 * boss.Phase + 44 * Math.Max(Burden, Hero.Gilded)) * dt);
            if (!move.Begun && move.Time > lasts - 1.2)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 98, 1.2, 42, FallKind.GoldFist);
            }
            return MoveEnd.NotYet;
        }

        // ---- The Mole King. Stand on a hole and it is gone. With none left he has to stay and fight.

        private void TreadOnHoles(double dt)
        {
            foreach (var hole in _holes)
            {
                if (hole.IsShut) continue;
                if (AwayFromHero(hole.X, hole.Y) < 20 && Hero.Dash == null)
                {
                    if ((hole.Pressed += dt) >= .55) Shut(hole);
                }
                else hole.Pressed = Math.Max(0, hole.Pressed - dt);
            }
        }

        private void Shut(Hole hole)
        {
            hole.IsShut = true;
            Say(HappeningKind.HoleShut, hole.X, hole.Y);
        }

        private void DigHoles(FoeBody boss)
        {
            _holes.Clear();
            for (var i = 0; i < 80 && _holes.Count < 4 + boss.Phase; i++)
            {
                var hole = new Hole { X = 46 + _rng.Next() * (Arena.Width - 92), Y = BossTop + 6 + _rng.Next() * (Arena.Height - BossTop - 40) };
                if (AwayFromHero(hole.X, hole.Y) > 60 && _holes.TrueForAll(other => Geometry.Distance(other.X, other.Y, hole.X, hole.Y) > 96)
                    && Arena.Solids.TrueForAll(solid => Geometry.Distance(solid.X, solid.Y, hole.X, hole.Y) > solid.Radius + 24)) _holes.Add(hole);
            }
        }

        private MoveEnd PopUp(FoeBody boss, BossMove move, double dt)
        {
            if (!_holes.Exists(hole => !hole.IsShut))
            {
                if (boss.HasDug)
                {
                    boss.IsUnder = false;
                    boss.HasDug = false;
                    Threaten(boss.X, boss.Y, 44, .05, 0, FallKind.Burst);
                    Beat(boss, 3.6, .6);
                    return MoveEnd.NotYet;
                }
                boss.HasDug = true;
                DigHoles(boss);
            }
            if (move.Hole == null)
            {
                var open = _holes.FindAll(hole => !hole.IsShut);
                open.Sort((a, b) => AwayFromHero(a.X, a.Y).CompareTo(AwayFromHero(b.X, b.Y)));
                move.Hole = open[_rng.Next() < .62 ? 0 : _rng.Below(open.Count)];
            }
            if (move.HalfAt < 0)
            {
                boss.IsUnder = true;
                if (Geometry.Distance(boss.X, boss.Y, move.Hole.X, move.Hole.Y) > 9)
                {
                    var way = Geometry.Angle(boss.X, boss.Y, move.Hole.X, move.Hole.Y);
                    boss.Fly(Math.Cos(way) * 330, Math.Sin(way) * 330);
                    return MoveEnd.NotYet;
                }
                boss.Fly(0, 0);
                if (!move.Begun)
                {
                    move.Begun = true;
                    move.LastAt = move.Time;
                    Threaten(move.Hole.X, move.Hole.Y, 46, .62, 33, FallKind.Burst);
                }
                if (move.Time - move.LastAt < .62) return MoveEnd.NotYet;
                move.HalfAt = move.Time;
                boss.IsUnder = false;
                boss.Flies = false;
                ThrowCircle(ShotLook.Grit, boss.X, boss.Y, 11 + 2 * boss.Phase, _rng.Next() * 6, 86, 5, 17, 20);
            }
            if (move.Time - move.HalfAt < .3) boss.Pose = BossPose.Warn;
            return move.Time - move.HalfAt > 1.5 - .2 * boss.Phase ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Tremor(FoeBody boss, BossMove move, double dt)
        {
            boss.IsUnder = false;
            boss.Pose = BossPose.Warn;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .6, .3))
            {
                var angle = AngleToHero(boss);
                foreach (var turn in move.Count % 2 != 0 ? new[] { 0.0 } : new[] { -.35, .35 })
                    for (var i = 1; i < 10; i++)
                    {
                        var x = boss.X + Math.Cos(angle + turn) * i * 38;
                        var y = boss.Y + Math.Sin(angle + turn) * i * 38;
                        if (x > 8 && x < Arena.Width - 8 && y > 8 && y < Arena.Height - 8) Threaten(x, y, 23, .45 + i * .085, 26, FallKind.Burst);
                    }
            }
            return move.Time > .3 + count * .6 + .9 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Flurry(FoeBody boss, BossMove move, double dt)
        {
            boss.IsUnder = false;
            boss.Pose = move.Time % .4 < .2 ? BossPose.Warn : BossPose.Strike;
            var count = 4 + 2 * boss.Phase;
            if (IsDue(move, count, .4))
            {
                var angle = (move.Count % 2 == 0 ? .8 : -.8) + (_rng.Next() - .5) * .4;
                foreach (var aside in new[] { -15, 0, 15 })
                    Point("claw", Hero.X - Math.Cos(angle) * 80 - Math.Sin(angle) * aside, Hero.Y - Math.Sin(angle) * 80 + Math.Cos(angle) * aside, angle, 160, 12, .6, 26);
            }
            return move.Time > count * .4 + .6 ? MoveEnd.Open : MoveEnd.NotYet;
        }
    }
}
