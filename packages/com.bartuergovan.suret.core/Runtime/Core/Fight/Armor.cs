using System;

namespace Suret.Core
{
    /// <summary>How much of a blow a foe stops. Negative: it is weak to it and takes more.</summary>
    public static class Armor
    {
        private const double Most = .8;
        private const double Least = -.6;
        private const double CutBonusOnBareSkin = .2;
        private const string Magic = "spell:";

        /// <param name="blow">cut, reap, stab, pierce, crush, or "spell:" and an element.</param>
        public static double Stops(FoeBody foe, string blow, Mods hero)
        {
            double stopped;
            if (blow.StartsWith(Magic, StringComparison.Ordinal))
            {
                stopped = (Guard(foe, "mag") + foe.Seal + Guard(foe, blow.Substring(Magic.Length))) / 100;
                if (stopped > 0) stopped *= 1 - Math.Min(.8, hero["mpen"]);
            }
            else
            {
                stopped = (Guard(foe, "arm") + foe.Steel - foe.Dent + Guard(foe, blow)) / 100;
                if (stopped > 0) stopped *= 1 - Math.Min(.9, hero["pen"] + (blow == "stab" ? .5 : blow == "pierce" ? .3 : 0));
                if (blow == "cut" && stopped <= 0) stopped -= CutBonusOnBareSkin;
            }
            return Math.Max(Least, Math.Min(Most, stopped));
        }

        /// <summary>
        /// Average over the crowd a place sends in a round: 1 is full damage, 1.2 a fifth more. Heavier foes count more.
        /// The hero's own piercing is left out, so two weapons can be compared.
        /// </summary>
        public static double EffectAt(Rules rules, string place, int round, string blow)
        {
            var bare = new Mods();
            double dealt = 0, all = 0;
            foreach (var entry in rules.Crowd)
            {
                if (round < entry.FromRound) continue;
                var def = rules.Foes[entry.Kind];
                var weight = entry.WeightAt(rules.Places[place], round) * def.Hp;
                dealt += weight * (1 - Stops(new FoeBody(entry.Kind, def), blow, bare));
                all += weight;
            }
            return dealt / all;
        }

        private static double Guard(FoeBody foe, string key) => foe.Def.Guard.TryGetValue(key, out var value) ? value : 0;
    }
}
