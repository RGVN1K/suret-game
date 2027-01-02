using System;
using System.Linq;

namespace Suret.Core
{
    /// <summary>Thirty-six second skills, one for each road of each tree.</summary>
    public sealed partial class Fight
    {
        private const double WhirlReach = 66, WhirlEvery = .27;

        private void UseSecond()
        {
            var falls = _later.Count;
            Signed(_second!.Id, DoTheSecond);
            for (; falls < _later.Count; falls++)
            {
                var later = _later[falls];
                later.Skill = _second.Id;
                if (later.Kind == LaterKind.Blast) _happenings.Add(new Happening { Kind = HappeningKind.FallsSoon, X = later.X, Y = later.Y, Value = later.Radius, Width = later.TimeLeft, Skill = later.Skill });
            }
        }

        private void DoTheSecond()
        {
            var hero = Hero;
            var scale = SkillScale * Stronger;
            double Grows(double from, double each) => (from + each * Round) * scale;
            var whole = Stats.MaxHpOf(_loadout);
            hero.SecondIn = SecondRests!.Value;
            var aim = Pointer();
            Say(HappeningKind.SecondUsed, hero.X, hero.Y, 0, aim, _second!.Id);
            switch (_second.Id)
            {
                case "wall": Busy(Act.Wall, 3.5, Grows(10, 6)); break;
                case "whirl": Busy(Act.Whirl, 2.4, Grows(11, 4)); break;
                case "spear": ThrowLine(aim, 260, 11, Grows(34, 13), "spell:light"); break;

                case "firewall": RaiseFire(aim, Grows(6, 2.6)); break;
                case "freeze":
                    Say(HappeningKind.Blast, hero.X, hero.Y, 115, 0, "ice");
                    foreach (var foe in FoesNear(hero.X, hero.Y, 115))
                    {
                        HitFoe(foe, Grows(14, 5), 20, AngleFromHero(foe), "spell:ice");
                        foe.NumbAgainAt = 0;
                        Freeze(foe, 1.6);
                    }
                    break;
                case "flood":
                    for (var i = 0; i < 12; i++) _later.Add(new Later { TimeLeft = .09 * i, Kind = LaterKind.Spell, Angle = aim + (_rng.Next() - .5) * .9, Damage = Grows(12, 4.2) });
                    break;

                case "sharpshot": ThrowLine(aim, 330, 8, Grows(48, 18), "pierce"); break;
                case "gust": Busy(Act.Gust, 3, 0); break;
                case "arrowrain": RainArrows(aim, Grows(15, 5.5)); break;

                case "boulder":
                    March(aim, 8, 30, 27, Grows(20, 8), "crush", .8);
                    break;
                case "bloodfrenzy":
                    hero.FrenzyFor = 5;
                    hero.KillRush = 5;
                    hero.KillRushFor = 5;
                    break;
                case "keg":
                    var (kegX, kegY) = Spot(aim, 150);
                    Lay(new Zone { Kind = ZoneKind.Keg, X = kegX, Y = kegY, Radius = 95, TimeLeft = 1.8, Damage = Grows(48, 18) });
                    break;

                case "parry": Busy(Act.Parry, 1.6, Grows(60, 22)); break;
                case "draw":
                    Busy(Act.Draw, .45, Grows(58, 21));
                    hero.ActAngle = aim;
                    break;
                case "spirits": SendSpirits(Grows(26, 10)); break;

                case "smoke": Lay(new Zone { Kind = ZoneKind.Smoke, X = hero.X, Y = hero.Y, Radius = 78, TimeLeft = 4 }); break;
                case "blades":
                    for (var i = 0; i < 9; i++)
                        _shots.Add(new Shot
                        {
                            Kind = ShotKind.Arrow, X = hero.X, Y = hero.Y, FromX = hero.X, FromY = hero.Y, SpeedX = Math.Cos(aim + (i - 4) * .12) * 290, SpeedY = Math.Sin(aim + (i - 4) * .12) * 290,
                            TimeLeft = .7, Damage = Grows(17, 6.5), FoesLeft = 2, Blow = "stab",
                        });
                    break;
                case "toxin":
                    var (toxinX, toxinY) = Spot(aim, 170);
                    Lay(new Zone { Kind = ZoneKind.Toxin, Big = true, X = toxinX, Y = toxinY, Radius = 62 * CurrentStats().Area, TimeLeft = 6, Damage = Grows(6, 2.8) });
                    break;

                case "dome":
                    Busy(Act.Dome, 5, 0);
                    hero.Shell = Math.Max(hero.Shell, whole * .25);
                    break;
                case "beamcut": CutThrough(aim, Grows(24, 9), Grows(26, 10)); break;
                case "runerain":
                    var (rainX, rainY) = Spot(aim, 190);
                    for (var i = 0; i < 6; i++)
                        _later.Add(new Later { TimeLeft = .2 + .14 * i, Kind = LaterKind.Blast, X = rainX + (_rng.Next() - .5) * 90, Y = rainY + (_rng.Next() - .5) * 70, Radius = 36, Damage = Grows(20, 7.5), Blow = "spell:fire" });
                    break;

                case "bloodspear":
                    Owe(whole * .08);
                    Heal(whole * .04 * Math.Min(6, ThrowLine(aim, 230, 12, Grows(40, 15), "spell:dark")));
                    break;
                case "handover":
                    var debt = hero.Debt;
                    hero.Debt = hero.Owed = 0;
                    foreach (var foe in FoesNear(hero.X, hero.Y, 120)) HitFoe(foe, Grows(16, 6) + 2 * debt, 40, AngleFromHero(foe), "spell:dark");
                    break;
                case "drain": Busy(Act.Drain, 4, Grows(7, 3)); break;

                case "leap":
                    var (leapX, leapY) = Spot(aim, 140);
                    JumpTo(leapX, leapY);
                    hero.SafeFor = .5;
                    Say(HappeningKind.Blast, hero.X, hero.Y, 66, 0, "crush");
                    foreach (var foe in FoesNear(hero.X, hero.Y, 66))
                    {
                        HitFoe(foe, Grows(30, 11), 130, AngleFromHero(foe), "reap");
                        Anger(3);
                    }
                    break;
                case "roar":
                    Say(HappeningKind.Howl, hero.X, hero.Y, 115);
                    foreach (var foe in FoesNear(hero.X, hero.Y, 115))
                    {
                        HitFoe(foe, Grows(12, 5), 120, AngleFromHero(foe), "crush");
                        foe.NumbAgainAt = 0;
                        Numb(foe, 1.3);
                    }
                    hero.Shell = Math.Max(hero.Shell, whole * .25);
                    break;
                case "axes":
                    var late = 0;
                    foreach (var foe in Strongest(300).Take(5)) _later.Add(new Later { TimeLeft = .12 + .12 * late++, Kind = LaterKind.Dive, Foe = foe, Damage = Grows(32, 12) });
                    break;

                case "oath":
                    hero.SafeFor = 2;
                    Heal(whole * .15);
                    break;
                case "sunhammer": March(aim, 5, 38, 34, Grows(24, 9.5), "spell:light"); break;
                case "column":
                    var (columnX, columnY) = Spot(aim, 200);
                    Lay(new Zone { Kind = ZoneKind.Omen, X = columnX, Y = columnY, Radius = 74, TimeLeft = .9 });
                    _later.Add(new Later { TimeLeft = .9, Kind = LaterKind.Blast, X = columnX, Y = columnY, Radius = 74, Damage = Grows(56, 21), Blow = "spell:light", Glows = true });
                    break;

                case "holyshield": hero.Shell = Math.Max(hero.Shell, whole * .45); break;
                case "judgment": StrikeTheStrongest(Grows(75, 28)); break;
                case "lightring":
                    Blast(hero.X, hero.Y, 100, Grows(16, 6), "spell:light", 260);
                    Lay(new Zone { Kind = ZoneKind.Holy, Big = true, X = hero.X, Y = hero.Y, Radius = 52, TimeLeft = 5, Damage = Grows(4, 1.8) });
                    break;

                case "sleep":
                    Busy(Act.Sleep, 2, 0);
                    hero.SafeFor = 2.1;
                    break;
                case "hunt":
                    var (huntX, huntY) = Spot(aim, 150);
                    JumpTo(huntX, huntY);
                    hero.SafeFor = .5;
                    Say(HappeningKind.Blast, hero.X, hero.Y, 58, 0, "crush");
                    foreach (var foe in FoesNear(hero.X, hero.Y, 58))
                    {
                        HitFoe(foe, Grows(24, 9), 40, AngleFromHero(foe), "cut");
                        Bleed(foe, Grows(24, 9) * .1);
                    }
                    break;
                case "roots":
                    var (rootsX, rootsY) = Spot(aim, 190);
                    Say(HappeningKind.Blast, rootsX, rootsY, 85, 0, "spell:poison");
                    foreach (var foe in FoesNear(rootsX, rootsY, 85))
                    {
                        HitFoe(foe, Grows(14, 5.5), blow: "spell:poison");
                        foe.NumbAgainAt = 0;
                        Numb(foe, 2.2);
                    }
                    break;
                default: throw new InvalidOperationException("No such skill: " + _second.Id);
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
            hero.SmokeFor -= dt;
            if (hero.Act == Act.None) return;
            hero.ActFor -= dt;
            hero.ActTick -= dt;
            switch (hero.Act)
            {
                case Act.Whirl when hero.ActTick <= 0:
                    hero.ActTick = WhirlEvery;
                    var reach = WhirlReach * stats.Area;
                    _happenings.Add(new Happening { Kind = HappeningKind.Swing, X = hero.X, Y = hero.Y, Angle = Time * 9, Value = reach, HalfArc = 2.2 });
                    foreach (var foe in FoesNear(hero.X, hero.Y, reach)) HitFoe(foe, hero.ActDamage, 55, AngleFromHero(foe), "reap");
                    break;
                case Act.Drain when hero.ActTick <= 0:
                    hero.ActTick = .4;
                    var near = FoesNear(hero.X, hero.Y, 92 * stats.Area);
                    foreach (var foe in near)
                    {
                        _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = foe.X, Y = foe.Y, ToX = hero.X, ToY = hero.Y, Blow = "bleed" });
                        HitFoe(foe, hero.ActDamage, blow: "spell:dark");
                    }
                    Heal(Math.Min(6, near.Count) * .9);
                    break;
                case Act.Sleep: Heal(stats.MaxHp * .35 * dt / 2); break;
                case Act.Dome:
                    foreach (var shot in _foeShots)
                        if (AwayFromHero(shot.X, shot.Y) < 62) shot.TimeLeft = 0;
                    foreach (var foe in FoesNear(hero.X, hero.Y, 62)) foe.SlowFor = Math.Max(foe.SlowFor, .2);
                    break;
            }
            if (hero.ActFor > 0) return;
            var ended = hero.Act;
            hero.Act = Act.None;
            if (ended == Act.Draw) Signed("draw", () => ThrowLine(_aim ?? hero.ActAngle, 250, 13, hero.ActDamage, "cut", 60, foe => Bleed(foe, hero.ActDamage * .05)));
        }

        /// <summary>He waited for this blow.</summary>
        private void Parry()
        {
            var hero = Hero;
            var damage = hero.ActDamage;
            hero.Act = Act.None;
            hero.SafeFor = .8;
            Say(HappeningKind.Blocked, hero.X, hero.Y);
            foreach (var foe in FoesNear(hero.X, hero.Y, 82)) HitFoe(foe, damage, 140, AngleFromHero(foe), "cut");
            _happenings.Add(new Happening { Kind = HappeningKind.Swing, X = hero.X, Y = hero.Y, Value = 82, HalfArc = Math.PI });
        }

        private static void Bleed(FoeBody foe, double damage)
        {
            foe.BleedFor = 3;
            foe.BleedLeft = 5;
            foe.BleedDamage = Math.Max(foe.BleedDamage, damage);
        }

        private (double X, double Y) Ahead(double angle, double away) =>
            (Geometry.Clamp(Hero.X + Math.Cos(angle) * away, 10, Arena.Width - 10), Geometry.Clamp(Hero.Y + Math.Sin(angle) * away, 10, Arena.Height - 10));

        /// <summary>Where a skill falls: under the mouse, but not further than it reaches. Without a mouse, on the nearest foe.</summary>
        private (double X, double Y) Spot(double angle, double most)
        {
            if (_aim != null) return Ahead(angle, Math.Min(most, _aimAt));
            var foe = NearestFoe(Hero.X, Hero.Y, most, null);
            return foe != null ? (foe.X, foe.Y) : Ahead(angle, Math.Min(80, most));
        }

        private IOrderedEnumerable<FoeBody> Strongest(double reach) => FoesNear(Hero.X, Hero.Y, reach).OrderByDescending(foe => foe.Hp);

        /// <summary>Blasts that walk away from the hero, one step after the other.</summary>
        private void March(double angle, int steps, double length, double radius, double damage, string blow, double numbs = 0)
        {
            for (var i = 1; i <= steps; i++)
            {
                var (x, y) = Ahead(angle, i * length);
                _later.Add(new Later { TimeLeft = .08 * i, Kind = LaterKind.Blast, X = x, Y = y, Radius = radius, Damage = damage, Blow = blow, Numbs = numbs });
            }
        }

        private void RaiseFire(double aim, double damage)
        {
            var (x, y) = Ahead(aim, 75);
            for (var i = -2; i <= 2; i++)
                Lay(new Zone
                {
                    Kind = ZoneKind.Fire, X = Geometry.Clamp(x - Math.Sin(aim) * i * 27, 8, Arena.Width - 8), Y = Geometry.Clamp(y + Math.Cos(aim) * i * 27, 8, Arena.Height - 8),
                    Radius = 21, TimeLeft = 5, Damage = damage,
                });
        }

        private void RainArrows(double aim, double damage)
        {
            var (x, y) = Spot(aim, 210);
            Lay(new Zone { Kind = ZoneKind.Omen, X = x, Y = y, Radius = 62, TimeLeft = 2.1 });
            for (var i = 0; i < 14; i++)
                _later.Add(new Later { TimeLeft = .35 + .12 * i, Kind = LaterKind.Rain, X = x + (_rng.Next() - .5) * 100, Y = y + (_rng.Next() - .5) * 80, Damage = damage });
        }

        private void SendSpirits(double damage)
        {
            var near = FoesNear(Hero.X, Hero.Y, 230).OrderBy(foe => AwayFromHero(foe.X, foe.Y)).ToList();
            for (var i = 0; i < 6 && near.Count > 0; i++)
            {
                var foe = near[i % near.Count];
                _happenings.Add(new Happening { Kind = HappeningKind.Cut, X = foe.X - 60 * Math.Cos(i), Y = foe.Y - 60 * Math.Sin(i), Angle = i, Value = 90 });
                HitFoe(foe, damage, 30, AngleFromHero(foe), "stab");
            }
        }

        private void CutThrough(double aim, double onTheWay, double whereHeLands)
        {
            var (x, y) = Spot(aim, 130);
            ThrowLine(aim, AwayFromHero(x, y) + 20, 12, onTheWay, "cut");
            JumpTo(x, y);
            Hero.SafeFor = .5;
            Blast(Hero.X, Hero.Y, 62 * CurrentStats().Area, whereHeLands, "spell:light", 120);
        }

        private void StrikeTheStrongest(double damage)
        {
            var foe = Strongest(240).FirstOrDefault();
            if (foe == null)
            {
                Hero.SecondIn = .5;
                return;
            }
            _happenings.Add(new Happening { Kind = HappeningKind.Bolt, X = foe.X + 14, Y = -5, ToX = foe.X, ToY = foe.Y, Blow = "light" });
            foe.GlowFor = 5;
            foe.GlowPower = .3;
            HitFoe(foe, damage, 30, 0, "spell:light");
        }
    }
}
