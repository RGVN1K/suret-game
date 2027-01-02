using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>A seedling somewhere in the arena that is allowed to rot.</summary>
    public sealed class Rot
    {
        public double X, Y, Age;
        public const double Ripe = 5;
        public bool IsRipe => Age >= Ripe;
        internal bool Gone;
    }

    /// <summary>The druid's keepers: animals that may not stay dead, one who cleans away every rot, and an autumn in chains.</summary>
    public sealed partial class Fight
    {
        private readonly List<Rot> _rots = new List<Rot>();

        public IReadOnlyList<Rot> Rots => _rots;

        // ---- The Sewn Forest. Three animals that were not allowed to stay dead. Strike the part it strikes with.

        private const int Wolf = 1, Bear = 2, Owl = 4, AllParts = 7;

        private double StrikeSewn(FoeBody boss, double damage, bool struck)
        {
            var missing = 0;
            foreach (var one in new[] { Wolf, Bear, Owl })
                if ((boss.Parts & one) == 0) missing++;
            damage *= .8 + .12 * missing;
            var act = boss.Move?.Do;
            var part = act == (BossAct)BiteWithWolf ? Wolf : act == (BossAct)MaulWithBear ? Bear : act == (BossAct)ThrowFeathers ? Owl : 0;
            if ((boss.Parts & part) == 0 || !struck) return damage;
            boss.Torn += damage / (boss.MaxHp * .024);
            if (boss.Torn >= 1) TearOff(boss, part);
            return damage;
        }

        private void TearOff(FoeBody boss, int part)
        {
            boss.Torn = 0;
            boss.Parts &= ~part;
            Say(HappeningKind.PartLost, boss.X, boss.Y - 20, part, 0, boss.Kind);
            CallHelper("scrap", Geometry.Clamp(boss.X + (_rng.Next() - .5) * 90, 16, Arena.Width - 16), Geometry.Clamp(boss.Y + 40, BossTop, Arena.Height - 16)).Part = part;
            if (boss.Parts == 0)
            {
                Beat(boss, 4);
                return;
            }
            boss.Move = null;
            boss.Flies = false;
            boss.NextMoveIn = .9;
        }

        private void SewItBack(FoeBody boss, double dt)
        {
            if (boss.Parts == 0 && boss.OpenFor <= 0)
            {
                boss.Parts = AllParts;
                foreach (var scrap in _foes)
                    if (scrap.Kind == "scrap") scrap.Hp = 0;
                Say(HappeningKind.Howl, boss.X, boss.Y);
            }
            foreach (var scrap in _foes)
                if (scrap.Kind == "scrap" && scrap.Alive && (scrap.Age += dt) > 9 && WalksHome(scrap, boss, 84, 13) && boss.OpenFor <= 0 && boss.Parts != 0) boss.Parts |= scrap.Part;
        }

        private MoveEnd BiteWithWolf(FoeBody boss, BossMove move, double dt)
        {
            if ((boss.Parts & Wolf) == 0) return move.Time > .5 ? MoveEnd.Done : MoveEnd.NotYet;
            var plan = new RushPlan { Count = 3 + boss.Phase, Warns = .55, Beyond = 70, Margin = 24, Speed = 560, What = "claw", Width = 36, Damage = 28 };
            return RushAlong(boss, move, plan) == RushState.Over ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd MaulWithBear(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .85;
            if ((boss.Parts & Bear) == 0) return move.Time > .5 ? MoveEnd.Done : MoveEnd.NotYet;
            boss.Pose = move.Time % 1.05 < warns ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, 1.05))
            {
                var cos = Math.Cos(AngleToHero(boss));
                var sin = Math.Sin(AngleToHero(boss));
                Threaten(boss.X + cos * 62, boss.Y + sin * 62, 64, warns, 34, FallKind.Foot);
                for (var i = 2; i < 8; i++)
                {
                    var x = boss.X + cos * (62 + i * 34);
                    var y = boss.Y + sin * (62 + i * 34);
                    if (IsInside(x, y, 6)) Threaten(x, y, 22, warns + i * .07, 24, FallKind.Foot);
                }
            }
            return move.Time > count * 1.05 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd ThrowFeathers(FoeBody boss, BossMove move, double dt)
        {
            if ((boss.Parts & Owl) == 0) return move.Time > .5 ? MoveEnd.Done : MoveEnd.NotYet;
            boss.Pose = BossPose.Warn;
            var lasts = 2.6 + .4 * boss.Phase;
            if ((move.NextIn -= dt) <= 0 && move.Time > .3 && move.Time < lasts)
            {
                move.NextIn = .34;
                move.Count++;
                for (var i = -3; i < 4; i++) Throw(ShotLook.Quill, boss.X + i * 9, boss.Y - 26, AngleToHero(boss) + (move.Count % 2 != 0 ? .12 : -.12) + i * .19, 108, 5, 17);
            }
            return move.Time > lasts + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Lurch(FoeBody boss, BossMove move, double dt)
        {
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 92, 1, 34, FallKind.Foot);
            }
            boss.Pose = move.Time < 1 ? BossPose.Warn : BossPose.Strike;
            return move.Time > 1.3 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Enemy of Rot. Everything it cut away comes back to it, if somebody carries it there.

        private static double StrikeCleaner(FoeBody boss, double damage, ref bool held)
        {
            held = boss.Taint <= .3;
            return damage * (.72 + .28 * boss.Taint);
        }

        private void LetThingsRot(FoeBody boss, double dt)
        {
            if ((boss.SowsIn -= dt) <= 0)
            {
                boss.SowsIn = 3.4;
                if (_rots.Count < 5)
                {
                    var known = new List<(double X, double Y)> { (Hero.X, Hero.Y) };
                    foreach (var rot in _rots) known.Add((rot.X, rot.Y));
                    foreach (var (x, y) in FindPlaces(1, 60, known.ToArray())) _rots.Add(new Rot { X = x, Y = y });
                }
            }
            foreach (var rot in _rots)
            {
                rot.Age += dt;
                if (!rot.IsRipe || AwayFromHero(rot.X, rot.Y) >= 20 || boss.OpenFor > 0) continue;
                rot.Gone = true;
                TakeDamage(Stats.MaxHpOf(_loadout) * .012);
                Soil(boss, rot.X, rot.Y, .26);
            }
            _rots.RemoveAll(rot => rot.Gone);
        }

        private void Soil(FoeBody boss, double x, double y, double amount)
        {
            _happenings.Add(new Happening { Kind = HappeningKind.Tossed, X = x, Y = y, ToX = boss.X, ToY = boss.Y - 20, Blow = "rot" });
            if (boss.OpenFor > 0) return;
            boss.Taint = Math.Min(1, boss.Taint + amount);
            if (boss.Taint < 1) return;
            boss.Taint = 0;
            Beat(boss, 3.8);
        }

        private MoveEnd TrimTheRot(FoeBody boss, BossMove move, double dt)
        {
            const double warns = 1.05;
            if (move.Rot == null)
            {
                var nearest = double.MaxValue;
                foreach (var rot in _rots)
                {
                    var far = Geometry.Distance(rot.X, rot.Y, boss.X, boss.Y);
                    if (!rot.IsRipe || far >= nearest) continue;
                    nearest = far;
                    move.Rot = rot;
                }
                if (move.Rot == null || move.Count > 1 + boss.Phase)
                {
                    move.Rot = null;
                    return move.Time > .4 ? MoveEnd.Done : MoveEnd.NotYet;
                }
                move.Count++;
                move.Repeated = false;
                move.LastAt = move.Time;
                Threaten(move.Rot.X, move.Rot.Y, 42, warns, 30, FallKind.Shears);
            }
            boss.Flies = false;
            if (move.Time - move.LastAt < warns)
            {
                boss.Pose = BossPose.Warn;
                var angle = Geometry.Angle(boss.X, boss.Y, move.Rot.X, move.Rot.Y);
                var away = Geometry.Distance(boss.X, boss.Y, move.Rot.X, move.Rot.Y);
                var speed = Math.Min(300, away * 4);
                if (away > 30) boss.Fly(Math.Cos(angle) * speed, Math.Sin(angle) * speed);
                return MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            if (!move.Rot.Gone)
            {
                move.Rot.Gone = true;
                _rots.Remove(move.Rot);
                boss.Taint = Math.Max(0, boss.Taint - .1);
            }
            if (move.Time - move.LastAt > 1.3) move.Rot = null;
            return MoveEnd.NotYet;
        }

        private MoveEnd Snip(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .7 < .55 ? BossPose.Warn : BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .7))
            {
                var x = Geometry.Clamp(Hero.X, 20, Arena.Width - 20);
                var y = Geometry.Clamp(Hero.Y, 20, Arena.Height - 20);
                foreach (var turn in new[] { .4, -.4 })
                {
                    var angle = AngleToHero(boss) + turn;
                    Point("blade", x - Math.Cos(angle) * 130, y - Math.Sin(angle) * 130, angle, 260, 24, .7, 27);
                }
            }
            return move.Time > count * .7 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd SprayClean(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var lasts = 2.5 + .4 * boss.Phase;
            if ((move.NextIn -= dt) <= 0 && move.Time < lasts)
            {
                move.NextIn = .1;
                if (move.Count++ == 0) move.Angle = AngleToHero(boss);
                var turn = Math.Sin(move.Count * .42) * .95;
                foreach (var side in boss.Phase > 1 ? new[] { turn, -turn } : new[] { turn }) Throw(ShotLook.Cotton, boss.X, boss.Y - 20, move.Angle + side, 112, 5, 16);
            }
            return move.Time > lasts + .4 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Hedge(FoeBody boss, BossMove move, double dt)
        {
            const int wide = 46;
            boss.Pose = BossPose.Warn;
            var count = boss.Phase > 0 ? 3 : 2;
            if (IsDue(move, count, 1.1))
            {
                var flat = move.Count % 2 == 0;
                var rows = (int)(flat ? Arena.Height : Arena.Width) / wide;
                var mine = Geometry.Clamp(Math.Truncate((flat ? Hero.Y : Hero.X) / wide), 0, rows);
                var gap = (int)Geometry.Clamp(mine + (_rng.Next() < .5 ? -1 : 1), 0, rows);
                for (var i = 0; i <= rows; i++)
                    if (i != gap) Point("hedge", flat ? 0 : i * wide + 23, flat ? i * wide + 23 : 0, flat ? 0 : Math.PI / 2, flat ? Arena.Width : Arena.Height, 40, 1.1, 27);
            }
            return move.Time > count * 1.1 + .5 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Chained Autumn. The pegs hold the chain, the chain holds the year.

        private double StrikeEvergreen(double damage, ref bool held)
        {
            var pegs = CountHelpers("peg");
            held = pegs > 2;
            return damage * (1 - .14 * pegs);
        }

        private void PullTheChains(FoeBody boss, double dt)
        {
            var pegs = HelpersOf("peg");
            if (boss.IsChained && pegs.Count == 0 && boss.OpenFor <= 0)
            {
                boss.IsChained = false;
                LeavesFallFor = 4;
                boss.Hp = Math.Max(1, boss.Hp - boss.MaxHp * .03);
                Beat(boss, 4.2);
            }
            LeavesFallFor -= dt;
            boss.ChainBitesIn -= dt;
            if (boss.OpenFor > 0 || boss.ChainBitesIn > 0 || Hero.Dash != null) return;
            foreach (var peg in pegs)
            {
                var length = Geometry.Distance(peg.X, peg.Y, boss.X, boss.Y);
                if (length == 0) length = 1;
                var along = ((Hero.X - peg.X) * (boss.X - peg.X) + (Hero.Y - peg.Y) * (boss.Y - peg.Y)) / length / length;
                if (along < .1 || along > .86) continue;
                if (Geometry.Length(Hero.X - peg.X - (boss.X - peg.X) * along, Hero.Y - peg.Y - (boss.Y - peg.Y) * along) >= 9) continue;
                boss.ChainBitesIn = .9;
                HurtHero(14, null);
                break;
            }
        }

        /// <summary>Autumn is free for a while, and its leaves come down.</summary>
        public double LeavesFallFor { get; private set; }

        private MoveEnd Shackle(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            if (CountHelpers("peg") > 0) return move.Time > .3 ? MoveEnd.Done : MoveEnd.NotYet;
            if (!move.Begun)
            {
                move.Begun = true;
                foreach (var (x, y) in FindPlaces(4, 130, (Hero.X, Hero.Y), (boss.X, boss.Y)))
                {
                    move.Marks.Add((x, y, 0));
                    Threaten(x, y, 24, .9, 20, FallKind.Foot);
                }
            }
            if (!move.Repeated && move.Time > .9)
            {
                move.Repeated = true;
                foreach (var (x, y, _) in move.Marks) CallHelper("peg", x, y, false, true);
                boss.IsChained = true;
            }
            return move.Time > 1.3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Vines(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .85 < .5 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .85, .2))
                foreach (var turn in move.Count % 2 != 0 ? new[] { -.4, 0, .4 } : new[] { -.2, .2 })
                    for (var i = 1; i < 11; i++)
                    {
                        var angle = AngleToHero(boss) + turn + Math.Sin(i * .9) * .12;
                        var x = boss.X + Math.Cos(angle) * i * 38;
                        var y = boss.Y + Math.Sin(angle) * i * 38;
                        if (IsInside(x, y, 6)) Threaten(x, y, 21, .5 + i * .085, 25, FallKind.Root);
                    }
            return move.Time > .2 + count * .85 + 1 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd PetalStorm(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var lasts = 2.7 + .4 * boss.Phase;
            if ((move.NextIn -= dt) <= 0 && move.Time > .2 && move.Time < lasts)
            {
                move.NextIn = .15;
                move.Angle += .27;
                var arms = boss.Phase > 1 ? 4 : 3;
                for (var i = 0; i < arms; i++)
                {
                    var angle = move.Angle + i * 2 * Math.PI / arms;
                    Throw(ShotLook.Petal, boss.X + Math.Cos(angle) * 24, boss.Y - 12 + Math.Sin(angle) * 24, angle, 82, 7, 16, .4);
                }
            }
            return move.Time > lasts + .3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd LashBranches(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % .95 < .8 ? BossPose.Warn : BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, .95))
                foreach (var turn in move.Count % 2 != 0 ? new[] { -.5, 0, .5 } : new[] { -.25, .25, 1, -1 }) Point("wood", boss.X, boss.Y, AngleToHero(boss) + turn, 300, 32, .85, 28);
            return move.Time > count * .95 + .4 ? MoveEnd.Open : MoveEnd.NotYet;
        }
    }
}
