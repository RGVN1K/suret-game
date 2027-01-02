using System;

namespace Suret.Core
{
    public sealed partial class Fight
    {
        private const double AimedBonus = 1.15;
        private const double BlockRests = 6;
        private const double SafeAfterHit = .45;
        private const double PostRadius = 48, WatchFillsIn = 8;
        private const double RememberPress = .25;

        private int _dashes;
        private double? _aim;

        /// <summary>Where the player points, as an angle from the hero. Null: nobody points.</summary>
        public double? Aim => _aim;
        private double _aimAt = 120;

        private void MoveHero(FightInput input, double dt)
        {
            var hero = Hero;
            Now = CurrentStats();
            var stats = Now;

            LoseYourself(ref input, dt);
            var length = Geometry.Length(input.X, input.Y);
            var x = length > 1 ? input.X / length : input.X;
            var y = length > 1 ? input.Y / length : input.Y;
            var walks = length > .05;
            _aim = input.Aim;
            _aimAt = input.AimAt ?? 120;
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
            hero.KillRushFor -= dt;
            hero.FrenzyFor -= dt;
            hero.FlowFor -= dt;
            hero.PactFor -= dt;
            if (hero.KillRushFor <= 0) hero.KillRush = 0;
            hero.WalkingFor = walks ? hero.WalkingFor + dt : 0;
            hero.StillFor = walks ? 0 : hero.StillFor + dt;
            GrowShell(dt);
            LeaveATrail(walks, dt);
            BurnThoseAround(stats, dt);
            SwallowShot(dt);
            hero.Hp = Math.Min(stats.MaxHp, hero.Hp + _loadout.Mods["regen"] * Healing * dt);

            RememberPresses(ref input);
            var early = _loadout.Mods.Has("charge") ? stats.SkillCooldown : 0;   // a second charge waits behind the first
            if (input.Skill && CallsInTheDebt())
            {
                input.Skill = false;
                CallInTheDebt();
            }
            if (input.Skill && hero.SkillIn <= early && hero.Dash == null && hero.Act != Act.Sleep)
            {
                if (_loadout.HeroId != "mage") UseSkill(stats);
                else if (hero.Brew <= 0) hero.Brew = .001;   // his skill grows as long as the button is held
            }
            BrewTheSpell(input.Hold, stats, dt);
            if (hero.Dead) return;
            GoOnWithAct(stats, dt);
            if (input.Second && _second != null && hero.SecondIn <= 0 && hero.Dash == null && hero.Act == Act.None) UseSecond();
            hero.StepIn -= dt;
            if (input.Dash && hero.StepIn <= 0 && hero.Dash == null && hero.Act != Act.Sleep && hero.AwedFor <= 0) StepAside(x, y);

            if (hero.Dash != null) Rush(hero.Dash, dt);
            else Walk(x, y, stats.Speed, dt);

            Arena.PushOut(ref hero.X, ref hero.Y, 6, out _, out _);
            hero.X = Arena.KeepX(hero.X);
            hero.Y = Arena.KeepY(hero.Y);
            BurnInLava(dt);

            if (Chest != null && AwayFromHero(Chest.X, Chest.Y) < 16) OpenChest(Chest);
            hero.Purse = _climb.Gold;
            if (hero.AttackIn <= 0 && Attack(input.Aim, stats)) hero.AttackIn = stats.Cooldown;
            TurnOrbs(stats, dt);
            RingTheBell(dt);
            LiveWithTheSin(stats, dt);
            if (!hero.Dead) TakeCoins(dt);
        }

        /// <summary>A voice or the cold holds him: he stands there and only looks. Without his weapon he walks, but does not strike.</summary>
        private void LoseYourself(ref FightInput input, double dt)
        {
            var hero = Hero;
            hero.DeafFor -= dt;
            if (hero.DisarmedFor > 0)
            {
                hero.DisarmedFor -= dt;
                hero.AttackIn = Math.Max(hero.AttackIn, .12);
            }
            if (hero.AwedFor <= 0) return;
            hero.AwedFor -= dt;
            hero.AttackIn = Math.Max(hero.AttackIn, .12);
            input = new FightInput { Aim = input.Aim, AimAt = input.AimAt, Hold = input.Hold };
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
            var grip = _climb.Road.Place == "glacier" ? Math.Min(1, 4.5 * dt) : 1;   // on ice he keeps sliding the old way for a while
            hero.VelocityX += (x - hero.VelocityX) * grip;
            hero.VelocityY += (y - hero.VelocityY) * grip;
            var ground = Arena.IsWet(hero.X, hero.Y) ? .62 : Arena.IsPath(hero.X, hero.Y) ? 1.15 : 1;
            var way = (StandsOn(PatchKind.Web) ? .5 : 1) * ground * speed * dt;
            hero.X += hero.VelocityX * way;
            hero.Y += hero.VelocityY * way;
        }

        private void StepAside(double x, double y)
        {
            var hero = Hero;
            var length = Geometry.Length(x, y);
            if (length <= .05)
            {
                length = Geometry.Length(hero.LastX, hero.LastY);
                if (length == 0) length = 1;
                x = hero.LastX == 0 ? hero.Face * length : hero.LastX;   // he who walked straight up or down steps to the side he looks at, too
                y = hero.LastY;
            }
            var step = _loadout.Hero.Step;
            hero.StepIn = step.Rests;
            StartDash(new Dash
            {
                IsStep = true,
                TimeLeft = step.Lasts,
                SpeedX = x / length * step.Length / step.Lasts,
                SpeedY = y / length * step.Length / step.Lasts,
                Damage = step.Push > 0 ? 2 + Round : 0,
                Push = step.Push,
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
                if (dash.Damage == 0) break;   // it goes past them
                if (foe.DashThatHit == _dashes || AwayFromHero(foe.X, foe.Y) >= foe.Radius + 15) continue;
                foe.DashThatHit = _dashes;
                if (dash.Cuts) Bleed(foe, dash.Damage * .06);
                if (!dash.IsStep && _loadout.Mods.Has("dashStun")) Stun(foe, _loadout.Mods["dashStun"]);
                HitFoe(foe, dash.Damage, 170 * dash.Push, Math.Atan2(foe.Y - hero.Y, foe.X - hero.X));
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

        /// <summary>What is left of all healing under a curse.</summary>
        private double Healing => 1 - Math.Min(.9, _loadout.Mods["sick"]);

        private void Heal(double amount)
        {
            if (Hero.Dead) return;
            amount *= Healing;
            var whole = Stats.MaxHpOf(_loadout);
            var healed = Math.Min(whole - Hero.Hp, amount);
            if (healed > 0) Hero.Hp += healed;
            // "What heals you too much becomes a shield."
            if (amount > healed && _loadout.Mods.Has("overheal")) Hero.Shell = Math.Min(whole * .35, Hero.Shell + (amount - Math.Max(0, healed)) * .6);
        }

        /// <summary>The ward: four seconds without a scratch, and the shield of light grows back.</summary>
        private void GrowShell(double dt)
        {
            Hero.Gilded = Math.Max(0, Hero.Gilded - .05 * dt);
            Hero.UnhurtFor += dt;
            var ward = _loadout.Mods["ward"];
            if (ward != 0 && Hero.UnhurtFor > 4) Hero.Shell = Math.Max(Hero.Shell, Math.Min(ward, Hero.Shell + ward * dt));
        }

        private void SwallowShot(double dt)
        {
            if (!_loadout.Mods.Has("shotEat") || (Hero.SwallowIn -= dt) > 0) return;
            var shot = _foeShots.Find(near => AwayFromHero(near.X, near.Y) < 34);
            if (shot == null) return;
            shot.TimeLeft = 0;
            Hero.SwallowIn = 1.5;
            Say(HappeningKind.Blocked, Hero.X, Hero.Y);
        }

        /// <param name="by">The foe that touched him. Null: an arrow, a rock, an explosion.</param>
        private void HurtHero(double damage, FoeBody? by)
        {
            var hero = Hero;
            var mods = _loadout.Mods;
            if (_loadout.HeroId == "paladin" && !hero.Dead && hero.Dash == null) Judge(by ?? (Boss != null && Boss.Alive ? Boss : null));
            if (by != null && by.WetFor > 0) damage *= 1 - by.WetPower;
            if (hero.SafeFor > 0 || hero.Dash != null || hero.Dead) return;
            if (hero.Act == Act.Parry)
            {
                Parry();
                return;
            }
            if (hero.Act == Act.Wall)
            {
                damage *= .3;
                if (by != null)
                {
                    HitFoe(by, hero.ActDamage, 150, AngleFromHero(by), "crush");
                    Numb(by, .6);
                }
            }
            if (SlipsAway()) return;
            if (by != null && _loadout.Walks(Road.Tank, 6)) HitFoe(by, 10 + 6 * Round);
            if (by != null && mods.Has("thorn")) HitFoe(by, mods["thorn"]);

            hero.SafeFor = SafeAfterHit;
            if (_loadout.HeroId == "knight" && hero.BlockIn <= 0)
            {
                hero.BlockIn = BlockRests - mods["block"];
                Say(HappeningKind.Blocked, hero.X, hero.Y);
                if (mods.Has("blockBlast")) BlastFromTheShield();
                return;
            }
            TakeDamage(damage);
            if (mods.Has("counter")) Blast(hero.X, hero.Y, 70, 14 + 8 * Round, _loadout.Blow, 130);
        }

        private void BlastFromTheShield()
        {
            Blast(Hero.X, Hero.Y, 66, 14 + 8 * Round, "crush", 150);
            foreach (var foe in _foes)
                if (!foe.IsUnder && AwayFromHero(foe.X, foe.Y) < 66) Stun(foe, 1);
        }

        private void TakeDamage(double damage)
        {
            var hero = Hero;
            if (hero.Dead) return;
            var armor = hero.WildFor > 0 ? 0 : Math.Max(-5, _loadout.Mods["armor"] + _loadout.Hero.Armor + 9 * Burden + 9 * hero.Vigil);
            var taken = damage * 12 / (12 + armor) * (_loadout.Walks(Road.Tank, 6) ? .85 : 1);
            if (_loadout.Mods.Has("lastStand") && hero.Hp < Stats.MaxHpOf(_loadout) * .35) taken *= .6;
            hero.UnhurtFor = 0;
            if (hero.WildFor > 0) taken *= 1.1;
            if (hero.Shell > 0)
            {
                var stopped = Math.Min(hero.Shell, taken);
                hero.Shell -= stopped;
                taken -= stopped;
            }
            if (taken > 0) taken = FeelTheBlow(taken);
            hero.Hp -= taken;
            hero.HurtFor = .2;
            Say(HappeningKind.HeroHurt, hero.X, hero.Y, taken);
            Fall();
        }

        private void Fall()
        {
            var hero = Hero;
            if (hero.Dead || hero.Hp > 0) return;
            hero.Debt = 0;
            if (ComesBack()) return;
            hero.Hp = 0;
            hero.Dead = true;
            Say(HappeningKind.HeroDied, hero.X, hero.Y);
        }
    }
}
