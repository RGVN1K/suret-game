using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>What the skill tree adds to the charge, and the second skill of each road.</summary>
    public sealed partial class Fight
    {
        private const double FrenzyLasts = 3;
        private const double WhirlReach = 66, WhirlEvery = .27;
        private const double PillarReach = 180, PillarEvery = .55;

        private readonly List<Zone> _zones = new List<Zone>();
        public IReadOnlyList<Zone> Zones => _zones;

        /// <summary>Seconds the second skill rests. Null: no road was chosen in the tree.</summary>
        public double? SecondRests => _second == null ? (double?)null : _second.Cooldown * Now.SkillCooldown / _loadout.Hero.SkillCooldown;

        private double SkillScale => 1 + _loadout.Mods["skillDmg"];

        /// <summary>"Your skill first pulls foes toward you."</summary>
        private void PullTheCrowd()
        {
            if (!_loadout.Mods.Has("vortex")) return;
            foreach (var foe in _foes)
            {
                var distance = AwayFromHero(foe.X, foe.Y);
                if (foe.IsBoss || foe.IsTotem || foe.IsUnder || distance >= 150) continue;
                var angle = Geometry.Angle(foe.X, foe.Y, Hero.X, Hero.Y);
                var way = Math.Max(0, distance - 34) * .8;
                foe.X += Math.Cos(angle) * way;
                foe.Y += Math.Sin(angle) * way;
            }
        }

        private void LeaveBehind(double x, double y, Stats stats)
        {
            var mods = _loadout.Mods;
            if (mods.Has("turret"))
                _zones.Add(new Zone { Kind = ZoneKind.Pillar, X = Geometry.Clamp(x + 14, 20, Arena.Width - 20), Y = y, TimeLeft = 8, ActsIn = .3, Damage = (9 + 4.5 * Round) * SkillScale * (1 + mods["dmg"]) });
            if (mods.Has("afterburn"))
                _zones.Add(new Zone { Kind = ZoneKind.Fire, X = x, Y = y, Radius = 46 * stats.Area, TimeLeft = 5, Damage = (4 + 2.2 * Round) * SkillScale });
            if (mods.Has("skillWard")) Hero.Shell = Math.Min(stats.MaxHp * .5, Hero.Shell + stats.MaxHp * .2);
            if (mods.Has("skillHeal")) Heal(stats.MaxHp * .08);
            if (mods.Has("frenzy")) Hero.FrenzyFor = FrenzyLasts;
            if (mods.Has("comet")) DropComets(stats);
        }

        private void DropComets(Stats stats)
        {
            for (var i = 0; i < 4; i++)
            {
                var place = _rng.Below(_foes.Count);
                if (_foes.Count == 0) continue;
                var foe = _foes[place];
                if (foe.IsUnder) continue;
                _later.Add(new Later { TimeLeft = .2 + .15 * i, Kind = LaterKind.Blast, X = foe.X, Y = foe.Y, Radius = 40 * stats.Area, Damage = (22 + 8 * Round) * SkillScale, Blow = "spell:fire" });
            }
        }

        private void TendZones(double dt)
        {
            foreach (var zone in _zones)
            {
                zone.TimeLeft -= dt;
                if ((zone.ActsIn -= dt) > 0) continue;
                if (zone.Kind == ZoneKind.Fire) BurnAround(zone);
                else ShootFromPillar(zone);
            }
            _zones.RemoveAll(zone => zone.TimeLeft <= 0);
        }

        private void BurnAround(Zone zone)
        {
            zone.ActsIn = .5;
            foreach (var foe in _foes)
                if (Geometry.Distance(foe.X, foe.Y, zone.X, zone.Y) < zone.Radius + foe.Radius) HitFoe(foe, zone.Damage, blow: "spell:fire");
        }

        private void ShootFromPillar(Zone pillar)
        {
            var foe = NearestFoe(pillar.X, pillar.Y, PillarReach, null);
            if (foe == null) return;
            pillar.ActsIn = PillarEvery;
            _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = pillar.X, Y = pillar.Y - 26, ToX = foe.X, ToY = foe.Y, Blow = _loadout.Blow });
            HitFoe(foe, pillar.Damage, 20, Geometry.Angle(pillar.X, pillar.Y, foe.X, foe.Y), _loadout.Blow);
        }

        private void UseSecond()
        {
            var hero = Hero;
            var scale = SkillScale * (1 + _loadout.Mods["dmg"]);
            double Grows(double from, double each) => (from + each * Round) * scale;
            hero.SecondIn = SecondRests!.Value;
            Say(HappeningKind.SecondUsed, hero.X, hero.Y, 0, 0, _second!.Id);
            switch (_second.Id)
            {
                case "wall": Busy(Act.Wall, 3.5, Grows(10, 6)); break;
                case "whirl": Busy(Act.Whirl, 2.4, Grows(11, 4)); break;
                case "spear": ThrowLine(Pointer(), 260, 11, Grows(34, 13), "spell:light"); break;
                default: throw new InvalidOperationException(_second.Id + " is not ported yet.");
            }
        }

        private void Busy(Act act, double seconds, double damage)
        {
            Hero.Act = act;
            Hero.ActFor = seconds;
            Hero.ActTick = 0;
            Hero.ActDamage = damage;
        }

        private void GoOnWithAct(Stats stats, double dt)
        {
            var hero = Hero;
            hero.SecondIn -= dt;
            if (hero.Act == Act.None) return;
            hero.ActFor -= dt;
            hero.ActTick -= dt;
            if (hero.Act == Act.Whirl && hero.ActTick <= 0)
            {
                hero.ActTick = WhirlEvery;
                var reach = WhirlReach * stats.Area;
                _happenings.Add(new Happening { Kind = HappeningKind.Swing, X = hero.X, Y = hero.Y, Angle = Time * 9, Value = reach, HalfArc = 2.2 });
                foreach (var foe in FoesNear(hero.X, hero.Y, reach)) HitFoe(foe, hero.ActDamage, 55, AngleFromHero(foe), "reap");
            }
            if (hero.ActFor <= 0) hero.Act = Act.None;
        }

        /// <summary>Where the hero points: at the mouse, at the nearest foe, or the way he walks.</summary>
        private double Pointer()
        {
            if (_aim is double aim) return aim;
            var foe = NearestFoe(Hero.X, Hero.Y, 260, null);
            return foe != null ? AngleFromHero(foe) : Math.Atan2(Hero.LastY, Hero.LastX);
        }

        /// <summary>Pierces everyone on a line.</summary>
        private void ThrowLine(double angle, double length, double half, double damage, string blow)
        {
            Say(HappeningKind.LineThrown, Hero.X, Hero.Y, length, angle, blow);
            var x = Math.Cos(angle);
            var y = Math.Sin(angle);
            foreach (var foe in _foes)
            {
                var along = (foe.X - Hero.X) * x + (foe.Y - Hero.Y) * y;
                var aside = Math.Abs((foe.X - Hero.X) * y - (foe.Y - Hero.Y) * x);
                if (foe.Alive && along > -4 && along < length && aside < half + foe.Radius) HitFoe(foe, damage, 60, angle, blow);
            }
        }

        /// <summary>The last breath: once in a climb death is only a pause.</summary>
        private bool ComesBack()
        {
            var hero = Hero;
            if (!_loadout.Mods.Has("revive") || hero.CameBack) return false;
            hero.CameBack = true;
            hero.Hp = Stats.MaxHpOf(_loadout) * .5;
            hero.SafeFor = 2;
            foreach (var foe in _foes)
                if (AwayFromHero(foe.X, foe.Y) < 90) Stun(foe, 1.5);
            Say(HappeningKind.CameBack, hero.X, hero.Y, 90);
            return true;
        }
    }
}
