using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>What flies, falls or lies on the ground.</summary>
    public sealed partial class Fight
    {
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<Shot> _foeShots = new List<Shot>();
        private readonly List<WarningLine> _lines = new List<WarningLine>();
        private readonly List<FallingRock> _rocks = new List<FallingRock>();
        private readonly List<Mud> _mud = new List<Mud>();
        private readonly List<Patch> _patches = new List<Patch>();
        /// <summary>Rocks and houses a boss walked through. They are gone at the end of the step.</summary>
        private readonly HashSet<Solid> _crushed = new HashSet<Solid>();

        public IReadOnlyList<Shot> Shots => _shots;
        public IReadOnlyList<Shot> FoeShots => _foeShots;
        public IReadOnlyList<WarningLine> Lines => _lines;
        public IReadOnlyList<FallingRock> Rocks => _rocks;
        public IReadOnlyList<Mud> Muds => _mud;
        public IReadOnlyList<Patch> Patches => _patches;

        private void FireLines(double dt)
        {
            foreach (var line in _lines)
            {
                if (line.By != null && (!line.By.Alive || line.By.StunFor > 0))
                {
                    line.TimeLeft = 0;   // a dead or stunned archer lets the string go
                    continue;
                }
                if ((line.TimeLeft -= dt) > 0 || line.Damage == 0) continue;
                _happenings.Add(new Happening { Kind = HappeningKind.LineFired, X = line.X, Y = line.Y, Angle = line.Angle, Value = line.Length, Blow = line.What });
                var cos = Math.Cos(line.Angle);
                var sin = Math.Sin(line.Angle);
                var ahead = (Hero.X - line.X) * cos + (Hero.Y - line.Y) * sin;
                var aside = Math.Abs(-(Hero.X - line.X) * sin + (Hero.Y - line.Y) * cos);
                if (ahead > 0 && ahead < line.Length && aside < line.Width / 2 + (line.Width < 16 ? 4 : 0)) HurtHero(line.Damage, null);
            }
            _lines.RemoveAll(line => line.TimeLeft <= 0);
        }

        private void SpreadMud(double dt)
        {
            foreach (var mud in _mud)
            {
                mud.TimeLeft -= dt;
                foreach (var foe in FoesNear(mud.X, mud.Y, mud.Radius)) foe.SlowFor = Math.Max(foe.SlowFor, .2);
            }
            _mud.RemoveAll(mud => mud.TimeLeft <= 0);
        }

        private void DropRocks(double dt)
        {
            foreach (var rock in _rocks)
            {
                if ((rock.TimeLeft -= dt) > 0) continue;
                _happenings.Add(new Happening { Kind = HappeningKind.RockLanded, X = rock.X, Y = rock.Y, Value = rock.Radius, Fall = rock.Kind });
                if (rock.By != null && rock.By.Alive) Expose(rock.By, 1.3);
                if (rock.BreaksStone) ScatterStones(rock);
                if (rock.Burns) _patches.Add(new Patch { Kind = PatchKind.Fire, X = rock.X, Y = rock.Y, Radius = rock.Radius * .85, TimeLeft = 3.6 });
                if (rock.LeavesWeb) _patches.Add(new Patch { Kind = PatchKind.Web, X = rock.X, Y = rock.Y, Radius = rock.Radius * .9, TimeLeft = 7 });
                foreach (var foe in _foes)   // a rock from the roof does not take sides
                    if (rock.HitsFoes && !foe.IsBoss && !foe.IsUnder && Geometry.Distance(foe.X, foe.Y, rock.X, rock.Y) < rock.Radius + foe.Radius)
                        HitFoe(foe, 12 + 8 * Round, 60, Geometry.Angle(rock.X, rock.Y, foe.X, foe.Y));
                if (AwayFromHero(rock.X, rock.Y) < rock.Radius + 4) HurtHero(rock.Damage, null);
            }
            _rocks.RemoveAll(rock => rock.TimeLeft <= 0);
        }

        private void ScatterStones(FallingRock blow)
        {
            for (var i = 0; i < 3; i++)
            {
                var angle = _rng.Next() * 6.283;
                var stone = new Solid { X = blow.X + Math.Cos(angle) * 70, Y = blow.Y + Math.Sin(angle) * 70, Radius = 11 + _rng.Next() * 5 };
                var inside = stone.X > 30 && stone.X < Arena.Width - 30 && stone.Y > 30 && stone.Y < Arena.Height - 30;
                if (Arena.Solids.Count < 12 && inside && AwayFromHero(stone.X, stone.Y) > stone.Radius + 16) Arena.Solids.Add(stone);
            }
        }

        private void FlyShots(double dt)
        {
            foreach (var shot in _shots)
            {
                Fly(shot, dt);
                foreach (var foe in _foes)
                {
                    if (!foe.Alive || Geometry.Distance(foe.X, foe.Y, shot.X, shot.Y) > foe.Radius + 4 || shot.Seen.Contains(foe)) continue;
                    shot.Seen.Add(foe);
                    HitFoe(foe, shot.Damage, 35, Math.Atan2(shot.SpeedY, shot.SpeedX));
                    if (--shot.FoesLeft > 0) continue;
                    shot.TimeLeft = 0;
                    break;
                }
            }
            _shots.RemoveAll(shot => shot.TimeLeft <= 0);

            foreach (var shot in _foeShots)
            {
                Fly(shot, dt);
                if (shot.TimeLeft <= 0 || AwayFromHero(shot.X, shot.Y) >= 8 || Hero.Dash != null) continue;
                HurtHero(shot.Damage, null);
                shot.TimeLeft = 0;
            }
            _foeShots.RemoveAll(shot => shot.TimeLeft <= 0 || HitsWall(shot) || shot.X <= 0 || shot.X >= Arena.Width || shot.Y <= 0 || shot.Y >= Arena.Height);
        }

        private static void Fly(Shot shot, double dt)
        {
            shot.X += shot.SpeedX * dt;
            shot.Y += shot.SpeedY * dt;
            shot.TimeLeft -= dt;
        }

        private bool HitsWall(Shot shot) => !Arena.IsFree(shot.X, shot.Y, 0);
    }
}
