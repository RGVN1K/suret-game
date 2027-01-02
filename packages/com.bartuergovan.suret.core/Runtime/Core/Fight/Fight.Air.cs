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
        private readonly List<Patch> _patches = new List<Patch>();
        /// <summary>Rocks and houses a boss walked through. They are gone at the end of the step.</summary>
        private readonly HashSet<Solid> _crushed = new HashSet<Solid>();

        public IReadOnlyList<Shot> Shots => _shots;
        public IReadOnlyList<Shot> FoeShots => _foeShots;
        public IReadOnlyList<WarningLine> Lines => _lines;
        public IReadOnlyList<FallingRock> Rocks => _rocks;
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
                _happenings.Add(new Happening { Kind = HappeningKind.LineFired, X = line.X, Y = line.Y, Angle = line.Angle, Value = line.Length, Width = line.Width, Blow = line.What });
                var cos = Math.Cos(line.Angle);
                var sin = Math.Sin(line.Angle);
                var ahead = (Hero.X - line.X) * cos + (Hero.Y - line.Y) * sin;
                var aside = Math.Abs(-(Hero.X - line.X) * sin + (Hero.Y - line.Y) * cos);
                if (ahead > 0 && ahead < line.Length && aside < line.Width / 2 + (line.Width < 16 ? 4 : 0)) HurtHero(line.Damage, null);
            }
            _lines.RemoveAll(line => line.TimeLeft <= 0);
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
                var away = AwayFromHero(rock.X, rock.Y);
                if (away >= rock.Radius + 4 || rock.Hollow > 0 && away < rock.Hollow) continue;
                if (rock.Awes && Hero.SafeFor <= 0 && Hero.Dash == null && Hero.DeafFor <= 0)
                {
                    Hero.AwedFor = 1;
                    Hero.DeafFor = 4;
                    Say(HappeningKind.Awed, Hero.X, Hero.Y);
                }
                HurtHero(rock.Damage, null);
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
                if (shot.Hunts != null && shot.Hunts.Alive && !shot.Hunts.IsUnder && shot.TimeLeft < 2) TurnAfter(shot, shot.Hunts, dt);
                Fly(shot, dt);
                if (shot.Kind == ShotKind.Axe) SpinOn(shot, dt);
                else Pierce(shot);
                if (shot.Kind == ShotKind.Ball && shot.TimeLeft <= 0) Blast(shot.X, shot.Y, shot.Radius, shot.Damage, shot.Blow!, slows: shot.Slows);
            }
            _shots.RemoveAll(shot => shot.TimeLeft <= 0);

            foreach (var shot in _foeShots)
            {
                if (shot.Curve != 0) Bend(shot, dt);
                Fly(shot, dt);
                if (shot.TimeLeft <= 0 || AwayFromHero(shot.X, shot.Y) >= 8 || Hero.Dash != null) continue;
                HurtHero(shot.Damage, null);
                shot.TimeLeft = 0;
            }
            _foeShots.RemoveAll(shot => shot.TimeLeft <= 0 || HitsWall(shot) || shot.X <= 0 || shot.X >= Arena.Width || shot.Y <= 0 || shot.Y >= Arena.Height);
        }

        private void Pierce(Shot shot)
        {
            foreach (var foe in _foes)
            {
                if (!foe.Alive || Geometry.Distance(foe.X, foe.Y, shot.X, shot.Y) > foe.Radius + 4) continue;
                if (shot.Kind == ShotKind.Ball)
                {
                    shot.TimeLeft = 0;
                    return;
                }
                if (shot.Seen.Contains(foe)) continue;
                shot.Seen.Add(foe);
                var far = shot.Kind == ShotKind.Arrow && Geometry.Distance(shot.X, shot.Y, shot.FromX, shot.FromY) > 105;   // an arrow needs way to gain its strength
                _loose = shot.Loose;
                HitFoe(foe, shot.Damage * (far ? 1.6 + _loadout.Mods["far"] : 1), 35, Math.Atan2(shot.SpeedY, shot.SpeedX), shot.Blow);
                _loose = false;
                if (--shot.FoesLeft > 0) continue;
                shot.TimeLeft = 0;
                return;
            }
        }

        /// <summary>Out, and back to the hand. Whoever is in the way is cut both times.</summary>
        private void SpinOn(Shot axe, double dt)
        {
            if ((axe.TurnsIn -= dt) <= 0)
            {
                if (!axe.Returns)
                {
                    axe.Returns = true;
                    axe.Seen.Clear();
                }
                var home = Geometry.Angle(axe.X, axe.Y, Hero.X, Hero.Y);
                axe.SpeedX = Math.Cos(home) * 270;
                axe.SpeedY = Math.Sin(home) * 270;
                if (AwayFromHero(axe.X, axe.Y) < 12) axe.TimeLeft = 0;
            }
            foreach (var foe in _foes)
            {
                if (!foe.Alive || axe.Seen.Contains(foe) || Geometry.Distance(foe.X, foe.Y, axe.X, axe.Y) >= foe.Radius + axe.Radius) continue;
                axe.Seen.Add(foe);
                HitFoe(foe, axe.Damage, 70, Math.Atan2(axe.SpeedY, axe.SpeedX));
            }
        }

        private static void TurnAfter(Shot shot, FoeBody prey, double dt)
        {
            var angle = Geometry.Angle(shot.X, shot.Y, prey.X, prey.Y);
            var turn = Math.Min(1, dt * 9);
            shot.SpeedX += (Math.Cos(angle) * 210 - shot.SpeedX) * turn;
            shot.SpeedY += (Math.Sin(angle) * 210 - shot.SpeedY) * turn;
        }

        private static void Bend(Shot shot, double dt)
        {
            var cos = Math.Cos(shot.Curve * dt);
            var sin = Math.Sin(shot.Curve * dt);
            (shot.SpeedX, shot.SpeedY) = (shot.SpeedX * cos - shot.SpeedY * sin, shot.SpeedX * sin + shot.SpeedY * cos);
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
