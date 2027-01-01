using System;
using System.Collections.Generic;
using System.Linq;

namespace Suret.Core
{
    public sealed partial class Fight
    {
        private const double UsualPush = 95;

        private enum LaterKind { SecondCut, Twin, Blast }

        /// <summary>Something the hero did that lands a moment later.</summary>
        private sealed class Later
        {
            public double TimeLeft;
            public LaterKind Kind;
            public double X, Y, Radius;
            public double Damage, Area, Angle;
            public string Blow = "";
        }

        private readonly List<Later> _later = new List<Later>();
        private readonly List<Orb> _orbs = new List<Orb>();

        /// <summary>The balls and skulls that circle the hero now.</summary>
        public IReadOnlyList<Orb> Orbs => _orbs;

        /// <summary>The hero attacks by himself as soon as a foe is in reach. Where the blow goes is up to the player.</summary>
        private bool Attack(double? aim, Stats stats)
        {
            var hero = Hero;
            var weapon = _loadout.Weapon;
            var reach = weapon.Range * stats.Area;
            var target = NearestFoe(hero.X, hero.Y, reach, null);
            if (target == null) return false;

            var damage = stats.Damage;
            var angle = AngleFromHero(target);
            if (aim is double mouse)
            {
                angle = mouse;
                damage *= AimedBonus;
                target = FoeUnderTheAim(mouse, reach);
                if (target == null && weapon.How == "bolt")
                {
                    hero.Casts++;   // thrown at nobody: it flies out and comes back
                    var x = hero.X + Math.Cos(mouse) * reach * .6;
                    var y = hero.Y + Math.Sin(mouse) * reach * .6;
                    _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = hero.X, Y = hero.Y, ToX = x, ToY = y });
                    return true;
                }
            }
            hero.Face = Math.Cos(angle) < 0 ? -1 : 1;
            hero.AimAngle = angle;
            hero.Casts++;
            if (_loadout.Walks(Road.Fighter, 6) && hero.Casts % 5 == 0) damage *= 2;

            switch (weapon.How)
            {
                case "sweep":
                    Sweep(damage, stats.Area, angle);
                    if (weapon.Style == "cut" && ++hero.Slashes % 3 == 0)
                        _later.Add(new Later { TimeLeft = .13, Kind = LaterKind.SecondCut, Damage = damage * .5, Area = stats.Area, Angle = angle });
                    SendWave(damage, angle);
                    break;
                case "bolt": Bounce(target!, damage, stats.Area); break;
                case "orbit": break;   // its ball is always out, see TurnOrbs
                default: throw new InvalidOperationException(weapon.How + " weapons are not ported yet.");
            }
            if (_loadout.Mods.Has("combo") && hero.Casts % 4 == 0) Blast(hero.X, hero.Y, 62 * stats.Area, damage * 1.1, _loadout.Blow, 90);
            return true;
        }

        /// <param name="besides">These do not count.</param>
        private FoeBody? NearestFoe(double x, double y, double reach, List<FoeBody>? besides)
        {
            FoeBody? best = null;
            foreach (var foe in _foes)
            {
                if (foe.IsUnder || besides != null && (!foe.Alive || besides.Contains(foe))) continue;
                var gap = Geometry.Distance(foe.X, foe.Y, x, y) - foe.Radius;
                if (gap >= reach) continue;
                reach = gap;
                best = foe;
            }
            return best;
        }

        private FoeBody? FoeUnderTheAim(double aim, double reach)
        {
            FoeBody? best = null;
            var closest = double.MaxValue;
            foreach (var foe in _foes)
            {
                if (!foe.Alive || foe.IsUnder) continue;
                var distance = AwayFromHero(foe.X, foe.Y);
                if (distance - foe.Radius >= reach || distance >= closest) continue;
                if (Geometry.Turn(AngleFromHero(foe), aim) >= .42 && distance >= foe.Radius + 12) continue;
                closest = distance;
                best = foe;
            }
            return best;
        }

        private readonly List<FoeBody> _caught = new List<FoeBody>();

        private void Sweep(double damage, double area, double angle)
        {
            var hero = Hero;
            var weapon = _loadout.Weapon;
            var wider = _loadout.Mods["arc"] * (weapon.Arc < 60 ? .4 : 1);
            var half = Math.Min(Math.PI, (weapon.Arc + wider) / 2 * Math.PI / 180);
            var reach = weapon.Range * area;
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
            foreach (var foe in weapon.Style == "stab" ? Pierced(weapon) : _caught) HitFoe(foe, damage, push, AngleFromHero(foe));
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

        /// <summary>The thrown shield visits one foe after the other.</summary>
        private void Bounce(FoeBody first, double damage, double area)
        {
            var weapon = _loadout.Weapon;
            var seen = new List<FoeBody>();
            var fromX = Hero.X;
            var fromY = Hero.Y;
            for (var at = first; at != null && seen.Count < weapon.Jumps; at = NearestFoe(at.X, at.Y, 72 * area, seen)!)
            {
                seen.Add(at);
                _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = fromX, Y = fromY, ToX = at.X, ToY = at.Y });
                fromX = at.X;
                fromY = at.Y;
                HitFoe(at, damage, weapon.Push > 0 ? weapon.Push : 20, AngleFromHero(at), weapon.Metal ? weapon.Style : _loadout.Blow);
            }
        }

        private void TurnOrbs(Stats stats, double dt)
        {
            var hero = Hero;
            var weapon = _loadout.Weapon;
            hero.Spin += dt;
            _orbs.Clear();
            if (weapon.How == "orbit") TurnCircle(1, weapon.Range * stats.Area, weapon.Size * stats.Area, stats.Damage, stats.Cooldown, 6.2, false);
            var skulls = _loadout.Mods["skulls"];
            if (skulls != 0) TurnCircle(3 * skulls, 44, 8, 10 + 6 * Round, .45, -3.4, true);
        }

        private void TurnCircle(double count, double radius, double size, double damage, double rests, double speed, bool skull)
        {
            var hero = Hero;
            for (var i = 0; i < count; i++)
            {
                var angle = hero.Spin * speed + i * 2 * Math.PI / count;
                var x = hero.X + Math.Cos(angle) * radius;
                var y = hero.Y + Math.Sin(angle) * radius;
                _orbs.Add(new Orb { X = x, Y = y, Size = size, Skull = skull });
                foreach (var foe in _foes)
                {
                    if (!foe.Alive || (skull ? foe.SkullAgainAt : foe.FlailAgainAt) > Time) continue;
                    // The chain hurts too: whoever stands right at the hero is hit wherever the ball is.
                    var touched = Geometry.Distance(foe.X, foe.Y, x, y) < foe.Radius + size || !skull && AwayFromHero(foe.X, foe.Y) < foe.Radius + 9;
                    if (!touched) continue;
                    if (skull) foe.SkullAgainAt = Time + rests;
                    else foe.FlailAgainAt = Time + rests;
                    HitFoe(foe, damage, skull ? 25 : 120, AngleFromHero(foe));
                }
            }
        }

        private void RingTheBell(double dt)
        {
            var bell = _loadout.Mods["bell"];
            if (bell == 0 || (Hero.BellIn -= dt) > 0) return;
            Hero.BellIn = 5;
            var count = 2 + (int)Math.Floor(2 * bell + .5);
            for (var i = 0; i < count && _foes.Count > 0; i++)
            {
                var foe = _foes[_rng.Below(_foes.Count)];
                _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = foe.X + 20, Y = -5, ToX = foe.X, ToY = foe.Y, Blow = "thunder" });
                HitFoe(foe, 14 + 9 * Round, 20, 0);
            }
        }

        private void StrikeLater(double dt)
        {
            // A blow can kill somebody whose body explodes, and that explosion joins this list while it is being read.
            for (var i = 0; i < _later.Count; i++)
            {
                var later = _later[i];
                if ((later.TimeLeft -= dt) > 0) continue;
                switch (later.Kind)
                {
                    case LaterKind.SecondCut when !Hero.Dead:
                        Sweep(later.Damage, later.Area, later.Angle);
                        SendWave(later.Damage, later.Angle);
                        break;
                    case LaterKind.Twin: Blast(Hero.X, Hero.Y, 64, later.Damage, _loadout.Blow, 110, slows: true); break;
                    case LaterKind.Blast: Blast(later.X, later.Y, later.Radius, later.Damage, later.Blow); break;
                }
            }
            _later.RemoveAll(later => later.TimeLeft <= 0);
        }

        private void Blast(double x, double y, double radius, double damage, string blow, double push = 40, bool slows = false)
        {
            Say(HappeningKind.Blast, x, y, radius, 0, blow);
            foreach (var foe in _foes)
            {
                if (Geometry.Distance(foe.X, foe.Y, x, y) >= radius + foe.Radius) continue;
                HitFoe(foe, damage, push, Geometry.Angle(x, y, foe.X, foe.Y), blow);
                if (slows) foe.SlowFor = 1.6;
            }
        }

        private static void Stun(FoeBody foe, double seconds) => foe.StunFor = Math.Max(foe.StunFor, foe.IsBoss ? seconds * .3 : seconds);

        /// <summary>Freezing and shocking wear off: for a while after one, the next does nothing.</summary>
        private bool Numb(FoeBody foe, double seconds)
        {
            if (foe.NumbAgainAt > Time) return false;
            foe.NumbAgainAt = Time + seconds + 1.8;
            Stun(foe, seconds);
            return true;
        }

        /// <param name="push">0 for harm that is not a blow, like burning. It does not carry elements either.</param>
        /// <param name="blow">Null: the way of the weapon.</param>
        private void HitFoe(FoeBody foe, double damage, double push = 0, double angle = 0, string? blow = null)
        {
            if (!foe.Alive || foe.IsUnder) return;   // nobody reaches a digger under the ground
            var mods = _loadout.Mods;
            blow ??= _loadout.Blow;
            var stopped = Armor.Stops(foe, blow, mods);
            damage *= 1 - stopped;
            var struck = push != 0;
            if (blow == "crush" && struck) foe.Dent = Math.Min(30, foe.Dent + 6);
            if (foe.Kind == "shield" && struck && foe.StunFor <= 0 && Math.Cos(angle - foe.LooksAt) < -.35)
            {
                damage *= .3;   // right on the shield: go around it
                push *= .4;
            }
            if (foe.IsStone)
            {
                damage *= .4;
                push *= .01;
            }
            if (foe.OpenFor > 0) damage *= OpenBonus;
            else damage *= 1 - .35 * foe.Oath;
            if (foe.GlowFor > 0) damage *= 1 + foe.GlowPower;
            if (blow == "crush" && struck && _rng.Next() < .2) Numb(foe, .4);
            if (blow == "crush") push *= 1.4;

            var critical = _rng.Next() < Now.Critical;
            if (critical) damage *= (blow == "stab" ? 2.5 : 2) + Math.Max(0, Now.Critical - 1) + mods["critDmg"];
            foe.Hp -= damage;
            if (struck && foe.Alive) CarryElements(foe, damage);
            if (struck && mods.Has("execute") && !foe.IsBoss && foe.Hp < foe.MaxHp * mods["execute"]) foe.Hp = 0;
            if (struck)
            {
                if (mods.Has("hitBurn"))
                {
                    foe.BurnFor = Math.Max(foe.BurnFor, 2);
                    foe.BurnDamage = Math.Max(foe.BurnDamage, mods["hitBurn"]);
                }
                if (mods.Has("hitSlow") && _rng.Next() < mods["hitSlow"]) foe.SlowFor = 1.5;
            }
            if (struck && foe.HasPost) ShoveFromPost(foe, push, angle);
            if (struck && !foe.IsTotem && !foe.IsBoss)
            {
                foe.PushX += Math.Cos(angle) * push / (foe.Radius / 6);
                foe.PushY += Math.Sin(angle) * push / (foe.Radius / 6);
            }
            _happenings.Add(new Happening { Kind = HappeningKind.FoeHit, X = foe.X, Y = foe.Y, Value = damage, Angle = angle, Critical = critical, Held = stopped > .3, Foe = foe, Blow = blow });
            if (!foe.Alive) Bury(foe);
        }

        private void Bury(FoeBody foe)
        {
            var mods = _loadout.Mods;
            if (!foe.IsTotem && !foe.IsBoss) TellTheGhouls(foe);
            _climb.Kills++;
            if (foe.IsBoss) _climb.Fell(foe.Kind);
            _happenings.Add(new Happening { Kind = HappeningKind.FoeDied, X = foe.X, Y = foe.Y, Foe = foe });
            if (foe.Splits)
                foreach (var side in new[] { -9, 9 })
                    _arrivals.Add(new Arrival { Kind = "goblin", X = Geometry.Clamp(foe.X + side, 10, Arena.Width - 10), Y = foe.Y, TimeLeft = .3, Small = true });
            if (foe.IsTotem) CountTowardsGoal("totems");
            else if (foe.Prey) CountTowardsGoal("hunt");
            if (foe.BurnFor > 0 && _loadout.Elements.ContainsKey("fire")) SpreadFire(foe);
            if (mods.Has("corpse"))
                _later.Add(new Later { TimeLeft = .1, Kind = LaterKind.Blast, X = foe.X, Y = foe.Y, Radius = 34, Damage = (8 + 6 * Round) * mods["corpse"], Blow = _loadout.Blow });
            if (!Hero.Dead)
            {
                if (mods.Has("leech")) Drink(mods["leech"]);
                if (mods.Has("killRush"))
                {
                    Hero.KillRushFor = 2.5;
                    Hero.KillRush = Math.Min(5, Hero.KillRush + 1);
                }
            }
            for (var left = _climb.WholeCoins(foe.Gold * CrowdScale.At(_rules.CrowdScale.Gold, Round)); left > 0;)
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
