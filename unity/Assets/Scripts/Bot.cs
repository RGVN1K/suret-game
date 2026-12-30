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
            if (fight.Chest != null && close < 3)
            {
                input.X = fight.Chest.X - hero.X;
                input.Y = fight.Chest.Y - hero.Y;
            }
            var length = Geometry.Length(input.X, input.Y);
            if (length > .01)
            {
                input.X /= length;
                input.Y /= length;
            }
            else input.X = input.Y = 0;
            if (nearest != null) input.Aim = Math.Atan2(nearest.Y - hero.Y, nearest.X - hero.X);
            input.Skill = close > 3;
            input.Dash = close > 1;
            return input;
        }
    }
}
