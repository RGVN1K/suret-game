using System;

namespace Suret.Core
{
    /// <summary>The battlemage's keepers: the two who taught him, a pair of hands that wants his, and one who fights exactly like he does.</summary>
    public sealed partial class Fight
    {
        // ---- The Two Masters. One at a time, then side by side. The sword guards against swords, the book against spells.

        private double StrikeMaster(FoeBody boss, double damage, ref bool held)
        {
            var near = AwayFromHero(boss.X, boss.Y) < NearEnds;
            if (near == boss.IsSage) return damage * 1.35;
            held = true;
            return damage * .4;
        }

        /// <summary>The second master has no life of his own: what he takes, both take.</summary>
        private void StrikeElder(FoeBody elder, double damage, double push, double angle, string? blow)
        {
            if (Boss == null || !Boss.Alive) return;
            var near = AwayFromHero(elder.X, elder.Y) < NearEnds;
            _throughElder = elder;
            HitFoe(Boss, damage * (Boss.OpenFor > 0 ? 1 : near ? 1.35 : .4), push, angle, blow);
            _throughElder = null;
        }

        private FoeBody? _throughElder;

        private void ChangeMasters(FoeBody boss)
        {
            boss.Move = null;
            boss.Flies = false;
            boss.OpenFor = 0;
            boss.StandsWithOther = boss.Phase > 1;
            boss.IsSage = boss.Phase <= 1;
            Vanish(boss, Geometry.Clamp(Arena.Width - Hero.X, 60, Arena.Width - 60), Geometry.Clamp(Arena.Height - Hero.Y, BossTop, Arena.Height - 40));
        }

        private void CallTheOther(FoeBody boss)
        {
            if (boss.OpenFor > 0 || !boss.StandsWithOther || boss.CalledOther) return;
            boss.CalledOther = true;
            var elder = CallHelper("elder", Geometry.Clamp(Arena.Width - boss.X, 60, Arena.Width - 60), Geometry.Clamp(Arena.Height - boss.Y + 20, BossTop, Arena.Height - 40));
            elder.Phase = boss.Phase;
            elder.IsSage = true;
            Say(HappeningKind.Vanishes, elder.X, elder.Y);
        }

        private MoveEnd FirstLesson(FoeBody boss, BossMove move, double dt) => Teach(boss, move, dt, 0);
        private MoveEnd SecondLesson(FoeBody boss, BossMove move, double dt) => Teach(boss, move, dt, 1);
        private MoveEnd ThirdLesson(FoeBody boss, BossMove move, double dt) => Teach(boss, move, dt, 2);
        private MoveEnd LastLesson(FoeBody boss, BossMove move, double dt) => Teach(boss, move, dt, 3);

        /// <summary>When both stand there, each gives a lesson of his own, and the next begins when both are done.</summary>
        private MoveEnd Teach(FoeBody boss, BossMove move, double dt, int lesson)
        {
            var other = boss.StandsWithOther ? _foes.Find(foe => foe.Kind == "elder" && foe.Alive) : null;
            var done = Give(boss.IsSage, boss, move, dt, lesson);
            if (other != null)
            {
                var his = move.Beside ??= new BossMove(move.Do) { Time = -.35 };
                his.Time += dt;
                other.StandsWithOther = true;
                if (his.Time > 0) done = Give(true, other, his, dt, (lesson + 2) % 4) && done;
                else done = false;
                if (his.IsOver) other.Pose = BossPose.Walk;
            }
            return !done ? MoveEnd.NotYet : lesson == 3 ? MoveEnd.Open : MoveEnd.Done;
        }

        private bool Give(bool sage, FoeBody master, BossMove move, double dt, int lesson)
        {
            if (move.IsOver) return true;
            master.Pose = BossPose.Walk;
            move.IsOver = sage ? GiveSpell(master, move, lesson) : GiveSword(master, move, lesson);
            return move.IsOver;
        }

        private bool GiveSword(FoeBody master, BossMove move, int lesson)
        {
            var two = master.StandsWithOther;
            switch (lesson)
            {
                case 0:
                    return RushAlong(master, move, new RushPlan { Count = two ? 2 : 3, Warns = .62, Beyond = 95, Speed = 640, LineBeyond = 16, Width = 32, Damage = 28 }) == RushState.Over;
                case 1:
                    if (!move.Begun)
                    {
                        move.Begun = true;
                        Threaten(master.X, master.Y, 94, .95, 34, FallKind.Foot);
                    }
                    master.Pose = move.Time < .95 ? BossPose.Warn : BossPose.Strike;
                    if (!move.Repeated && move.Time > .95)
                    {
                        move.Repeated = true;
                        var blades = two ? 5 : 8;
                        for (var i = 0; i < blades; i++) Point("blade", master.X, master.Y, AngleToHero(master) + (i + .5) * 2 * Math.PI / blades, 300, 20, .7, 25);
                    }
                    return move.Time > 1.8;
                case 2:
                    var rows = two ? 1 : 2;
                    master.Pose = BossPose.Strike;
                    if (move.Count == 0) move.Angle = AngleToHero(master);
                    if (IsDue(move, rows, .95))
                    {
                        var cos = Math.Cos(move.Angle);
                        var sin = Math.Sin(move.Angle);
                        for (var i = -6; i < 7; i++)
                        {
                            var aside = i * 64 + (move.Count - 1) * 32;
                            Point("blade", Arena.Width / 2 - sin * aside - cos * 420, Arena.Height / 2 + cos * aside - sin * 420, move.Angle, 840, 30, .95, 27);
                        }
                    }
                    return move.Time > rows * .95 + .4;
                default:
                    var count = two ? 4 : 6;
                    master.Pose = move.Time % .36 < .2 ? BossPose.Warn : BossPose.Strike;
                    if (IsDue(move, count, .36)) Point("blade", master.X, master.Y, AngleToHero(master) + (move.Count % 3 - 1) * .16, 215, 24, .6, 25);
                    return move.Time > count * .36 + .7;
            }
        }

        private bool GiveSpell(FoeBody master, BossMove move, int lesson)
        {
            var two = master.StandsWithOther;
            switch (lesson)
            {
                case 0:
                    var fans = two ? 2 : 4;
                    master.Pose = BossPose.Strike;
                    if (IsDue(move, fans, .62, .3))
                    {
                        var ice = move.Count % 2 != 0;
                        for (var i = -3; i < 4; i++) Throw(ice ? ShotLook.Cold : ShotLook.Ember, master.X, master.Y - 26, AngleToHero(master) + (ice ? 0 : .1) + i * .21, ice ? 84 : 112, 5, 17);
                    }
                    return move.Time > .3 + fans * .62 + .5;
                case 1:
                    var runes = two ? 6 : 10;
                    master.Pose = BossPose.Warn;
                    if (IsDue(move, runes, .19))
                    {
                        var (x, y) = move.Count % 3 != 0 ? NearHero(170) : AheadOfHero(26, 24);
                        Threaten(x, y, 31, .85, 26, move.Count % 2 != 0 ? FallKind.RuneOfFire : FallKind.RuneOfIce);
                    }
                    return move.Time > runes * .19 + .9;
                case 2:
                    var turns = two ? 4 : 7;
                    master.Pose = BossPose.Strike;
                    if (move.Side == 0)
                    {
                        move.Angle = AngleToHero(master) + .7;
                        move.Side = _rng.Next() < .5 ? -1 : 1;
                    }
                    if (IsDue(move, turns, .5))
                    {
                        for (var i = 0; i < (two ? 2 : 4); i++) Point("prism", master.X, master.Y - 20, move.Angle + i * Math.PI / (two ? 1 : 2), 430, 22, .72, 25);
                        move.Angle += .26 * move.Side;
                    }
                    return move.Time > turns * .5 + .8;
                default:
                    master.Pose = move.Time < 1.1 ? BossPose.Warn : BossPose.Strike;
                    if (!move.Begun)
                    {
                        move.Begun = true;
                        move.X = Geometry.Clamp(Hero.X, 70, Arena.Width - 70);
                        move.Y = Geometry.Clamp(Hero.Y, 70, Arena.Height - 60);
                        Threaten(move.X, move.Y, 86, 1.15, 38, FallKind.FootOfFire, rock => rock.Burns = true);
                    }
                    if (!move.Repeated && move.Time > 1.15)
                    {
                        move.Repeated = true;
                        ThrowCircle(ShotLook.Cold, move.X, move.Y, two ? 12 : 18, 0, 80, 5, 17, 40);
                    }
                    return move.Time > 1.8;
            }
        }

        // ---- The Empty Hands. Neither the sword nor the spell: only hands, and they want yours.

        /// <summary>One hand is raised against blows from near, the other against blows from far. Whoever changes his way meets the wrong one.</summary>
        private double StrikePalms(FoeBody boss, double damage, bool struck, ref bool held)
        {
            var near = AwayFromHero(boss.X, boss.Y) < NearEnds;
            var raised = near ? boss.PalmNear : boss.PalmFar;
            var other = near ? boss.PalmFar : boss.PalmNear;
            if (struck && other >= .85)
            {
                boss.PalmNear = boss.PalmFar = 0;
                Beat(boss, 2.6, .7);
                boss.LearnsAgainAt = Time + 4;
                return damage;
            }
            held = raised > .4;
            if (struck && boss.PaidAgainAt <= Time && boss.LearnsAgainAt <= Time)
            {
                boss.PaidAgainAt = Time + .22;
                var (up, down) = (Math.Min(1, raised + .13), Math.Max(0, other - .05));
                (boss.PalmNear, boss.PalmFar) = near ? (up, down) : (down, up);
            }
            return damage * (1 - .65 * raised);
        }

        private MoveEnd Jab(FoeBody boss, BossMove move, double dt)
        {
            var count = 5 + 2 * boss.Phase;
            boss.Pose = move.Time % .34 < .17 ? BossPose.Warn : BossPose.Strike;
            if (move.Time < count * .34) boss.Stride = 1.9;
            if (IsDue(move, count, .34))
            {
                var angle = AngleToHero(boss);
                var side = move.Count % 2 != 0 ? 1 : -1;
                Point("fist", boss.X - Math.Sin(angle) * 13 * side, boss.Y + Math.Cos(angle) * 13 * side, angle, 138, 30, .55, 24);
            }
            return move.Time > count * .34 + .6 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Grab(FoeBody boss, BossMove move, double dt)
        {
            var hit = move.Hit;
            var state = RushAlong(boss, move, new RushPlan { Count = 1 + boss.Phase, Warns = .66, Beyond = 60, Speed = 600, What = "fist", LineBeyond = 12, Width = 34 });
            if (state == RushState.Over) return MoveEnd.Done;
            if (state == RushState.Warns || hit || AwayFromHero(boss.X, boss.Y) >= 30 || Hero.Dash != null || Hero.SafeFor > 0) return MoveEnd.NotYet;
            move.Hit = true;
            HurtHero(24, null);
            Hero.DisarmedFor = 2.2;
            Say(HappeningKind.Disarmed, Hero.X, Hero.Y);
            return MoveEnd.NotYet;
        }

        private MoveEnd SlapTheGround(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .8;
            boss.Pose = move.Time % 1.2 < warns ? BossPose.Warn : BossPose.Strike;
            var count = boss.Phase > 0 ? 2 : 1;
            if (IsDue(move, count, 1.2))
            {
                var turn = _rng.Next() * 6.283;
                var cracks = 7 + boss.Phase;
                Threaten(boss.X, boss.Y, 46, warns, 32, FallKind.Foot);
                for (var crack = 0; crack < cracks; crack++)
                    for (var i = 1; i < 9; i++)
                    {
                        var angle = turn + crack * 2 * Math.PI / cracks;
                        var x = boss.X + Math.Cos(angle) * (34 + i * 30);
                        var y = boss.Y + Math.Sin(angle) * (34 + i * 30);
                        if (IsInside(x, y, 4)) Threaten(x, y, 17, warns + i * .075, 25, FallKind.Foot);
                    }
            }
            return move.Time > count * 1.2 + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ClapHands(FoeBody boss, BossMove move, double dt)
        {
            const int pieces = 22;
            boss.Pose = move.Time % .95 < .6 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .95, .6))
            {
                var angle = AngleToHero(boss);
                var gap = (_rng.Next() * 2 - 1) * .7;
                for (var i = 0; i < pieces; i++)
                {
                    var turn = (i - (pieces - 1) / 2.0) * .14;
                    if (Math.Abs(turn - gap) < .21) continue;
                    Throw(ShotLook.Grit, boss.X + Math.Cos(angle + turn) * 22, boss.Y - 6 + Math.Sin(angle + turn) * 22, angle + turn, 108, 6, 18);
                }
            }
            return move.Time > .6 + count * .95 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ReachForHands(FoeBody boss, BossMove move, double dt)
        {
            const double lasts = 2.3;
            boss.Pose = BossPose.Strike;
            if (move.Time >= lasts) return move.Time > lasts + .15 ? MoveEnd.Open : MoveEnd.NotYet;
            Pull(boss, (34 + 9 * boss.Phase) * dt);
            if (!move.Begun && move.Time > lasts - 1.1)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 90, 1.1, 40, FallKind.Foot);
            }
            return MoveEnd.NotYet;
        }

        // ---- The Old Client. He fights as the hero does: steel fills one side, spells the other, and both together burst.

        private void PayTheClient(FoeBody boss)
        {
            if (boss.PaidAgainAt > Time) return;
            boss.PaidAgainAt = Time + .22;
            if (AwayFromHero(boss.X, boss.Y) < NearEnds) boss.SteelSide = Math.Max(0, boss.SteelSide - .05);
            else boss.RuneSide = Math.Max(0, boss.RuneSide - .05);
        }

        private void JoinHisHands(FoeBody boss)
        {
            if (boss.OpenFor > 0 || boss.SteelSide < .6 || boss.RuneSide < .6 || boss.Move?.Do == (BossAct)Union) return;
            boss.SteelSide = boss.RuneSide = 0;
            boss.Flies = false;
            boss.Move = new BossMove(Union);
            Say(HappeningKind.Howl, boss.X, boss.Y);
        }

        /// <summary>The hero joined his own hands next to him. That throws him off, and most of all while he is joining his.</summary>
        private void BreakHisBalance()
        {
            if (Boss == null || Boss.Kind != "client" || !Boss.Alive || Boss.OpenFor > 0 || AwayFromHero(Boss.X, Boss.Y) >= 190) return;
            var joins = Boss.Move?.Do == (BossAct)Union;
            if (joins) _rocks.RemoveAll(rock => rock.Kind == FallKind.Union);
            Boss.SteelSide = Boss.RuneSide = 0;
            Beat(Boss, joins ? 3.8 : 2);
        }

        private static double Fill(double side, double by) => Math.Min(1, side + by);

        private MoveEnd ClientCuts(FoeBody boss, BossMove move, double dt)
        {
            var before = move.Count;
            var state = RushAlong(boss, move, new RushPlan { Count = 2 + boss.Phase, Warns = .6, Beyond = 90, Speed = 640, Width = 32, Damage = 28 });
            if (move.Count > before) boss.SteelSide = Fill(boss.SteelSide, .24);
            return state == RushState.Over ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ClientOrbs(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .55, .25))
            {
                boss.RuneSide = Fill(boss.RuneSide, .2);
                for (var i = 0; i < 12; i++)
                {
                    var angle = AngleToHero(boss) + move.Count * .17 + i * Math.PI / 6;
                    Throw(i % 2 == 0 ? ShotLook.Ember : ShotLook.Cold, boss.X + Math.Cos(angle) * 16, boss.Y - 16 + Math.Sin(angle) * 16, angle, i % 2 != 0 ? 78 : 108, 5, 17);
                }
            }
            return move.Time > .25 + count * .55 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ClientLeap(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .75;
            if (!move.Begun)
            {
                if (move.Count >= (boss.Phase > 0 ? 2 : 1)) return MoveEnd.Done;
                move.Count++;
                move.Begun = true;
                move.Repeated = false;
                move.LastAt = move.Time;
                boss.SteelSide = Fill(boss.SteelSide, .22);
                move.X = Geometry.Clamp(Hero.X, 30, Arena.Width - 30);
                move.Y = Geometry.Clamp(Hero.Y, BossTop, Arena.Height - 30);
                Point("blade", boss.X, boss.Y, Geometry.Angle(boss.X, boss.Y, move.X, move.Y), Geometry.Distance(boss.X, boss.Y, move.X, move.Y), 26, warns, 26);
                Threaten(move.X, move.Y, 52, warns + .12, 32, FallKind.FootOfFire);
            }
            if (move.Time - move.LastAt < warns)
            {
                boss.Pose = BossPose.Warn;
                return MoveEnd.NotYet;
            }
            if (!move.Repeated)
            {
                move.Repeated = true;
                Vanish(boss, move.X, move.Y);
            }
            boss.Pose = BossPose.Strike;
            if (move.Time - move.LastAt >= warns + .45) move.Begun = false;
            return MoveEnd.NotYet;
        }

        private MoveEnd ClientRain(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 7 + 3 * boss.Phase;
            if (Drips(move, dt, .2, count))
            {
                boss.RuneSide = Fill(boss.RuneSide, .06);
                var (x, y) = NearHero(move.Count % 3 != 0 ? 170 : 20);
                Threaten(x, y, 30, .85, 26, move.Count % 2 != 0 ? FallKind.RuneOfFire : FallKind.RuneOfIce);
            }
            return move.Time > count * .2 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ClientBurst(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time < .9 ? BossPose.Warn : BossPose.Strike;
            if (!move.Begun)
            {
                move.Begun = true;
                boss.SteelSide = Fill(boss.SteelSide, .12);
                boss.RuneSide = Fill(boss.RuneSide, .12);
                Threaten(boss.X, boss.Y, 88, .9, 34, FallKind.FootOfIce);
            }
            if (!move.Repeated && move.Time > .9)
            {
                move.Repeated = true;
                var rays = 6 + boss.Phase;
                for (var i = 0; i < rays; i++) Point("prism", boss.X, boss.Y - 10, AngleToHero(boss) + .5236 + i * 2 * Math.PI / rays, 420, 22, .7, 25);
            }
            return move.Time > 1.8 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        private MoveEnd Union(FoeBody boss, BossMove move, double dt)
        {
            const double warns = 1.55;
            boss.Pose = BossPose.Warn;
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 136 + 8 * boss.Phase, warns, 46, FallKind.Union);
            }
            if (!move.Repeated && move.Time > warns)
            {
                move.Repeated = true;
                Say(HappeningKind.Joined, boss.X, boss.Y);
                for (var i = 0; i < 18; i++)
                {
                    var angle = i * Math.PI / 9;
                    Throw(i % 2 == 0 ? ShotLook.Ember : ShotLook.Cold, boss.X + Math.Cos(angle) * 70, boss.Y + Math.Sin(angle) * 70, angle, 88, 5, 17);
                }
            }
            return move.Time > 2 ? MoveEnd.Done : MoveEnd.NotYet;
        }
    }
}
