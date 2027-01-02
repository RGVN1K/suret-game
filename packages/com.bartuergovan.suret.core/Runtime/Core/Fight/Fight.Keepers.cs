using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>
    /// What the keepers of the summit have in common. Each hero has three of his own, and every one of them asks something about his sin.
    /// Their moves are in the files next to this one, three keepers in each. All numbers were copied from the web game, and the tests play against them.
    /// </summary>
    public sealed partial class Fight
    {
        /// <summary>Some keepers ask whether the hero strikes from near or from far. This is where near ends.</summary>
        private const double NearEnds = 82;

        private void Throw(ShotLook look, double x, double y, double angle, double speed, double lasts, double damage, double curve = 0) =>
            _foeShots.Add(new Shot { Look = look, X = x, Y = y, SpeedX = Math.Cos(angle) * speed, SpeedY = Math.Sin(angle) * speed, TimeLeft = lasts, Damage = damage, Curve = curve });

        /// <summary>A full circle of shots that leave from a little way out.</summary>
        private void ThrowCircle(ShotLook look, double x, double y, int pieces, double turn, double speed, double lasts, double damage, double from = 0)
        {
            for (var i = 0; i < pieces; i++)
            {
                var angle = turn + i * 2 * Math.PI / pieces;
                Throw(look, x + Math.Cos(angle) * from, y + Math.Sin(angle) * from, angle, speed, lasts, damage);
            }
        }

        /// <summary>True when the next of a quick row may fall: one every few hundredths of a second, until there were enough.</summary>
        private static bool Drips(BossMove move, double dt, double every, int count = int.MaxValue)
        {
            if ((move.NextIn -= dt) > 0 || move.Count >= count) return false;
            move.NextIn = every;
            move.Count++;
            return true;
        }

        /// <summary>A little ahead of a hero who walks, right under one who stands.</summary>
        private (double X, double Y) AheadOfHero(double lead, double margin)
        {
            if (!Hero.Walking) lead = 0;
            return (Geometry.Clamp(Hero.X + Hero.LastX * lead, margin, Arena.Width - margin), Geometry.Clamp(Hero.Y + Hero.LastY * lead, margin, Arena.Height - margin));
        }

        private static bool IsInside(double x, double y, double margin) => x > margin && x < Arena.Width - margin && y > margin && y < Arena.Height - margin;

        /// <summary>Pulls the hero towards the boss. A dash tears him loose.</summary>
        private void DragHero(FoeBody boss, double way)
        {
            if (Hero.Dash != null || _bossAway < boss.Radius + 10) return;
            var angle = Geometry.Angle(Hero.X, Hero.Y, boss.X, boss.Y);
            Hero.X = Geometry.Clamp(Hero.X + Math.Cos(angle) * way, 10, Arena.Width - 10);
            Hero.Y = Geometry.Clamp(Hero.Y + Math.Sin(angle) * way, 12, Arena.Height - 10);
        }

        private void Pull(FoeBody boss, double way)
        {
            boss.IsPulling = true;
            DragHero(boss, way);
        }

        /// <summary>The hero did what this keeper cannot bear, and it stands open for longer than usual.</summary>
        private void Beat(FoeBody boss, double seconds, double rests = .8)
        {
            Say(HappeningKind.KeeperBeaten, boss.X, boss.Y, 0, 0, boss.Kind);
            Expose(boss, seconds);
            boss.NextMoveIn = rests;
        }

        private static void Mend(FoeBody boss, double share) => boss.Hp = Math.Min(boss.MaxHp, boss.Hp + boss.MaxHp * share);

        // ---- rushing along a line

        /// <summary>One rush after the other, each along a line that was shown before.</summary>
        private sealed class RushPlan
        {
            public int Count = 1;
            /// <summary>How long the line is seen before the rush.</summary>
            public double Warns;
            /// <summary>The whole move is this one rush, so its clock began a step earlier.</summary>
            public bool IsWholeMove;
            /// <summary>How far past the hero it goes, and how long the way may be at most.</summary>
            public double Beyond, AtMost = double.MaxValue;
            /// <summary>It keeps this far from the wall.</summary>
            public double Margin = 20;
            /// <summary>The share of the way it really goes. The blow reaches further than its feet.</summary>
            public double Share = 1;
            public double Speed;
            /// <summary>A rush that takes longer than this is over.</summary>
            public double TakesAtMost = .7;
            public double ArrivesWithin = 14;
            public string What = "blade";
            public double LineBeyond = 14, Width, Damage;
        }

        private enum RushState { Warns, Rushes, Arrives, Over }

        private RushState RushAlong(FoeBody boss, BossMove move, RushPlan plan)
        {
            if (!move.Begun)
            {
                if (move.Count >= plan.Count) return RushState.Over;
                move.Count++;
                move.Begun = true;
                move.Hit = false;
                move.LastAt = plan.IsWholeMove ? 0 : move.Time;
                move.Angle = AngleToHero(boss);
                var way = Math.Min(Math.Min(AwayFromHero(boss.X, boss.Y) + plan.Beyond, plan.AtMost), ToWall(boss, move.Angle, plan.Margin));
                move.X = boss.X + Math.Cos(move.Angle) * way * plan.Share;
                move.Y = boss.Y + Math.Sin(move.Angle) * way * plan.Share;
                Point(plan.What, boss.X, boss.Y, move.Angle, way + plan.LineBeyond, plan.Width, plan.Warns, plan.Damage);
            }
            if (move.Time - move.LastAt < plan.Warns)
            {
                boss.Pose = BossPose.Warn;
                return RushState.Warns;
            }
            boss.Pose = BossPose.Strike;
            if (Geometry.Distance(boss.X, boss.Y, move.X, move.Y) > plan.ArrivesWithin && move.Time - move.LastAt < plan.Warns + plan.TakesAtMost)
            {
                boss.Fly(Math.Cos(move.Angle) * plan.Speed, Math.Sin(move.Angle) * plan.Speed);
                return RushState.Rushes;
            }
            boss.Flies = false;
            move.Begun = false;
            return RushState.Arrives;
        }

        /// <summary>It hangs in the air for a moment and comes down where the hero stood. True while it is still on its way.</summary>
        private bool LeapsStill(FoeBody boss, BossMove move, double lands, double least = .04)
        {
            if (move.Time < lands - .3)
            {
                boss.Pose = BossPose.Warn;
                return true;
            }
            boss.Flies = false;
            if (move.Time >= lands) return false;
            var angle = Geometry.Angle(boss.X, boss.Y, move.X, move.Y);
            var way = Geometry.Distance(boss.X, boss.Y, move.X, move.Y);
            var speed = way / Math.Max(least, lands - move.Time);
            if (way > 8) boss.Fly(Math.Cos(angle) * speed, Math.Sin(angle) * speed);
            return true;
        }

        // ---- helpers of a keeper, and places it needs

        /// <summary>Somebody who belongs to a keeper: no armor of chance, no champion, no trick.</summary>
        private FoeBody CallHelper(string kind, double x, double y, bool mayBeArmored = false, bool isStone = false)
        {
            Spawn(new Arrival { Kind = kind, X = x, Y = y, Rank = 0 });
            var helper = _foes[_foes.Count - 1];
            helper.Champion = false;
            helper.IsStone = isStone;
            if (!mayBeArmored) helper.Steel = helper.Seal = 0;
            return helper;
        }

        private int CountHelpers(string kind)
        {
            var count = 0;
            foreach (var foe in _foes)
                if (foe.Kind == kind && foe.Alive) count++;
            return count;
        }

        private List<FoeBody> HelpersOf(string kind) => _foes.FindAll(foe => foe.Kind == kind && foe.Alive);

        /// <summary>A helper that was away for too long walks back into its keeper. True when it got there.</summary>
        private static bool WalksHome(FoeBody helper, FoeBody boss, double speed, double within)
        {
            var angle = Geometry.Angle(helper.X, helper.Y, boss.X, boss.Y);
            helper.Fly(Math.Cos(angle) * speed, Math.Sin(angle) * speed);
            if (Geometry.Distance(helper.X, helper.Y, boss.X, boss.Y) >= boss.Radius + within) return false;
            helper.Hp = 0;
            return true;
        }

        /// <summary>Free places far enough from each other and from everything in <paramref name="avoid"/>.</summary>
        private List<(double X, double Y)> FindPlaces(int count, double apart, params (double X, double Y)[] avoid)
        {
            var places = new List<(double X, double Y)>();
            for (var i = 0; i < 120 && places.Count < count; i++)
            {
                var x = 46 + _rng.Next() * (Arena.Width - 92);
                var y = BossTop + 12 + _rng.Next() * (Arena.Height - BossTop - 50);
                bool FarFrom((double X, double Y) other) => Geometry.Distance(other.X, other.Y, x, y) > apart;
                if (places.TrueForAll(FarFrom) && Array.TrueForAll(avoid, FarFrom) && AwayFromStones(x, y, 26) && !Arena.IsLava(x, y)) places.Add((x, y));
            }
            return places;
        }

        private bool AwayFromStones(double x, double y, double room) =>
            Arena.Solids.TrueForAll(solid => Geometry.Distance(solid.X, solid.Y, x, y) > solid.Radius + room);

        /// <summary>One who sits. Pushed away, it goes back to its seat.</summary>
        private static void KeepSeat(FoeBody boss, double x, double y, double dt)
        {
            var away = Geometry.Distance(boss.X, boss.Y, x, y);
            boss.Flies = false;
            if (away <= 3) return;
            var speed = Math.Min(away / dt, 120);
            boss.Fly((x - boss.X) / away * speed, (y - boss.Y) / away * speed);
        }

        private void Vanish(FoeBody boss, double x, double y)
        {
            Say(HappeningKind.Vanishes, boss.X, boss.Y);
            boss.X = x;
            boss.Y = y;
            Say(HappeningKind.Vanishes, x, y);
        }

        /// <summary>A helper of a keeper was killed. Some keepers feel it.</summary>
        private void MissTheHelper(FoeBody helper)
        {
            var boss = Boss != null && Boss.Alive && Boss.OpenFor <= 0 ? Boss : null;
            switch (helper.Kind)
            {
                case "jar": OpenJar(helper); break;
                case "teddy":
                    if (boss?.Kind == "daughter" && CountHelpers("teddy") == 0) Beat(boss, 3.2);
                    break;
                case "crumb":
                    if (boss?.Kind != "lone" || ++boss.Lost < 6) break;
                    boss.Lost = 0;
                    Beat(boss, 3.6);
                    break;
                case "guest":
                    for (var i = 0; i < 5; i++) Throw(ShotLook.Knife, helper.X, helper.Y - 14, Geometry.Angle(helper.X, helper.Y, Hero.X, Hero.Y) + (i - 2) * .5, 78, 4, 13);
                    break;
            }
        }
    }
}
