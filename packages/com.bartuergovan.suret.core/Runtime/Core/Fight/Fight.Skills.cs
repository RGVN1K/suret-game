using System;
using System.Linq;

namespace Suret.Core
{
    /// <summary>The skill every hero is born with. Most of them spend what the sin has gathered.</summary>
    public sealed partial class Fight
    {
        private const double ChargeSpeed = 330, ChargeLasts = .3, ChargeDamage = 30;

        private double Stronger => 1 + _loadout.Mods["dmg"];

        private void UseSkill(Stats stats) => Signed(Who, () => DoTheSkill(stats));

        /// <summary>Everything that happens, lies or flies because of this carries the name of the skill, so the screen can give it a picture of its own.</summary>
        private void Signed(string? skill, Action act)
        {
            var (happened, laid, thrown) = (_happenings.Count, _zones.Count, _shots.Count);
            act();
            if (skill == null) return;
            for (; happened < _happenings.Count; happened++)
            {
                var what = _happenings[happened];
                what.Skill ??= skill;
                _happenings[happened] = what;
            }
            for (; laid < _zones.Count; laid++) _zones[laid].Skill ??= skill;
            for (; thrown < _shots.Count; thrown++) _shots[thrown].Skill ??= skill;
        }

        private void DoTheSkill(Stats stats)
        {
            var hero = Hero;
            var mods = _loadout.Mods;
            hero.SkillSaved = 0;
            hero.SkillIn = (mods.Has("charge") ? Math.Max(0, hero.SkillIn) : 0) + stats.SkillCooldown;
            if (mods.Has("twin")) _later.Add(new Later { TimeLeft = 1, Kind = LaterKind.Twin, Damage = 40 * SkillScale * Stronger });
            PullTheCrowd();

            var length = Geometry.Length(hero.LastX, hero.LastY);
            if (length == 0) length = 1;
            var aims = _aim != null && (Who == "knight" || Who == "samurai");   // the others go where they walk
            var x = aims ? Math.Cos(_aim!.Value) : hero.LastX / length;
            var y = aims ? Math.Sin(_aim!.Value) : hero.LastY / length;
            var fromX = hero.X;
            var fromY = hero.Y;
            Say(HappeningKind.SkillUsed, hero.X, hero.Y, hero.Brewed, Math.Atan2(y, x), Who);
            switch (Who)
            {
                case "knight": Charge(x, y); break;
                case "mage": Leap(x, y, stats); break;
                case "ranger": Roll(x, y, stats); break;
                case "dwarf": SlamTheGround(); break;
                case "samurai": LightSlash(x, y); break;
                case "assassin": StepThroughTheShadow(); break;
                case "battlemage": BurstTheRune(stats); break;
                case "warlock": SignThePact(stats); break;
                case "barbarian": HowlAtThem(); break;
                case "paladin": HallowTheGround(stats); break;
                case "priest":
                    Heal(stats.MaxHp * (.22 + mods["mercy"]));
                    Blast(hero.X, hero.Y, 112 * stats.Area, (20 + 7 * Round) * SkillScale * Stronger, "spell:light", 90);
                    foreach (var foe in _foes)
                        if (!foe.IsUnder && AwayFromHero(foe.X, foe.Y) < 112 * stats.Area) Stun(foe, .8);
                    break;
                case "druid": GatherTheBuds(stats); break;
            }
            LeaveBehind(fromX, fromY, stats);
            if (_loadout.Walks(Road.Caster, 6))
                _later.Add(new Later { TimeLeft = .12, Kind = LaterKind.Blast, X = hero.X, Y = hero.Y, Radius = 80 * stats.Area, Damage = (16 + 8 * Round) * SkillScale, Blow = "spell:dark" });
        }

        /// <summary>Half of his watch goes with him, which is the only way to leave the post without losing it all.</summary>
        private void Charge(double x, double y)
        {
            var hero = Hero;
            var watch = hero.Vigil;
            hero.Vigil = watch * .5;
            hero.HasPost = false;
            hero.CarriesPost = true;
            StartDash(new Dash { TimeLeft = ChargeLasts, SpeedX = x * ChargeSpeed, SpeedY = y * ChargeSpeed, Damage = ChargeDamage * SkillScale * (1 + 1.2 * watch) * Stronger });
        }

        private void JumpTo(double x, double y, double top = 10)
        {
            Say(HappeningKind.Vanished, Hero.X, Hero.Y);
            Hero.X = Geometry.Clamp(x, 10, Arena.Width - 10);
            Hero.Y = Geometry.Clamp(y, top, Arena.Height - 10);
        }

        /// <summary>The mage leaps, and the spell he held bursts where he lands.</summary>
        private void Leap(double x, double y, Stats stats)
        {
            var hero = Hero;
            JumpTo(hero.X + x * 95, hero.Y + y * 95);
            hero.SafeFor = .5;
            if (_loadout.Mods.Has("echo"))
                _later.Add(new Later { TimeLeft = .01, Kind = LaterKind.Blast, X = hero.X - x * 95, Y = hero.Y - y * 95, Radius = 52 * stats.Area, Damage = 36 * SkillScale, Blow = _loadout.Blow, Slows = true });
            var held = hero.Brewed;
            var radius = 52 * stats.Area * (1 + .85 * held);
            Blast(hero.X, hero.Y, radius, (27 + 3 * Round) * SkillScale * (1 + 2.4 * held) * Stronger, _loadout.Blow, 120);
            if (held < 1) return;
            foreach (var foe in FoesNear(hero.X, hero.Y, radius)) Freeze(foe, 1);
        }

        /// <summary>The ranger rolls out of the crowd and looses arrows all around.</summary>
        private void Roll(double x, double y, Stats stats)
        {
            StartDash(new Dash { TimeLeft = .24, SpeedX = x * 290, SpeedY = y * 290 });
            var arrows = 10 + _loadout.Mods["rollArrows"];
            for (var i = 0; i < arrows; i++) ShootArrow(i * 2 * Math.PI / arrows, 12 * SkillScale * Stronger, stats.Area, true);
        }

        /// <summary>The dwarf: the heavier the sack, the harder the ground is hit. Half of it falls off.</summary>
        private void SlamTheGround()
        {
            var hero = Hero;
            var scale = SkillScale * (1 + 1.1 * Burden);
            hero.Pack *= .5;
            hero.SafeFor = Math.Max(hero.SafeFor, .3);
            _later.Add(new Later { TimeLeft = .2, Kind = LaterKind.Quake, Damage = scale });
            if (_loadout.Mods.Has("aftershock")) _later.Add(new Later { TimeLeft = .7, Kind = LaterKind.Quake, Damage = scale * .7 });
        }

        private void Quake(double scale)
        {
            var hero = Hero;
            var stun = _loadout.Mods["stun"];
            var radius = 78 * (1 + .4 * stun) * Math.Sqrt(CurrentStats().Area);
            foreach (var hole in _holes)
                if (!hole.IsShut && AwayFromHero(hole.X, hole.Y) < radius + 8) Shut(hole);
            Signed("quake", () => Say(HappeningKind.Blast, hero.X, hero.Y, radius, 0, "crush"));
            hero.SafeFor = Math.Max(hero.SafeFor, .3);
            foreach (var foe in _foes)
            {
                if (AwayFromHero(foe.X, foe.Y) >= radius + foe.Radius) continue;
                HitFoe(foe, 42 * scale * Stronger, 200, AngleFromHero(foe));
                Stun(foe, 1.3 + stun);
            }
        }

        /// <summary>The samurai draws. All that the sheath has gathered goes into one cut.</summary>
        private void LightSlash(double x, double y)
        {
            var hero = Hero;
            var mods = _loadout.Mods;
            var spent = hero.Sheath * (mods.Has("charge") ? .6 : 1);
            hero.Sheath -= spent;
            hero.Drawn = spent;
            hero.DrawnAt = Time;
            var speed = (560 + mods["longcut"] * 160) * (1 + .45 * spent);
            _happenings.Add(new Happening { Kind = HappeningKind.Cut, X = hero.X, Y = hero.Y, Angle = Math.Atan2(y, x), Value = speed * .2, HalfArc = spent });
            StartDash(new Dash { TimeLeft = .2, SpeedX = x * speed, SpeedY = y * speed, Damage = (34 + 7 * Round) * SkillScale * (1 + 2.6 * spent) * Stronger, Cuts = true });
        }

        /// <summary>At the ball nobody knows who is who. There he takes the nearest, or his skill would give the host away.</summary>
        private bool IsBetterPrey(FoeBody foe, FoeBody than) =>
            Boss != null && Boss.IsHidden ? AwayFromHero(foe.X, foe.Y) < AwayFromHero(than.X, than.Y) : foe.Hp > than.Hp;

        /// <summary>The assassin appears behind the strongest of them.</summary>
        private void StepThroughTheShadow()
        {
            var hero = Hero;
            FoeBody? best = null;
            foreach (var foe in _foes)
                if (!foe.IsUnder && AwayFromHero(foe.X, foe.Y) < 200 && (best == null || IsBetterPrey(foe, best))) best = foe;
            if (best == null)
            {
                hero.SkillIn = .5;
                return;
            }
            var angle = AngleFromHero(best);
            JumpTo(best.X + Math.Cos(angle) * (best.Radius + 10), best.Y + Math.Sin(angle) * (best.Radius + 10), 12);
            hero.Face = Math.Cos(angle) < 0 ? 1 : -1;
            hero.SafeFor = .7 + _loadout.Mods["vanish"];
            HitFoe(best, (30 + 9 * Round) * SkillScale * Stronger, 40, angle + Math.PI);
            if (!best.Alive) hero.SkillIn *= .6;
        }

        private void BurstTheRune(Stats stats)
        {
            var damage = (24 + 6 * Round) * SkillScale * Stronger;
            var ice = _loadout.WeaponId == "frostblade";
            Blast(Hero.X, Hero.Y, 68 * stats.Area, damage, InnateBlow, 120, slows: ice);
            var runes = 6 + _loadout.Mods["runes"];
            for (var i = 0; i < runes; i++) ThrowBall(i * 2 * Math.PI / runes, 150, .7, 22 * stats.Area, damage * .6, InnateBlow, ice);
        }

        // ---------------------------------------------------------------- warlock

        /// <summary>Strength now, paid for later. While the pact holds, hungry skulls leave him. Pressed again, it is called in.</summary>
        private void SignThePact(Stats stats)
        {
            var hero = Hero;
            Owe(Stats.MaxHpOf(_loadout) * (.25 - _loadout.Mods["cheap"]));
            hero.PactFor = PactLasts + _loadout.Mods["pactT"];
            hero.GhostsIn = .2;
            Blast(hero.X, hero.Y, 60 * stats.Area, (16 + 5 * Round) * SkillScale, "cut", 90);
        }

        private bool CallsInTheDebt() => Who == "warlock" && Hero.PactFor > 0 && Hero.PactFor < PactLasts + _loadout.Mods["pactT"] - .5;

        private void CallInTheDebt()
        {
            var hero = Hero;
            var stats = CurrentStats();
            var debt = Math.Min(1, hero.Debt / stats.MaxHp);
            hero.PactFor = 0;
            hero.GhostsIn = null;
            Say(HappeningKind.Joined, hero.X, hero.Y, (66 + 62 * debt) * stats.Area);
            Blast(hero.X, hero.Y, (66 + 62 * debt) * stats.Area, Math.Max((22 + 10 * Round) * Stronger, stats.Damage * 1.4) * (1 + 2.6 * debt) * SkillScale, "spell:dark", 140);
            hero.Debt *= .5;
            if (hero.Debt < 1) hero.Debt = hero.Owed = 0;
        }

        private void SendGhosts(Stats stats, double dt)
        {
            var hero = Hero;
            if (hero.GhostsIn == null) return;
            if (hero.PactFor <= 0)
            {
                CallInTheDebt();
                return;
            }
            if ((hero.GhostsIn -= dt) > 0) return;
            hero.GhostsIn = .42;
            var debt = Math.Min(1, hero.Debt / stats.MaxHp);
            var near = FoesNear(hero.X, hero.Y, 270).OrderBy(foe => AwayFromHero(foe.X, foe.Y)).ToList();
            if (near.Count == 0) return;
            for (var i = 0; i < 1 + (debt > .25 ? 1 : 0) + (debt > .55 ? 1 : 0); i++)
            {
                var angle = _rng.Next() * 6.283;
                var skull = ThrowBall(angle, 120, 2.2, 20, Math.Max((5 + 2.6 * Round) * Stronger, stats.Damage * .3) * SkillScale, "spell:dark");
                skull.X += Math.Cos(angle) * 16;
                skull.Y += Math.Sin(angle) * 12 - 12;
                skull.IsSkull = true;
                skull.Hunts = near[i % near.Count];
            }
        }

        // ---------------------------------------------------------------- the rest

        private void HowlAtThem()
        {
            var hero = Hero;
            if (hero.WildFor > 0) hero.WildFor += 1.5;
            else Anger(30);
            Say(HappeningKind.Howl, hero.X, hero.Y, 140);
            foreach (var foe in _foes)
            {
                if (foe.IsUnder || AwayFromHero(foe.X, foe.Y) >= 140) continue;
                foe.SlowFor = 2.2;
                HitFoe(foe, (14 + 6 * Round) * SkillScale * Stronger, 90, AngleFromHero(foe));
            }
        }

        /// <summary>The paladin: all the marked are judged at once, wherever they stand.</summary>
        private void HallowTheGround(Stats stats)
        {
            var mods = _loadout.Mods;
            foreach (var foe in _foes)
            {
                if (!foe.Judged || !foe.Alive) continue;
                foe.Judged = false;
                Say(HappeningKind.Verdict, foe.X, foe.Y);
                Heal(1);
                HitFoe(foe, (18 + 8 * Round) * SkillScale * Stronger * (1 + mods["verdict"]), blow: "spell:light");
            }
            Lay(new Zone { Kind = ZoneKind.Holy, Big = true, X = Hero.X, Y = Hero.Y, Radius = 74 * stats.Area * (1 + mods["ground"]), TimeLeft = 6, Damage = (6 + 2.6 * Round) * SkillScale });
        }

        /// <summary>The druid: every bud bursts, and its petals come to him as a shield.</summary>
        private void GatherTheBuds(Stats stats)
        {
            var hero = Hero;
            var shield = .08;
            for (var i = 0; i < hero.Buds.Count; i++)   // whoever dies of it may leave a bud of his own, and that one counts too
            {
                var bud = hero.Buds[i];
                var ripe = bud.Ripeness;
                shield += .025 + .045 * ripe;
                Say(HappeningKind.Bloomed, bud.X, bud.Y, ripe);
                Blast(bud.X, bud.Y, 28 + 30 * ripe, Math.Max((8 + 5.5 * Round) * Stronger, stats.Damage * .8) * (.3 + 1.5 * ripe) * SkillScale, "spell:poison");
            }
            hero.Petals = Math.Min(10, 4 + hero.Buds.Count);
            hero.Buds.Clear();
            hero.Shell = Math.Max(hero.Shell, stats.MaxHp * Math.Min(.45, shield));
            hero.PetalsFor = 9;
            hero.PetalTick = 0;
            hero.PetalPower = SkillScale;
            Say(HappeningKind.Bloomed, hero.X, hero.Y, 1);
            foreach (var foe in FoesNear(hero.X, hero.Y, 110))
            {
                foe.SlowFor = 3;
                foe.VenomFor = 5;
                foe.VenomPower = foe.IsBoss ? .2 : .4;
                HitFoe(foe, (12 + 3.5 * Round) * SkillScale * Stronger, 10, AngleFromHero(foe));
            }
        }
    }
}
