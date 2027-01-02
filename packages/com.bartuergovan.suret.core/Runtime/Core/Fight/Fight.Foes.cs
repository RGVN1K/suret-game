using System;

namespace Suret.Core
{
    /// <summary>What each kind of foe does with its time. Every danger shows itself first: a crouch, a line, a hiss.</summary>
    public sealed partial class Fight
    {
        private const double TotemCallsEvery = 5.5;

        /// <summary>Where a foe wants to go in this step, and how fast.</summary>
        private struct Intent
        {
            public double X, Y;
            public double Speed;

            public void Toward(FoeBody foe, double x, double y)
            {
                var distance = Geometry.Distance(x, y, foe.X, foe.Y);
                if (distance < 4)
                {
                    Speed = 0;
                    return;
                }
                X = (x - foe.X) / distance;
                Y = (y - foe.Y) / distance;
            }
        }

        private void MoveFoes(double dt)
        {
            _crowd.Fill(_foes);
            foreach (var foe in _foes)
            {
                if (!foe.Alive || !Suffer(foe, dt)) continue;
                if (foe.IsTotem)
                {
                    CallGoblins(foe, dt);
                    continue;
                }

                // In "guard" some of them care more about the fire than about the hero.
                var elsewhere = foe.HuntsTheFire && Goal.Hp > 0 && AwayFromHero(foe.X, foe.Y) > 60;
                var targetX = elsewhere ? Goal.X : Hero.X;
                var targetY = elsewhere ? Goal.Y : Hero.Y;
                if (!foe.IsBoss && BaitFor(foe) is Zone bait)
                {
                    elsewhere = true;   // anything but the hero
                    targetX = bait.X;
                    targetY = bait.Y;
                }
                var distance = Geometry.Distance(foe.X, foe.Y, targetX, targetY);
                if (distance == 0) distance = 1;
                var intent = new Intent { X = (targetX - foe.X) / distance, Y = (targetY - foe.Y) / distance, Speed = SpeedOf(foe) };

                if (foe.Kind == "shield") TurnShield(foe, intent, dt);
                switch (foe.Kind)
                {
                    case "bomber":
                        if (!BurnFuse(foe, distance, dt)) continue;
                        if (foe.FuseFor > 0 && _fuseHeld) intent.Speed = 0;
                        break;
                    case "archer": DrawBow(foe, ref intent, distance, !elsewhere, dt); break;
                    case "ram": AimCharge(foe, intent, distance, dt); break;
                    case "gargoyle": TurnToStone(foe, ref intent, distance, dt); break;
                    case "digger": Dig(foe, ref intent, distance, dt); break;
                    case "shaman": HealTheOthers(foe, ref intent, distance, dt); break;
                    case "wraith" when distance < 120: intent.Speed *= distance < 95 ? -.6 : 0; break;   // keeps its distance
                }
                ScorchFoe(foe, dt);
                ShootAt(foe, intent, distance, dt);
                if (foe.Kind == "wolf" && foe.RushFor <= 0 && foe.WaitFor <= 0) Crouch(foe, distance, dt);
                if (foe.Rages && foe.Hp < foe.MaxHp * .45) intent.Speed *= 1.75;
                if (foe.Flank is double flank && foe.RestFor > 0 && foe.RushFor <= 0 && foe.WaitFor <= 0 && !elsewhere)
                {
                    var angle = flank + Time * .55;
                    intent.Speed *= 1.35;
                    intent.Toward(foe, Geometry.Clamp(targetX + Math.Cos(angle) * 74, 8, Arena.Width - 8), Geometry.Clamp(targetY + Math.Sin(angle) * 74, 8, Arena.Height - 8));
                }
                if (foe.Kind == "ghoul" && foe.StunFor <= 0) Feed(foe, ref intent, dt);
                WalkInSquad(foe, ref intent, targetX, targetY, distance, elsewhere);

                if (foe.IsBoss) intent.Speed *= LeadBoss(foe, intent, distance, dt);

                if (foe.StunFor > 0)
                {
                    foe.StunFor -= dt;
                    intent.Speed = 0;
                    if (foe.ShootIn != 0) foe.ShootIn = Math.Max(foe.ShootIn, .4);
                }
                else if (foe.WaitFor > 0)
                {
                    foe.WaitFor -= dt;
                    intent.Speed = 0;
                    if (foe.WaitFor <= 0 && foe.Jumps) Leap(foe, intent);
                }
                if (foe.IsBoss) MoveBoss(foe, intent, dt);
                else Move(foe, intent, dt);
                if (foe.Kind != "bomber" && !foe.IsStone && !foe.IsUnder && AwayFromHero(foe.X, foe.Y) < foe.Radius + 6) HurtHero(foe.Damage, foe);
            }
        }

        private double SpeedOf(FoeBody foe)
        {
            var ground = Arena.Wades(foe) ? .68 : 1;
            foe.LampFor -= StepTime;
            var slowed = Math.Min(foe.SlowFor > 0 ? .5 : foe.LampFor > 0 ? .65 : 1, foe.VenomFor > 0 ? 1 - (foe.VenomPower == 0 ? .3 : foe.VenomPower) : 1);
            return foe.Speed * ground * slowed * (1 - Math.Min(.4, _loadout.Mods["chill"]));
        }

        private void Move(FoeBody foe, Intent intent, double dt)
        {
            var charges = false;
            if (foe.RushFor > 0)
            {
                foe.RushFor -= dt;
                intent.Speed *= foe.Kind == "wolf" ? 4.4 : foe.Kind == "ram" ? 8 : 3;
                charges = foe.RushFor > 0 && (foe.Kind == "wolf" || foe.Kind == "ram");
            }
            var x = charges ? foe.RushX : intent.X;
            var y = charges ? foe.RushY : intent.Y;
            var (apartX, apartY) = _crowd.PushApart(foe);
            if (foe.Flies)   // a piece of a keeper on its way back
            {
                foe.X = Geometry.Clamp(foe.X + foe.FlyX * dt, foe.Radius, Arena.Width - foe.Radius);
                foe.Y = Geometry.Clamp(foe.Y + foe.FlyY * dt, BossTop, Arena.Height - foe.Radius);
                intent.Speed = 0;
            }
            foe.X = Geometry.Clamp(foe.X + (x * intent.Speed + foe.PushX + apartX * 7) * dt, 5, Arena.Width - 5);
            foe.Y = Geometry.Clamp(foe.Y + (y * intent.Speed + foe.PushY + apartY * 7) * dt, 5, Arena.Height - 5);
            if (foe.Kind != "wraith" && !foe.IsUnder && Arena.PushOut(ref foe.X, ref foe.Y, foe.Radius * .8, out var normalX, out var normalY))
            {
                if (foe.Kind == "ram" && foe.RushFor > 0)
                {
                    foe.RushFor = 0;   // ran into a wall: the best moment to strike it
                    Stun(foe, 1.8);
                    Say(HappeningKind.Blast, foe.X - normalX * foe.Radius, foe.Y - normalY * foe.Radius, 26, 0, "crush");
                }
                else
                {
                    var side = normalX * intent.Y - normalY * intent.X > 0 ? 1 : -1;   // slide around the house on the shorter side
                    foe.X -= normalY * side * intent.Speed * dt;
                    foe.Y += normalX * side * intent.Speed * dt;
                }
            }
            var fade = 1 - Math.Min(1, 8 * dt);
            foe.PushX *= fade;
            foe.PushY *= fade;
        }

        /// <summary>Under the ground it is quick and safe. It rises right below the hero, and then it has to walk like everyone else.</summary>
        private void Dig(FoeBody foe, ref Intent intent, double distance, double dt)
        {
            if (!foe.IsUnder)
            {
                intent.Speed *= .45;
                if ((foe.StaysUpFor -= dt) <= 0 && foe.StunFor <= 0) foe.IsUnder = true;
            }
            else if (foe.RisesFor > 0)
            {
                intent.Speed = 0;
                if ((foe.RisesFor -= dt) > 0) return;
                foe.IsUnder = false;
                foe.StaysUpFor = 3.4;
            }
            else if (distance < 20)
            {
                foe.RisesFor = .6;
                Threaten(foe.X, foe.Y, 27, .6, foe.Damage, FallKind.Dig);
            }
        }

        /// <summary>Weak alone, but everyone around it gets a third of their health back again and again. Kill it first.</summary>
        private void HealTheOthers(FoeBody shaman, ref Intent intent, double distance, double dt)
        {
            const double reach = 85;
            if (distance < 130) intent.Speed *= distance < 100 ? -.7 : 0;
            if (shaman.StunFor > 0 || (shaman.CastIn -= dt) > 0) return;
            shaman.CastIn = 3.6;
            Say(HappeningKind.HealedFoes, shaman.X, shaman.Y, reach);
            foreach (var foe in _foes)
                if (!foe.IsBoss && foe != shaman && Geometry.Distance(foe.X, foe.Y, shaman.X, shaman.Y) < reach)
                    foe.Hp = Math.Min(foe.MaxHp, foe.Hp + foe.MaxHp * .3);
        }

        /// <summary>Shields walk shoulder to shoulder, healers and shades hide behind them.</summary>
        private void WalkInSquad(FoeBody foe, ref Intent intent, double targetX, double targetY, double distance, bool elsewhere)
        {
            if (foe.Kind == "shield" && foe.Rank is int rank && rank != 0 && distance > 60)
            {
                var across = Math.Atan2(intent.Y, intent.X) + Math.PI / 2;
                intent.Toward(foe, targetX + Math.Cos(across) * rank * 30, targetY + Math.Sin(across) * rank * 30);
            }
            if (elsewhere || foe.Kind != "shaman" && !(foe.Kind == "wraith" && foe.Rank != null)) return;
            FoeBody? shield = null;
            var closest = 210.0;
            foreach (var other in _foes)
            {
                if (other.Kind != "shield" || !other.Alive) continue;
                var away = Geometry.Distance(other.X, other.Y, foe.X, foe.Y);
                if (away >= closest) continue;
                closest = away;
                shield = other;
            }
            if (shield == null) return;
            var behind = AngleFromHero(shield);
            intent.Speed = foe.Speed * 1.15 * (foe.SlowFor > 0 ? .5 : 1);
            intent.Toward(foe, Geometry.Clamp(shield.X + Math.Cos(behind) * 30, 8, Arena.Width - 8), Geometry.Clamp(shield.Y + Math.Sin(behind) * 30, 8, Arena.Height - 8));
        }

        /// <summary>It turns slower than a hero can run around it.</summary>
        private static void TurnShield(FoeBody foe, Intent intent, double dt)
        {
            if (foe.StunFor > 0) return;
            var turn = Math.Atan2(intent.Y, intent.X) - foe.LooksAt;
            turn = Math.Atan2(Math.Sin(turn), Math.Cos(turn));
            foe.LooksAt += Geometry.Clamp(turn, -1.5 * dt, 1.5 * dt);
        }

        /// <summary>Stone while the hero faces it. Turning takes a moment, and that moment is the chance.</summary>
        private void TurnToStone(FoeBody foe, ref Intent intent, double distance, double dt)
        {
            var faces = _aim ?? Math.Atan2(Hero.LastY, Hero.LastX == 0 ? 1 : Hero.LastX);
            var seen = distance < 260 && Geometry.Turn(AngleFromHero(foe), faces) < .62;
            foe.SeenFor = Geometry.Clamp(foe.SeenFor + (seen ? dt : -dt * 1.6), 0, .75);
            foe.IsStone = foe.SeenFor > (foe.IsStone ? .15 : .45);
            if (!foe.IsStone) return;
            intent.Speed = 0;
            foe.PushX = foe.PushY = 0;
        }

        private void CallGoblins(FoeBody totem, double dt)
        {
            if ((totem.CallIn -= dt) > 0 || totem.StunFor > 0) return;
            totem.CallIn = TotemCallsEvery;
            if (_foes.Count >= MostFoes) return;
            _arrivals.Add(new Arrival
            {
                Kind = "goblin",
                X = Geometry.Clamp(totem.X + (_rng.Next() - .5) * 50, 12, Arena.Width - 12),
                Y = Geometry.Clamp(totem.Y + 24, 12, Arena.Height - 12),
                TimeLeft = .7,
            });
        }

        private bool _fuseHeld;

        /// <summary>A bomber that is close enough stops and hisses. Returns false if it blew up.</summary>
        private bool BurnFuse(FoeBody foe, double distance, double dt)
        {
            _fuseHeld = foe.FuseFor > 0;
            if (!_fuseHeld)
            {
                if (distance < 30) foe.FuseFor = .65;
                return true;
            }
            if (foe.StunFor > 0 || (foe.FuseFor -= dt) > 0) return true;
            Say(HappeningKind.Blast, foe.X, foe.Y, 44, 0, "bomb");
            foreach (var other in _foes)
                if (other != foe && Geometry.Distance(other.X, other.Y, foe.X, foe.Y) < 44 + other.Radius)
                    HitFoe(other, 20 + 9 * Round, 90, Geometry.Angle(foe.X, foe.Y, other.X, other.Y));
            if (AwayFromHero(foe.X, foe.Y) < 48) HurtHero(foe.Damage, null);
            HitFoe(foe, foe.Hp * 2);
            return false;
        }

        private void DrawBow(FoeBody foe, ref Intent intent, double distance, bool atHero, double dt)
        {
            const double range = 200, draws = .75;
            foe.NockIn = (foe.NockIn ?? 1 + _rng.Next() * 1.5) - dt;
            if (foe.StunFor > 0) foe.DrawFor = 0;
            if (foe.DrawFor > 0)
            {
                foe.DrawFor -= dt;
                intent.Speed = 0;
            }
            else if (foe.NockIn <= 0 && distance < range && atHero && foe.StunFor <= 0)
            {
                foe.DrawFor = draws;
                foe.NockIn = 3.2;
                Warn(foe, foe.Y - 6, Math.Atan2(intent.Y, intent.X), 280, 10, draws, foe.Damage * 1.1);
                intent.Speed = 0;
            }
            else if (distance < 150) intent.Speed *= distance < 105 ? -.7 : 0;
        }

        private void AimCharge(FoeBody foe, Intent intent, double distance, double dt)
        {
            if (foe.StunFor > 0) return;
            foe.RestFor -= dt;
            if (foe.RushFor > 0 || foe.WaitFor > 0 || distance >= 200 || foe.RestFor > 0) return;
            foe.WaitFor = .7;
            foe.Jumps = true;
            foe.RestFor = 4.2;
            foe.ChargeX = intent.X;
            foe.ChargeY = intent.Y;
            Warn(foe, foe.Y, Math.Atan2(intent.Y, intent.X), 195, 22, .7, 0);
        }

        private void Warn(FoeBody foe, double y, double angle, double length, double width, double lasts, double damage) =>
            _lines.Add(new WarningLine
            {
                X = foe.X,
                Y = y,
                Angle = angle,
                Length = Arena.Reach(foe.X, foe.Y, angle, length),
                Width = width,
                TimeLeft = lasts,
                Lasts = lasts,
                Damage = damage,
                By = foe,
            });

        private void ShootAt(FoeBody foe, Intent intent, double distance, double dt)
        {
            if (foe.ShootIn == 0 || (foe.ShootIn -= dt) > 0) return;
            foe.ShootIn = foe.Def.ShootsEvery;
            if (distance >= 230) return;
            var angle = Math.Atan2(intent.Y, intent.X);
            _foeShots.Add(new Shot { X = foe.X, Y = foe.Y, SpeedX = Math.Cos(angle) * 95, SpeedY = Math.Sin(angle) * 95, TimeLeft = 4, Damage = foe.Damage });
        }

        /// <summary>A wolf stops, crouches and jumps. The pause is the warning.</summary>
        private static void Crouch(FoeBody foe, double distance, double dt)
        {
            foe.RestFor -= dt;
            if (distance >= 78 || foe.RestFor > 0) return;
            foe.WaitFor = .38;
            foe.Jumps = true;
            foe.RestFor = 2.4;
        }

        private static void Leap(FoeBody foe, Intent intent)
        {
            foe.Jumps = false;
            foe.RushFor = foe.Kind == "ram" ? .7 : .32;
            foe.RushX = foe.ChargeX ?? intent.X;
            foe.RushY = foe.ChargeY ?? intent.Y;
        }

        private void TellTheGhouls(FoeBody dead)
        {
            foreach (var ghoul in _foes)
                if (ghoul.Kind == "ghoul" && ghoul != dead && ghoul.Alive && ghoul.Smells == null && ghoul.Meals < 3 && Geometry.Distance(ghoul.X, ghoul.Y, dead.X, dead.Y) < 140)
                    ghoul.Smells = new Meal { X = dead.X, Y = dead.Y, TimeLeft = 3.5 };
        }

        /// <summary>A ghoul runs to the dead and grows with every meal.</summary>
        private void Feed(FoeBody foe, ref Intent intent, double dt)
        {
            if (foe.EatFor > 0)
            {
                intent.Speed = 0;
                if ((foe.EatFor -= dt) > 0) return;
                foe.Smells = null;
                foe.Meals++;
                foe.MaxHp *= 1.3;
                foe.Hp = Math.Min(foe.MaxHp, foe.Hp + foe.MaxHp * .4);
                foe.Damage *= 1.13;
                foe.Speed *= 1.08;
                foe.Radius += 1.3;
                Say(HappeningKind.Fed, foe.X, foe.Y);
            }
            else if (foe.Smells != null)
            {
                if ((foe.Smells.TimeLeft -= dt) <= 0)
                {
                    foe.Smells = null;
                    return;
                }
                intent.Speed *= 1.6;
                var distance = Geometry.Distance(foe.X, foe.Y, foe.Smells.X, foe.Smells.Y);
                intent.Toward(foe, foe.Smells.X, foe.Smells.Y);
                if (distance < 9) foe.EatFor = .9;
            }
        }
    }
}
