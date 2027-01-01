using System;
using System.Collections.Generic;
using System.Linq;

namespace Suret.Core
{
    /// <summary>
    /// Nine elements. Only weapons and rings can carry one. Two that know each other react when they meet on the same foe.
    /// </summary>
    public sealed partial class Fight
    {
        private const double ReactionRests = 2;

        private void CarryElements(FoeBody foe, double damage)
        {
            if (_loadout.Elements.Count == 0) return;
            React(foe, damage);
            if (!foe.Alive) return;
            var easier = foe.WetFor > 0 ? 2 : 1;   // a wet foe freezes and shocks twice as easily
            foreach (var carried in _loadout.Elements)
            {
                foe.Def.Guard.TryGetValue(carried.Key, out var guard);
                var power = _rules.Element(carried.Key).Power[carried.Value - 1] * Math.Max(.2, 1 - guard / 100);
                switch (carried.Key)
                {
                    case "fire":
                        foe.BurnFor = 3;
                        foe.BurnDamage = Math.Max(foe.BurnDamage, damage * power / 6);
                        break;
                    case "bleed":
                        foe.BleedFor = 3;
                        foe.BleedLeft = 5;
                        foe.BleedDamage = Math.Max(foe.BleedDamage, damage * power / 10);
                        break;
                    case "poison":
                        foe.VenomFor = 5;
                        foe.VenomPower = Math.Min(.7, power) * (foe.IsBoss ? .5 : 1);
                        break;
                    case "water": Soak(foe, power); break;
                    case "light":
                        foe.GlowFor = 3;
                        foe.GlowPower = power;
                        break;
                    case "dark": Drink(damage * power); break;
                    case "ice":
                        if (_rng.Next() < power * easier) Freeze(foe, 1.3);
                        break;
                    case "thunder":
                        if (_rng.Next() < power * easier && Numb(foe, .7)) JumpToNext(foe, damage);
                        break;
                    case "earth":
                        if (_rng.Next() < power && Hero.QuakeAgainAt <= Time) ShakeGround(foe, damage);
                        break;
                }
            }
        }

        private void Soak(FoeBody foe, double power)
        {
            foe.WetFor = 4;
            foe.WetPower = Math.Min(.5, power);
            if (foe.IsTotem || foe.IsBoss) return;
            var angle = AngleFromHero(foe);
            foe.PushX += Math.Cos(angle) * 45;
            foe.PushY += Math.Sin(angle) * 45;
        }

        private void Freeze(FoeBody foe, double seconds)
        {
            if (Numb(foe, seconds)) foe.FrozenFor = foe.StunFor;
        }

        private void JumpToNext(FoeBody from, double damage)
        {
            var next = NearestFoe(from.X, from.Y, 95, new List<FoeBody> { from });
            if (next == null) return;
            _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = from.X, Y = from.Y, ToX = next.X, ToY = next.Y, Blow = "thunder" });
            Numb(next, .7);
            HitFoe(next, damage * .4, blow: "spell:thunder");
        }

        private void ShakeGround(FoeBody under, double damage)
        {
            Hero.QuakeAgainAt = Time + .25;
            Say(HappeningKind.Blast, under.X, under.Y, 46, 0, "earth");
            foreach (var foe in _foes)
                if (foe != under && foe.Alive && Geometry.Distance(foe.X, foe.Y, under.X, under.Y) < 46 + foe.Radius)
                    HitFoe(foe, damage * .5, blow: "spell:earth");
        }

        /// <summary>The fire of a burning foe leaps to those beside it when it dies.</summary>
        private void SpreadFire(FoeBody dead)
        {
            foreach (var foe in _foes)
            {
                if (!foe.Alive || foe.IsUnder || Geometry.Distance(foe.X, foe.Y, dead.X, dead.Y) >= 50) continue;
                foe.BurnDamage = Math.Max(foe.BurnFor > 0 ? foe.BurnDamage : 0, dead.BurnDamage);
                foe.BurnFor = 3;
            }
        }

        private void React(FoeBody foe, double damage)
        {
            if (foe.ReactAgainAt > Time) return;
            var elements = _loadout.Elements;
            bool Both(string one, string other) => elements.ContainsKey(one) && elements.ContainsKey(other);
            void Begin() => foe.ReactAgainAt = Time + ReactionRests;

            if (Both("fire", "ice"))                       // steam
            {
                Begin();
                HitAround(foe, 58, damage * .8, "spell:water");
            }
            if (Both("fire", "poison"))                    // poison fire
            {
                Begin();
                foreach (var other in HitAround(foe, 56, damage * .5, "spell:fire"))
                {
                    other.BurnFor = 3;
                    other.BurnDamage = Math.Max(other.BurnDamage, damage * .12);
                }
            }
            if (Both("water", "thunder"))                  // conduction
            {
                Begin();
                foreach (var other in FoesNear(foe.X, foe.Y, 115).Where(near => near != foe).Take(4).ToList())
                {
                    _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = foe.X, Y = foe.Y, ToX = other.X, ToY = other.Y, Blow = "thunder" });
                    HitFoe(other, damage * .6, blow: "spell:thunder");
                    Numb(other, .6);
                }
            }
            if (Both("ice", "water"))                      // hoarfrost
            {
                Begin();
                Say(HappeningKind.Blast, foe.X, foe.Y, 52, 0, "ice");
                foreach (var other in FoesNear(foe.X, foe.Y, 52)) Freeze(other, 1);
            }
            if (Both("bleed", "dark"))                     // blood drain
            {
                Begin();
                Heal(4);
                HitFoe(foe, damage * .5, blow: "spell:dark");
            }
            if (Both("dark", "light"))                     // eclipse
            {
                Begin();
                Say(HappeningKind.Blast, foe.X, foe.Y, 26, 0, "dark");
                HitFoe(foe, damage, blow: "spell:light");
            }
            if (Both("earth", "water"))                    // mud
            {
                Begin();
                Lay(new Zone { Kind = ZoneKind.Mud, X = foe.X, Y = foe.Y, Radius = 46, TimeLeft = 4 });
            }
            if (Both("earth", "thunder"))                  // magnet
            {
                Begin();
                foreach (var other in FoesNear(foe.X, foe.Y, 105))
                {
                    if (other == foe || other.IsTotem || other.IsBoss) continue;
                    var angle = Geometry.Angle(other.X, other.Y, foe.X, foe.Y);
                    var way = Math.Max(0, Geometry.Distance(other.X, other.Y, foe.X, foe.Y) - 16) * .7;
                    other.X += Math.Cos(angle) * way;
                    other.Y += Math.Sin(angle) * way;
                }
            }
        }

        private List<FoeBody> HitAround(FoeBody center, double radius, double damage, string blow)
        {
            Say(HappeningKind.Blast, center.X, center.Y, radius, 0, blow);
            var near = FoesNear(center.X, center.Y, radius);
            foreach (var foe in near) HitFoe(foe, damage, blow: blow);
            return near;
        }

        /// <summary>What an element left behind goes on working. Returns false if the foe died of it before it could move.</summary>
        private bool Suffer(FoeBody foe, double dt)
        {
            foe.SlowFor -= dt;
            foe.WetFor -= dt;
            foe.GlowFor -= dt;
            foe.MarkFor -= dt;
            foe.FrozenFor -= dt;
            var longer = 1 + _loadout.Mods["dot"];
            if (foe.BurnFor <= 0) foe.BurnDamage = 0;
            if (foe.BleedFor > 0 || foe.VenomFor > 0)
            {
                foe.SoreTick += dt;
                if (foe.SoreTick > .5)
                {
                    foe.SoreTick = 0;
                    if (foe.BleedFor > 0) HitFoe(foe, (foe.BleedDamage == 0 ? 1 : foe.BleedDamage) * longer, blow: "spell:bleed");
                }
                if ((foe.BleedLeft -= dt) <= 0) foe.BleedFor = foe.BleedDamage = 0;
                foe.VenomFor -= dt;
                if (!foe.Alive) return false;
            }
            if (foe.BurnFor > 0)
            {
                foe.BurnFor -= dt;
                foe.BurnTick += dt;
                if (foe.BurnTick > .5)
                {
                    foe.BurnTick = 0;
                    HitFoe(foe, foe.BurnDamage * longer, blow: "spell:fire");
                }
            }
            return true;
        }
    }
}
