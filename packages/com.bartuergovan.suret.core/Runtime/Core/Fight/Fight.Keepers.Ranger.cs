using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>The ranger's keepers: one that eats arrows, one that is only seen by its tracks, and one that swallows distance.</summary>
    public sealed partial class Fight
    {
        private readonly List<Footprint> _footprints = new List<Footprint>();

        public IReadOnlyList<Footprint> Footprints => _footprints;

        // ---- The Arrow Eater. Every blow leaves a shaft in its back. Sooner or later it gives them all back at once.

        private const double MostStuck = 44;

        private MoveEnd RainQuills(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 9 + 4 * boss.Phase;
            if (Drips(move, dt, .13, count))
            {
                var (x, y) = move.Count % 3 != 0 ? NearHero(210) : AheadOfHero(26, 12);
                Threaten(x, y, 20, .85, 23, FallKind.Quill);
            }
            return move.Time > count * .13 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Roll(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .7, speed = 360;
            if (!move.Begun)
            {
                move.Begun = true;
                move.Angle = AngleToHero(boss);
                move.Length = ToWall(boss, move.Angle);
                Point("charge", boss.X, boss.Y, move.Angle, move.Length + boss.Radius, 54, warns, 0);
            }
            if (move.Time < warns)
            {
                boss.Pose = BossPose.Warn;
                return MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            boss.Fly(Math.Cos(move.Angle) * speed, Math.Sin(move.Angle) * speed);
            if ((move.DropIn -= dt) <= 0)
            {
                move.DropIn = .16;
                foreach (var side in new[] { -1, 1 }) Throw(ShotLook.Quill, boss.X, boss.Y, move.Angle + side * 1.57, 86, 4, 17);
            }
            if (move.Time < warns + move.Length / speed) return MoveEnd.NotYet;
            boss.Flies = false;
            Say(HappeningKind.WallHit, boss.X, boss.Y, 30);
            if (++move.Count > boss.Phase) return MoveEnd.Done;
            move.Begun = false;
            move.Time = 0;
            return MoveEnd.NotYet;
        }

        private MoveEnd Volley(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .6))
                foreach (var turn in new[] { -.42, -.21, 0, .21, .42 }) Point("arrow", boss.X, boss.Y - 14, AngleToHero(boss) + turn, 420, 14, .62, 25);
            return move.Time > count * .6 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ShakeOff(FoeBody boss, BossMove move, double dt)
        {
            if (move.Time < .95)
            {
                boss.Pose = BossPose.Warn;
                return MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            if ((move.NextIn -= dt) <= 0 && boss.Stuck > 0 || move.Count == 0)
            {
                move.NextIn = .34;
                move.Count++;
                var pieces = (int)Geometry.Clamp(Math.Ceiling(boss.Stuck / Math.Max(1, 4 - move.Count)), 8, 18);
                boss.Stuck = move.Count > 2 ? 0 : Math.Max(0, boss.Stuck - pieces);
                ThrowCircle(ShotLook.Quill, boss.X, boss.Y - 10, pieces, _rng.Next() * 6.283, 98 + 8 * move.Count, 6, 18, 16);
            }
            if (move.Count < 3 && boss.Stuck > 0) return MoveEnd.NotYet;
            boss.Stuck = 0;
            return MoveEnd.Open;
        }

        // ---- The Mist Stag. Only the prints are seen. They stop where the charge begins.

        private MoveEnd Roam(FoeBody boss, BossMove move, double dt)
        {
            const double roams = 2.1, warns = .68, speed = 430;
            boss.IsVeiled = true;
            if (move.Time < roams)
            {
                if (move.Side == 0) move.Side = _rng.Next() < .5 ? -1 : 1;
                var around = Geometry.Angle(Hero.X, Hero.Y, boss.X, boss.Y) + move.Side * .75;
                var x = Geometry.Clamp(Hero.X + Math.Cos(around) * 150, 40, Arena.Width - 40) - boss.X;
                var y = Geometry.Clamp(Hero.Y + Math.Sin(around) * 150 * .8, BossTop, Arena.Height - 30) - boss.Y;
                var way = Math.Sqrt(x * x + y * y);
                if (way > 6) boss.Fly(x / way * 175, y / way * 175);
                else
                {
                    boss.Fly(0, 0);
                    move.Side = -move.Side;
                }
                LeaveTracks(boss, move, dt);
                return MoveEnd.NotYet;
            }
            if (!move.Begun)
            {
                move.Begun = true;
                boss.Flies = false;
                move.Angle = AngleToHero(boss);
                move.Length = ToWall(boss, move.Angle);
                Point("charge", boss.X, boss.Y, move.Angle, move.Length + boss.Radius, 46, warns, 0);
            }
            if (move.Time < roams + warns)
            {
                boss.Pose = BossPose.Warn;
                boss.IsVeiled = move.Time < roams + .34;
                return MoveEnd.NotYet;
            }
            boss.IsVeiled = false;
            boss.Pose = BossPose.Strike;
            boss.Fly(Math.Cos(move.Angle) * speed, Math.Sin(move.Angle) * speed);
            if (move.Time < roams + warns + move.Length / speed) return MoveEnd.NotYet;
            boss.Flies = false;
            Say(HappeningKind.WallHit, boss.X + Math.Cos(move.Angle) * 22, boss.Y + Math.Sin(move.Angle) * 20, 40);
            if (++move.Count > boss.Phase - 1) return MoveEnd.Open;
            move.Begun = false;
            move.Time = roams - .9;
            return MoveEnd.NotYet;
        }

        private void LeaveTracks(FoeBody boss, BossMove move, double dt)
        {
            if ((move.DropIn -= dt) > 0) return;
            move.DropIn = .13;
            var angle = Math.Atan2(boss.FlyY, boss.FlyX);
            _footprints.Add(new Footprint { X = boss.X, Y = boss.Y + 16, Angle = angle, TimeLeft = 2.2 });
            if (boss.Phase == 0) return;
            var y = Geometry.Clamp(Arena.Height + BossTop - 40 - boss.Y, 40, Arena.Height - 14) + 16;
            _footprints.Add(new Footprint { X = Arena.Width - boss.X, Y = y, Angle = angle + Math.PI, TimeLeft = 2.2 });
        }

        private MoveEnd Bellow(FoeBody boss, BossMove move, double dt)
        {
            const int pieces = 20;
            boss.IsVeiled = move.Time < .5;
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .7, .7))
            {
                var turn = AngleToHero(boss) + (move.Count % 2 == 0 ? Math.PI / pieces : 0);
                for (var i = 0; i < pieces; i++)
                    if (i % 5 != 3) Throw(ShotLook.Cold, boss.X, boss.Y - 20, turn + i * 2 * Math.PI / pieces, 90, 6, 18);
            }
            return move.Time > .7 + count * .7 + .3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>Antlers of ice grow out of the ground, branch by branch.</summary>
        private MoveEnd GrowAntlers(FoeBody boss, BossMove move, double dt)
        {
            boss.IsVeiled = move.Time < .3;
            boss.Pose = BossPose.Warn;
            if (!move.Begun)
            {
                move.Begun = true;
                foreach (var side in boss.Phase > 0 ? new[] { -.95, -.35, .35, .95 } : new[] { -.4, .4 })
                {
                    var (x, y, angle, turn) = (boss.X, boss.Y, AngleToHero(boss) + side, Math.Sign(side));
                    for (var i = 1; i < 9; i++)
                    {
                        angle += (i % 3 == 0 ? -.38 : .14) * turn;
                        x += Math.Cos(angle) * 36;
                        y += Math.Sin(angle) * 36;
                        GrowIce(x, y, .55 + i * .1);
                        if (i % 3 == 1) GrowIce(x + Math.Cos(angle + 1.1 * turn) * 38, y + Math.Sin(angle + 1.1 * turn) * 38, .6 + i * .1);
                    }
                }
            }
            return move.Time > 1.7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private void GrowIce(double x, double y, double lasts)
        {
            if (x > 8 && x < Arena.Width - 8 && y > 8 && y < Arena.Height - 8) Threaten(x, y, 21, lasts, 26, FallKind.Icicle);
        }

        // ---- The Undertow. It eats distance. The last breath must be left with a jump or an early start.

        private MoveEnd Inhale(FoeBody boss, BossMove move, double dt)
        {
            const double lasts = 2.6;
            boss.Pose = BossPose.Warn;
            if (move.Time >= lasts)
            {
                boss.Pose = BossPose.Strike;
                return move.Time > lasts + .15 ? MoveEnd.Open : MoveEnd.NotYet;
            }
            Pull(boss, (44 + 7 * boss.Phase) * dt);
            if ((move.NextIn -= dt) <= 0)
            {
                move.NextIn = .24 - .04 * boss.Phase;
                var from = _rng.Next() * 6.283;
                var x = Geometry.Clamp(boss.X + Math.Cos(from) * 420, 4, Arena.Width - 4);
                var y = Geometry.Clamp(boss.Y + Math.Sin(from) * 300, 4, Arena.Height - 4);
                Throw(ShotLook.Grit, x, y, Geometry.Angle(x, y, boss.X, boss.Y), 96, Geometry.Distance(x, y, boss.X, boss.Y) / 96, 16);
            }
            if (!move.Begun && move.Time > lasts - 1.25)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 104, 1.25, 30, FallKind.Maw);
            }
            return MoveEnd.NotYet;
        }

        private MoveEnd SpinGrit(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var arms = 2 + boss.Phase;
            if (move.Time > .4 && move.Time < 3 && (move.NextIn -= dt) <= 0)
            {
                move.NextIn = .17;
                if (move.Side == 0)
                {
                    move.Angle = _rng.Next() * 6;
                    move.Side = _rng.Next() < .5 ? -1 : 1;
                }
                move.Angle += .3 * move.Side;
                for (var i = 0; i < arms; i++)
                {
                    var angle = move.Angle + i * 2 * Math.PI / arms;
                    Throw(ShotLook.Grit, boss.X + Math.Cos(angle) * 24, boss.Y + Math.Sin(angle) * 24, angle, 82, 6, 18, .55 * move.Side);
                }
            }
            return move.Time > 3.3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd TossRocks(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .5 < .25 ? BossPose.Warn : BossPose.Strike;
            var count = 6 + 3 * boss.Phase;
            if (Drips(move, dt, .2, count))
            {
                var (x, y) = move.Count % 2 != 0 ? AheadOfHero(30, 24) : NearHero(240);
                Threaten(x, y, 28, .9, 26, FallKind.Rubble);
            }
            return move.Time > count * .2 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Gale(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .85))
                foreach (var turn in new[] { -.5, 0, .5 }) Point("gale", boss.X, boss.Y, AngleToHero(boss) + turn + (move.Count % 2 != 0 ? .25 : 0), 330, 40, .8, 27);
            return move.Time > count * .85 + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }
    }
}
