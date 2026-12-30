using System;

namespace Suret.Core
{
    /// <summary>The numbers a fight uses. Always computed, never stored and patched.</summary>
    public sealed class Stats
    {
        public double MaxHp { get; private set; }
        public double Speed { get; private set; }
        public double Damage { get; private set; }
        /// <summary>Seconds between two attacks.</summary>
        public double Cooldown { get; private set; }
        public double Area { get; private set; }
        public double Critical { get; private set; }
        public double SkillCooldown { get; private set; }
        public double Magnet { get; private set; }

        private const double LowestMaxHp = 20;
        private const double MagnetReach = 34;

        /// <summary>Health does not depend on the moment, so it can be asked without one.</summary>
        public static double MaxHpOf(Loadout loadout) => Math.Max(LowestMaxHp, BaseHp(loadout));

        public static Stats Of(Loadout loadout, Condition now)
        {
            var hero = loadout.Hero;
            var mods = loadout.Mods;
            var baseHp = BaseHp(loadout);
            var fury = Fury(loadout, now);
            var load = Load(loadout, now);
            var rush = now.KillRushTime > 0 ? now.KillRush : 0;
            var wild = now.WildTime > 0;

            return new Stats
            {
                MaxHp = Math.Max(LowestMaxHp, baseHp),
                Speed = hero.Speed * SpeedScale(loadout, now, rush, load, wild),
                Damage = DamageOf(loadout, now, baseHp, fury, load, wild),
                Cooldown = loadout.Weapon.Cooldown * (mods.Has("big") ? 1.8 : 1)
                    / ((1 + mods["rate"] + .06 * rush + .3 * fury + .05 * now.Chain + (now.FrenzyTime > 0 ? .5 : 0) + loadout.Work("rate"))
                       * (now.PactTime > 0 ? 1.25 : 1)),
                Area = 1 + mods["area"] + loadout.Work("area") + (loadout.Walks(Road.Caster, 6) ? .15 : 0) + (mods.Has("giant") ? .15 : 0),
                Critical = mods["crit"] + loadout.Work("crit"),
                SkillCooldown = hero.SkillCooldown / (1 + mods["cool"] + (loadout.Walks(Road.Caster, 3) ? .2 : 0)),
                Magnet = MagnetReach * (1 + mods["magnet"]),
            };
        }

        private static double BaseHp(Loadout loadout)
        {
            var mods = loadout.Mods;
            var scale = 1 + (loadout.Walks(Road.Tank, 3) ? .2 : 0) + (mods.Has("giant") ? .35 : 0) - (mods.Has("glass") ? .3 : 0);
            return (loadout.Hero.Hp + mods["hp"]) * scale;
        }

        private static double SpeedScale(Loadout loadout, Condition now, int rush, double load, bool wild)
        {
            var mods = loadout.Mods;
            var gold = loadout.HeroId == "dwarf" ? 0 : .3 * now.Gilded;   // gold does not slow the one who loves it
            return (1 - .22 * now.Wading)
                * (1 - gold)
                * (1 + mods["speed"] + .04 * rush - (mods.Has("giant") ? .12 : 0) + (wild ? .18 : 0) + .04 * now.Chain
                   - load * (mods.Has("porter") ? .11 : .22))
                * (now.Brew > 0 ? .7 : 1)
                * WalkDuring(now.Act);
        }

        private static double WalkDuring(Act act)
        {
            switch (act)
            {
                case Act.Gust: return 1.5;
                case Act.Sleep: return 0;
                case Act.Grace: return .35;
                case Act.Parry: return .4;
                case Act.Draw: return .3;
                case Act.Whirl: return .9;
                default: return 1;
            }
        }

        private static double DamageOf(Loadout loadout, Condition now, double baseHp, double fury, double load, bool wild)
        {
            var mods = loadout.Mods;
            var hp = now.Hp ?? baseHp;

            // Everything in this sum is added together first, so ten small bonuses never multiply each other.
            var bonus = 1 + mods["dmg"];
            if (hp < baseHp / 2) bonus += mods["rage"];
            bonus += .4 * fury;
            bonus += .4 * load;
            if (now.Debt > 0) bonus += Math.Min(.4, now.Debt / baseHp * .8);
            bonus += .4 * now.Vigil;
            bonus += .05 * now.Chain;
            bonus += .06 * Math.Min(5, now.Guilty);
            bonus += .07 * now.Faith;
            if (loadout.Walks(Road.Fighter, 3)) bonus += .12;
            if (now.FlowTime > 0) bonus += .3 + mods["flow"];
            if (mods.Has("still") && now.StillFor > .5) bonus += .6;
            if (mods.Has("momentum")) bonus += Math.Min(.45, now.WalkingFor * .15);
            if (mods.Has("bloodprice")) bonus += .4;
            if (mods.Has("glass")) bonus += .45;
            if (mods.Has("greed")) bonus += Math.Min(.5, now.Purse * .002);

            return loadout.Weapon.Damage
                * loadout.WeaponRarityDef.WeaponPower
                * (1 + loadout.Work("dmg"))
                * bonus
                * (now.PactTime > 0 ? 1.6 : 1)
                * (wild ? 1.35 : 1)
                * (mods.Has("big") ? 2.2 : 1)
                * loadout.Hero.DamageScale;
        }

        private static double Fury(Loadout loadout, Condition now) =>
            loadout.HeroId != "barbarian" ? 0 : now.WildTime > 0 ? 1 : now.Fury / 100;

        /// <summary>How heavy the dwarf's sack is, 0 to 1. A full sack takes more gold in later rounds.</summary>
        private static double Load(Loadout loadout, Condition now) =>
            loadout.HeroId != "dwarf" ? 0 : Math.Min(1, now.Pack / (16 + 9 * now.Level));
    }
}
