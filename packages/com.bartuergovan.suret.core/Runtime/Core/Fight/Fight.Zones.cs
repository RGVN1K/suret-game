using System;

namespace Suret.Core
{
    /// <summary>What the hero leaves on the ground: pools, traps, smoke, a pillar, a bait.</summary>
    public sealed partial class Fight
    {
        private const double BaitSmells = 170;

        private void TendZones(double dt)
        {
            for (var i = 0; i < _zones.Count; i++)
            {
                var zone = _zones[i];
                zone.TimeLeft -= dt;
                switch (zone.Kind)
                {
                    case ZoneKind.Omen: break;   // only a sign of what will fall here
                    case ZoneKind.Decoy:
                    case ZoneKind.Keg:
                        if (zone.TimeLeft <= 0) Signed(zone.Kind == ZoneKind.Keg ? "keg" : null, () => Blast(zone.X, zone.Y, zone.Radius, zone.Damage, _loadout.Blow, 140));
                        break;
                    case ZoneKind.Smoke:
                    case ZoneKind.Mud:
                        if (zone.Kind == ZoneKind.Smoke && AwayFromHero(zone.X, zone.Y) < zone.Radius) Hero.SmokeFor = .1;
                        foreach (var foe in FoesNear(zone.X, zone.Y, zone.Radius)) foe.SlowFor = Math.Max(foe.SlowFor, .2);
                        break;
                    case ZoneKind.Pillar:
                        if ((zone.ActsIn -= dt) <= 0) ShootFromPillar(zone);
                        break;
                    case ZoneKind.Trap:
                        if ((zone.ActsIn -= dt) > 0 || !_foes.Exists(foe => Geometry.Distance(foe.X, foe.Y, zone.X, zone.Y) < foe.Radius + 11)) break;
                        zone.TimeLeft = 0;
                        Blast(zone.X, zone.Y, zone.Radius, zone.Damage, "spell:poison", 70);
                        break;
                    default:
                        if ((zone.ActsIn -= dt) <= 0) HurtThoseIn(zone);
                        break;
                }
            }
            _zones.RemoveAll(zone => zone.TimeLeft <= 0);
        }

        private void HurtThoseIn(Zone pool)
        {
            pool.ActsIn = .5;
            if (pool.Kind == ZoneKind.Holy && AwayFromHero(pool.X, pool.Y) < pool.Radius) Heal(pool.Big ? 1.2 : 1);
            foreach (var foe in _foes)
            {
                if (Geometry.Distance(foe.X, foe.Y, pool.X, pool.Y) >= pool.Radius + foe.Radius) continue;
                if (pool.Kind == ZoneKind.Toxin)
                {
                    foe.VenomFor = 1.5;
                    foe.VenomPower = .45;
                }
                HitFoe(foe, pool.Damage, blow: BlowOf(pool.Kind));
                if (pool.Kind != ZoneKind.Fire && !pool.Big && foe.Alive) CarryElements(foe, pool.Damage * 1.6);
                if (pool.Kind == ZoneKind.Frost) foe.SlowFor = .8;
                if (pool.Kind == ZoneKind.FelFire)
                {
                    foe.BurnFor = 2;
                    foe.BurnDamage = Math.Max(foe.BurnDamage, 2 + Round);
                }
                Ignite(foe);
            }
        }

        private static string BlowOf(ZoneKind pool)
        {
            switch (pool)
            {
                case ZoneKind.Holy: return "spell:light";
                case ZoneKind.Frost: return "spell:ice";
                case ZoneKind.Fire:
                case ZoneKind.FelFire: return "spell:fire";
                default: return "spell:poison";
            }
        }

        /// <summary>A shadow or a keg that smells better than the hero. The last one laid wins.</summary>
        private Zone? BaitFor(FoeBody foe) =>
            _zones.FindLast(zone => (zone.Kind == ZoneKind.Decoy || zone.Kind == ZoneKind.Keg) && Geometry.Distance(foe.X, foe.Y, zone.X, zone.Y) < BaitSmells);

        /// <summary>"Your steps leave fire."</summary>
        private void LeaveATrail(bool walks, double dt)
        {
            if (!_loadout.Mods.Has("trail") || !walks || (Hero.DripIn -= dt) > 0) return;
            Hero.DripIn = .45;
            Lay(new Zone { Kind = ZoneKind.Fire, X = Hero.X, Y = Hero.Y + 4, Radius = 15, TimeLeft = 2.2, Damage = 3 + 1.9 * Round, ActsIn = .1 });
        }

        private void BurnThoseAround(Stats stats, double dt)
        {
            var burns = _loadout.Mods.Has("aura");
            var cools = _loadout.Mods.Has("frostAura");
            if (!burns && !cools || (Hero.PulseIn -= dt) > 0) return;
            Hero.PulseIn = .5;
            var holy = _loadout.HeroId == "paladin" || _loadout.HeroId == "priest";
            foreach (var foe in _foes)
            {
                if (foe.IsUnder || AwayFromHero(foe.X, foe.Y) >= 66 * stats.Area + foe.Radius) continue;
                if (burns) HitFoe(foe, 2.5 + 1.7 * Round, blow: holy ? "spell:light" : "spell:fire");
                if (cools) foe.SlowFor = Math.Max(foe.SlowFor, .6);
            }
        }
    }
}
