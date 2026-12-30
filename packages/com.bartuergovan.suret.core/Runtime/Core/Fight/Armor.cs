using System;
using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>How much of a blow a foe stops. Negative: it is weak to it and takes more.</summary>
    public static class Armor
    {
        private const double Most = .8;
        private const double Least = -.6;
        private const double CutBonusOnBareSkin = .2;

        /// <param name="guard">The foe's own table, in percent.</param>
        /// <param name="style">cut, reap, stab, pierce or crush.</param>
        /// <param name="piercing">Armor piercing of the hero, 0 to 1.</param>
        public static double Stops(IReadOnlyDictionary<string, double> guard, string style, double piercing)
        {
            var stopped = (Of(guard, "arm") + Of(guard, style)) / 100;
            if (stopped > 0) stopped *= 1 - Math.Min(.9, piercing + (style == "stab" ? .5 : style == "pierce" ? .3 : 0));
            if (style == "cut" && stopped <= 0) stopped -= CutBonusOnBareSkin;
            return Math.Max(Least, Math.Min(Most, stopped));
        }

        private static double Of(IReadOnlyDictionary<string, double> guard, string key) => guard.TryGetValue(key, out var value) ? value : 0;
    }
}
