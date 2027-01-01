using System;
using Suret.Core;

namespace Suret.Game
{
    /// <summary>A simple player for watching and testing: keeps away from the crowd, looks at the nearest goblin, charges when cornered.</summary>
    public static class Bot
    {
        public static FightInput Play(Fight fight)
        {
            var hero = fight.Hero;
            var input = new FightInput { X = (Arena.Width / 2 - hero.X) * .0004, Y = (Arena.Height / 2 - hero.Y) * .0004 };
            FoeBody nearest = null;
            var closest = 120.0;
            var close = 0;
            foreach (var foe in fight.Foes)
            {
                var distance = Math.Max(1, Geometry.Distance(foe.X, foe.Y, hero.X, hero.Y));
                if (distance >= 120) continue;
                input.X += (hero.X - foe.X) / distance / distance;
                input.Y += (hero.Y - foe.Y) / distance / distance;
                if (distance < 40) close++;
                if (distance >= closest) continue;
                closest = distance;
                nearest = foe;
            }
            if (close < 3 && Wanted(fight) is (double X, double Y) wanted)
            {
                input.X = wanted.X - hero.X;
                input.Y = wanted.Y - hero.Y;
                if (fight.Chest == null && Geometry.Length(input.X, input.Y) < 24) input.X = input.Y = 0;
            }
            var length = Geometry.Length(input.X, input.Y);
            if (length > .01)
            {
                input.X /= length;
                input.Y /= length;
            }
            else input.X = input.Y = 0;
            if (nearest != null)
            {
                input.Aim = Math.Atan2(nearest.Y - hero.Y, nearest.X - hero.X);
                input.AimAt = Geometry.Distance(nearest.X, nearest.Y, hero.X, hero.Y);
            }
            input.Skill = close > 2;
            input.Hold = hero.Brew < .9;
            input.Second = close > 1;
            input.Dash = close > 1;
            return input;
        }

        /// <summary>A chest first, then whatever the road asked for.</summary>
        private static (double X, double Y)? Wanted(Fight fight)
        {
            if (fight.Chest != null) return (fight.Chest.X, fight.Chest.Y);
            foreach (var plea in fight.Pleas) return (plea.X, plea.Y);
            foreach (var bud in fight.Hero.Buds) if (bud.Ripeness >= 1) return (bud.X, bud.Y);
            foreach (var stone in fight.Goal.Stones) if (!stone.Lit) return (stone.X, stone.Y);
            foreach (var foe in fight.Foes) if (foe.IsTotem || foe.Prey) return (foe.X, foe.Y);
            return null;
        }

        /// <summary>Buys what it can pay for.</summary>
        public static void Shop(Climb climb)
        {
            for (var place = 0; place < climb.Shop.Count; place++) climb.Buy(place);
        }
    }
}
