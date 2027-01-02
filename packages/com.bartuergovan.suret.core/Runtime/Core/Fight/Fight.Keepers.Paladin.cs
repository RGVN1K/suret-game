using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>Ground that was sworn the wrong way. It burns the hero and heals its master until its seal is broken.</summary>
    public sealed class BlackGround
    {
        public double X, Y;
        public const double Radius = 50;
        /// <summary>0 to 1: how far its seal is pressed.</summary>
        public double Pressed;
        /// <summary>0 to 1: it wakes slowly.</summary>
        public double Awake;
        internal double BurnsIn;
        internal bool Gone;
    }

    /// <summary>The paladin's keepers: one who only carries out, one who turned a word of the oath, and one who judges by ear.</summary>
    public sealed partial class Fight
    {
        private readonly List<BlackGround> _blackGrounds = new List<BlackGround>();

        public IReadOnlyList<BlackGround> BlackGrounds => _blackGrounds;

        // ---- The Hangman. He carries out what others decide. Decide faster.

        private MoveEnd Execute(FoeBody boss, BossMove move, double dt)
        {
            var warns = 1.5 - .12 * boss.Phase;
            if (move.Foe == null)
            {
                move.Foe = ChooseTheDoomed(boss);
                if (move.Foe == null)
                {
                    if (!move.Begun)
                    {
                        move.Begun = true;
                        for (var i = 0; i < 3; i++)
                        {
                            var x = Geometry.Clamp(Hero.X + (_rng.Next() - .5) * 180, 16, Arena.Width - 16);
                            _arrivals.Add(new Arrival { Kind = "goblin", TimeLeft = .5, X = x, Y = Geometry.Clamp(Hero.Y + (_rng.Next() - .5) * 140, BossTop, Arena.Height - 16) });
                        }
                    }
                    return move.Time > 1.4 ? MoveEnd.Done : MoveEnd.NotYet;
                }
                move.Foe.Judged = true;
                move.Foe.IsDoomed = true;
                move.Foe.StunFor = Math.Max(move.Foe.StunFor, warns + .2);
                move.LastAt = move.Time;
                move.X = move.Foe.X;
                move.Y = move.Foe.Y;
                Say(HappeningKind.Judged, move.X, move.Y);
                Threaten(move.X, move.Y, 34, warns, 34, FallKind.Sentence);
            }
            boss.Flies = false;
            if (move.Time - move.LastAt < warns)
            {
                boss.Pose = BossPose.Warn;
                var x = move.X + (boss.X < move.X ? -34 : 34);
                var away = Geometry.Distance(boss.X, boss.Y, x, move.Y - 6);
                var angle = Geometry.Angle(boss.X, boss.Y, x, move.Y - 6);
                var speed = Math.Min(260, away * 5);
                if (away > 10) boss.Fly(Math.Cos(angle) * speed, Math.Sin(angle) * speed);
                return MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            if (!move.Repeated)
            {
                move.Repeated = true;
                if (!move.Foe.Alive || !move.Foe.Judged)   // the hero was faster: the axe is stuck in the stone
                {
                    boss.Due = Math.Max(0, boss.Due - .2);
                    Beat(boss, 3.4);
                    return MoveEnd.NotYet;
                }
                move.Foe.Hp = 0;
                boss.Due = Math.Min(1, boss.Due + .2);
                Mend(boss, .018);
                Say(HappeningKind.Executed, boss.X, boss.Y, 46);
            }
            return move.Time - move.LastAt > warns + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>The nearest of those the hero already marked. If there is none, whoever is nearest to the hero.</summary>
        private FoeBody? ChooseTheDoomed(FoeBody boss)
        {
            FoeBody? marked = null, other = null;
            foreach (var foe in _foes)
            {
                if (foe.IsBoss || !foe.Alive || foe.IsUnder || foe.IsTotem) continue;
                if (foe.Judged && (marked == null || Geometry.Distance(foe.X, foe.Y, boss.X, boss.Y) < Geometry.Distance(marked.X, marked.Y, boss.X, boss.Y))) marked = foe;
                if (other == null || AwayFromHero(foe.X, foe.Y) < AwayFromHero(other.X, other.Y)) other = foe;
            }
            return marked ?? other;
        }

        private MoveEnd Cleave(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .75;
            boss.Pose = move.Time % .95 < warns ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .95)) SweepGround(boss, move.Count % 2 != 0 ? 1 : -1, 4, .3, 80, 30, warns, .045, 28 * (1 + .3 * boss.Due), FallKind.Foot);
            return move.Time > count * .95 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd DropBlocks(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 6 + 3 * boss.Phase;
            if (Drips(move, dt, .26, count))
            {
                var (x, y) = AheadOfHero(26, 26);
                Threaten(x, y, 36, .82, 27 * (1 + .3 * boss.Due), FallKind.Stamp);
            }
            return move.Time > count * .26 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd GreatAxe(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .85;
            boss.Pose = move.Time % 1.05 < warns ? BossPose.Warn : BossPose.Strike;
            var count = boss.Phase > 0 ? 3 : 2;
            if (IsDue(move, count, 1.05))
            {
                Point("blade", boss.X, boss.Y, AngleToHero(boss), 460, 46, warns, 34 * (1 + .3 * boss.Due));
                foreach (var turn in new[] { -.7, .7 }) Point("verdict", boss.X, boss.Y, AngleToHero(boss) + turn, 300, 22, warns + .25, 24);
            }
            return move.Time > count * 1.05 + .4 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Broken Oath. The same oath with one word turned.

        private void PressTheSeals(FoeBody boss, double dt)
        {
            var had = _blackGrounds.Count > 0;
            foreach (var ground in _blackGrounds)
            {
                ground.Awake = Math.Min(1, ground.Awake + dt * 2);
                if (ground.Awake < 1) continue;
                var away = AwayFromHero(ground.X, ground.Y);
                if (_zones.Exists(zone => zone.Kind == ZoneKind.Holy && zone.Big && Geometry.Distance(zone.X, zone.Y, ground.X, ground.Y) < zone.Radius + 16)) ground.Pressed = 9;
                else if (away < 17) ground.Pressed += dt / .6;
                else ground.Pressed = Math.Max(0, ground.Pressed - dt);
                if (away < BlackGround.Radius && Hero.Dash == null && (ground.BurnsIn -= dt) <= 0)
                {
                    ground.BurnsIn = .5;
                    TakeDamage(3.4 + boss.Phase * .8);
                    Mend(boss, .0012);
                }
                if (ground.Pressed < 1) continue;
                ground.Gone = true;
                Say(HappeningKind.SealBroken, ground.X, ground.Y);
            }
            _blackGrounds.RemoveAll(ground => ground.Gone);
            if (had && _blackGrounds.Count == 0 && boss.OpenFor <= 0) Beat(boss, 3.4);
        }

        private MoveEnd Profane(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var wanted = 3 + boss.Phase;
            if (_blackGrounds.Count >= wanted - 1) return MoveEnd.Done;
            if (!move.Begun)
            {
                move.Begun = true;
                for (var i = 0; i < 90 && move.Marks.Count + _blackGrounds.Count < wanted; i++)
                {
                    var x = 60 + _rng.Next() * (Arena.Width - 120);
                    var y = BossTop + 14 + _rng.Next() * (Arena.Height - BossTop - 66);
                    if (move.Marks.Exists(mark => Geometry.Distance(mark.X, mark.Y, x, y) <= 100) || _blackGrounds.Exists(ground => Geometry.Distance(ground.X, ground.Y, x, y) <= 100) || AwayFromHero(x, y) <= 30) continue;
                    move.Marks.Add((x, y, 0));
                    Threaten(x, y, BlackGround.Radius, 1, 24, FallKind.Sentence);
                }
            }
            if (!move.Repeated && move.Time > 1)
            {
                move.Repeated = true;
                foreach (var (x, y, _) in move.Marks) _blackGrounds.Add(new BlackGround { X = x, Y = y });
            }
            return move.Time > 1.4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd MarchOfSentences(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .8 < .5 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .8, .3))
            {
                var angle = AngleToHero(boss);
                foreach (var turn in move.Count % 2 != 0 ? new[] { 0.0 } : new[] { -.3, .3 })
                    for (var i = 1; i < 11; i++)
                    {
                        var x = boss.X + Math.Cos(angle + turn) * i * 38;
                        var y = boss.Y + Math.Sin(angle + turn) * i * 38;
                        if (IsInside(x, y, 6)) Threaten(x, y, 25, .5 + i * .08, 27, FallKind.Sentence);
                    }
            }
            return move.Time > .3 + count * .8 + .9 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd BlackHammer(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .7;
            boss.Pose = move.Time % .85 < warns ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .85))
            {
                Point("verdict", boss.X, boss.Y - 10, AngleToHero(boss), 360, 32, warns, 29);
                var (x, y) = AheadOfHero(30, 30);
                Threaten(x, y, 44, warns + .35, 29, FallKind.Foot);
            }
            return move.Time > count * .85 + .6 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd BlackCharge(FoeBody boss, BossMove move, double dt)
        {
            var plan = new RushPlan { IsWholeMove = true, Warns = .7, Beyond = 110, Margin = 22, Speed = 500, TakesAtMost = .9, What = "shield", LineBeyond = 16, Width = 46, Damage = 32 };
            return RushAlong(boss, move, plan) == RushState.Arrives ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd RingOfTheOath(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .75, .35)) ThrowCircle(ShotLook.Sound, boss.X, boss.Y - 6, 20, move.Count * .5 * 2 * Math.PI / 20, 84, 6, 17, 20);
            return move.Time > .35 + count * .75 + .5 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- Blind Justice. She hears steps and weighs silence.

        private void Listen(FoeBody boss, double dt)
        {
            if (boss.StrikesIn is double strikesIn)
            {
                strikesIn -= dt;
                boss.StrikesIn = strikesIn;
                if (Hero.HurtFor > 0 && strikesIn < .05) boss.StruckTrue = true;
                if (strikesIn <= -.12)
                {
                    boss.StrikesIn = null;
                    if (!boss.StruckTrue && boss.OpenFor <= 0 && boss.MissesAgainAt <= Time)
                    {
                        boss.MissesAgainAt = Time + 8;
                        Beat(boss, 2.5, .7);
                    }
                }
            }
            if (boss.OpenFor > 0)
            {
                boss.Ear = boss.Scale = 0;
                return;
            }
            var keen = 1 + .14 * boss.Phase;
            var moves = Hero.Walking || Hero.Dash != null;
            boss.Ear = Geometry.Clamp(boss.Ear + (Hero.Dash != null ? .9 : Hero.Walking ? .27 * keen : -.55) * dt, 0, 1);
            boss.Scale = Geometry.Clamp(boss.Scale + (moves ? -.4 : .3 * keen) * dt, 0, 1);
            if (boss.Heard == null || moves) boss.Heard = (Hero.X, Hero.Y);
            if (boss.Ear >= 1 && boss.StrikesIn == null)
            {
                boss.Ear = .1;
                boss.StrikesIn = .66;
                boss.StruckTrue = false;
                Point("verdict", boss.X, boss.Y - 20, Geometry.Angle(boss.X, boss.Y - 20, Hero.X, Hero.Y), AwayFromHero(boss.X, boss.Y) + 30, 26, .66, 29);
                Threaten(Hero.X, Hero.Y, 36, .66, 29, FallKind.GoldFist);
            }
            if (boss.Scale < 1) return;
            boss.Scale = 0;
            Say(HappeningKind.ScalesTipped, boss.X, boss.Y);
            Threaten(Hero.X, Hero.Y, 84, 1, 38, FallKind.GoldFist);
        }

        private MoveEnd TapWithTheSword(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .75 < .6 ? BossPose.Warn : BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .75))
            {
                var (x, y) = boss.Heard ?? (Hero.X, Hero.Y);
                var wide = (1 - boss.Ear) * 90;   // the less she hears, the further she misses
                x += (_rng.Next() - .5) * wide;
                y += (_rng.Next() - .5) * wide;
                foreach (var turn in boss.Phase > 1 ? new[] { -.26, .26, 0 } : new[] { -.26, .26 }) Point("blade", boss.X, boss.Y - 10, Geometry.Angle(boss.X, boss.Y, x, y) + turn, 330, 22, .68, 25);
            }
            return move.Time > count * .75 + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd DropWeights(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 8 + 3 * boss.Phase;
            if (Drips(move, dt, .22, count))
            {
                var (x, y) = boss.Heard ?? (Hero.X, Hero.Y);
                (x, y) = Near(x, y, move.Count % 2 != 0 ? 210 : 60);
                Threaten(x, y, 31, .85, 26, FallKind.Gold);
            }
            return move.Time > count * .22 + .9 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Gavel(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % 1 < .8 ? BossPose.Warn : BossPose.Strike;
            var count = boss.Phase > 0 ? 3 : 2;
            if (IsDue(move, count, 1))
            {
                var pieces = 16 + 2 * boss.Phase;
                var turn = _rng.Next() * 6;
                Threaten(boss.X, boss.Y, 60, .8, 30, FallKind.GoldFist);
                for (var i = 0; i < pieces; i++)
                {
                    if (i % 8 <= 1) continue;
                    var angle = turn + i * 2 * Math.PI / pieces;
                    Throw(ShotLook.Coin, boss.X + Math.Cos(angle) * 20, boss.Y - 10 + Math.Sin(angle) * 20, angle, 80, 6, 17);
                }
            }
            return move.Time > count + .6 ? MoveEnd.Open : MoveEnd.NotYet;
        }
    }
}
