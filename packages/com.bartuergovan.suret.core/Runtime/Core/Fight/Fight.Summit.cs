using System;

namespace Suret.Core
{
    /// <summary>
    /// The knight's own keepers on the summit: a wall with a spear, a walking bell, and a sentry who keeps watch like he does.
    /// Every number here was copied from the web game, and the tests play against all of them.
    /// </summary>
    public sealed partial class Fight
    {
        private const double PostReach = 54;
        private const double ClosesBefore = 8, CloseSpeed = 38, WidestCircle = 400;

        // How often the ground joins in, once the keeper is wounded. 0: not yet.
        private double _pikesEvery, _pikesIn = 1.2;
        private double _echoesEvery, _echoesIn = 1.2;
        private int _echoes;
        private double _chillIn;

        /// <summary>Nobody waits a summit out. Shortly before the time is up a circle closes, and outside of it there is only harm. Null: not yet.</summary>
        public double? CircleRadius { get; private set; }

        private void LetTheSummitAct(double dt)
        {
            if (!IsSummit || Boss == null || !Boss.Alive) return;
            if (_pikesEvery > 0 && (_pikesIn -= dt) <= 0) SendPike();
            if (_echoesEvery > 0 && (_echoesIn -= dt) <= 0) SendEcho();
            CloseTheCircle(dt);
        }

        private void SendPike()
        {
            _pikesIn = _pikesEvery;
            var across = _rng.Next() < .5;
            var at = Geometry.Clamp((across ? Hero.Y : Hero.X) + (_rng.Next() - .5) * 110, 20, (across ? Arena.Height : Arena.Width) - 20);
            Point("spear", across ? 0 : at, across ? at : 0, across ? 0 : Math.PI / 2, across ? Arena.Width : Arena.Height, 22, 1.1, 22);
        }

        /// <summary>The sound comes back from a corner, always with one gap.</summary>
        private void SendEcho()
        {
            _echoesIn = _echoesEvery;
            const double w = Arena.Width, h = Arena.Height;
            var (x, y) = new[] { (0.0, 0.0), (w, 0), (0, h), (w, h) }[_rng.Below(4)];
            var middle = Math.Atan2(h / 2 - y, w / 2 - x);
            for (var i = -3; i < 4; i++)
                if (i != ++_echoes % 3 - 1)
                    Ring(Geometry.Clamp(x, 2, w - 2), Geometry.Clamp(y, 2, h - 2), middle + i * .2, 70, 9, 15);
        }

        private void CloseTheCircle(double dt)
        {
            if (Time <= Length - ClosesBefore && CircleRadius == null) return;
            if (CircleRadius == null)
            {
                CircleRadius = WidestCircle;
                Say(HappeningKind.CircleCloses, Arena.Width / 2, Arena.Height / 2);
            }
            CircleRadius = Math.Max(0, CircleRadius.Value - CloseSpeed * dt);
            if ((_chillIn -= dt) > 0 || Hero.Dead || AwayFromHero(Arena.Width / 2, Arena.Height / 2) <= CircleRadius) return;
            _chillIn = .4;
            var late = Math.Max(0, Time - Length);
            TakeDamage((8 + .9 * Round) * (1 + late / 5) + (late > 0 ? Stats.MaxHpOf(_loadout) * .03 : 0));
        }

        // ---- what the three have in common

        private void Point(string what, double x, double y, double angle, double length, double width, double lasts, double damage) =>
            _lines.Add(new WarningLine { X = x, Y = y, Angle = angle, Length = length, Width = width, TimeLeft = lasts, Lasts = lasts, Damage = damage, What = what });

        private void Ring(double x, double y, double angle, double speed, double lasts, double damage) =>
            _foeShots.Add(new Shot { X = x, Y = y, SpeedX = Math.Cos(angle) * speed, SpeedY = Math.Sin(angle) * speed, TimeLeft = lasts, Damage = damage, IsSound = true });

        private double AngleToHero(FoeBody boss) => Geometry.Angle(boss.X, boss.Y, Hero.X, Hero.Y);

        /// <summary>True when the next of a row of blows is due.</summary>
        private static bool IsDue(BossMove move, int count, double every, double first = 0)
        {
            if (move.Count >= count || move.Time < first + move.Count * every) return false;
            move.Count++;
            return true;
        }

        // ---- The Speared Wall. The long reach is the danger, its own feet are the safe place, until the shoulder comes.

        private MoveEnd Thrust(FoeBody boss, BossMove move)
        {
            const double every = .62;
            var count = 3 + boss.Phase;
            boss.Pose = move.Time % every < .38 ? BossPose.Warn : BossPose.Strike;
            if (IsDue(move, count, every))
            {
                var ahead = Hero.Walking ? 26 : 0;
                var last = move.Count == count;
                var angle = Geometry.Angle(boss.X, boss.Y - 8, Hero.X + Hero.LastX * ahead, Hero.Y + Hero.LastY * ahead);
                Point("pike", boss.X, boss.Y - 8, angle, last ? 210 : 330, last ? 34 : 24, every, last ? 36 : 30);
            }
            return move.Time > count * every + .25 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        private MoveEnd SweepPike(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            if (move.Side == 0)
            {
                move.Side = _rng.Next() < .5 ? -1 : 1;
                move.Angle = AngleToHero(boss) - move.Side * 1.5;
            }
            if (move.Time > .35 && move.Time < 2.6 && (move.NextIn -= dt) <= 0)
            {
                move.NextIn = .12;
                move.Angle += move.Side * .19;
                for (var i = 0; i < (boss.Phase > 1 ? 2 : 1); i++)
                {
                    var angle = move.Angle + i * Math.PI;
                    Point("pike", boss.X + Math.Cos(angle) * 74, boss.Y + Math.Sin(angle) * 74, angle, 175, 36, .46, 28);
                }
            }
            return move.Time > 3.1 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Shove(FoeBody boss, BossMove move)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 78, .85, 36, FallKind.Club);
            }
            boss.Pose = move.Time < .85 ? BossPose.Warn : BossPose.Open;
            return move.Time > 1.15 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>Pikes out of the ground in circles around it, each with a gap two pikes wide.</summary>
        private MoveEnd Fence(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 2 + boss.Phase;
            if ((move.NextIn -= dt) <= 0 && move.Count < count)
            {
                move.NextIn = .75;
                var radius = new[] { 92.0, 150, 205, 118 }[move.Count++ % 4];
                var pikes = (int)Math.Floor(radius / 13 + .5);
                var turn = _rng.Next() * 6;
                var gap = _rng.Below(pikes);
                for (var i = 0; i < pikes; i++)
                {
                    if (i == gap || i == (gap + 1) % pikes) continue;
                    var angle = turn + i * 2 * Math.PI / pikes;
                    var x = boss.X + Math.Cos(angle) * radius;
                    var y = boss.Y + Math.Sin(angle) * radius * .9;
                    if (x > 4 && x < Arena.Width - 4 && y > 4 && y < Arena.Height - 4) Threaten(x, y, 23, .85, 26, FallKind.Pikes);
                }
            }
            return move.Time > .75 * count + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        // ---- The Bell. Rings with one gap: stand where the gap will be, or walk to it.

        private MoveEnd Toll(FoeBody boss, BossMove move, double toHero)
        {
            boss.Pose = move.LastAt >= 0 && move.Time - move.LastAt < .3 ? BossPose.Strike : BossPose.Warn;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .95, .6))
            {
                const int pieces = 30;
                move.LastAt = move.Time;
                Say(HappeningKind.BellRang, boss.X, boss.Y - 24);
                var gap = toHero + (_rng.Next() - .5) * 2.2;
                for (var i = 0; i < pieces; i++)
                {
                    var angle = i * 2 * Math.PI / pieces;
                    var turn = Geometry.Turn(angle, gap);
                    if (boss.Phase > 1) turn = Math.Min(turn, Math.PI - turn);   // a cracked bell leaves a second gap, on the other side
                    if (turn > .42) Ring(boss.X, boss.Y - 10, angle, 92, 6, 19);
                }
            }
            return move.Time > .6 + count * .95 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd SwingBell(FoeBody boss, BossMove move)
        {
            boss.Pose = BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .55))
            {
                var side = move.Count % 2 == 0 ? 1 : -1;
                foreach (var turn in new[] { .24, .72 }) Point("bell", boss.X, boss.Y, AngleToHero(boss) + side * turn, 215, 58, .75, 30);
            }
            return move.Time > count * .55 + .6 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd DropBell(FoeBody boss, BossMove move)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                move.Count = 0;
                move.X = Geometry.Clamp(Hero.X, 40, Arena.Width - 40);
                move.Y = Geometry.Clamp(Hero.Y, BossTop - 10, Arena.Height - 34);
                Threaten(move.X, move.Y, 60, 1.1, 40, FallKind.Bell);
                boss.BellIsDown = false;
            }
            boss.Pose = BossPose.Bare;
            if (move.Time < 1.1) return MoveEnd.NotYet;
            if (move.Count == 0)
            {
                const int pieces = 22;
                move.Count = 1;
                boss.BellIsDown = true;
                boss.BellX = move.X;
                boss.BellY = move.Y;
                Say(HappeningKind.BellRang, move.X, move.Y);
                var turn = _rng.Next() * 6;
                for (var i = 0; i < pieces; i++)
                    if (i % 11 > 1) Ring(move.X, move.Y, turn + i * 2 * Math.PI / pieces, 88, 5, 18);
            }
            if (boss.Phase > 1 && !move.Repeated && move.Time > 1.5)
            {
                Repeats(boss, move, 0);
                return MoveEnd.NotYet;
            }
            return move.Time > 1.35 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Black Sentry. Every blow shoves him, and his oath holds only inside the circle.

        private void KeepOath(FoeBody sentry, double dt)
        {
            if (sentry.OpenFor > 0)
            {
                sentry.HasPost = false;
                sentry.Oath = 0;
            }
            else if (!sentry.HasPost)
            {
                if ((sentry.SwearsIn -= dt) > 0) return;
                sentry.HasPost = true;
                sentry.PostX = sentry.X;
                sentry.PostY = sentry.Y;
                sentry.Oath = 0;
                sentry.SwearsIn = 1.2;
            }
            else
            {
                sentry.Oath = Math.Min(1, sentry.Oath + dt / (8 - 1.5 * sentry.Phase));
                if (Geometry.Distance(sentry.X, sentry.Y, sentry.PostX, sentry.PostY) <= PostReach) return;
                sentry.HasPost = false;
                Say(HappeningKind.OathBroken, sentry.X, sentry.Y);
                Expose(sentry, 2.6);
                sentry.NextMoveIn = .8;
            }
        }

        private void ShoveFromPost(FoeBody sentry, double push, double angle)
        {
            var strength = Math.Min(push, 190) / 190;
            var way = strength * strength * 13 * (Hero.Dash != null ? 2.2 : 1);
            sentry.X = Geometry.Clamp(sentry.X + Math.Cos(angle) * way, sentry.Radius, Arena.Width - sentry.Radius);
            sentry.Y = Geometry.Clamp(sentry.Y + Math.Sin(angle) * way, BossTop, Arena.Height - sentry.Radius);
        }

        private MoveEnd Cross(FoeBody boss, BossMove move)
        {
            boss.Pose = BossPose.Warn;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .7))
            {
                var x = Geometry.Clamp(Hero.X, 30, Arena.Width - 30);
                var y = Geometry.Clamp(Hero.Y, 30, Arena.Height - 30);
                for (var i = 0; i < 2; i++)
                {
                    var angle = (move.Count % 2 == 0 ? Math.PI / 4 : 0) + i * Math.PI / 2;
                    Point("vow", x - Math.Cos(angle) * 110, y - Math.Sin(angle) * 110, angle, 220, 30, .75, 29);
                }
            }
            return move.Time > count * .7 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Lunge(FoeBody boss, BossMove move)
        {
            var count = 3 + boss.Phase;
            boss.Pose = move.Time % .6 < .4 ? BossPose.Warn : BossPose.Strike;
            if (IsDue(move, count, .6)) Point("vow", boss.X, boss.Y - 10, Geometry.Angle(boss.X, boss.Y - 10, Hero.X, Hero.Y), 250, 32, .55, 30);
            return move.Time > count * .6 + .3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>The heavier his oath, the wider the sentence. A heavy one costs him the oath.</summary>
        private MoveEnd Judge(FoeBody boss, BossMove move)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                move.Heavy = boss.Oath > .55;
                Threaten(boss.X, boss.Y, 74 + 62 * boss.Oath, 1.05, 40, FallKind.Verdict);
            }
            boss.Pose = move.Time < 1.05 ? BossPose.Warn : BossPose.Strike;
            if (move.Time < 1.35) return MoveEnd.NotYet;
            if (!move.Heavy) return MoveEnd.Done;
            boss.Oath = 0;
            return MoveEnd.Open;
        }

        private MoveEnd Wheel(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            if (move.Side == 0)
            {
                move.Side = _rng.Next() < .5 ? -1 : 1;
                move.Angle = AngleToHero(boss) + Math.PI / 2;
            }
            if (move.Time > .3 && move.Time < 2.5 && (move.NextIn -= dt) <= 0)
            {
                move.NextIn = .13;
                move.Angle += move.Side * .16;
                for (var i = 0; i < 2; i++) Point("vow", boss.X, boss.Y - 8, move.Angle + i * Math.PI, 190, 30, .46, 28);
            }
            return move.Time > 3 ? MoveEnd.Done : MoveEnd.NotYet;
        }
    }
}
