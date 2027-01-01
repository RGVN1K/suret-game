using System;
using System.Collections.Generic;
using System.Linq;

namespace Suret.Core
{
    /// <summary>Thirteen ways a weapon can strike. Sixty weapons share them, and differ only in their numbers.</summary>
    public sealed partial class Fight
    {
        private const double ArrowSpeed = 270, BallSpeed = 165, HeavyBallSpeed = 110, AxeSpeed = 230;
        private const double UsualNear = 54;

        /// <summary>One strike: how hard, where to, and at whom. Without a foe it still goes to a spot on the ground.</summary>
        private struct Blow
        {
            public double Damage, Area, Angle;
            public FoeBody? Target;
            public double X, Y;
            /// <summary>Every fourth spell of the mage is made of ice.</summary>
            public bool Ice;
        }

        /// <summary>The element a spell of this weapon carries.</summary>
        private string InnateBlow => "spell:" + (_loadout.Weapon.InnateElement ?? "dark");

        /// <summary>A power like "two more arrows" counts for everything that is thrown.</summary>
        private double Count => 1 + _loadout.Mods["count"];

        private void Strike(WeaponDef weapon, Blow blow)
        {
            var hero = Hero;
            switch (weapon.How)
            {
                case "sweep": Sweep(blow.Damage, blow.Area, blow.Angle, weapon.Range); break;
                case "bolt" when blow.Target != null: Bounce(blow.Target, blow, weapon.Jumps); break;
                case "orbit": break;   // its ball is always out, see TurnOrbs
                case "ball": ThrowBalls(weapon, blow); break;
                case "arrow": ShootArrows(weapon, blow); break;
                case "axe":
                    _shots.Add(new Shot
                    {
                        Kind = ShotKind.Axe, X = hero.X, Y = hero.Y, SpeedX = Math.Cos(blow.Angle) * AxeSpeed, SpeedY = Math.Sin(blow.Angle) * AxeSpeed,
                        TurnsIn = weapon.Range * blow.Area / AxeSpeed, TimeLeft = 4, Damage = blow.Damage, Radius = 11 * blow.Area,
                    });
                    break;
                case "smash": Smash(weapon, blow); break;
                case "pool": Pour(weapon, blow); break;
                case "beam": Shine(weapon, blow); break;
                case "mine": LayTraps(weapon, blow); break;
                case "nova":
                    var reach = weapon.Range * blow.Area;
                    Blast(hero.X, hero.Y, reach, blow.Damage, _loadout.Blow, 80);
                    if (weapon.Stun == 0) break;
                    foreach (var foe in _foes)
                        if (!foe.IsUnder && AwayFromHero(foe.X, foe.Y) < reach + foe.Radius) Stun(foe, weapon.Stun);
                    break;
                case "rift":
                    for (var i = 1; i <= 4; i++)
                        _later.Add(new Later
                        {
                            TimeLeft = .07 * i, Kind = LaterKind.Blast, X = hero.X + Math.Cos(blow.Angle) * i * 27 * blow.Area, Y = hero.Y + Math.Sin(blow.Angle) * i * 27 * blow.Area,
                            Radius = weapon.Radius * blow.Area, Damage = blow.Damage, Blow = "crush",
                        });
                    break;
                case "dual": StrikeInTwoWays(weapon, blow); break;
            }
        }

        /// <summary>The blade when someone is close, the spell when nobody is.</summary>
        private void StrikeInTwoWays(WeaponDef weapon, Blow blow)
        {
            var near = weapon.Near > 0 ? weapon.Near : UsualNear;
            var close = AwayFromHero(blow.X, blow.Y) - (blow.Target?.Radius ?? 0) < near * blow.Area;
            if (Hero.Close != null && Hero.Close != close) Hero.FlowFor = Math.Max(Hero.FlowFor, 2);
            Hero.Close = close;
            ChangeHands(close);
            if (close) Sweep(blow.Damage * 1.05, blow.Area, blow.Angle, near);
            else if (weapon.Jumps > 0 && blow.Target != null)
            {
                blow.Damage *= .55;
                Bounce(blow.Target, blow, weapon.Jumps);
            }
            else
            {
                blow.Damage *= .8;
                blow.Ice = weapon.Ice;
                ThrowBalls(weapon, blow);
            }
        }

        private readonly List<FoeBody> _caught = new List<FoeBody>();

        private void Sweep(double damage, double area, double angle, double range)
        {
            _swingRange = range;
            Cut(damage, area, angle, true);
        }

        private double _swingRange;

        /// <param name="first">Every third cut is followed by a second, lighter one. That one brings no third.</param>
        private void Cut(double damage, double area, double angle, bool first = false)
        {
            var hero = Hero;
            var weapon = _loadout.Weapon;
            var wider = _loadout.Mods["arc"] * (weapon.Arc < 60 ? .4 : 1);
            var half = Math.Min(Math.PI, (weapon.Arc + wider) / 2 * Math.PI / 180);
            var reach = _swingRange * area;
            _happenings.Add(new Happening { Kind = HappeningKind.Swing, X = hero.X, Y = hero.Y, Angle = angle, Value = reach, HalfArc = half });

            // First see who is caught, then hit. A blow that throws one foe must not change who else it reaches.
            _caught.Clear();
            foreach (var foe in _foes)
            {
                var distance = AwayFromHero(foe.X, foe.Y);
                if (!foe.Alive || foe.IsUnder || distance >= reach + foe.Radius) continue;
                var turn = Math.Abs(AngleFromHero(foe) - angle);
                if (turn > Math.PI) turn = 2 * Math.PI - turn;
                if (turn <= half + .08 || distance < foe.Radius + 10) _caught.Add(foe);
            }
            var push = weapon.Push > 0 ? weapon.Push : UsualPush;
            var thicker = weapon.Style == "reap" ? 1 + Math.Min(.3, .06 * (_caught.Count - 1)) : 1;   // a reaping blow loves a crowd
            foreach (var foe in weapon.Style == "stab" ? Pierced(weapon) : _caught) HitFoe(foe, damage * thicker, push, AngleFromHero(foe));
            if (first && weapon.Style == "cut" && ++hero.Slashes % 3 == 0)
                _later.Add(new Later { TimeLeft = .13, Kind = LaterKind.SecondCut, Damage = damage * .5, Area = area, Angle = angle });
            SendWave(damage, angle);
        }

        /// <summary>A thrust stops in the first foe, or a few further if the weapon is long.</summary>
        private List<FoeBody> Pierced(WeaponDef weapon)
        {
            // "Pierce 1.6" from a rare item means one more foe, not two.
            var count = (int)(1 + weapon.Pierces + _loadout.Mods["pierce"]);
            return _caught.OrderBy(foe => AwayFromHero(foe.X, foe.Y)).Take(count).ToList();
        }

        /// <summary>"Your close swings send a cutting wave forward."</summary>
        private void SendWave(double damage, double angle)
        {
            var strength = _loadout.Mods["slashwave"];
            if (strength == 0) return;
            _shots.Add(new Shot { X = Hero.X, Y = Hero.Y, SpeedX = Math.Cos(angle) * 230, SpeedY = Math.Sin(angle) * 230, TimeLeft = .75, Damage = damage * .45 * strength, FoesLeft = 5 });
        }

        /// <summary>Lightning, a shield, a chain: it visits one foe after the other.</summary>
        private void Bounce(FoeBody first, Blow blow, int jumps)
        {
            var weapon = _loadout.Weapon;
            var seen = new List<FoeBody>();
            var fromX = Hero.X;
            var fromY = Hero.Y;
            var way = weapon.Metal ? weapon.Style : InnateBlow;
            var most = jumps + 2 * _loadout.Mods["count"];
            for (FoeBody? at = first; at != null && seen.Count < most; at = NearestFoe(at.X, at.Y, 72 * blow.Area, seen))
            {
                seen.Add(at);
                _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = fromX, Y = fromY, ToX = at.X, ToY = at.Y, Blow = weapon.Metal ? null : way });
                fromX = at.X;
                fromY = at.Y;
                HitFoe(at, blow.Damage, weapon.Push > 0 ? weapon.Push : 20, AngleFromHero(at), way);
                if (blow.Ice) at.SlowFor = 1.6;
                Ignite(at);
            }
        }

        private void ThrowBalls(WeaponDef weapon, Blow blow)
        {
            var count = Count;
            var speed = weapon.Slow ? HeavyBallSpeed : BallSpeed;
            // A weapon without a ball of its own, thrown at nobody, only makes a light in the air.
            var radius = weapon.Radius == 0 ? double.NaN : weapon.Radius * (blow.Ice ? 1.5 : 1) * blow.Area;
            for (var i = 0; i < count; i++) ThrowBall(blow.Angle + (i - (count - 1) / 2) * .38, speed, weapon.Range * blow.Area / speed, radius, blow.Damage, InnateBlow, blow.Ice || weapon.Ice);
        }

        private Shot ThrowBall(double angle, double speed, double lasts, double radius, double damage, string blow, bool ice = false)
        {
            var ball = new Shot { Kind = ShotKind.Ball, X = Hero.X, Y = Hero.Y, SpeedX = Math.Cos(angle) * speed, SpeedY = Math.Sin(angle) * speed, TimeLeft = lasts, Radius = radius, Damage = damage, Blow = blow, Slows = ice };
            _shots.Add(ball);
            return ball;
        }

        private void ShootArrows(WeaponDef weapon, Blow blow)
        {
            var several = weapon.Arrows > 0;
            var count = (several ? weapon.Arrows : 1) + _loadout.Mods["count"];
            for (var i = 0; i < count; i++) ShootArrow(blow.Angle + (i - (count - 1) / 2) * (several ? .13 : .16), blow.Damage, blow.Area);
        }

        private void ShootArrow(double angle, double damage, double area, bool loose = false)
        {
            var weapon = _loadout.Weapon;
            _shots.Add(new Shot
            {
                Kind = ShotKind.Arrow, X = Hero.X, Y = Hero.Y, FromX = Hero.X, FromY = Hero.Y, SpeedX = Math.Cos(angle) * ArrowSpeed, SpeedY = Math.Sin(angle) * ArrowSpeed,
                TimeLeft = (weapon.How == "arrow" ? weapon.Range : 200) * area / ArrowSpeed, Damage = damage, Blow = "pierce", Loose = loose,
                FoesLeft = Math.Max(1, weapon.ArrowPierces) + _loadout.Mods["pierce"],
            });
        }

        private void Smash(WeaponDef weapon, Blow blow)
        {
            var x = Hero.X + Math.Cos(blow.Angle) * weapon.Range * .6;
            var y = Hero.Y + Math.Sin(blow.Angle) * weapon.Range * .6;
            var radius = weapon.Radius * blow.Area;
            Say(HappeningKind.Blast, x, y, radius, 0, "crush");
            foreach (var foe in _foes)
            {
                if (Geometry.Distance(foe.X, foe.Y, x, y) >= radius + foe.Radius) continue;
                HitFoe(foe, blow.Damage, 60, AngleFromHero(foe));
                Stun(foe, .7);
            }
        }

        private void Pour(WeaponDef weapon, Blow blow)
        {
            var kind = weapon.Holy ? ZoneKind.Holy : blow.Ice ? ZoneKind.Frost : weapon.InnateElement == "fire" ? ZoneKind.FelFire : ZoneKind.Poison;
            for (var i = 0; i < Count; i++)
            {
                double x = blow.X, y = blow.Y;
                if (i > 0 && NearestFoe(Hero.X, Hero.Y, weapon.Range * blow.Area, _foes.FindAll(foe => Geometry.Distance(foe.X, foe.Y, blow.X, blow.Y) <= 30)) is FoeBody other)
                {
                    x = other.X;
                    y = other.Y;
                }
                Lay(new Zone { Kind = kind, X = x, Y = y, Radius = weapon.Radius * (blow.Ice ? 1.4 : 1) * blow.Area, TimeLeft = 4, Damage = blow.Damage });
            }
        }

        private void Shine(WeaponDef weapon, Blow blow)
        {
            var count = Count;
            var half = weapon.Wide * (blow.Ice ? 1.8 : 1) * Math.Sqrt(blow.Area);
            for (var i = 0; i < count; i++)
                ThrowLine(blow.Angle + (i - (count - 1) / 2) * .3, weapon.Range * blow.Area, half, blow.Damage, InnateBlow, 30, foe =>
                {
                    if (blow.Ice) foe.SlowFor = 1.6;
                }, true);
        }

        private void LayTraps(WeaponDef weapon, Blow blow)
        {
            for (var i = 0; i <= _loadout.Mods["count"]; i++)
            {
                var angle = _rng.Next() * 7;
                var away = i > 0 ? 26 : 0;
                Lay(new Zone
                {
                    Kind = ZoneKind.Trap, X = Geometry.Clamp(Hero.X + Math.Cos(angle) * away, 10, Arena.Width - 10), Y = Geometry.Clamp(Hero.Y + Math.Sin(angle) * away, 10, Arena.Height - 10),
                    Radius = weapon.Radius * blow.Area, TimeLeft = 14, ActsIn = .35, Damage = blow.Damage * (1 + .25 * _loadout.Mods["pierce"]),
                });
            }
        }

        private void Lay(Zone zone)
        {
            zone.Lasts = zone.TimeLeft;
            _zones.Add(zone);
        }
    }
}
