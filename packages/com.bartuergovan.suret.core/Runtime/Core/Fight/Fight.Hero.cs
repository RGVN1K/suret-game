using System;

namespace Suret.Core
{
    public sealed partial class Fight
    {
        private const double AimedBonus = 1.15;
        private const double StepLength = 46, StepLasts = .2, StepRests = 3.2;
        private const double ChargeSpeed = 330, ChargeLasts = .3, ChargeDamage = 30;
        private const double BlockRests = 6;
        private const double SafeAfterHit = .45;
        private const double PostRadius = 48, WatchFillsIn = 8;
        private const double RememberPress = .25;

        private void MoveHero(FightInput input, double dt)
        {
            var hero = Hero;
            Now = CurrentStats();
            var stats = Now;

            var length = Geometry.Length(input.X, input.Y);
            var x = length > 1 ? input.X / length : input.X;
            var y = length > 1 ? input.Y / length : input.Y;
            var walks = length > .05;
            if (walks)
            {
                hero.LastX = x;
                hero.LastY = y;
                if (Math.Abs(x) > .1) hero.Face = x < 0 ? -1 : 1;
            }
            if (input.Aim is double aim)
            {
                hero.AimAngle = aim;
                if (Math.Abs(Math.Cos(aim)) > .1) hero.Face = Math.Cos(aim) < 0 ? -1 : 1;
            }
            hero.Walking = walks;

            hero.SafeFor -= dt;
            hero.BlockIn -= dt;
            hero.SkillIn -= dt;
            hero.HurtFor -= dt;
            hero.AttackIn -= dt;
            hero.WalkingFor = walks ? hero.WalkingFor + dt : 0;
            hero.StillFor = walks ? 0 : hero.StillFor + dt;
            hero.Hp = Math.Min(stats.MaxHp, hero.Hp + _loadout.Mods["regen"] * dt);

            RememberPresses(ref input);
            if (input.Skill && hero.SkillIn <= 0 && hero.Dash == null) Charge(input, stats);
            hero.StepIn -= dt;
            if (input.Dash && hero.StepIn <= 0 && hero.Dash == null) StepAside(x, y);

            if (hero.Dash != null) Rush(hero.Dash, dt);
            else Walk(x, y, stats.Speed, dt);

            Arena.PushOut(ref hero.X, ref hero.Y, 6, out _, out _);
            hero.X = Arena.KeepX(hero.X);
            hero.Y = Arena.KeepY(hero.Y);

            if (Chest != null && AwayFromHero(Chest.X, Chest.Y) < 16) OpenChest(Chest);
            if (hero.AttackIn <= 0 && Attack(input.Aim, stats)) hero.AttackIn = stats.Cooldown;
            KeepWatch(dt);
        }

        /// <summary>A key pressed a moment too early, while still dashing, is not lost. It works as soon as the dash ends.</summary>
        private void RememberPresses(ref FightInput input)
        {
            var hero = Hero;
            if (hero.Dash != null)
            {
                if (input.Skill) hero.SkillAsked = RememberPress;
                if (input.Dash && !hero.Dash.IsStep) hero.DashAsked = RememberPress;
                return;
            }
            if (hero.SkillAsked > 0) { input.Skill = true; hero.SkillAsked = 0; }
            if (hero.DashAsked > 0) { input.Dash = true; hero.DashAsked = 0; }
        }

        private void Walk(double x, double y, double speed, double dt)
        {
            var hero = Hero;
            hero.VelocityX += x - hero.VelocityX;
            hero.VelocityY += y - hero.VelocityY;
            var ground = Arena.IsWet(hero.X, hero.Y) ? .62 : Arena.IsPath(hero.X, hero.Y) ? 1.15 : 1;
            var way = ground * speed * dt;
            hero.X += hero.VelocityX * way;
            hero.Y += hero.VelocityY * way;
        }

        /// <summary>The knight's skill. Half of his watch goes with him, which is the only way to leave the post without losing it all.</summary>
        private void Charge(FightInput input, Stats stats)
        {
            var hero = Hero;
            var mods = _loadout.Mods;
            var length = Geometry.Length(hero.LastX, hero.LastY);
            if (length == 0) length = 1;
            var x = input.Aim is double a ? Math.Cos(a) : hero.LastX / length;
            var y = input.Aim is double b ? Math.Sin(b) : hero.LastY / length;
            var watch = hero.Vigil;
            hero.SkillIn = stats.SkillCooldown;
            hero.Vigil = watch * .5;
            hero.HasPost = false;
            hero.CarriesPost = true;
            StartDash(new Dash
            {
                TimeLeft = ChargeLasts,
                SpeedX = x * ChargeSpeed,
                SpeedY = y * ChargeSpeed,
                Damage = ChargeDamage * (1 + mods["skillDmg"]) * (1 + 1.2 * watch) * (1 + mods["dmg"]),
            });
        }

        private void StepAside(double x, double y)
        {
            var hero = Hero;
            var length = Geometry.Length(x, y);
            if (length <= .05)
            {
                x = hero.LastX;
                y = hero.LastY;
                length = Geometry.Length(x, y);
                if (length == 0) length = 1;
            }
            hero.StepIn = StepRests;
            StartDash(new Dash
            {
                IsStep = true,
                TimeLeft = StepLasts,
                SpeedX = x / length * StepLength / StepLasts,
                SpeedY = y / length * StepLength / StepLasts,
                Damage = 2 + Round,
            });
        }

        private void StartDash(Dash dash)
        {
            Hero.Dash = dash;
            _dashes++;
            Say(HappeningKind.DashStarted, Hero.X, Hero.Y, dash.IsStep ? 0 : 1, Math.Atan2(dash.SpeedY, dash.SpeedX));
        }

        private void Rush(Dash dash, double dt)
        {
            var hero = Hero;
            hero.X += dash.SpeedX * dt;
            hero.Y += dash.SpeedY * dt;
            foreach (var foe in _foes)
            {
                if (foe.DashThatHit == _dashes || AwayFromHero(foe.X, foe.Y) >= foe.Radius + 15) continue;
                foe.DashThatHit = _dashes;
                HitFoe(foe, dash.Damage, 170, Math.Atan2(foe.Y - hero.Y, foe.X - hero.X));
            }
            dash.TimeLeft -= dt;
            if (dash.TimeLeft > 0) return;
            hero.Dash = null;
            hero.SafeFor = Math.Max(hero.SafeFor, dash.IsStep ? .06 : .25);
        }

        /// <summary>
        /// The watch: stand still for a moment and a circle opens. Inside it the knight grows stronger, up to eight seconds.
        /// Walk out and it is gone.
        /// </summary>
        private void KeepWatch(double dt)
        {
            var hero = Hero;
            if (hero.Dash != null && !hero.Dash.IsStep)
            {
                hero.HasPost = false;
            }
            else if (!hero.HasPost)
            {
                if (!hero.CarriesPost && hero.StillFor <= .2) return;
                hero.HasPost = true;
                hero.PostX = hero.X;
                hero.PostY = hero.Y;
                hero.CarriesPost = false;
            }
            else if (AwayFromHero(hero.PostX, hero.PostY) > PostRadius)
            {
                if (hero.Vigil > .3) Say(HappeningKind.WatchLost, hero.X, hero.Y);
                hero.HasPost = false;
                hero.Vigil = 0;
            }
            else if (hero.Vigil < 1 && _foes.Count > 0)
            {
                hero.Vigil = Math.Min(1, hero.Vigil + dt / WatchFillsIn * (1 + _loadout.Mods["vigil"]));
                if (hero.Vigil >= 1) Say(HappeningKind.WatchFull, hero.X, hero.Y);
            }
        }

        private void HurtHero(double damage)
        {
            var hero = Hero;
            if (hero.SafeFor > 0 || hero.Dash != null || hero.Dead) return;
            hero.SafeFor = SafeAfterHit;
            if (hero.BlockIn <= 0)
            {
                hero.BlockIn = BlockRests - _loadout.Mods["block"];
                Say(HappeningKind.Blocked, hero.X, hero.Y);
                return;
            }
            var armor = Math.Max(-5, _loadout.Mods["armor"] + _loadout.Hero.Armor + 9 * hero.Vigil);
            hero.Hp -= damage * 12 / (12 + armor) * (_loadout.Walks(Road.Tank, 6) ? .85 : 1);
            hero.HurtFor = .2;
            Say(HappeningKind.HeroHurt, hero.X, hero.Y, damage);
            if (hero.Hp > 0) return;
            hero.Hp = 0;
            hero.Dead = true;
            Say(HappeningKind.HeroDied, hero.X, hero.Y);
        }
    }
}
