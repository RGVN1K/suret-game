using System;
using System.Collections.Generic;

namespace Suret.Core
{
    public sealed partial class Fight
    {
        private const double UsualPush = 95;

        /// <summary>Every third swing of a cutting weapon cuts again a moment later, at half strength.</summary>
        private sealed class SecondCut
        {
            public double TimeLeft;
            public double Damage;
            public double Area;
            public double Angle;
        }

        /// <summary>The hero attacks by himself as soon as a foe is in reach. Where the blow goes is up to the player.</summary>
        private bool Attack(double? aim, Stats stats)
        {
            var hero = Hero;
            var nearest = NearestFoe(_loadout.Weapon.Range * stats.Area);
            if (nearest == null) return false;

            var damage = stats.Damage;
            var angle = Math.Atan2(nearest.Y - hero.Y, nearest.X - hero.X);
            if (aim is double mouse)
            {
                angle = mouse;
                damage *= AimedBonus;
            }
            hero.Face = Math.Cos(angle) < 0 ? -1 : 1;
            hero.AimAngle = angle;
            hero.Casts++;
            if (_loadout.Walks(Road.Fighter, 6) && hero.Casts % 5 == 0) damage *= 2;

            Sweep(damage, stats.Area, angle);
            if (_loadout.Weapon.Style == "cut" && ++hero.Slashes % 3 == 0)
                _secondCuts.Add(new SecondCut { TimeLeft = .13, Damage = damage * .5, Area = stats.Area, Angle = angle });
            return true;
        }

        private FoeBody? NearestFoe(double reach)
        {
            FoeBody? best = null;
            foreach (var foe in _foes)
            {
                var gap = AwayFromHero(foe.X, foe.Y) - foe.Radius;
                if (gap >= reach) continue;
                reach = gap;
                best = foe;
            }
            return best;
        }

        private readonly List<FoeBody> _caught = new List<FoeBody>();

        private void Sweep(double damage, double area, double angle)
        {
            var hero = Hero;
            var weapon = _loadout.Weapon;
            var wider = weapon.Arc < 360 ? _loadout.Mods["arc"] * (weapon.Arc < 60 ? .4 : 1) : 0;
            var half = Math.Min(Math.PI, (weapon.Arc + wider) / 2 * Math.PI / 180);
            var reach = weapon.Range * area;
            _happenings.Add(new Happening { Kind = HappeningKind.Swing, X = hero.X, Y = hero.Y, Angle = angle, Value = reach, HalfArc = half });

            // First see who is caught, then hit. A blow that throws one foe must not change who else it reaches.
            _caught.Clear();
            foreach (var foe in _foes)
            {
                var distance = AwayFromHero(foe.X, foe.Y);
                if (foe.Hp <= 0 || distance >= reach + foe.Radius) continue;
                var turn = Math.Abs(Math.Atan2(foe.Y - hero.Y, foe.X - hero.X) - angle);
                if (turn > Math.PI) turn = 2 * Math.PI - turn;
                if (turn <= half + .08 || distance < foe.Radius + 10) _caught.Add(foe);
            }
            var push = weapon.Push > 0 ? weapon.Push : UsualPush;
            foreach (var foe in _caught) HitFoe(foe, damage, push, Math.Atan2(foe.Y - hero.Y, foe.X - hero.X));
        }

        private void StrikeSecondCuts(double dt)
        {
            foreach (var cut in _secondCuts)
            {
                cut.TimeLeft -= dt;
                if (cut.TimeLeft <= 0 && !Hero.Dead) Sweep(cut.Damage, cut.Area, cut.Angle);
            }
            _secondCuts.RemoveAll(cut => cut.TimeLeft <= 0);
        }

        private void HitFoe(FoeBody foe, double damage, double push, double angle)
        {
            if (foe.Hp <= 0) return;
            damage *= 1 - Armor.Stops(foe.Def.Guard, _loadout.Weapon.Style, _loadout.Mods["pen"]);
            var critical = _rng.Next() < Now.Critical;
            if (critical) damage *= (_loadout.Weapon.Style == "stab" ? 2.5 : 2) + Math.Max(0, Now.Critical - 1) + _loadout.Mods["critDmg"];

            foe.Hp -= damage;
            foe.PushX += Math.Cos(angle) * push / (foe.Radius / 6);
            foe.PushY += Math.Sin(angle) * push / (foe.Radius / 6);
            _happenings.Add(new Happening { Kind = HappeningKind.FoeHit, X = foe.X, Y = foe.Y, Value = damage, Angle = angle, Critical = critical, Foe = foe });
            if (foe.Hp <= 0) Bury(foe);
        }

        private void Bury(FoeBody foe)
        {
            Kills++;
            _happenings.Add(new Happening { Kind = HappeningKind.FoeDied, X = foe.X, Y = foe.Y, Foe = foe });
            for (var left = foe.Gold; left > 0;)
            {
                var value = Math.Min(left, left >= 10 ? 5 : left >= 4 ? 2 : 1);
                left -= value;
                DropCoin(foe.X, foe.Y, foe.Radius * 2, 6, value);
            }
        }

        private void DropCoin(double x, double y, double spread, double margin, int value) =>
            _coins.Add(new Coin
            {
                X = Geometry.Clamp(x + (_rng.Next() - .5) * spread, margin, Arena.Width - margin),
                Y = Geometry.Clamp(y + (_rng.Next() - .5) * spread, margin, Arena.Height - margin),
                Value = value,
            });
    }
}
