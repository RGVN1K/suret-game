using System;
using System.Collections.Generic;
using System.Linq;

namespace Suret.Core
{
    public enum CardKind { Item, Weapon, Work, Risk }

    /// <summary>One card on the table of the shop.</summary>
    public sealed class ShopCard
    {
        public CardKind Kind { get; internal set; }
        public int Rarity { get; internal set; }
        public double Price { get; internal set; }
        /// <summary>Id of the item, the weapon, the work or the risk.</summary>
        public string Id { get; internal set; } = "";
        public string? Element { get; internal set; }
        /// <summary>For weapon work: how many percent it adds.</summary>
        public double Percent { get; internal set; }
        /// <summary>The treasure of a finished task: epic, at half price.</summary>
        public bool Treat { get; internal set; }
        /// <summary>A locked card is still here in the next shop.</summary>
        public bool Locked { get; set; }

        /// <summary>Two cards with the same key never lie on the table together.</summary>
        public string Key => (Kind == CardKind.Item ? "i" : Kind == CardKind.Weapon ? "w" : Kind == CardKind.Work ? "u" : "r") + Id;
    }

    /// <summary>Where a card would go if it were bought now.</summary>
    public sealed class Fitting
    {
        /// <summary>The free slot, or the slot of the twin it merges with.</summary>
        public string? Slot { get; internal set; }
        /// <summary>The hero already has the same one, equally rare: the two become one that is rarer.</summary>
        public bool Merges { get; internal set; }
        /// <summary>One of these has to be sold first.</summary>
        public IReadOnlyList<string> Taken { get; internal set; } = Array.Empty<string>();
        /// <summary>Set if it cannot be bought at all now.</summary>
        public string? Refusal { get; internal set; }

        public bool CanBuy => Refusal == null && Taken.Count == 0;
    }

    /// <summary>The blacksmith works an element into the weapon or a ring. The first job is free.</summary>
    public sealed class Blacksmith
    {
        internal Blacksmith(IReadOnlyList<string> offer) => Offer = offer;

        public IReadOnlyList<string> Offer { get; }
        public int JobsDone { get; internal set; }
    }

    public sealed partial class Climb
    {
        public const int MostWorks = 5;
        public const int MostRisks = 3;
        private const int Slots = 4;
        private const double MoneyBack = .4;

        private readonly ShopCard?[] _shop = new ShopCard?[Slots];
        private readonly List<string> _risks = new List<string>();
        private int _rerolls;

        /// <summary>Four places. Null: the card was bought.</summary>
        public IReadOnlyList<ShopCard?> Shop => _shop;
        public IReadOnlyList<string> Risks => _risks;
        public Blacksmith? Smith { get; private set; }
        public double SmithPrice => Smith == null || Smith.JobsDone == 0 ? 0 : RoundHalfUp(18 * Smith.JobsDone * Inflation);

        private double Inflation => 1 + .13 * (Round - 1);

        /// <summary>JavaScript rounds a half up, .NET to the nearest even number. The web prices must not change.</summary>
        private static double RoundHalfUp(double value) => Math.Floor(value + .5);

        /// <summary>New cards cost more each time in one shop, following the Fibonacci numbers, and a little more higher up.</summary>
        public int RerollPrice(int more = 0)
        {
            var steps = Math.Min(11, _rerolls + more + (Round - 1) / 3);
            int price = 2, next = 3;
            for (var i = 0; i < steps; i++) (price, next) = (next, price + next);
            return price;
        }

        public bool Reroll()
        {
            var price = RerollPrice();
            if (Gold < price) return false;
            Gold -= price;
            _rerolls++;
            DealCards();
            return true;
        }

        /// <summary>Chance weights of common, rare, epic and legendary at this height.</summary>
        public IReadOnlyList<double> RarityWeights
        {
            get
            {
                var luck = Loadout.Mods.Has("luck") ? 2 : 1;
                return new[] { Math.Max(8, 72 - 7.0 * Round), 23 + 1.6 * Round, (1.5 + 2.3 * Round) * luck, Math.Max(0, Round - 1.5) * luck };
            }
        }

        /// <summary>What a card really costs: a new weapon takes the old one in payment.</summary>
        public double CostOf(ShopCard card) =>
            card.Price - (card.Kind == CardKind.Weapon && !MergesWithWeapon(card) ? Math.Floor(Loadout.WeaponPaid * MoneyBack) : 0);

        public double MoneyBackFor(string slot) => Math.Floor(Loadout.Gear[slot].Paid * MoneyBack);

        public Fitting Fit(ShopCard card)
        {
            switch (card.Kind)
            {
                case CardKind.Risk: return new Fitting();
                case CardKind.Weapon:
                    if (MergesWithWeapon(card)) return new Fitting { Merges = true, Slot = "main" };
                    return Rules.Weapons[card.Id].TwoHanded && Loadout.Gear.Has("off") ? new Fitting { Taken = new[] { "off" } } : new Fitting { Slot = "main" };
                case CardKind.Work:
                    return Loadout.WorksDone < MostWorks ? new Fitting() : new Fitting { Refusal = "Your weapon already holds 5 works. It takes no more." };
            }
            var item = Rules.Item(card.Id);
            if (card.Rarity < 3 && item.FixedRarity == null)
                foreach (var worn in Loadout.Gear)
                    if (worn.Value.Id == card.Id && worn.Value.Rarity == card.Rarity) return new Fitting { Merges = true, Slot = worn.Key };
            if (item.Slot == "off" && Loadout.Weapon.TwoHanded) return new Fitting { Refusal = "Your weapon is two-handed, your off hand counts as full." };
            var free = item.Places.FirstOrDefault(place => !Loadout.Gear.Has(place));
            return free != null ? new Fitting { Slot = free } : new Fitting { Taken = item.Places };
        }

        private bool MergesWithWeapon(ShopCard card) =>
            card.Kind == CardKind.Weapon && card.Rarity < 3 && card.Id == Loadout.WeaponId && card.Rarity == Loadout.WeaponRarity;

        public bool Sell(string slot)
        {
            if (!Loadout.Gear.Has(slot)) return false;
            Gold += MoneyBackFor(slot);
            Loadout.Gear.Remove(slot);
            Loadout.Rebuild();
            return true;
        }

        public bool Buy(int place)
        {
            var card = _shop[place];
            if (card == null || Gold < CostOf(card)) return false;
            var fit = Fit(card);
            if (!fit.CanBuy) return false;
            Gold -= CostOf(card);
            switch (card.Kind)
            {
                case CardKind.Risk: TakeRisk(card.Id); break;
                case CardKind.Weapon: TakeWeapon(card, fit.Merges); break;
                case CardKind.Work:
                    Loadout.WeaponWork.TryGetValue(card.Id, out var percent);
                    Loadout.WeaponWork[card.Id] = percent + card.Percent;
                    Loadout.WorksDone++;
                    Loadout.WeaponPaid += card.Price;
                    break;
                default: PutOn(card, fit); break;
            }
            _shop[place] = null;
            Loadout.Rebuild();
            return true;
        }

        private void PutOn(ShopCard card, Fitting fit)
        {
            if (!fit.Merges)
            {
                Loadout.Gear[fit.Slot!] = new GearPiece(card.Id, card.Rarity, card.Element, card.Price);
                return;
            }
            var worn = Loadout.Gear[fit.Slot!];
            worn.Rarity++;
            worn.Element ??= card.Element;
            worn.Paid += card.Price;
        }

        private void TakeWeapon(ShopCard card, bool merges)
        {
            if (merges)
            {
                Loadout.WeaponRarity++;
                Loadout.WeaponElement ??= card.Element;
                Loadout.WeaponPaid += card.Price;
                return;
            }
            Loadout.WeaponId = card.Id;
            Loadout.WeaponRarity = card.Rarity;
            Loadout.WeaponElement = card.Element;
            Loadout.WeaponPaid = card.Price;
            Loadout.WeaponWork.Clear();
            Loadout.WorksDone = 0;
            if (!Loadout.Weapon.TwoHanded) return;

            // With both hands full, cards for the off hand are worth nothing. Deal others in their place.
            for (var i = 0; i < Slots; i++)
            {
                var other = _shop[i];
                if (other == null || other.Kind != CardKind.Item || other.Locked || Rules.Item(other.Id).Slot != "off") continue;
                _shop[i] = NewCard();
            }
        }

        internal void TakeRisk(string id)
        {
            _risks.Add(id);
            Loadout.Blessings.Add(Rules.Risks[id].Gift);
            Loadout.Blessings.Add(Rules.Risks[id].Curse);
        }

        internal string DrawRisk()
        {
            var left = Rules.Risks.Keys.Where(id => !_risks.Contains(id)).ToList();
            return left[Rng.Below(left.Count)];
        }

        /// <param name="place">"main" for the weapon, or the slot of a ring.</param>
        public bool Forge(string place, string element)
        {
            if (Smith == null || !Smith.Offer.Contains(element) || Gold < SmithPrice) return false;
            if (place == "main")
            {
                if (Loadout.Weapon.InnateElement != null || Loadout.WeaponElement == element) return false;
                Loadout.WeaponElement = element;
            }
            else
            {
                var ring = Loadout.Gear.At(place);
                if (ring == null || !place.StartsWith("ring", StringComparison.Ordinal) || ring.Element == element) return false;
                ring.Element = element;
            }
            Gold -= SmithPrice;
            Smith.JobsDone++;
            Loadout.Rebuild();
            return true;
        }

        private void CallTheSmith()
        {
            _rerolls = 0;
            Smith = null;
            if (!SmithIsComing) return;
            SmithIsComing = false;
            var elements = Rules.Elements.Select(element => element.Id).ToList();
            Smith = new Blacksmith(new[] { TakeOne(elements), TakeOne(elements), TakeOne(elements) });
        }

        private void OpenShop()
        {
            DealCards();
            if (!TreatIsComing) return;
            TreatIsComing = false;
            const int epic = 2;
            var items = ItemsFor(epic, anyRarity: true);
            var item = items[Rng.Below(items.Count)];
            _shop[Math.Max(0, Array.FindIndex(_shop, card => !card!.Locked))] = new ShopCard
            {
                Kind = CardKind.Item,
                Id = item.Id,
                Rarity = epic,
                Price = RoundHalfUp(item.Price * Rules.Rarities[epic].Price * Inflation * .5),
                Treat = true,
            };
        }

        /// <summary>Four places, anything can come. Only doubles are refused. A locked card stays where it is.</summary>
        private void DealCards()
        {
            for (var i = 0; i < Slots; i++)
                if (_shop[i]?.Locked != true) _shop[i] = null;
            for (var i = 0; i < Slots; i++)
                if (_shop[i] == null) _shop[i] = NewCard();
        }

        private ShopCard NewCard()
        {
            ShopCard card;
            do card = DrawCard();
            while (_shop.Any(other => other?.Key == card.Key));
            return card;
        }

        private ShopCard DrawCard()
        {
            var rarity = DrawRarity();
            var what = Rng.Next();
            if (Round > 1 && _risks.Count < MostRisks && !_shop.Any(card => card?.Kind == CardKind.Risk) && Rng.Next() < .05)
                return new ShopCard { Kind = CardKind.Risk, Id = DrawRisk(), Rarity = 2 };
            if (what < .28)
            {
                var weapon = DrawWeapon(rarity);
                if (weapon != null) return weapon;
            }
            if (what < .52 && Loadout.WorksDone < MostWorks)
            {
                var work = Rules.Upgrades[Rng.Below(Rules.Upgrades.Count)];
                return new ShopCard { Kind = CardKind.Work, Id = work.Id, Rarity = rarity, Percent = RoundHalfUp(work.Amount * Rules.Rarities[rarity].ItemPower), Price = PriceOf(work.Price, rarity) };
            }
            return DrawItem(rarity);
        }

        private int DrawRarity()
        {
            var weights = RarityWeights;
            var left = Rng.Next() * weights.Sum();
            for (var i = 0; i < weights.Count; i++)
                if ((left -= weights[i]) < 0) return i;
            return 0;
        }

        /// <summary>Only weapons that would be a step up. Null if there is none.</summary>
        private ShopCard? DrawWeapon(int rarity)
        {
            var better = Loadout.Hero.Weapons.Where(id => rarity > Loadout.WeaponRarity || rarity == Loadout.WeaponRarity && (id != Loadout.WeaponId || rarity < 3)).ToList();
            if (better.Count == 0) return null;
            var weapon = better[Rng.Below(better.Count)];
            var element = Rules.Weapons[weapon].InnateElement == null && Rng.Next() < Rules.WeaponElementOdds[rarity] ? Rules.Elements[Rng.Below(9)].Id : null;
            return new ShopCard { Kind = CardKind.Weapon, Id = weapon, Rarity = rarity, Element = element, Price = RoundHalfUp(PriceOf(23, rarity) * (element != null ? 1.2 : 1)) };
        }

        /// <summary>The table leans towards what the hero already is: his road, his set, and twins that could merge.</summary>
        private ShopCard DrawItem(int rarity)
        {
            var items = ItemsFor(rarity, anyRarity: false);
            var lead = Loadout.Lead?.ToString().ToLowerInvariant();
            double Weight(ItemDef item)
            {
                var worn = item.Set != null && Loadout.Sets.TryGetValue(item.Set, out var pieces) ? pieces : 0;
                return (1 + (lead != null && item.Road == lead ? .5 : 0) + worn * 1.6)
                    * (item.FixedRarity != null ? 1.8 : 1)
                    * (IsWorn(item.Id) ? 5 : 1);
            }
            var left = Rng.Next() * items.Aggregate(0.0, (sum, item) => sum + Weight(item));
            var drawn = items[0];
            foreach (var item in items)
                if ((left -= Weight(item)) < 0)
                {
                    drawn = item;
                    break;
                }
            var element = drawn.Slot == "ring" && Rng.Next() < Rules.RingElementOdds[rarity] ? drawn.Element : null;
            return new ShopCard { Kind = CardKind.Item, Id = drawn.Id, Rarity = rarity, Element = element, Price = RoundHalfUp(PriceOf(drawn.Price, rarity) * (element != null ? 1.2 : 1)) };
        }

        private bool IsWorn(string id) => Loadout.Gear.Values.Any(piece => piece.Id == id);

        /// <param name="anyRarity">The treasure may be something already worn, but never one of the items with a rarity of their own.</param>
        private List<ItemDef> ItemsFor(int rarity, bool anyRarity)
        {
            bool Twin(ItemDef item) => Loadout.Gear.Values.Any(piece => piece.Id == item.Id && piece.Rarity == rarity);
            return Rules.Items.Where(item =>
                item.CanBeWornBy(Loadout.HeroId, Loadout.Hero)
                && !(item.Slot == "off" && Loadout.Weapon.TwoHanded)
                && (anyRarity
                    ? item.FixedRarity == null
                    : (item.FixedRarity == null || item.FixedRarity == rarity) && (!IsWorn(item.Id) || item.FixedRarity == null && rarity < 3 && Twin(item)))).ToList();
        }

        private double PriceOf(double price, int rarity) =>
            RoundHalfUp(price * Rules.Rarities[rarity].Price * Inflation * (1 + Loadout.Mods["tax"]));
    }
}
