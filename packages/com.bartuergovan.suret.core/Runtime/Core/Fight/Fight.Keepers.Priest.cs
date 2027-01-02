using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>A light that means to fall on somebody. Whoever stands in it long enough is the one.</summary>
    public sealed class FallingLight
    {
        public double X, Y, TimeLeft, Lasts;
        /// <summary>How long the hero stood in it, of <see cref="Needs"/>.</summary>
        public double Had;
        public const double Needs = .8, Radius = 27;
    }

    /// <summary>Somebody in the water. He follows the hero to the boat.</summary>
    public sealed class LostSoul
    {
        public double X, Y, TimeLeft = 15, Sway;
        public bool Follows;
        internal bool Gone;
    }

    /// <summary>A lamp the hero can light by standing next to it.</summary>
    public sealed class WickLamp
    {
        public double X, Y;
        public bool IsLit;
        /// <summary>0 to 1: how far the flame has come.</summary>
        public double Flame;
    }

    /// <summary>The priest's keepers: one who waits to be looked after, one who counts the drowned, and a lamp that gave up.</summary>
    public sealed partial class Fight
    {
        private readonly List<LostSoul> _lost = new List<LostSoul>();
        private readonly List<WickLamp> _lamps = new List<WickLamp>();
        private double _boatWay = 1;

        /// <summary>Where the light will fall next. Null: nowhere yet.</summary>
        public FallingLight? Grace { get; private set; }
        public (double X, double Y)? Boat { get; private set; }
        public IReadOnlyList<LostSoul> LostSouls => _lost;
        public IReadOnlyList<WickLamp> Lamps => _lamps;

        // ---- The Waiter. He sits and is looked after. Stand where the light means to fall.

        private static double StrikeWaiter(FoeBody boss, double damage, ref bool held)
        {
            if (!boss.IsWarded) return damage;
            held = true;
            return damage * .42;
        }

        private void LetLightFall(FoeBody boss, double dt)
        {
            KeepSeat(boss, Arena.Width / 2, BossTop + 46, dt);
            if (boss.OpenFor > 0)
            {
                Grace = null;
                boss.LightIn = 2.5;
                return;
            }
            if (Grace == null)
            {
                if ((boss.LightIn -= dt) > 0) return;
                var place = (X: Arena.Width / 2, Y: Arena.Height - 60);
                var best = double.MaxValue;
                foreach (var (x, y) in FindPlaces(12, 30, (boss.X, boss.Y)))
                {
                    var far = Math.Abs(AwayFromHero(x, y) - 120);
                    if (Geometry.Distance(x, y, boss.X, boss.Y) <= 70 || far >= best) continue;
                    best = far;
                    place = (x, y);
                }
                var lasts = 5 - .4 * boss.Phase;
                Grace = new FallingLight { X = place.X, Y = place.Y, TimeLeft = lasts, Lasts = lasts };
                return;
            }
            Grace.TimeLeft -= dt;
            if (AwayFromHero(Grace.X, Grace.Y) < FallingLight.Radius) Grace.Had += dt;
            if (Grace.Had >= FallingLight.Needs)
            {
                Grace = null;
                boss.LightIn = 3.2;
                boss.IsWarded = false;
                var whole = Stats.MaxHpOf(_loadout);
                Hero.Shell = Math.Min(whole * .35, Hero.Shell + whole * .1);
                Heal(whole * .03);
                Say(HappeningKind.LightTaken, Hero.X, Hero.Y, ++boss.Taken);
                if (boss.Taken < 3) return;
                boss.Taken = 0;
                Beat(boss, 3.8);
            }
            else if (Grace.TimeLeft <= 0)
            {
                Grace = null;
                boss.LightIn = 3.2;
                boss.IsWarded = true;
                boss.Taken = 0;
                Mend(boss, .015);
                Say(HappeningKind.HealedFoes, boss.X, boss.Y, 50);
            }
        }

        private MoveEnd SkyFalls(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 9 + 4 * boss.Phase;
            if (Drips(move, dt, .2, count))
            {
                var (x, y) = move.Count % 4 != 0 ? AheadOfHero((move.Count - 1) % 3 * 20, 24) : NearHero(220);
                Threaten(x, y, 30, .82, 26, FallKind.Sky);
            }
            return move.Time > count * .2 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Halo(FoeBody boss, BossMove move, double dt)
        {
            const int pieces = 24;
            boss.Pose = BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .8, .3))
            {
                var gap = _rng.Below(pieces);
                for (var i = 0; i < pieces; i++)
                {
                    if ((i - gap + pieces) % pieces <= 3) continue;
                    var angle = i * 2 * Math.PI / pieces;
                    Throw(ShotLook.Sound, boss.X + Math.Cos(angle) * 26, boss.Y - 16 + Math.Sin(angle) * 26, angle, 88, 7, 17);
                }
            }
            return move.Time > .3 + count * .8 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Suns(FoeBody boss, BossMove move, double dt)
        {
            const double apart = 74;
            boss.Pose = BossPose.Warn;
            var count = boss.Phase > 0 ? 3 : 2;
            if (IsDue(move, count, 1))
                for (var x = (Hero.X + (move.Count % 2 == 0 ? 0 : 37)) % apart - apart; x < Arena.Width + 37; x += apart) Point("gaze", x, 0, Math.PI / 2, Arena.Height, 36, 1, 26);
            return move.Time > count + .7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Doze(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Open;
            return move.Time > .9 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Keeper of the Flood. The boats keep passing. Somebody has to carry the others to them.

        private void LetWaterRise(FoeBody boss, double dt)
        {
            KeepSeat(boss, Arena.Width / 2, BossTop + 36, dt);
            var boat = Boat ?? (80, Arena.Height - 62);
            boat.X += _boatWay * (34 + 5 * boss.Phase) * dt;
            if (boat.X > Arena.Width - 60) _boatWay = -1;
            if (boat.X < 60) _boatWay = 1;
            Boat = boat;
            boss.Water = Geometry.Clamp(boss.Water + (boss.OpenFor > 0 ? -.16 : .02 + .006 * boss.Phase) * dt, 0, 1);
            Hero.Wading = boss.OpenFor > 0 ? 0 : boss.Water;
            if (boss.Water >= 1)
            {
                boss.Water = .55;
                Say(HappeningKind.Flooded, Hero.X, Hero.Y);
                HurtHero(34, null);
            }
            foreach (var soul in _lost) CarryTheLost(boss, soul, boat, dt);
            _lost.RemoveAll(soul => soul.Gone);
            if (boss.OpenFor > 0 || (boss.CriesIn -= dt) > 0) return;
            boss.CriesIn = 5.5;
            if (_lost.Count >= 3) return;
            var known = new List<(double X, double Y)> { (Hero.X, Hero.Y), (boss.X, boss.Y), boat };
            foreach (var soul in _lost) known.Add((soul.X, soul.Y));
            foreach (var (x, y) in FindPlaces(1, 70, known.ToArray())) _lost.Add(new LostSoul { X = x, Y = y, Sway = _rng.Next() * 6 });
        }

        private void CarryTheLost(FoeBody boss, LostSoul soul, (double X, double Y) boat, double dt)
        {
            var away = AwayFromHero(soul.X, soul.Y);
            if (!soul.Follows)
            {
                if (away < 22) soul.Follows = true;
                else if ((soul.TimeLeft -= dt) <= 0)
                {
                    soul.Gone = true;
                    boss.Water = Math.Min(1, boss.Water + .16);
                    Say(HappeningKind.PleaLost, soul.X, soul.Y);
                }
                return;
            }
            if (away > 18)
            {
                var step = Math.Min(away - 18, 140 * dt);
                (soul.X, soul.Y) = (soul.X + (Hero.X - soul.X) / away * step, soul.Y + (Hero.Y - soul.Y) / away * step);
            }
            if (Geometry.Distance(soul.X, soul.Y, boat.X, boat.Y) >= 36) return;
            soul.Gone = true;
            boss.Water = Math.Max(0, boss.Water - .24);
            Heal(Stats.MaxHpOf(_loadout) * .03);
            if (Who == "priest") Hero.Faith = Math.Min(MostFaith, Hero.Faith + 1);
            Say(HappeningKind.SoulSaved, boat.X, boat.Y, ++boss.Saved);
            if (boss.Saved < 3) return;
            boss.Saved = 0;
            Beat(boss, 3.8);
        }

        private MoveEnd Waves(FoeBody boss, BossMove move, double dt)
        {
            const int wide = 52, rows = 6;
            boss.Pose = BossPose.Strike;
            var count = 2 + boss.Phase;
            if (IsDue(move, count, 1.1))
            {
                var mine = Geometry.Clamp(Math.Truncate(Hero.Y / wide), 0, rows);
                var gap = (int)Geometry.Clamp(mine + _rng.Below(3) - 1, 0, rows);
                var fromLeft = move.Count % 2 != 0;
                for (var i = 0; i <= rows; i++)
                    if (i != gap) Point("tide", fromLeft ? 0 : Arena.Width, i * wide + wide / 2, fromLeft ? 0 : Math.PI, Arena.Width, wide - 6, 1.05, 26);
            }
            return move.Time > count * 1.1 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Swirls(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var count = 5 + 2 * boss.Phase;
            if (Drips(move, dt, .36, count))
            {
                var (x, y) = AheadOfHero(30, 30);
                Threaten(x, y, 44, .95, 28, FallKind.Swirl);
            }
            return move.Time > count * .36 + .9 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd HeavyRain(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            var lasts = 2.4 + .4 * boss.Phase;
            if ((move.NextIn -= dt) <= 0 && move.Time < lasts)
            {
                move.NextIn = .13 - .02 * boss.Phase;
                var x = _rng.Next() * (Arena.Width + 120) - 20;
                _foeShots.Add(new Shot { Look = ShotLook.Cold, X = Geometry.Clamp(x, 2, Arena.Width - 2), Y = 4, SpeedX = -34, SpeedY = 128, TimeLeft = 5, Damage = 16 });
            }
            return move.Time > lasts + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Tide(FoeBody boss, BossMove move, double dt)
        {
            const double warns = 1.3, h = Arena.Height;
            boss.Pose = move.Time % 1.45 < warns ? BossPose.Warn : BossPose.Strike;
            var count = boss.Phase > 1 ? 3 : 2;
            if (IsDue(move, count, 1.45)) Point("tide", 0, Hero.Y < h / 2 ? h / 4 : h * .75, 0, Arena.Width, h / 2, warns, 32);
            return move.Time > count * 1.45 + .2 ? MoveEnd.Open : MoveEnd.NotYet;
        }

        // ---- The Dead Lamp. Light the others, one by one, before it sighs.

        private double StrikeLamp(double damage, ref bool held)
        {
            var lit = _lamps.FindAll(lamp => lamp.IsLit).Count;
            held = lit < 2;
            return damage * (.42 + .145 * lit);
        }

        private void LightTheLamps(FoeBody boss, double dt)
        {
            if (!boss.HasDug)
            {
                boss.HasDug = true;
                foreach (var (x, y) in FindPlaces(4, 130, (Arena.Width / 2, BossTop + 30))) _lamps.Add(new WickLamp { X = x, Y = y });
            }
            foreach (var lamp in _lamps)
            {
                if (lamp.IsLit || boss.OpenFor > 0) continue;
                lamp.Flame = Geometry.Clamp(lamp.Flame + (AwayFromHero(lamp.X, lamp.Y) < 27 ? dt / .7 : -dt * .5), 0, 1);
                if (lamp.Flame < 1) continue;
                lamp.IsLit = true;
                lamp.Flame = 0;
                Say(HappeningKind.LampLit, lamp.X, lamp.Y, 60);
                if (!_lamps.TrueForAll(other => other.IsLit)) continue;
                Beat(boss, 4);
                boss.LampsGoOut = true;
            }
            if (!boss.LampsGoOut || boss.OpenFor > 0) return;
            boss.LampsGoOut = false;
            foreach (var lamp in _lamps) lamp.IsLit = false;
        }

        /// <summary>Whoever walks through the light of a lamp is slower for a moment.</summary>
        private void ShineOnFoes()
        {
            foreach (var lamp in _lamps)
                if (lamp.IsLit)
                    foreach (var foe in FoesNear(lamp.X, lamp.Y, 86))
                        if (!foe.IsBoss) foe.LampFor = .12;
        }

        private MoveEnd LampSmoke(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Strike;
            var count = 8 + 3 * boss.Phase;
            if (Drips(move, dt, .24, count))
            {
                var (x, y) = AheadOfHero((move.Count - 1) % 3 * 22, 22);
                Threaten(x, y, 31, .85, 26, FallKind.Smoke);
            }
            return move.Time > count * .24 + .8 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Sigh(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            if (!move.Begun)
            {
                move.Begun = true;
                var lit = _lamps.FindAll(lamp => lamp.IsLit);
                Shuffle(lit);
                var most = boss.Phase > 1 ? 2 : 1;
                if (lit.Count > most) lit.RemoveRange(most, lit.Count - most);
                move.Lamps = lit;
                foreach (var lamp in lit) Point("gale", boss.X, boss.Y - 20, Geometry.Angle(boss.X, boss.Y - 20, lamp.X, lamp.Y), Geometry.Distance(boss.X, boss.Y, lamp.X, lamp.Y) + 30, 34, 1.2, 24);
                if (lit.Count == 0)
                    foreach (var turn in new[] { -.3, 0, .3 }) Point("gale", boss.X, boss.Y - 20, AngleToHero(boss) + turn, 360, 30, .95, 25);
            }
            if (!move.Repeated && move.Time > 1.2)
            {
                move.Repeated = true;
                foreach (var lamp in move.Lamps!)
                {
                    lamp.IsLit = false;
                    lamp.Flame = 0;
                    Say(HappeningKind.LampOut, lamp.X, lamp.Y - 16);
                }
            }
            return move.Time > 1.7 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>
        /// Sorts by throwing a coin at every comparison, the way a browser sorts a short list: the order at the start is kept or turned around,
        /// then each one that is left looks for its place by halves. Any shuffle would do for the game; this one draws the same coins as the web.
        /// </summary>
        private void Shuffle<T>(List<T> list)
        {
            double Compare() => _rng.Next() - .5;
            if (list.Count < 2) return;
            var sorted = 2;
            var falls = Compare() < 0;
            while (sorted < list.Count && Compare() < 0 == falls) sorted++;
            if (falls) list.Reverse(0, sorted);
            for (; sorted < list.Count; sorted++)
            {
                var next = list[sorted];
                var (left, right) = (0, sorted);
                while (left < right)
                {
                    var middle = left + (right - left) / 2;
                    if (Compare() < 0) right = middle;
                    else left = middle + 1;
                }
                list.RemoveAt(sorted);
                list.Insert(left, next);
            }
        }

        private MoveEnd Sparks(FoeBody boss, BossMove move, double dt)
        {
            const int pieces = 18;
            boss.Pose = BossPose.Strike;
            var count = 3 + boss.Phase;
            if (IsDue(move, count, .7, .3))
                for (var i = 0; i < pieces; i++)
                {
                    var angle = (i + move.Count * .5) * 2 * Math.PI / pieces;
                    Throw(ShotLook.Night, boss.X + Math.Cos(angle) * 18, boss.Y - 10 + Math.Sin(angle) * 18, angle, i % 2 != 0 ? 78 : 98, 6, 17);
                }
            return move.Time > .3 + count * .7 + .5 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd Soot(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = move.Time % 1 < .85 ? BossPose.Warn : BossPose.Strike;
            var count = boss.Phase > 0 ? 3 : 2;
            if (IsDue(move, count, 1))
                for (var i = 0; i < 5; i++) Point("shade", boss.X, boss.Y - 10, AngleToHero(boss) + (move.Count % 2 != 0 ? 0 : .4) + i * 1.2566, 420, 28, .9, 27);
            return move.Time > count + .5 ? MoveEnd.Open : MoveEnd.NotYet;
        }
    }
}
