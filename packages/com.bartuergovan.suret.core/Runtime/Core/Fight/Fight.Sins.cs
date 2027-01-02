using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>
    /// Twelve sins. Each hero has one: a power that grows while he does what he cannot resist, and that punishes him for it.
    /// </summary>
    public sealed partial class Fight
    {
        private const double FullFury = 100, WildLasts = 5;
        private const int LongestChain = 8, MostFaith = 6, MostBuds = 8;
        private const double PactLasts = 5;
        private const double BeatsPerSecond = 4.5;

        private readonly List<Plea> _pleas = new List<Plea>();
        private double _pleaAt = 6;
        /// <summary>An arrow that was not aimed, like those of the ranger's roll, hunts nobody.</summary>
        private bool _loose;

        public IReadOnlyList<Plea> Pleas => _pleas;

        private string Who => _loadout.HeroId;

        /// <summary>0 to 1: how heavy the dwarf's sack is.</summary>
        private double Burden => Who != "dwarf" ? 0 : Math.Min(1, Hero.Pack / (16 + 9 * Round));

        public double WildLastsFor => WildLasts + _loadout.Mods["wildT"];
        public bool Rotting { get; private set; }
        private double _spring;

        /// <summary>How full the sin is, 0 to 1, for the bar under the health. The battlemage has two, and this is the smaller.</summary>
        public double SinNow
        {
            get
            {
                var h = Hero;
                switch (Who)
                {
                    case "knight": return h.Vigil;
                    case "mage": return Math.Min(1, h.Brew);
                    case "ranger": return h.Focus;
                    case "dwarf": return Burden;
                    case "samurai": return h.Sheath;
                    case "assassin": return h.Chain / (double)LongestChain;
                    case "battlemage": return Math.Min(1, Math.Min(h.Steel, h.Rune) / .6);
                    case "warlock": return Math.Min(1, h.Debt / Now.MaxHp);
                    case "barbarian": return h.WildFor > 0 ? h.WildFor / WildLastsFor : h.Fury / FullFury;
                    case "paladin": return Math.Min(1, h.Guilty / 5.0);
                    case "priest": return h.Faith / (double)MostFaith;
                    default: return Math.Min(1, _spring / 5);
                }
            }
        }

        private void LiveWithTheSin(Stats stats, double dt)
        {
            switch (Who)
            {
                case "knight": KeepWatch(dt); break;
                case "ranger": LoseThePrey(dt); break;
                case "assassin": HoldTheChain(stats, dt); break;
                case "priest": HearPleas(stats, dt); break;
                case "druid": TendTheGarden(stats, dt); break;
                case "paladin": Hero.Guilty = _foes.FindAll(foe => foe.Judged && foe.Alive).Count; break;
                case "barbarian": CoolDown(dt); break;
                case "samurai": FillTheSheath(dt); break;
                case "warlock":
                    SendGhosts(stats, dt);
                    PayTheDebt(stats, dt);
                    break;
            }
        }

        /// <summary>What the sin makes of a blow. The blows of a second count only four or five times, or one wide blow would fill everything at once.</summary>
        private double AddTheSin(FoeBody foe, double damage)
        {
            var hero = Hero;
            var mods = _loadout.Mods;
            if (hero.Riposte)
            {
                hero.Riposte = false;
                damage *= 2 + mods["riposte"];
            }
            switch (Who)
            {
                case "assassin":
                    if (foe.Hp >= foe.MaxHp * .98) damage *= 2.2 + mods["ambush"];   // nobody saw it coming
                    if (hero.Chain > 0 && foe.IsBoss) hero.ChainFor = Math.Max(hero.ChainFor, 1.4);
                    return damage;
                case "ranger": return damage * Hunt(foe);
                case "paladin": return foe.Judged ? damage * ((foe.IsBoss ? 1.15 : 1.4) + mods["verdict"]) : damage;
                case "barbarian" when Beats():
                    if (hero.WildFor > 0) Heal(Stats.MaxHpOf(_loadout) * .004);
                    Anger(1.5);
                    return damage;
                case "warlock" when Beats():
                    Repay(Stats.MaxHpOf(_loadout) * .005 * (AwayFromHero(foe.X, foe.Y) < 95 ? 2 : 1) * (1 + mods["settle"]));
                    return damage;
                default: return damage;
            }
        }

        private bool Beats()
        {
            var hero = Hero;
            hero.BeatsLeft = Math.Min(BeatsPerSecond, hero.BeatsLeft + (Time - hero.BeatAt) * BeatsPerSecond);
            hero.BeatAt = Time;
            if (hero.BeatsLeft < 1) return false;
            hero.BeatsLeft--;
            return true;
        }

        /// <summary>A foe died.</summary>
        private void FeedTheSin(FoeBody foe)
        {
            var hero = Hero;
            if (Who == "druid" && !foe.IsTotem && hero.Buds.Count < MostBuds && _rng.Next() < .34)
                hero.Buds.Add(new Bud { X = Geometry.Clamp(foe.X, 14, Arena.Width - 14), Y = Geometry.Clamp(foe.Y, 20, Arena.Height - 14) });
            if (Who != "assassin") return;
            hero.Chain = Math.Min(LongestChain, hero.Chain + 1);
            hero.ChainFor = 3.75 - .28 * hero.Chain + _loadout.Mods["chainT"];
        }

        /// <summary>A blow went through the armor. Returns what is left of it for the health.</summary>
        private double FeelTheBlow(double taken)
        {
            var hero = Hero;
            var mods = _loadout.Mods;
            Anger(taken / Stats.MaxHpOf(_loadout) * 130);
            if (Who == "samurai" && hero.Sheath > 0)
            {
                if (hero.Sheath > .3) Say(HappeningKind.SinLost, hero.X, hero.Y);
                hero.Sheath *= mods.Has("calmBlade") ? .5 : 0;
            }
            if (Who != "warlock") return taken;
            var owed = taken * Math.Min(.85, .6 + mods["credit"]);
            Owe(owed);
            return taken - owed;
        }

        private bool SlipsAway()
        {
            var hero = Hero;
            var mods = _loadout.Mods;
            var slips = _loadout.Hero.Dodge + mods["dodge"];
            var wind = hero.Act == Act.Gust;
            if (slips == 0 && hero.SmokeFor <= 0 && !wind) return false;
            if (_rng.Next() >= (hero.SmokeFor > 0 ? .8 : Math.Min(.65, slips + (wind ? .5 : 0)))) return false;
            hero.SafeFor = .35;
            Say(HappeningKind.Dodged, hero.X, hero.Y);
            if (Who == "samurai")
            {
                hero.Riposte = true;
                hero.Sheath = Math.Min(1, hero.Sheath + .06);
            }
            if (mods.Has("dodgeHeal")) Heal(4);
            if (mods.Has("dodgeBoom")) Blast(hero.X, hero.Y, 58, 12 + 7 * Round, _loadout.Blow, 110);
            return true;
        }

        // ---------------------------------------------------------------- mage: curiosity

        /// <summary>The longer the button is held, the bigger the spell. Too long, and it bursts in his hand.</summary>
        private void BrewTheSpell(bool held, Stats stats, double dt)
        {
            var hero = Hero;
            if (hero.Brew <= 0) return;
            if (!held)
            {
                hero.Brewed = Math.Min(1, hero.Brew);
                hero.Brew = 0;
                hero.BigSpellAt = Time;
                hero.BigSpell = hero.Brewed;
                UseSkill(stats);
                hero.Brewed = 0;
                return;
            }
            var before = hero.Brew;
            hero.Brew += dt / 1.5 * (1 + _loadout.Mods["brew"]);
            if (hero.Brew >= 1 && before < 1) Say(HappeningKind.SinFull, hero.X, hero.Y);
            if (hero.Brew < 1.34 + _loadout.Mods["steady"] / 1.5) return;
            hero.Brew = 0;
            hero.SkillIn = stats.SkillCooldown;
            hero.Hp -= stats.MaxHp * .2;
            hero.HurtFor = .2;
            Say(HappeningKind.SinLost, hero.X, hero.Y);
            Blast(hero.X, hero.Y, 80, (20 + 8 * Round) * (1 + _loadout.Mods["dmg"]), "spell:fire", 160);
            Fall();
        }

        // ---------------------------------------------------------------- ranger: the hunt

        private double Hunt(FoeBody foe)
        {
            var hero = Hero;
            if (_loose) return 1;
            if (hero.Prey == null)
            {
                hero.Prey = foe;
                _happenings.Add(new Happening { Kind = HappeningKind.PreyChosen, X = foe.X, Y = foe.Y, Foe = foe });
            }
            if (hero.Prey != foe)
            {
                hero.Focus = Math.Max(0, hero.Focus - .07);
                return 1;
            }
            var harder = 1 + hero.Focus;
            hero.Focus = Math.Min(1, hero.Focus + .1 * (1 + _loadout.Mods["fixate"]));
            return harder;
        }

        private void LoseThePrey(double dt)
        {
            if (Hero.Prey != null && (!Hero.Prey.Alive || Hero.Prey.IsUnder)) Hero.Prey = null;
            if (Hero.Prey == null) Hero.Focus = Math.Max(0, Hero.Focus - .1 * dt);
        }

        // ---------------------------------------------------------------- samurai: the sheath

        private void FillTheSheath(double dt)
        {
            if (_foes.Count == 0 || Hero.Sheath >= 1) return;
            Hero.Sheath = Math.Min(1, Hero.Sheath + .11 * (1 + _loadout.Mods["sheath"]) * dt);
            if (Hero.Sheath >= 1) Say(HappeningKind.SinFull, Hero.X, Hero.Y);
        }

        // ---------------------------------------------------------------- assassin: the chain

        private void HoldTheChain(Stats stats, double dt)
        {
            var hero = Hero;
            if (hero.Chain <= 0 || (hero.ChainFor -= dt) > 0) return;
            var links = hero.Chain;
            hero.Chain = 0;
            if (links < 3) return;
            hero.Hp = Math.Max(1, hero.Hp - stats.MaxHp * .015 * links);
            hero.HurtFor = .2;
            Say(HappeningKind.SinLost, hero.X, hero.Y, links);
        }

        // ---------------------------------------------------------------- battlemage: two hands

        private void ChangeHands(bool close)
        {
            var hero = Hero;
            if (Who != "battlemage") return;
            var more = .16 * (1 + _loadout.Mods["weave"]);
            if (close)
            {
                hero.Rune = Math.Min(1, hero.Rune + more);
                hero.Steel = Math.Max(0, hero.Steel - .05);
            }
            else
            {
                hero.Steel = Math.Min(1, hero.Steel + more);
                hero.Rune = Math.Max(0, hero.Rune - .05);
            }
            if (hero.Steel < .6 || hero.Rune < .6) return;
            hero.Steel = hero.Rune = 0;
            hero.FlowFor = 4;
            var whole = Stats.MaxHpOf(_loadout);
            hero.Shell = Math.Min(whole * .3, hero.Shell + whole * .12);
            BreakHisBalance();
            Say(HappeningKind.Joined, hero.X, hero.Y);
            var now = CurrentStats();
            Blast(hero.X, hero.Y, 112 * now.Area, Math.Max((34 + 13 * Round) * (1 + _loadout.Mods["dmg"]), now.Damage * 2.6) * SkillScale, InnateBlow, 150);
        }

        // ---------------------------------------------------------------- warlock: debt

        private void Owe(double amount)
        {
            Hero.Debt += amount;
            Hero.Owed = Math.Max(Hero.Owed, Hero.Debt);
        }

        private void Repay(double amount)
        {
            var hero = Hero;
            if (hero.Debt <= 0) return;
            hero.Debt -= amount;
            if (hero.Debt > 0) return;
            hero.Debt = 0;
            if (_loadout.Mods.Has("debtBoom") && hero.Owed >= Stats.MaxHpOf(_loadout) * .2)
                _later.Add(new Later { TimeLeft = .01, Kind = LaterKind.Blast, X = hero.X, Y = hero.Y, Radius = 85, Damage = (22 + 10 * Round) * (1 + _loadout.Mods["dmg"]), Blow = "spell:dark" });
            hero.Owed = 0;
            Say(HappeningKind.SinSpent, hero.X, hero.Y);
        }

        private void PayTheDebt(Stats stats, double dt)
        {
            var hero = Hero;
            if (hero.Debt <= 0) return;
            var paid = Math.Min(hero.Debt, (hero.Debt * .13 + stats.MaxHp * .005) * dt);
            hero.Debt -= paid;
            hero.Hp -= paid;
            if (hero.Debt < .05) hero.Debt = hero.Owed = 0;
            Fall();
        }

        // ---------------------------------------------------------------- barbarian: rage

        private void Anger(double amount)
        {
            var hero = Hero;
            if (Who != "barbarian" || hero.WildFor > 0 || hero.Dead) return;
            hero.ColdFor = 0;
            hero.Fury = Math.Min(FullFury, hero.Fury + amount * (1 + _loadout.Mods["furyGain"]) * (hero.Hp < Stats.MaxHpOf(_loadout) * .5 ? 1.6 : 1));
            if (hero.Fury < FullFury) return;
            hero.WildFor = WildLastsFor;
            Say(HappeningKind.SinFull, hero.X, hero.Y);
        }

        private void CoolDown(double dt)
        {
            var hero = Hero;
            if (hero.WildFor > 0)
            {
                if ((hero.WildFor -= dt) > 0) return;
                hero.Fury = 0;
                Say(HappeningKind.SinSpent, hero.X, hero.Y);
                return;
            }
            hero.ColdFor += dt;
            if (hero.ColdFor > 2.5) hero.Fury = Math.Max(0, hero.Fury - 7 * dt);
        }

        // ---------------------------------------------------------------- paladin: judgment

        private void Judge(FoeBody? foe)
        {
            if (foe == null || foe.Judged || !foe.Alive) return;
            foreach (var other in _foes)
            {
                if (other != foe && (foe.IsBoss || !other.Alive || other.IsUnder || Geometry.Distance(other.X, other.Y, foe.X, foe.Y) >= 34)) continue;
                other.Judged = true;
                _happenings.Add(new Happening { Kind = HappeningKind.Judged, X = other.X, Y = other.Y, Foe = other });
            }
        }

        // ---------------------------------------------------------------- priest: the savior

        private void HearPleas(Stats stats, double dt)
        {
            var hero = Hero;
            if (Time > _pleaAt && Time < Length - 9)
            {
                _pleaAt = Time + 12;
                for (var i = 0; i < 30; i++)
                {
                    var angle = _rng.Next() * 6.283;
                    var away = 100 + _rng.Next() * 90;
                    var plea = new Plea { X = hero.X + Math.Cos(angle) * away, Y = hero.Y + Math.Sin(angle) * away, Lasts = 9 + _loadout.Mods["call"] };
                    plea.TimeLeft = plea.Lasts;
                    if (plea.X < 30 || plea.X > Arena.Width - 30 || plea.Y < 40 || plea.Y > Arena.Height - 30 || Arena.IsLava(plea.X, plea.Y) || !Arena.IsFree(plea.X, plea.Y, 16)) continue;
                    _pleas.Add(plea);
                    Say(HappeningKind.PleaCame, plea.X, plea.Y);
                    foreach (var side in new[] { -24, 24 })   // whoever asks for help is not alone
                        _arrivals.Add(new Arrival { Kind = "goblin", X = Geometry.Clamp(plea.X + side, 10, Arena.Width - 10), Y = plea.Y, TimeLeft = .8 });
                    break;
                }
            }
            foreach (var plea in _pleas)
            {
                plea.TimeLeft -= dt;
                if (AwayFromHero(plea.X, plea.Y) < 26 && (plea.Heard += dt) >= Plea.Takes)
                {
                    plea.TimeLeft = 0;
                    hero.Faith = Math.Min(MostFaith, hero.Faith + 1);
                    Heal(stats.MaxHp * .1);
                    Blast(plea.X, plea.Y, 82, 18 + 8 * Round, "spell:light", 120);
                    Say(HappeningKind.PleaHeard, plea.X, plea.Y);
                    continue;
                }
                if (plea.TimeLeft > 0) continue;
                hero.Faith = Math.Max(0, hero.Faith - 2);
                Say(HappeningKind.PleaLost, plea.X, plea.Y);
            }
            _pleas.RemoveAll(plea => plea.TimeLeft <= 0);
        }

        // ---------------------------------------------------------------- druid: spring

        private void TendTheGarden(Stats stats, double dt)
        {
            var hero = Hero;
            TurnPetals(stats, dt);
            if (_foes.Count > 0 && (hero.SowIn -= dt) <= 0)
            {
                hero.SowIn = 4;
                for (var i = 0; i < 12 && hero.Buds.Count < MostBuds; i++)
                {
                    var angle = _rng.Next() * 6.283;
                    var away = 45 + _rng.Next() * 75;
                    var x = Geometry.Clamp(hero.X + Math.Cos(angle) * away, 24, Arena.Width - 24);
                    var y = Geometry.Clamp(hero.Y + Math.Sin(angle) * away, 50, Arena.Height - 24);
                    if (Arena.IsLava(x, y) || !Arena.IsFree(x, y, 10)) continue;
                    hero.Buds.Add(new Bud { X = x, Y = y });
                    break;
                }
            }
            Rotting = false;
            _spring = 0;
            foreach (var bud in hero.Buds)
            {
                bud.Age += dt * (1 + _loadout.Mods["ripen"]);
                if (bud.Ripeness >= 1 && bud.Age <= Bud.Turns && AwayFromHero(bud.X, bud.Y) < 18)
                {
                    bud.Gone = true;
                    Heal(stats.MaxHp * .05);
                    Say(HappeningKind.Bloomed, bud.X, bud.Y, .5);
                    continue;
                }
                _spring += bud.Ripeness;
                if (bud.Age > Bud.Turns) Rotting = true;
                if (bud.Age <= Bud.Rots) continue;
                bud.Gone = true;
                if (Boss?.Kind == "cleaner" && Boss.Alive)   // here rot is of use
                {
                    Soil(Boss, bud.X, bud.Y, .34);
                    continue;
                }
                hero.Hp = Math.Max(1, hero.Hp - stats.MaxHp * .04);
                hero.HurtFor = .2;
                _patches.Add(new Patch { Kind = PatchKind.Spores, X = bud.X, Y = bud.Y, Radius = 24, TimeLeft = 3 });
                Say(HappeningKind.SinLost, bud.X, bud.Y);
            }
            hero.Buds.RemoveAll(bud => bud.Gone);
        }

        /// <summary>They turn around him as long as the shield holds, then fly apart.</summary>
        private void TurnPetals(Stats stats, double dt)
        {
            var hero = Hero;
            if (hero.Petals == 0) return;
            hero.PetalsFor -= dt;
            var scale = 1 + _loadout.Mods["dmg"];
            if (hero.PetalsFor <= 0 || hero.Shell <= 0)
            {
                var petals = hero.Petals;
                hero.Petals = 0;
                hero.Shell *= .5;
                Say(HappeningKind.Bloomed, hero.X, hero.Y, 1.4);
                Blast(hero.X, hero.Y, 78 * stats.Area, Math.Max((14 + 6 * Round) * scale, stats.Damage) * (.5 + .13 * petals) * hero.PetalPower, "spell:poison", 130);
                return;
            }
            if ((hero.PetalTick -= dt) > 0) return;
            hero.PetalTick = .4;
            foreach (var foe in FoesNear(hero.X, hero.Y, 46))
                HitFoe(foe, Math.Max((3 + 1.5 * Round) * scale, stats.Damage * .2) * (.4 + .09 * hero.Petals) * hero.PetalPower, blow: "spell:poison");
        }
    }
}
