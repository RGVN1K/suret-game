using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>The samurai's keepers: one with more swords than he has, one that knows every move by heart, and one that folds.</summary>
    public sealed partial class Fight
    {
        // ---- Thousand Arms. As many swords as arms. Every arm you take makes the next blow thinner.

        private const int AllArms = 8;

        private double StrikeArms(FoeBody boss, double damage, bool struck, ref bool held)
        {
            damage *= 1 - .055 * boss.Arms;
            held = boss.Arms > 3;
            boss.Hewn += damage / (boss.MaxHp * .0125);
            if (struck && Time - Hero.DrawnAt < .4 && boss.CutAt != Hero.DrawnAt)
            {
                boss.CutAt = Hero.DrawnAt;
                CutArms(boss, 1 + (int)Math.Floor(Hero.Drawn * 3 + .5));
            }
            else if (boss.Hewn >= 1)
            {
                boss.Hewn = 0;
                CutArms(boss, 1);
            }
            return damage;
        }

        private void CutArms(FoeBody boss, int count)
        {
            boss.Arms = Math.Max(0, boss.Arms - count);
            Say(HappeningKind.PartLost, boss.X, boss.Y - 26, count, 0, boss.Kind);
            if (boss.Arms == 0) Beat(boss, 3.6);
        }

        private void GrowArms(FoeBody boss)
        {
            if (boss.OpenFor > 0 || boss.Arms > 0) return;
            boss.Arms = AllArms;
            boss.Hewn = 0;
            Say(HappeningKind.Howl, boss.X, boss.Y);
        }

        private MoveEnd FanOfSwords(FoeBody boss, BossMove move, double dt)
        {
            const double apart = 2.3 / AllArms;
            boss.Pose = move.Time % .95 < .8 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .95))
                for (var i = 0; i < boss.Arms; i++)
                    Point("blade", boss.X, boss.Y - 10, AngleToHero(boss) + (i - (boss.Arms - 1) / 2.0) * apart + (move.Count % 2 != 0 ? 0 : apart / 2), 225, 18, .85, 27);
            return move.Time > count * .95 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd PressPalms(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = boss.Arms + 2 * boss.Phase;
            if (Drips(move, dt, .17, count))
            {
                var (x, y) = move.Count % 3 != 0 ? NearHero(150) : AheadOfHero(26, 24);
                Threaten(x, y, 32, .85, 27, FallKind.Palm);
            }
            return move.Time > count * .17 + 1 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd WheelOfSwords(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var blades = Math.Max(2, (int)Math.Ceiling(boss.Arms / 2.0));
            var count = 5 + 2 * boss.Phase;
            if (move.Count == 0) move.Angle = AngleToHero(boss) + .5;
            if (IsDue(move, count, .5, .1))
            {
                for (var i = 0; i < blades; i++) Point("blade", boss.X, boss.Y - 10, move.Angle + i * 2 * Math.PI / blades, 430, 18, .72, 26);
                move.Angle += .24;
            }
            return move.Time > count * .5 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd HurlSwords(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time < .35 ? BossPose.Warn : BossPose.Strike;
            var count = boss.Arms + 3 * boss.Phase;
            if (IsDue(move, count, .2, .35))
            {
                var hand = move.Count - 1;
                var x = boss.X + (hand % 2 != 0 ? 22 : -22);
                Throw(ShotLook.Sword, x, boss.Y - 30, Geometry.Angle(x, boss.Y - 30, Hero.X, Hero.Y) + (hand % 3 - 1) * .14, 165, 4, 20);
            }
            return move.Time > .35 + count * .2 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        // ---- The Master's Puppet. Always the same five, always in the same order. Between two of them the strings hang loose.

        private static double StrikePuppet(FoeBody boss, double damage, ref bool held)
        {
            held = boss.Move != null;
            return damage * (held ? .5 : 1.45);
        }

        private MoveEnd PuppetCut(FoeBody boss, BossMove move, double dt)
        {
            var lasts = .8 - .1 * boss.Phase;
            if (!move.Begun)
            {
                move.Begun = true;
                for (var i = 0; i < (boss.Phase > 1 ? 2 : 1); i++) Point("wood", boss.X, boss.Y, AngleToHero(boss), 235, 50, lasts + i * .5, 32);
            }
            boss.Pose = move.Time < lasts ? BossPose.Warn : BossPose.Strike;
            return move.Time > lasts + (boss.Phase > 1 ? .7 : .25) ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd PuppetSweep(FoeBody boss, BossMove move, double dt)
        {
            var lasts = .65 - .06 * boss.Phase;
            if (!move.Begun)
            {
                move.Begun = true;
                var angle = AngleToHero(boss);
                for (var row = 0; row < (boss.Phase > 0 ? 2 : 1); row++)
                    for (var i = -4; i < 5; i++)
                    {
                        var at = angle + (row > 0 ? -i : i) * .36;
                        Threaten(boss.X + Math.Cos(at) * (62 + row * 56), boss.Y + Math.Sin(at) * (62 + row * 56), 28, lasts + (i + 4) * .06 + row * .35, 28, FallKind.Foot);
                    }
            }
            boss.Pose = move.Time < lasts ? BossPose.Warn : BossPose.Strike;
            return move.Time > lasts + .55 + (boss.Phase > 0 ? .35 : 0) ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd PuppetThrust(FoeBody boss, BossMove move, double dt)
        {
            var plan = new RushPlan { IsWholeMove = true, Warns = .62 - .05 * boss.Phase, Beyond = 90, Speed = 620, TakesAtMost = .8, ArrivesWithin = 12, What = "wood", LineBeyond = 20, Width = 28, Damage = 31 };
            return RushAlong(boss, move, plan) == RushState.Arrives ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd PuppetSpin(FoeBody boss, BossMove move, double dt)
        {
            var lasts = .95 - .08 * boss.Phase;
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 98, lasts, 34, FallKind.Foot);
            }
            if (!move.Repeated && move.Time > lasts)
            {
                move.Repeated = true;
                ThrowCircle(ShotLook.Grit, boss.X, boss.Y, 16 + 4 * boss.Phase, 0, 84, 5, 17, 70);
            }
            boss.Pose = move.Time < lasts ? BossPose.Warn : BossPose.Strike;
            return move.Time > lasts + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd PuppetBow(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Open;
            return move.Time > .5 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Paper Dragon. Three shapes, three folds. The red line shows where the page will give.

        private static readonly double[] Folds = { 0, Math.PI / 2, Math.PI / 4 };

        /// <summary>The way of the fold, in radians. A blow along it counts.</summary>
        public static double FoldOf(FoeBody dragon) => Folds[dragon.Shape];

        private double StrikePaper(FoeBody boss, double damage, bool struck, double angle, ref bool held)
        {
            if (struck && Math.Abs(Math.Cos(angle - FoldOf(boss))) > .8)
            {
                damage *= 1.2;
                boss.Crease += damage / (boss.MaxHp * .055) + (Time - Hero.DrawnAt < .4 ? .12 : 0);
                return damage;
            }
            held = true;
            return damage * .55;
        }

        private void UnfoldPaper(FoeBody boss)
        {
            if (boss.Crease < 1 || boss.OpenFor > 0) return;
            boss.Crease = 0;
            Beat(boss, 3.4, .7);
        }

        private MoveEnd ShredPaper(FoeBody boss, BossMove move, double dt)
        {
            boss.Shape = 0;
            var count = 4 + boss.Phase;
            if (IsDue(move, count, .6, .35))
            {
                var angle = AngleToHero(boss) + (move.Count % 2 != 0 ? 0 : .1);
                for (var i = -3; i < 4; i++) Throw(ShotLook.Scrap, boss.X + Math.Cos(angle) * 26, boss.Y - 16, angle + i * .2, 96 + 7 * Math.Abs(i), 5, 17);
            }
            return move.Time > .35 + count * .6 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd DivePaper(FoeBody boss, BossMove move, double dt)
        {
            boss.Shape = 1;
            var plan = new RushPlan { Count = 2 + boss.Phase, Warns = .62, Beyond = 120, Margin = 24, Speed = 640, TakesAtMost = .8, What = "page", LineBeyond = 16, Width = 40, Damage = 28 };
            return RushAlong(boss, move, plan) == RushState.Over ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd SpinPaper(FoeBody boss, BossMove move, double dt)
        {
            boss.Shape = 2;
            boss.Stride = 1.1;
            var lasts = 2.6 + .4 * boss.Phase;
            if ((move.NextIn -= dt) <= 0 && move.Time > .3 && move.Time < lasts)
            {
                move.NextIn = .11;
                move.Angle += .27;
                ThrowCircle(ShotLook.Scrap, boss.X, boss.Y - 14, boss.Phase > 1 ? 3 : 2, move.Angle, 92, 5, 16, 30);
            }
            return move.Time > lasts + .3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>Half of the arena folds over.</summary>
        private MoveEnd TurnPage(FoeBody boss, BossMove move, double dt)
        {
            const double w = Arena.Width, h = Arena.Height;
            boss.Shape = 0;
            var count = boss.Phase > 0 ? 3 : 2;
            if (IsDue(move, count, 1.45))
            {
                if (move.Count % 2 != 0) Point("page", 0, Hero.Y < h / 2 ? h / 4 : h * .75, 0, w, h / 2, 1.25, 33);
                else Point("page", Hero.X < w / 2 ? w / 4 : w * .75, 0, Math.PI / 2, h, w / 2, 1.25, 33);
            }
            return move.Time > count * 1.45 + .2 ? MoveEnd.Open : MoveEnd.NotYet;
        }
    }
}
