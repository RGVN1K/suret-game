using System;

namespace Suret.Core
{
    public sealed partial class Fight
    {
        private const double ChestStays = 18;

        private double _chestAt;

        public Chest? Chest { get; private set; }

        private void PlaceChest(double dt)
        {
            if (Time > _chestAt)
            {
                _chestAt = Time + (24 + _rng.Next() * 10) * Length / 60;
                for (var i = 0; i < 20 && Chest == null; i++)
                {
                    var x = 40 + _rng.Next() * (Arena.Width - 80);
                    var y = 54 + _rng.Next() * (Arena.Height - 90);
                    if (Arena.IsLava(x, y) || !Arena.IsFree(x, y, 14) || AwayFromHero(x, y) <= 120) continue;
                    Chest = new Chest { X = x, Y = y, TimeLeft = ChestStays };
                    Say(HappeningKind.ChestAppeared, x, y);
                }
            }
            if (Chest != null && (Chest.TimeLeft -= dt) <= 0) Chest = null;
        }

        /// <summary>Half the time gold, sometimes healing, sometimes lightning on everyone's head.</summary>
        private void OpenChest(Chest chest)
        {
            Chest = null;
            var luck = _rng.Next();
            if (luck < .5)
            {
                Say(HappeningKind.ChestGold, chest.X, chest.Y);
                for (var i = 0; i < 4 + Round; i++) DropCoin(chest.X, chest.Y, 50, 8, 2);
            }
            else if (luck < .8)
            {
                Say(HappeningKind.ChestHealing, chest.X, chest.Y);
                var whole = Stats.MaxHpOf(_loadout);
                Hero.Hp = Math.Min(whole, Hero.Hp + whole * .3);
            }
            else
            {
                Say(HappeningKind.ChestLightning, chest.X, chest.Y);
                var struck = Math.Min(14, _foes.Count);
                for (var i = 0; i < struck; i++) HitFoe(_foes[i], 25 + 16 * Round, 30, 0);
            }
        }

        private void TakeCoins(double dt)
        {
            var hero = Hero;
            if (hero.Dead) return;
            foreach (var coin in _coins)
            {
                if (!coin.InsideArena)
                {
                    coin.InsideArena = true;
                    coin.X = Arena.KeepX(coin.X);
                    coin.Y = Arena.KeepY(coin.Y);
                }
                if (coin.HeldFor > 0)
                {
                    coin.HeldFor -= dt;
                    continue;
                }
                var distance = AwayFromHero(coin.X, coin.Y);
                if (distance >= Now.Magnet) continue;
                if (distance > 0)
                {
                    var pull = Math.Min(Math.Max(120, 260 - distance * 3) * dt, distance);
                    coin.X += (hero.X - coin.X) / distance * pull;
                    coin.Y += (hero.Y - coin.Y) / distance * pull;
                }
                if (distance >= 9) continue;
                if (coin.IsFalse)
                {
                    TakeFalseGold(coin);
                    continue;
                }
                coin.Taken = true;
                hero.Pack += coin.Value;
                _climb.Gold += _climb.GoldFrom(coin.Value) * (1 + _loadout.Mods["goldx"]);
                Say(HappeningKind.CoinTaken, coin.X, coin.Y);
            }
            _coins.RemoveAll(coin => coin.Taken);
        }
    }
}
