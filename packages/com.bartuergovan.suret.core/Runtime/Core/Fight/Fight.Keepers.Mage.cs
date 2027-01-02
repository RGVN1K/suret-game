using System;

namespace Suret.Core
{
    /// <summary>The mage's keepers: a mirror, a needle that listens for held spells, and glass that only a full spell can break.</summary>
    public sealed partial class Fight
    {
        // ---- The Mirror Monk. Whatever strikes the glass comes back. The robe behind it is only cloth.

        private void TurnMirror(FoeBody boss, double dt)
        {
            if (boss.OpenFor > 0 || boss.Move?.Do == (BossAct)Pray) return;
            var left = AngleToHero(boss) - boss.LooksAt;
            left = Math.Atan2(Math.Sin(left), Math.Cos(left));
            var step = (.75 + .12 * boss.Phase) * dt;
            boss.LooksAt += Geometry.Clamp(left, -step, step);
        }

        private double StrikeMirror(FoeBody boss, double damage, double angle, ref bool held)
        {
            if (Math.Cos(angle + Math.PI - boss.LooksAt) <= .3) return damage * 1.3;
            held = true;
            if (boss.EchoAgainAt <= Time)
            {
                boss.EchoAgainAt = Time + .45;
                var back = AngleToHero(boss);
                foreach (var turn in boss.Phase > 0 ? new[] { -.13, .13 } : new[] { 0.0 })
                    _foeShots.Add(new Shot { Look = ShotLook.Cold, X = boss.X + Math.Cos(back) * 14, Y = boss.Y - 20, SpeedX = Math.Cos(back + turn) * 125, SpeedY = Math.Sin(back + turn) * 125, TimeLeft = 4, Damage = 16 });
                Say(HappeningKind.MirrorHeld, boss.X, boss.Y - 40);
            }
            return damage * .15;
        }

        private MoveEnd CastRays(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .72))
                Bounce(boss.X, boss.Y - 24, Geometry.Angle(boss.X, boss.Y - 24, Hero.X, Hero.Y) + (move.Count % 3 - 1) * .22, boss.Phase > 0 ? 3 : 2);
            return move.Time > count * .72 + .9 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>Light runs to the wall and comes back: every leg is a line of its own.</summary>
        private void Bounce(double x, double y, double angle, int legs)
        {
            for (var i = 0; i < legs; i++)
            {
                var cos = Math.Cos(angle);
                var sin = Math.Sin(angle);
                var across = cos > .001 ? (Arena.Width - x) / cos : cos < -.001 ? -x / cos : 1e9;
                var down = sin > .001 ? (Arena.Height - y) / sin : sin < -.001 ? -y / sin : 1e9;
                var length = Math.Min(across, down);
                Point("mirror", x, y, angle, length, 22, .8 + i * .12, 27);
                x += cos * length * .999;
                y += sin * length * .999;
                angle = across < down ? Math.PI - angle : -angle;
            }
        }

        private MoveEnd ThrowShards(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .7, .4)) ThrowCircle(ShotLook.Cold, boss.X, boss.Y - 20, 16, move.Count * .2, 88, 6, 17);
            return move.Time > .4 + count * .7 + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd StepThroughMirror(FoeBody boss, BossMove move, double dt)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                Say(HappeningKind.Vanishes, boss.X, boss.Y);
                Threaten(boss.X, boss.Y, 52, .8, 30, FallKind.Mirror);
                boss.X = Geometry.Clamp(Arena.Width - Hero.X, 40, Arena.Width - 40);
                boss.Y = Geometry.Clamp(Arena.Height - Hero.Y + 30, BossTop, Arena.Height - 30);
                Say(HappeningKind.Vanishes, boss.X, boss.Y);
                boss.LooksAt = AngleToHero(boss) + 2.4;
            }
            boss.Pose = BossPose.Warn;
            return move.Time > 1.5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Pray(FoeBody boss, BossMove move, double dt)
        {
            const double lasts = 2.4;
            if ((move.NextIn -= dt) <= 0 && move.Time < lasts - .4)
            {
                move.NextIn = .5 - .08 * boss.Phase;
                foreach (var side in new[] { 0, Math.PI })
                    Point("mirror", boss.X, boss.Y - 20, boss.LooksAt + Math.PI / 2 + side + (_rng.Next() - .5) * .7, 260, 20, .6, 22);
            }
            return move.Time > lasts ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Husher. It listens for a spell being held. Let it hear one, then let it go.

        private void ListenForSpell(FoeBody boss, double dt)
        {
            boss.FooledFor -= dt;
            if (boss.OpenFor > 0 || boss.FooledFor > 0 || Hero.Brew <= .48 || _bossAway >= 380 || boss.Move?.Do == (BossAct)LungeAtVoice) return;
            boss.Move = new BossMove(LungeAtVoice) { Lured = true };
            boss.Flies = false;
            boss.FooledFor = 8;
        }

        private MoveEnd Stitch(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            if (!move.Begun)
            {
                move.Begun = true;
                var x = boss.X;
                var y = boss.Y - 10;
                for (var i = 0; i < 8 + 3 * boss.Phase; i++)
                {
                    double toX, toY;
                    if (i % 2 != 0)
                    {
                        toX = Hero.X + (_rng.Next() - .5) * 50;
                        toY = Hero.Y + (_rng.Next() - .5) * 50;
                    }
                    else
                    {
                        toX = 20 + _rng.Next() * (Arena.Width - 40);
                        toY = 20 + _rng.Next() * (Arena.Height - 40);
                    }
                    Point("stitch", x, y, Geometry.Angle(x, y, toX, toY), Geometry.Distance(x, y, toX, toY), 18, .66 + i * .1, 31);
                    x = toX;
                    y = toY;
                }
            }
            return move.Time > 1.4 + .26 * boss.Phase ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>Needles from all around close in on the hero. A fifth of the circle stays free.</summary>
        private MoveEnd CloseIn(FoeBody boss, BossMove move, double dt)
        {
            const int pieces = 24;
            const double radius = 165, speed = 76;
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, 1.05, .3))
            {
                var turn = _rng.Next() * 6.283;
                for (var i = 5; i < pieces; i++)
                {
                    var angle = turn + i * 2 * Math.PI / pieces;
                    var x = Hero.X + Math.Cos(angle) * radius;
                    var y = Hero.Y + Math.Sin(angle) * radius;
                    if (x > 3 && x < Arena.Width - 3 && y > 3 && y < Arena.Height - 3) Throw(ShotLook.Pin, x, y, angle + Math.PI, speed, radius / speed + .3, 23);
                }
            }
            return move.Time > .3 + count * 1.05 + 1.2 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd LungeAtVoice(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .44;
            if (move.Time < warns)
            {
                boss.Pose = BossPose.Warn;
                if (!move.Begun && move.Time > .18)
                {
                    move.Begun = true;
                    move.Angle = AngleToHero(boss);
                    var way = Math.Min(AwayFromHero(boss.X, boss.Y) + 46, ToWall(boss, move.Angle, 20));
                    move.X = boss.X + Math.Cos(move.Angle) * way;
                    move.Y = boss.Y + Math.Sin(move.Angle) * way;
                    Point("needle", boss.X, boss.Y, move.Angle, way, 30, warns - move.Time, 0);
                }
                return MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            if (!move.Hit && AwayFromHero(boss.X, boss.Y) < 30 && Hero.Dash == null && Hero.SafeFor <= 0)
            {
                move.Hit = true;
                HurtHero(44, null);
                Hero.Brew = 0;
                Hero.SkillIn = Math.Max(Hero.SkillIn, 3.5);
                Say(HappeningKind.Hushed, Hero.X, Hero.Y);
            }
            if (Geometry.Distance(boss.X, boss.Y, move.X, move.Y) > 12 && move.Time < warns + 1)
            {
                var angle = Geometry.Angle(boss.X, boss.Y, move.X, move.Y);
                boss.Fly(Math.Cos(angle) * 560, Math.Sin(angle) * 560);
                return MoveEnd.NotYet;
            }
            boss.Flies = false;
            if (move.Lured && !move.Hit) Say(HappeningKind.KeeperBeaten, boss.X, boss.Y, 0, 0, boss.Kind);
            return MoveEnd.Open;
        }

        // ---- The Glass Giant. Small blows only scratch. A whole spell makes a crack.

        private double StrikeGlass(FoeBody boss, double damage, bool struck, ref bool held)
        {
            if (struck && Who == "mage" && Time - Hero.BigSpellAt < .4)
            {
                boss.Crack += .12 + .42 * Hero.BigSpell * Hero.BigSpell;
                Hero.BigSpellAt = -9;
                Say(HappeningKind.MirrorHeld, boss.X, boss.Y - 20);
                return damage;
            }
            held = true;
            if (struck) boss.Crack += Who == "mage" ? .005 : .03;
            return damage * .55;
        }

        private void BreakGlass(FoeBody boss)
        {
            if (boss.Crack < 1 || boss.OpenFor > 0) return;
            boss.Crack = 0;
            Beat(boss, 3.4, .8);
        }

        private MoveEnd Prism(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = boss.Phase > 0 ? 3 : 2;
            if (IsDue(move, count * 2, .62))
            {
                if (move.Count % 2 != 0)
                {
                    move.Angle = Geometry.Angle(boss.X, boss.Y - 8, Hero.X, Hero.Y);
                    move.Length = Geometry.Clamp(AwayFromHero(boss.X, boss.Y) * .55, 60, 150);
                    Point("prism", boss.X, boss.Y - 8, move.Angle, move.Length, 26, .62, 26);
                }
                else
                {
                    var rays = 3 + boss.Phase;
                    for (var i = 0; i < rays; i++)
                        Point("prism", boss.X + Math.Cos(move.Angle) * move.Length, boss.Y - 8 + Math.Sin(move.Angle) * move.Length, move.Angle + (i - (rays - 1) / 2.0) * .42, 420, 20, .62, 26);
                }
            }
            return move.Time > count * 1.24 + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd RainGlass(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 8 + 4 * boss.Phase;
            if (Drips(move, dt, .14, count))
            {
                var (x, y) = NearHero(move.Count % 3 != 0 ? 230 : 36);
                Threaten(x, y, 25, .85, 25, FallKind.Glass);
            }
            return move.Time > count * .14 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd StompGlass(FoeBody boss, BossMove move, double dt)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 84, .9, 36, FallKind.GlassFoot);
            }
            boss.Pose = move.Time < .9 ? BossPose.Warn : BossPose.Strike;
            if (!move.Repeated && move.Time > .9)
            {
                move.Repeated = true;
                ThrowCircle(ShotLook.Violet, boss.X, boss.Y, 18 + 4 * boss.Phase, 0, 92, 6, 18, 30);
            }
            return move.Time > 1.5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>Panes of glass over the whole arena, first lying, then standing. The hero stands in front of one of them.</summary>
        private MoveEnd Panes(FoeBody boss, BossMove move, double dt)
        {
            const double apart = 62;
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .9))
            {
                var flat = move.Count % 2 != 0;
                for (var at = (flat ? Hero.Y : Hero.X) % apart - apart; at < (flat ? Arena.Height : Arena.Width) + 31; at += apart)
                    Point("prism", flat ? 0 : at, flat ? at : 0, flat ? 0 : Math.PI / 2, flat ? Arena.Width : Arena.Height, 30, .95, 27);
            }
            return move.Time > count * .9 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }
    }
}
