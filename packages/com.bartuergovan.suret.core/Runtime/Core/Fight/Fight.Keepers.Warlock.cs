using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>The warlock's keepers: somebody who calls him father, one who keeps his evenings in jars, and what he still owes.</summary>
    public sealed partial class Fight
    {
        // ---- The Ash Girl. A child, then her bear, then what was under both of them.

        private double StrikeDaughter(double damage, ref bool held)
        {
            held = CountHelpers("teddy") > 0;
            return held ? damage * .4 : damage;
        }

        private void ChangeDisguise(FoeBody boss)
        {
            boss.Move = null;
            boss.Flies = false;
            foreach (var teddy in _foes)
                if (teddy.Kind == "teddy") teddy.Hp = 0;
        }

        private MoveEnd Play(FoeBody boss, BossMove move, double dt)
        {
            if (boss.Phase == 0) return PlayWithChalk(boss, move);
            if (boss.Phase == 1)
            {
                boss.Pose = move.Time % .62 < .4 ? BossPose.Warn : BossPose.Strike;
                if (IsDue(move, 4, .62)) SweepGround(boss, move.Count % 2 != 0 ? 1 : -1, 3, .34, 74, 30, .6, .04, 29, FallKind.Foot);
                return move.Time > 4 * .62 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            if (IsDue(move, 3, .75))
                foreach (var turn in move.Count % 2 != 0 ? new[] { -.4, 0, .4 } : new[] { -.2, .2 }) Point("fire", boss.X, boss.Y - 10, AngleToHero(boss) + turn, 430, 26, .75, 27);
            return move.Time > 3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>She draws a hopscotch towards him, and every square burns.</summary>
        private MoveEnd PlayWithChalk(FoeBody boss, BossMove move)
        {
            boss.Pose = BossPose.Strike;
            if (IsDue(move, 2, 1.05))
            {
                var cos = Math.Cos(AngleToHero(boss));
                var sin = Math.Sin(AngleToHero(boss));
                for (var i = 1; i < 10; i++)
                    foreach (var aside in i % 2 != 0 ? new[] { 0 } : new[] { -19, 19 })
                    {
                        var x = boss.X + cos * i * 33 - sin * aside;
                        var y = boss.Y + sin * i * 33 + cos * aside;
                        if (IsInside(x, y, 6)) Threaten(x, y, 20, .5 + i * .09, 23, FallKind.Chalk);
                    }
            }
            return move.Time > 2.7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>A bow of blows in front of the boss, falling one after the other from side to side.</summary>
        private void SweepGround(FoeBody boss, int side, int half, double apart, double away, double radius, double warns, double later, double damage, FallKind kind)
        {
            var angle = AngleToHero(boss);
            for (var i = -half; i <= half; i++)
                Threaten(boss.X + Math.Cos(angle + side * i * apart) * away, boss.Y + Math.Sin(angle + side * i * apart) * away, radius, warns + (i + half) * later, damage, kind);
        }

        /// <summary>"Father." Whoever hears it stands still for a moment. Close to her nothing is heard.</summary>
        private MoveEnd CallFather(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 150 + 14 * boss.Phase, 1.15, 6, FallKind.Call, rock =>
                {
                    rock.Hollow = 56;
                    rock.Awes = true;
                });
            }
            if (!move.Repeated && move.Time > 1.15)
            {
                move.Repeated = true;
                for (var i = 0; i < 2 + boss.Phase; i++)
                {
                    var (x, y) = NearHero(i > 0 ? 120 : 8);
                    Threaten(x, y, 32, 1.75 + i * .12, 27, FallKind.FootOfFire, rock => rock.Burns = boss.Phase > 1);
                }
            }
            return move.Time > 2.1 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd BringTheBear(FoeBody boss, BossMove move, double dt)
        {
            if (boss.Phase == 0)
            {
                if (CountHelpers("teddy") > 0) return MoveEnd.Done;
                boss.Pose = move.Time < .5 ? BossPose.Warn : BossPose.Strike;
                if (!move.Begun)
                {
                    move.Begun = true;
                    (move.X, move.Y) = NearHero(130);
                    Threaten(move.X, move.Y, 28, 1, 22, FallKind.Foot);
                }
                if (!move.Repeated && move.Time > 1)
                {
                    move.Repeated = true;
                    CallHelper("teddy", move.X, move.Y);
                }
                return move.Time > 1.3 ? MoveEnd.Done : MoveEnd.NotYet;
            }
            if (boss.Phase == 1)
            {
                const double lands = .95;
                if (!move.Begun)
                {
                    move.Begun = true;
                    move.X = Geometry.Clamp(Hero.X, 40, Arena.Width - 40);
                    move.Y = Geometry.Clamp(Hero.Y, BossTop, Arena.Height - 36);
                    Threaten(move.X, move.Y, 70, lands, 38, FallKind.Foot);
                }
                if (LeapsStill(boss, move, lands, .03)) return MoveEnd.NotYet;
                boss.Pose = BossPose.Strike;
                if (move.Time < lands + .25) return MoveEnd.NotYet;
                return AwayFromHero(boss.X, boss.Y) > 66 ? MoveEnd.Open : MoveEnd.Done;   // it missed him and sits there
            }
            boss.Pose = BossPose.Warn;
            if (IsDue(move, 8, .26))
            {
                var (x, y) = AheadOfHero(move.Count % 3 * 22, 24);
                Threaten(x, y, 29, .78, 28, FallKind.FootOfFire, rock => rock.Burns = move.Count % 2 == 0);
            }
            return move.Time > 8 * .26 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Tantrum(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            if (boss.Phase < 2)
            {
                var count = 2 + boss.Phase;
                if (IsDue(move, count, .75, .3))
                {
                    var pieces = 14 + 4 * boss.Phase;
                    ThrowCircle(boss.Phase == 0 ? ShotLook.Ember : ShotLook.Cotton, boss.X, boss.Y - 8, pieces, move.Count * .5 * 2 * Math.PI / pieces, 84, 6, 17, 16);
                }
                return move.Time > .3 + count * .75 + .6 ? MoveEnd.Open : MoveEnd.NotYet;
            }
            if ((move.NextIn -= dt) <= 0 && move.Time < 3)
            {
                move.NextIn = .12;
                move.Angle += .31;
                for (var i = 0; i < 3; i++)
                {
                    var angle = move.Angle + i * 2.094;
                    Throw(ShotLook.Ember, boss.X + Math.Cos(angle) * 18, boss.Y - 14 + Math.Sin(angle) * 18, angle, 88, 6, 17);
                }
            }
            return move.Time > 3.3 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Jar Keeper. Shelves of other people's evenings. Break them and they come back, a little angry.

        private double StrikeJarKeeper(double damage, ref bool held)
        {
            var jars = CountHelpers("jar");
            held = jars > 2;
            return damage * (1 - Math.Min(.45, .1 * jars));
        }

        private void OpenJar(FoeBody jar)
        {
            Hero.FlowFor = Math.Max(Hero.FlowFor, 4);
            Repay(Stats.MaxHpOf(_loadout) * .12);
            Say(HappeningKind.Healed, Hero.X, Hero.Y, 30);
            CallHelper("recall", jar.X, jar.Y, true);
            if (Boss != null && Boss.Kind == "jars" && Boss.Alive && Boss.OpenFor <= 0 && CountHelpers("jar") == 0) Beat(Boss, 3.4);
        }

        private MoveEnd FillShelves(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var jars = HelpersOf("jar");
            var wanted = 4 + boss.Phase;
            if (jars.Count >= wanted - 1) return MoveEnd.Done;
            if (!move.Begun)
            {
                move.Begun = true;
                for (var i = 0; i < 90 && move.Marks.Count + jars.Count < wanted; i++)
                {
                    var x = 40 + _rng.Next() * (Arena.Width - 80);
                    var y = BossTop + _rng.Next() * (Arena.Height - BossTop - 30);
                    if (AwayFromHero(x, y) <= 58 || Geometry.Distance(x, y, boss.X, boss.Y) <= 52) continue;
                    if (move.Marks.Exists(mark => Geometry.Distance(mark.X, mark.Y, x, y) <= 84) || jars.Exists(jar => Geometry.Distance(jar.X, jar.Y, x, y) <= 84)) continue;
                    if (!AwayFromStones(x, y, 20) || Arena.IsLava(x, y)) continue;
                    move.Marks.Add((x, y, 0));
                    Threaten(x, y, 20, .8, 16, FallKind.IceShard);
                }
            }
            if (!move.Repeated && move.Time > .8)
            {
                move.Repeated = true;
                foreach (var (x, y, _) in move.Marks) CallHelper("jar", x, y, false, true);
            }
            return move.Time > 1.2 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd TossJars(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .55 < .3 ? BossPose.Warn : BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .55))
            {
                var (x, y) = AheadOfHero(34, 26);
                move.Marks.Add((x, y, move.Time + .85));
                Threaten(x, y, 33, .85, 26, FallKind.Glass);
            }
            while (move.Marks.Count > 0 && move.Time >= move.Marks[0].At)
            {
                var (x, y, _) = move.Marks[0];
                move.Marks.RemoveAt(0);
                var turn = _rng.Next() * 6;
                for (var i = 0; i < 6; i++)
                {
                    var angle = turn + i * 1.047;
                    Throw(ShotLook.Violet, x + Math.Cos(angle) * 12, y + Math.Sin(angle) * 12, angle, 76, 3, 15);
                }
            }
            return move.Time > count * .55 + 1 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>A name comes out of every jar that still stands.</summary>
        private MoveEnd CallNames(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = boss.Phase > 1 ? 3 : 2;
            if (IsDue(move, count, 1.05))
            {
                var jars = HelpersOf("jar");
                foreach (var jar in jars) Point("names", jar.X, jar.Y - 6, Geometry.Angle(jar.X, jar.Y, Hero.X, Hero.Y), AwayFromHero(jar.X, jar.Y) + 110, 20, .95, 23);
                if (jars.Count < 2)
                    foreach (var turn in new[] { -.3, 0, .3 }) Point("names", boss.X, boss.Y - 10, AngleToHero(boss) + turn, 380, 20, .95, 23);
            }
            return move.Time > count * 1.05 + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd RattleJars(FoeBody boss, BossMove move, double dt)
        {
            const int pieces = 20;
            boss.Pose = BossPose.Warn;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .8, .35))
            {
                var turn = _rng.Next() * 6.283;
                for (var i = 3; i < pieces; i++)
                {
                    var angle = turn + i * 2 * Math.PI / pieces;
                    Throw(move.Count % 2 == 0 ? ShotLook.Violet : ShotLook.Cold, boss.X + Math.Cos(angle) * 18, boss.Y - 8 + Math.Sin(angle) * 18, angle, 86, 6, 17);
                }
            }
            return move.Time > .35 + count * .8 + .5 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Unpaid Shade. As tall as what the warlock still owes. For anyone else: as tall as the wounds he gave.

        private double StrikeShade(FoeBody boss, double damage, bool struck, ref bool held)
        {
            held = boss.Fat > .5;
            damage *= 1 - .45 * boss.Fat;
            if (Who == "warlock" || !struck || boss.PaidAgainAt > Time) return damage;
            boss.PaidAgainAt = Time + .22;
            boss.Tab = Math.Max(0, boss.Tab - .022);
            return damage;
        }

        private void GrowWithTheDebt(FoeBody boss, double dt)
        {
            var whole = Stats.MaxHpOf(_loadout);
            var before = boss.SawHealth ?? Hero.Hp;
            if (Hero.Hp < before && Who != "warlock") boss.Tab = Math.Min(1, boss.Tab + (before - Hero.Hp) / whole * 1.3);
            boss.SawHealth = Hero.Hp;
            boss.Tab = Math.Max(0, boss.Tab - .035 * dt);
            var owed = Who == "warlock" ? Math.Min(1, Hero.Debt / whole * 1.7) : boss.Tab;
            boss.Fat += (owed - boss.Fat) * Math.Min(1, dt * 3);
            boss.Radius = 20 + 12 * boss.Fat;
            boss.MostOwed = Math.Max(boss.MostOwed, owed);
            boss.WaitsToShrink -= dt;
            if (owed > .01 || boss.MostOwed <= .2 || boss.OpenFor > 0 || boss.WaitsToShrink > 0) return;
            boss.MostOwed = 0;
            boss.WaitsToShrink = 5;
            Beat(boss, 3);
        }

        private MoveEnd ShadeClaws(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .85 < .65 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .85))
                foreach (var turn in new[] { -.32, 0, .32 }) Point("shade", boss.X, boss.Y, AngleToHero(boss) + turn, 190 + 130 * boss.Fat, 20 + 18 * boss.Fat, .75, 25 + 8 * boss.Fat);
            return move.Time > count * .85 + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ShadePools(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 7 + 3 * boss.Phase;
            if (Drips(move, dt, .24, count))
            {
                var (x, y) = AheadOfHero((move.Count - 1) % 3 * 20, 22);
                Threaten(x, y, 25 + 17 * boss.Fat, .8, 25 + 7 * boss.Fat, FallKind.Smoke);
            }
            return move.Time > count * .24 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ShadeCollects(FoeBody boss, BossMove move, double dt)
        {
            var plan = new RushPlan { Count = boss.Phase > 0 ? 3 : 2, Warns = .72, Beyond = 80, Margin = 24, Speed = 520, TakesAtMost = .8, What = "shade", LineBeyond = 18, Width = 36 + 26 * boss.Fat, Damage = 30 + 8 * boss.Fat };
            return RushAlong(boss, move, plan) == RushState.Over ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ShadeWaves(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            var pieces = 12 + (int)Math.Floor(12 * boss.Fat + .5);
            if (IsDue(move, count, .75, .3)) ThrowCircle(ShotLook.Night, boss.X, boss.Y - 6, pieces, move.Count * .5 * 2 * Math.PI / pieces, 82, 6, 17, 20);
            return move.Time > .3 + count * .75 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ShadeSwallows(FoeBody boss, BossMove move, double dt)
        {
            const double lasts = 2.2;
            boss.Pose = BossPose.Warn;
            if (move.Time >= lasts)
            {
                boss.Pose = BossPose.Strike;
                return move.Time > lasts + .15 ? MoveEnd.Open : MoveEnd.NotYet;
            }
            Pull(boss, (24 + 44 * boss.Fat) * dt);
            if (!move.Begun && move.Time > lasts - 1.15)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 78 + 36 * boss.Fat, 1.15, 38 + 8 * boss.Fat, FallKind.FootOfNight);
            }
            return MoveEnd.NotYet;
        }
    }
}
