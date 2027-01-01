using System;
using System.Linq;

namespace Suret.Core
{
    public sealed partial class Climb
    {
        /// <summary>1 soul for the first finished round, 2 for the second and so on, more for the two great bosses and for every 36 foes.</summary>
        public int SoulsEarned
        {
            get
            {
                var done = Phase == ClimbPhase.Lost || Phase == ClimbPhase.Fighting ? Round - 1 : Round;
                return done * (done + 1) / 2 + (_felled.Contains(GateBoss) ? 8 : 0) + (_felled.Contains(SummitBoss) ? 25 : 0) + Souls + Kills / 36;
            }
        }

        public ClimbRecord Write() => new ClimbRecord
        {
            HeroId = Loadout.HeroId,
            Dice = Rng.State,
            Round = Round,
            Resting = Phase == ClimbPhase.Resting,
            Gold = Gold,
            LooseGold = _looseGold,
            Souls = Souls,
            Kills = Kills,
            Road = Road,
            Roads = _roads.ToList(),
            Penalty = Penalty,
            NextPenalty = NextPenalty,
            Ambush = Ambush?.ToList(),
            GateBoss = GateBoss,
            SummitBoss = SummitBoss,
            Felled = _felled.ToList(),
            EncountersAt = EncountersAt.ToList(),
            TalkedTo = _talkedTo.ToList(),
            Encounter = Encounter?.Id,
            SmithIsComing = SmithIsComing,
            TreatIsComing = TreatIsComing,
            Rerolls = _rerolls,
            Risks = _risks.ToList(),
            Shop = _shop.Select(Write).ToList(),
            SmithOffer = Smith?.Offer.ToList(),
            SmithJobs = Smith?.JobsDone ?? 0,
            GoalDone = GoalDone,
            Weapon = Loadout.WeaponId,
            WeaponRarity = Loadout.WeaponRarity,
            WeaponElement = Loadout.WeaponElement,
            WeaponPaid = Loadout.WeaponPaid,
            WorksDone = Loadout.WorksDone,
            WeaponWork = Loadout.WeaponWork.ToDictionary(work => work.Key, work => work.Value),
            Gear = Loadout.Gear.Select(worn => new GearRecord { Slot = worn.Key, Id = worn.Value.Id, Rarity = worn.Value.Rarity, Element = worn.Value.Element, Paid = worn.Value.Paid }).ToList(),
            Blessings = Loadout.Blessings.All.ToDictionary(mod => mod.Key, mod => mod.Value),
            Tree = Loadout.TreeRanks.ToDictionary(rank => rank.Key, rank => rank.Value),
            Rune = Loadout.RuneId,
            RuneRarity = Loadout.RuneRarity,
            Body = Hero.Write().ToList(),
        };

        private static CardRecord? Write(ShopCard? card) => card == null ? null : new CardRecord
        {
            Kind = card.Kind, Id = card.Id, Rarity = card.Rarity, Price = card.Price, Element = card.Element, Percent = card.Percent, Treat = card.Treat, Locked = card.Locked,
        };

        private static ShopCard? Read(CardRecord? card) => card == null ? null : new ShopCard
        {
            Kind = card.Kind, Id = card.Id, Rarity = card.Rarity, Price = card.Price, Element = card.Element, Percent = card.Percent, Treat = card.Treat, Locked = card.Locked,
        };

        public static Climb Read(Rules rules, ClimbRecord record)
        {
            var loadout = new Loadout(rules, record.HeroId)
            {
                WeaponId = record.Weapon,
                WeaponRarity = record.WeaponRarity,
                WeaponElement = record.WeaponElement,
                WeaponPaid = record.WeaponPaid,
                WorksDone = record.WorksDone,
                RuneId = record.Rune,
                RuneRarity = record.RuneRarity,
            };
            foreach (var work in record.WeaponWork) loadout.WeaponWork.Add(work.Key, work.Value);
            foreach (var worn in record.Gear) loadout.Gear.Add(worn.Slot, new GearPiece(worn.Id, worn.Rarity, worn.Element, worn.Paid));
            foreach (var rank in record.Tree) loadout.TreeRanks.Add(rank.Key, rank.Value);
            loadout.Blessings.Add(record.Blessings);
            loadout.Rebuild();

            var climb = new Climb(rules, loadout, 0, record.EncountersAt, record.GateBoss, record.SummitBoss)
            {
                Round = record.Round,
                Phase = record.Resting ? ClimbPhase.Resting : ClimbPhase.Fighting,
                Gold = record.Gold,
                Souls = record.Souls,
                Kills = record.Kills,
                Road = record.Road,
                Penalty = record.Penalty,
                NextPenalty = record.NextPenalty,
                Ambush = record.Ambush?.ToList(),
                Encounter = record.Encounter == null ? null : rules.Talks.Find(talk => talk.Id == record.Encounter),
                SmithIsComing = record.SmithIsComing,
                TreatIsComing = record.TreatIsComing,
                GoalDone = record.GoalDone,
                Smith = record.SmithOffer == null ? null : new Blacksmith(record.SmithOffer) { JobsDone = record.SmithJobs },
            };
            climb._looseGold = record.LooseGold;
            climb._rerolls = record.Rerolls;
            climb._roads.AddRange(record.Roads);
            climb._talkedTo.AddRange(record.TalkedTo);
            climb._risks.AddRange(record.Risks);
            climb._felled.UnionWith(record.Felled);
            for (var i = 0; i < Math.Min(Slots, record.Shop.Count); i++) climb._shop[i] = Read(record.Shop[i]);
            climb.Hero.Read(record.Body);
            climb.Rng.State = record.Dice;
            return climb;
        }
    }
}
