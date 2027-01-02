using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>One of the barbarian's own people, frozen where he stood. His rage warms them.</summary>
    public sealed class Kin
    {
        public double X, Y;
        /// <summary>0 to 1, then the ice breaks.</summary>
        public double Warm;
        /// <summary>How much longer he fights at the hero's side.</summary>
        public double FreeFor;
        public double SwingsFor;
        /// <summary>Where in its sway the drawing begins.</summary>
        public double Sway;
        internal double ThrowsIn;
        internal bool Gone;
    }

    /// <summary>The barbarian's keepers: his village, the winter that took it, and what he became.</summary>
    public sealed partial class Fight
    {
        private readonly List<Kin> _kin = new List<Kin>();

        public IReadOnlyList<Kin> Kins => _kin;

        // ---- The Frozen Tribe. Warm them, and they remember whose side they were on.

        private double StrikeChief(double damage, ref bool held)
        {
            var free = _kin.FindAll(kin => kin.FreeFor > 0).Count;
            held = free < 2;
            return damage * Math.Min(1, .58 + .16 * free);
        }

        private void WarmTheKin(FoeBody boss, double dt)
        {
            foreach (var kin in _kin)
            {
                if (kin.FreeFor > 0)
                {
                    kin.FreeFor -= dt;
                    if ((kin.ThrowsIn -= dt) <= 0)
                    {
                        kin.ThrowsIn = 1.25;
                        kin.SwingsFor = .3;
                        _happenings.Add(new Happening { Kind = HappeningKind.Tossed, X = kin.X, Y = kin.Y - 22, ToX = boss.X, ToY = boss.Y - 18, Blow = "axe" });
                        HitFoe(boss, boss.MaxHp * .0021, blow: "cut");
                    }
                    kin.SwingsFor -= dt;
                    kin.Gone = kin.FreeFor <= 0;
                    continue;
                }
                var away = AwayFromHero(kin.X, kin.Y);
                kin.Warm = Geometry.Clamp(kin.Warm + (Hero.WildFor > 0 && away < 84 ? dt / .3 : away < 44 ? dt / 1.5 : -dt * .25), 0, 1);
                if (kin.Warm < 1) continue;
                kin.FreeFor = 14;
                kin.ThrowsIn = .4;
                boss.Woken++;
                Say(HappeningKind.KinThawed, kin.X, kin.Y);
                if (boss.Woken < 3 || boss.OpenFor > 0) continue;
                boss.Woken = 0;
                Beat(boss, 3.6);
            }
            _kin.RemoveAll(kin => kin.Gone);
        }

        private MoveEnd CallTheVillage(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var wanted = boss.Phase > 0 ? 4 : 3;
            if (_kin.Count >= wanted) return MoveEnd.Done;
            if (!move.Begun)
            {
                move.Begun = true;
                for (var i = 0; i < 90 && move.Marks.Count + _kin.Count < wanted; i++)
                {
                    var x = 44 + _rng.Next() * (Arena.Width - 88);
                    var y = BossTop + 10 + _rng.Next() * (Arena.Height - BossTop - 44);
                    if (AwayFromHero(x, y) <= 64 || Geometry.Distance(x, y, boss.X, boss.Y) <= 60 || !AwayFromStones(x, y, 22)) continue;
                    if (move.Marks.Exists(mark => Geometry.Distance(mark.X, mark.Y, x, y) <= 96) || _kin.Exists(kin => Geometry.Distance(kin.X, kin.Y, x, y) <= 96)) continue;
                    move.Marks.Add((x, y, 0));
                    Threaten(x, y, 26, .9, 20, FallKind.FootOfIce);
                }
            }
            if (!move.Repeated && move.Time > .9)
            {
                move.Repeated = true;
                foreach (var (x, y, _) in move.Marks) _kin.Add(new Kin { X = x, Y = y, Sway = _rng.Next() * 3 });
            }
            return move.Time > 1.3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ChiefsAxe(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .8;
            boss.Pose = move.Time % 1 < warns ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, 1))
            {
                SweepGround(boss, move.Count % 2 != 0 ? 1 : -1, 4, .3, 76, 29, warns, .04, 29, FallKind.FootOfIce);
                if (boss.Phase > 0) Point("breath", boss.X, boss.Y, AngleToHero(boss), 330, 24, warns + .4, 26);
            }
            return move.Time > count + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ChiefsHail(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 10 + 4 * boss.Phase;
            if (Drips(move, dt, .17, count))
            {
                var (x, y) = NearHero(move.Count % 3 != 0 ? 230 : 26);
                Threaten(x, y, 27, .85, 25, FallKind.IceShard);
            }
            return move.Time > count * .17 + .9 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        private MoveEnd ChiefsBreath(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .6, .35))
                for (var i = -4; i < 5; i++) Throw(ShotLook.Cold, boss.X, boss.Y - 22, AngleToHero(boss) + (move.Count % 2 != 0 ? 0 : .09) + i * .17, 96, 5, 17);
            return move.Time > .35 + count * .6 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        // ---- The Last Winter. It does not hate anyone. It only comes back every year.

        /// <summary>Every blow rubs some of the cold off the hero.</summary>
        private void RubTheColdOff()
        {
            if (Hero.RubsAgainAt > Time) return;
            Hero.RubsAgainAt = Time + .2;
            Hero.Chill = Math.Max(0, Hero.Chill - .04);
        }

        private void FreezeTheHero(FoeBody boss, double dt)
        {
            var wild = Hero.WildFor > 0;
            Hero.Chill = Geometry.Clamp(Hero.Chill + (boss.OpenFor > 0 ? -.25 : wild ? -.7 : .062 + .014 * boss.Phase) * dt, 0, 1);
            if (Who == "barbarian" && !wild) Hero.Fury = Math.Max(0, Hero.Fury - 3 * dt);
            if (Hero.Chill >= 1)
            {
                Hero.Chill = .35;
                Hero.AwedFor = .85;
                HurtHero(20, null);
                Say(HappeningKind.Frozen, Hero.X, Hero.Y);
            }
            if (boss.OpenFor > 0) return;
            var away = AwayFromHero(boss.X, boss.Y);
            boss.Melted = Geometry.Clamp(boss.Melted + (wild && away < 120 ? dt / 1.5 : away < 62 ? dt / 11 : -dt * .03), 0, 1);
            if (boss.Melted < 1) return;
            boss.Melted = 0;
            Beat(boss, 3.4);
        }

        private MoveEnd Gusts(FoeBody boss, BossMove move, double dt)
        {
            const double apart = 84;
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .9))
            {
                var flat = move.Count % 2 != 0;
                for (var at = (flat ? Hero.Y : Hero.X) % apart - apart; at < (flat ? Arena.Height : Arena.Width) + apart / 2; at += apart)
                    Point("gale", flat ? 0 : at, flat ? at : 0, flat ? 0 : Math.PI / 2, flat ? Arena.Width : Arena.Height, 42, .95, 25);
            }
            return move.Time > count * .9 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd WinterIcicles(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 9 + 4 * boss.Phase;
            if (Drips(move, dt, .2, count))
            {
                var (x, y) = AheadOfHero((move.Count - 1) % 3 * 20, 22);
                Threaten(x, y, 28, .8, 25, FallKind.IceShard);
            }
            return move.Time > count * .2 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Whiteout(FoeBody boss, BossMove move, double dt)
        {
            var lasts = 2.8 + .4 * boss.Phase;
            boss.Pose = BossPose.Strike;
            if ((move.NextIn -= dt) <= 0 && move.Time > .2 && move.Time < lasts)
            {
                move.NextIn = .14;
                move.Angle += .24;
                for (var i = 0; i < 3; i++)
                {
                    var angle = move.Angle + i * 2.094;
                    Throw(ShotLook.Cold, boss.X + Math.Cos(angle) * 24, boss.Y - 14 + Math.Sin(angle) * 24, angle, 80, 7, 16);
                }
            }
            return move.Time > lasts + .3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Avalanche(FoeBody boss, BossMove move, double dt)
        {
            const double warns = 1.3, w = Arena.Width;
            boss.Pose = move.Time % 1.45 < warns ? BossPose.Warn : BossPose.Strike;
            var count = boss.Phase > 1 ? 3 : 2;
            if (IsDue(move, count, 1.45)) Point("snow", Hero.X < w / 2 ? w / 4 : w * .75, 0, Math.PI / 2, Arena.Height, w / 2, warns, 32);
            return move.Time > count * 1.45 + .2 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Red Self. Your rage feeds him. Let him burn it, then take him while he pants.

        private void FeedTheRedSelf(FoeBody boss, double dt)
        {
            var wild = Hero.WildFor > 0;
            if (boss.SawRage && !wild) boss.Wrath = Math.Min(1, boss.Wrath + .4);
            boss.SawRage = wild;
            if (boss.RagesFor > 0)
            {
                boss.RagesFor -= dt;
                if (boss.Move != null) boss.Move.Time += dt * .32;
                if (boss.RagesFor <= 0) Beat(boss, 3.6);
            }
            else if (boss.OpenFor <= 0)
            {
                boss.Wrath += .042 * dt;
                if (boss.Wrath < 1) return;
                boss.Wrath = 0;
                boss.RagesFor = 5;
                Say(HappeningKind.Enraged, boss.X, boss.Y);
            }
        }

        private MoveEnd Chop(FoeBody boss, BossMove move, double dt)
        {
            var plan = new RushPlan { Count = 3 + boss.Phase, Warns = .52, Beyond = 44, AtMost = 150, Share = .7, Speed = 460, TakesAtMost = .35, ArrivesWithin = 12, What = "rage", LineBeyond = 34, Width = 42, Damage = 29 };
            return RushAlong(boss, move, plan) == RushState.Over ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd RedLeap(FoeBody boss, BossMove move, double dt)
        {
            const double lands = .85;
            if (!move.Begun)
            {
                move.Begun = true;
                move.X = Geometry.Clamp(Hero.X, 34, Arena.Width - 34);
                move.Y = Geometry.Clamp(Hero.Y, BossTop, Arena.Height - 32);
                Threaten(move.X, move.Y, 62, lands, 36, FallKind.FootOfFire);
            }
            if (LeapsStill(boss, move, lands)) return MoveEnd.NotYet;
            boss.Pose = BossPose.Strike;
            if (!move.Repeated)
            {
                move.Repeated = true;
                ThrowCircle(ShotLook.Ember, boss.X, boss.Y, 10 + 2 * boss.Phase, 0, 90, 5, 17, 20);
            }
            return move.Time > lands + .35 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ThrowHatchets(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .55 < .3 ? BossPose.Warn : BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .55, .3))
                foreach (var turn in move.Count % 2 != 0 ? new[] { -.22, .22 } : new[] { -.4, 0, .4 }) Throw(ShotLook.Hatchet, boss.X, boss.Y - 20, AngleToHero(boss) + turn, 150, 4, 20);
            return move.Time > .3 + count * .55 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd RedWhirl(FoeBody boss, BossMove move, double dt)
        {
            const double reach = 56;
            boss.Pose = move.Time < .5 ? BossPose.Warn : BossPose.Strike;
            if (move.Time < .5) return MoveEnd.NotYet;
            boss.Flies = false;
            if (move.Time >= 2.2 + .3 * boss.Phase + .5) return MoveEnd.Done;
            var speed = boss.RagesFor > 0 ? 128 : 98;
            boss.Fly(Math.Cos(boss.ToHero) * speed, Math.Sin(boss.ToHero) * speed);
            if ((move.NextIn -= dt) > 0) return MoveEnd.NotYet;
            move.NextIn = .2;
            _happenings.Add(new Happening { Kind = HappeningKind.Swing, X = boss.X, Y = boss.Y, Angle = move.Time * 11, HalfArc = 2.4, Value = reach, Blow = "reap", Foe = boss });
            if (_bossAway < reach && Hero.Dash == null) HurtHero(22, null);
            return MoveEnd.NotYet;
        }

        private MoveEnd RedRoar(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 108, 1, 34, FallKind.FootOfFire);
            }
            if (!move.Repeated && move.Time > 1)
            {
                move.Repeated = true;
                for (var i = 0; i < 5 + boss.Phase; i++) Point("rage", boss.X, boss.Y, AngleToHero(boss) + (i - (4 + boss.Phase) / 2.0) * .42, 420, 26, .62, 26);
            }
            return move.Time > 1.9 ? MoveEnd.Open : MoveEnd.NotYet;
        }
    }
}
