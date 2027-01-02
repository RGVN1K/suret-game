using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>The assassin's keepers: a ball where everybody wears the same face, a knife in the back, and a giant made of those he left behind.</summary>
    public sealed partial class Fight
    {
        // ---- The Masked Ball. Seven guests and one host, all with the same face. Only the host casts no shadow.

        private const int Dancers = 8;

        private sealed class Ball
        {
            public int Host;
            public double Turn, Time, Speed;
        }

        private Ball? _ball;

        private double StrikeHost(FoeBody boss, double damage, bool struck)
        {
            if (!boss.IsHidden) return damage;
            if (!struck) return damage * .3;
            boss.IsHidden = false;
            Beat(boss, 2.7, .7);
            return damage;
        }

        private void LeadTheDance(FoeBody boss, double dt)
        {
            if (!boss.IsHidden)
            {
                if (_ball == null) return;
                _ball = null;
                foreach (var guest in _foes)
                {
                    if (guest.Kind != "guest" || !guest.Alive) continue;
                    guest.Hp = 0;
                    Say(HappeningKind.Vanishes, guest.X, guest.Y);
                }
                return;
            }
            var ball = _ball!;
            ball.Time += dt;
            foreach (var dancer in _foes)
            {
                if (dancer != boss && dancer.Kind != "guest") continue;
                var angle = ball.Turn + (dancer == boss ? ball.Host : dancer.Place) * 2 * Math.PI / Dancers + ball.Time * ball.Speed;
                var pull = Math.Min(1, ball.Time * 2);
                dancer.X += (Arena.Width / 2 + Math.Cos(angle) * 186 - dancer.X) * pull;
                dancer.Y += (Arena.Height / 2 + 38 + Math.Sin(angle) * 86 - dancer.Y) * pull;
                dancer.PushX = dancer.PushY = 0;
                dancer.ShowsFor -= dt;
            }
        }

        private MoveEnd Mingle(FoeBody boss, BossMove move, double dt)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                boss.IsHidden = true;
                _ball = new Ball { Host = _rng.Below(Dancers), Turn = _rng.Next() * 6.283, Speed = (_rng.Next() < .5 ? -1 : 1) * (.42 + .1 * boss.Phase) };
                Say(HappeningKind.Vanishes, boss.X, boss.Y);
                for (var i = 0; i < Dancers; i++)
                {
                    if (i == _ball.Host) continue;
                    var angle = _ball.Turn + i * 2 * Math.PI / Dancers;
                    CallHelper("guest", Arena.Width / 2 + Math.Cos(angle) * 60, Arena.Height / 2 + 16 + Math.Sin(angle) * 40).Place = i;
                }
                move.NextIn = 1.2;
            }
            if (!boss.IsHidden) return MoveEnd.Done;
            if ((move.NextIn -= dt) <= 0 && move.Time < 6)
            {
                move.NextIn = 1.15 - .12 * boss.Phase;
                var dancers = HelpersOf("guest");
                dancers.Insert(0, boss);
                for (var i = 0; i < 2 + boss.Phase && dancers.Count > 0; i++)
                {
                    var place = _rng.Below(dancers.Count);
                    var dancer = dancers[place];
                    dancers.RemoveAt(place);
                    dancer.ShowsFor = .45;
                    var angle = Geometry.Angle(dancer.X, dancer.Y, Hero.X, Hero.Y);
                    foreach (var turn in new[] { -.16, 0, .16 }) Throw(ShotLook.Knife, dancer.X, dancer.Y - 14, angle + turn, 96, 5, 16);
                }
            }
            if (boss.ShowsFor > 0) boss.Pose = BossPose.Strike;
            if (move.Time < 6.6) return MoveEnd.NotYet;
            boss.IsHidden = false;
            Say(HappeningKind.Howl, boss.X, boss.Y);
            return MoveEnd.Done;
        }

        private MoveEnd FanOfKnives(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .75 < .4 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .75, .4))
                for (var i = -4; i < 5; i++) Throw(ShotLook.Knife, boss.X, boss.Y - 16, AngleToHero(boss) + (move.Count % 2 != 0 ? 0 : .09) + i * .18, 112, 5, 17);
            return move.Time > .4 + count * .75 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Waltz(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 5 + 2 * boss.Phase;
            if (move.Side == 0)
            {
                move.Angle = AngleToHero(boss) + .6;
                move.Side = _rng.Next() < .5 ? -1 : 1;
            }
            if (IsDue(move, count, .48))
            {
                for (var i = 0; i < 3; i++) Point("ribbon", boss.X, boss.Y - 8, move.Angle + i * 2.094, 420, 24, .7, 25);
                move.Angle += .3 * move.Side;
            }
            return move.Time > count * .48 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Toast(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 7 + 3 * boss.Phase;
            if (Drips(move, dt, .2, count))
            {
                var (x, y) = NearHero(move.Count % 3 != 0 ? 200 : 24);
                Threaten(x, y, 30, .85, 26, FallKind.Glass);
            }
            return move.Time > count * .2 + .9 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Second Knife. He is wherever you are not looking. Look there.

        private double HeroLooks => _aim ?? Math.Atan2(Hero.LastY, Hero.LastX == 0 ? Hero.Face : Hero.LastX);

        private MoveEnd StabInTheBack(FoeBody boss, BossMove move, double dt)
        {
            var warns = .78 - .05 * boss.Phase;
            if (!move.Begun)
            {
                if (move.Count >= 2 + boss.Phase) return MoveEnd.Done;
                move.Count++;
                move.Begun = true;
                move.Hit = false;
                move.LastAt = move.Time;
                var looks = HeroLooks;
                Vanish(boss, Geometry.Clamp(Hero.X - Math.Cos(looks) * 62, 20, Arena.Width - 20), Geometry.Clamp(Hero.Y - Math.Sin(looks) * 62, BossTop, Arena.Height - 20));
                move.Angle = AngleToHero(boss);
                Point("stab", boss.X, boss.Y, move.Angle, 150, 30, warns, 0);
            }
            if (move.Time - move.LastAt < warns)
            {
                boss.Pose = BossPose.Warn;
                return MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            if (!move.Hit)
            {
                move.Hit = true;
                _happenings.Add(new Happening { Kind = HappeningKind.LineFired, X = boss.X, Y = boss.Y, Angle = move.Angle, Value = 150, Width = 30, Blow = "stab" });
                var cos = Math.Cos(move.Angle);
                var sin = Math.Sin(move.Angle);
                var ahead = (Hero.X - boss.X) * cos + (Hero.Y - boss.Y) * sin;
                var aside = Math.Abs(-(Hero.X - boss.X) * sin + (Hero.Y - boss.Y) * cos);
                if (ahead > -6 && ahead < 156 && aside < 20)
                {
                    if (Math.Cos(HeroLooks - AngleFromHero(boss)) > .75)   // he turned around in time
                    {
                        Hero.SafeFor = Math.Max(Hero.SafeFor, .3);
                        Beat(boss, 2.8, .6);
                        return MoveEnd.NotYet;
                    }
                    HurtHero(32, null);
                }
            }
            if (move.Time - move.LastAt > warns + .35) move.Begun = false;
            return MoveEnd.NotYet;
        }

        private MoveEnd KnivesFromBothSides(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .8 < .45 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .8, .45))
                foreach (var (x, y) in new[] { (boss.X, boss.Y - 12), (Geometry.Clamp(2 * Hero.X - boss.X, 10, Arena.Width - 10), Geometry.Clamp(2 * Hero.Y - boss.Y, 10, Arena.Height - 10)) })
                {
                    Say(HappeningKind.Vanishes, x, y);
                    for (var i = -2; i < 3; i++) Throw(ShotLook.Knife, x, y, Geometry.Angle(x, y, Hero.X, Hero.Y) + i * .2, 102, 5, 16);
                }
            return move.Time > .45 + count * .8 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd WalkInSmoke(FoeBody boss, BossMove move, double dt)
        {
            boss.IsVeiled = true;
            boss.Stride = 1.4;
            var count = 6 + 3 * boss.Phase;
            if (Drips(move, dt, .3, count))
            {
                var (x, y) = AheadOfHero((move.Count - 1) % 3 * 24, 22);
                Threaten(x, y, 30, .72, 26, FallKind.Smoke);
            }
            return move.Time > count * .3 + .6 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd CrossTheRoom(FoeBody boss, BossMove move, double dt)
        {
            var plan = new RushPlan { Count = 3 + boss.Phase, Warns = .6, Beyond = 110, Speed = 680, What = "stab", Width = 30, Damage = 28 };
            return RushAlong(boss, move, plan) == RushState.Over ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Lonely Giant. What falls off him gets up. Left alone it walks back into him.

        private double StrikeGiant(FoeBody boss, double damage, ref bool held)
        {
            held = true;
            damage *= .62;
            boss.Loose += damage / (boss.MaxHp * .013);
            return damage;
        }

        private void FallApart(FoeBody boss, double dt)
        {
            while (boss.Loose >= 1)
            {
                boss.Loose--;
                var angle = _rng.Next() * 6.283;
                LoseCrumb(boss.X + Math.Cos(angle) * 46, boss.Y + Math.Sin(angle) * 36);
            }
            foreach (var crumb in _foes)
            {
                if (crumb.Kind != "crumb" || !crumb.Alive || (crumb.Age += dt) <= 8.5 || !WalksHome(crumb, boss, 74, 12)) continue;
                Mend(boss, .011);
                Say(HappeningKind.HealedFoes, boss.X, boss.Y, 44);
            }
        }

        private void LoseCrumb(double x, double y)
        {
            if (CountHelpers("crumb") < 8) CallHelper("crumb", Geometry.Clamp(x, 12, Arena.Width - 12), Geometry.Clamp(y, BossTop, Arena.Height - 12), true);
        }

        private MoveEnd ShakeCrumbs(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            if (!move.Begun)
            {
                move.Begun = true;
                for (var i = 0; i < 3 + boss.Phase; i++)
                {
                    var (x, y) = NearHero(170);
                    move.Marks.Add((x, y, 0));
                    Threaten(x, y, 27, .95, 24, FallKind.Foot);
                }
            }
            if (!move.Repeated && move.Time > .95)
            {
                move.Repeated = true;
                foreach (var (x, y, _) in move.Marks) LoseCrumb(x, y);
            }
            return move.Time > 1.4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Clap(FoeBody boss, BossMove move, double dt)
        {
            const int pieces = 18;
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 100, 1, 38, FallKind.Foot);
            }
            boss.Pose = move.Time < 1 ? BossPose.Warn : BossPose.Strike;
            if (!move.Repeated && move.Time > 1)
            {
                move.Repeated = true;
                for (var ring = 0; ring < (boss.Phase > 0 ? 2 : 1); ring++) ThrowCircle(ShotLook.Grit, boss.X, boss.Y, pieces, ring * .5 * 2 * Math.PI / pieces, 88 - 26 * ring, 6, 17, 50);
            }
            return move.Time > 1.6 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd TossCrumbs(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .75 < .45 ? BossPose.Warn : BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .75))
            {
                var (x, y) = AheadOfHero(38, 30);
                move.Marks.Add((x, y, move.Time + .85));
                Threaten(x, y, 46, .85, 31, FallKind.Foot);
            }
            while (move.Marks.Count > 0 && move.Time >= move.Marks[0].At)
            {
                LoseCrumb(move.Marks[0].X, move.Marks[0].Y);
                move.Marks.RemoveAt(0);
            }
            return move.Time > count * .75 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ReachForHim(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % 1 < .85 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, 1))
                foreach (var turn in move.Count % 2 != 0 ? new[] { -.5, .5 } : new[] { 0, 1.1, -1.1 }) Point("flesh", boss.X, boss.Y, AngleToHero(boss) + turn, 230, 44, .88, 30);
            return move.Time > count + .3 ? MoveEnd.Open : MoveEnd.NotYet;
        }
    }
}
