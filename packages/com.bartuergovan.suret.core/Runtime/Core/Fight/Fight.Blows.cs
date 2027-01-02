using System;
using System.Collections.Generic;
using System.Linq;

namespace Suret.Core
{
    public sealed partial class Fight
    {
        private const double UsualPush = 95;

        private enum LaterKind { SecondCut, Twin, Blast, Quake, Spell, Rain, Dive }

        /// <summary>Something the hero did that lands a moment later.</summary>
        private sealed class Later
        {
            public double TimeLeft;
            public LaterKind Kind;
            public double X, Y, Radius;
            public double Damage, Area, Angle;
            public string Blow = "";
            public bool Slows, Glows;
            public double Numbs;
            /// <summary>The second skill it belongs to.</summary>
            public string? Skill;
            /// <summary>Whom an axe from the sky was thrown at.</summary>
            public FoeBody? Foe;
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

            var ice = _loadout.HeroId == "mage" && hero.Casts % (4 - _loadout.Mods["frost"]) == 0;
            var blow = new Blow { Damage = damage, Area = stats.Area, Angle = angle, Target = target, X = target?.X ?? 0, Y = target?.Y ?? 0, Ice = ice };
            if (target == null || weapon.How == "pool" && aim != null)   // a spot on the ground
            {
                var away = Math.Min(weapon.How == "pool" ? _aimAt : double.MaxValue, reach);
                blow.X = Geometry.Clamp(hero.X + Math.Cos(angle) * away, 8, Arena.Width - 8);
                blow.Y = Geometry.Clamp(hero.Y + Math.Sin(angle) * away, 8, Arena.Height - 8);
                blow.Target = null;
            }
            Strike(weapon, blow);

            var mods = _loadout.Mods;
            if (mods.Has("bloodprice") && hero.Hp > 12) hero.Hp--;
            if (mods.Has("second") && NearestFoe(hero.X, hero.Y, reach, blow.Target == null ? Nobody : new List<FoeBody> { blow.Target }) is FoeBody other)
                Strike(weapon, new Blow { Damage = damage * .5, Area = stats.Area, Angle = AngleFromHero(other), Target = other, X = other.X, Y = other.Y });
            if (mods.Has("combo") && hero.Casts % 4 == 0) Blast(hero.X, hero.Y, 62 * stats.Area, damage * 1.1, _loadout.Blow, 90);
            if (_loadout.HeroId == "paladin" && hero.Casts % 4 == 0)
            {
                Blast(hero.X, hero.Y, 64 * stats.Area, damage * .6 * (1 + mods["smite"]), "spell:light", 50);
                Heal(2);
            }
            return true;
        }

        private static readonly List<FoeBody> Nobody = new List<FoeBody>();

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
                if ((later.TimeLeft -= dt) <= 0) Signed(later.Skill, () => Strike(later));
            }
            _later.RemoveAll(later => later.TimeLeft <= 0);
        }

        private void Strike(Later later)
        {
            switch (later.Kind)
            {
                case LaterKind.SecondCut when !Hero.Dead:
                    Cut(later.Damage, later.Area, later.Angle);
                    break;
                case LaterKind.Twin: Blast(Hero.X, Hero.Y, 64, later.Damage, _loadout.Blow, 110, slows: true); break;
                case LaterKind.Blast: Blast(later.X, later.Y, later.Radius, later.Damage, later.Blow, slows: later.Slows, numbs: later.Numbs, glows: later.Glows); break;
                case LaterKind.Quake: Quake(later.Damage); break;
                case LaterKind.Spell: ThrowBall(later.Angle, 170, 1.1, 22, later.Damage, InnateBlow); break;
                case LaterKind.Rain:
                    Say(HappeningKind.LandsHere, later.X, later.Y, 17, 0, "pierce");
                    foreach (var foe in FoesNear(later.X, later.Y, 17)) HitFoe(foe, later.Damage, 15, 1.4, "pierce");
                    break;
                case LaterKind.Dive when later.Foe!.Alive:
                    Say(HappeningKind.LandsHere, later.Foe.X, later.Foe.Y, 20, 0, "stab");
                    HitFoe(later.Foe, later.Damage, 50, 1.2, "stab");
                    later.Foe.MarkFor = 3;
                    break;
            }
        }

        private void Blast(double x, double y, double radius, double damage, string blow, double push = 40, bool slows = false, double numbs = 0, bool glows = false)
        {
            Say(HappeningKind.Blast, x, y, radius, 0, blow);
            foreach (var foe in _foes)
            {
                if (!(Geometry.Distance(foe.X, foe.Y, x, y) < radius + foe.Radius)) continue;   // a ball without a size reaches nobody
                HitFoe(foe, damage, push, Geometry.Angle(x, y, foe.X, foe.Y), blow);
                if (numbs > 0) Numb(foe, numbs);
                if (glows)
                {
                    foe.GlowFor = 3;
                    foe.GlowPower = .25;
                }
                if (slows) foe.SlowFor = 1.6;
                Ignite(foe);
            }
        }

        /// <summary>"Your spells set foes on fire."</summary>
        private void Ignite(FoeBody foe)
        {
            if (!_loadout.Mods.Has("burn")) return;
            foe.BurnFor = 2;
            foe.BurnDamage = _loadout.Mods["burn"];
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
            if (foe.Kind == "elder")
            {
                StrikeElder(foe, damage, push, angle, blow);
                return;
            }
            var mods = _loadout.Mods;
            blow ??= _loadout.Blow;
            var stopped = Armor.Stops(foe, blow, mods);
            damage *= 1 - stopped;
            var struck = push != 0;
            if (blow == "crush" && struck) foe.Dent = Math.Min(30, foe.Dent + 6);
            if (struck && foe.Kind == "winter") RubTheColdOff();
            if (struck && mods.Has("shred")) foe.Dent = Math.Min(40, foe.Dent + 4);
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
            var held = false;
            if (foe.IsBoss && foe.OpenFor <= 0) damage = MeetTheKeeper(foe, damage, struck, angle, ref held);
            if (foe.MarkFor > 0) damage *= 1.2;
            if (foe.OpenFor > 0) damage *= OpenBonus;
            else damage *= 1 - .35 * foe.Oath;
            if (foe.GlowFor > 0) damage *= 1 + foe.GlowPower;
            if (blow == "crush" && struck && _rng.Next() < .2) Numb(foe, .4);
            if (blow == "crush") push *= 1.4;
            if (struck)
            {
                if (blow == "pierce" && AwayFromHero(foe.X, foe.Y) < 48 + foe.Radius) damage *= .75;   // no room to draw the bow
                damage = AddTheSin(foe, damage);
                var drained = _loadout.Weapon.Drain + (_loadout.HeroId == "priest" ? .02 + mods["grace"] : 0);
                if (drained > 0) Drink(Math.Min(foe.Hp, damage) * drained);
            }

            var critical = _rng.Next() < Now.Critical;
            if (critical) damage *= (blow == "stab" ? 2.5 : 2) + Math.Max(0, Now.Critical - 1) + mods["critDmg"];
            if (critical && struck && mods.Has("critBolt") && NearestFoe(foe.X, foe.Y, 110, new List<FoeBody> { foe }) is FoeBody next)
            {
                _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = foe.X, Y = foe.Y, ToX = next.X, ToY = next.Y, Blow = "thunder" });
                HitFoe(next, damage * .4, blow: "spell:thunder");
            }
            if (struck && mods.Has("marks")) foe.MarkFor = 2;
            foe.Hp -= damage;
            if (struck && foe.Alive) CarryElements(foe, damage);
            if (struck && mods.Has("execute") && !foe.IsBoss && foe.Hp < foe.MaxHp * mods["execute"]) foe.Hp = 0;
            if (struck)
            {
                if (mods.Has("hitBurn"))
                {
                    foe.BurnFor = Math.Max(foe.BurnFor, 2);
                    foe.BurnDamage = Math.Max(foe.BurnDamage, Math.Max(mods["hitBurn"], mods["burn"]));
                }
                if (mods.Has("hitSlow") && _rng.Next() < mods["hitSlow"]) foe.SlowFor = 1.5;
            }
            if (struck && foe.Kind == "tax") ShakeTheBag(foe);
            if (struck && foe.HasPost) ShoveFromPost(foe, push, angle);
            if (struck && foe.Kind == "quiver" && foe.OpenFor <= 0) foe.Stuck = Math.Min(MostStuck, foe.Stuck + 1);
            if (struck && !foe.IsTotem && !foe.IsBoss)
            {
                foe.PushX += Math.Cos(angle) * push / (foe.Radius / 6);
                foe.PushY += Math.Sin(angle) * push / (foe.Radius / 6);
            }
            _happenings.Add(new Happening { Kind = HappeningKind.FoeHit, X = foe.X, Y = foe.Y, Value = damage, Angle = angle, Critical = critical, Held = held || stopped > .3, ByHand = struck, Foe = foe, Blow = blow });
            if (!foe.Alive) Bury(foe);
        }

        private void Bury(FoeBody foe)
        {
            var mods = _loadout.Mods;
            if (!foe.IsTotem && !foe.IsBoss) TellTheGhouls(foe);
            _climb.Kills++;
            MissTheHelper(foe);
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
                FeedTheSin(foe);
                if (mods.Has("leech")) Drink(mods["leech"]);
                if (Hero.WildFor > 0 && mods.Has("wildHeal")) Heal(mods["wildHeal"]);
                if (mods.Has("killCd") && Hero.SkillIn > 0)
                {
                    var sooner = Math.Min(mods["killCd"], Now.SkillCooldown * .4 - Hero.SkillSaved);
                    if (sooner > 0)
                    {
                        Hero.SkillIn -= sooner;
                        Hero.SkillSaved += sooner;
                    }
                }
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
