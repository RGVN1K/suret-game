using System;
using System.Collections.Generic;
using System.Linq;

namespace Suret.Core
{
    /// <summary>
    /// Two or three times in a climb somebody stands on the road. What an answer brings is not written on it.
    /// </summary>
    public sealed partial class Climb
    {
        /// <summary>Who waits before the next stop. Null: nobody.</summary>
        public TalkDef? Encounter { get; internal set; }

        private IReadOnlyList<int> PlanEncounters()
        {
            var stops = new List<int> { 2, 3, 4, 6, 7, 8, 9 };
            var count = Rng.Next() < .4 ? 2 : 3;
            var chosen = new List<int>();
            while (chosen.Count < count) chosen.Add(TakeOne(stops));
            return chosen;
        }

        private TalkDef? MeetSomebody()
        {
            if (!EncountersAt.Contains(Round + 1)) return null;
            var strangers = Rules.Talks.Where(talk => !_talkedTo.Contains(talk.Id)).ToList();
            return strangers.Count == 0 ? null : strangers[Rng.Below(strangers.Count)];
        }

        /// <summary>Gives one of the three answers and says what came of it.</summary>
        public string Answer(int choice)
        {
            if (Encounter == null) return "";
            var id = Encounter.Id;
            Encounter = null;
            _talkedTo.Add(id);
            switch (id)
            {
                case "dwarf": return MeetDwarf(choice);
                case "seer": return MeetSeer(choice);
                case "altar": return MeetBloodStone(choice);
                case "camp": return MeetCamp(choice);
                case "blade": return MeetSingingSword(choice);
                case "dice": return MeetGambler(choice);
                case "pup": return MeetWolfPup(choice);
                case "letter": return MeetMessenger(choice);
                case "frozen": return MeetFrozenClimber(choice);
                default: throw new InvalidOperationException("Nobody wrote what " + id + " does.");
            }
        }

        private string MeetDwarf(int choice)
        {
            if (choice == 0)
            {
                if (Rng.Next() >= .7) return SetAmbush("bomber", 4, "The rock was the lid of a trap. The firebombers have your scent and are waiting at the next stop.");
                SmithIsComing = true;
                return "The dwarf turned out to be a blacksmith. He will wait for you in the next shop and do the first job for free.";
            }
            if (choice == 2) return "The curses followed you for a long time.";
            var found = 18 + 5 * Round;
            Gold += found;
            if (Rng.Next() >= .45) return $"You found {found} gold. The dwarf gave you the longest curse on the mountain.";
            NextPenalty = "fast";
            return $"You found {found} gold. The dwarf screamed at the top of his lungs, and now the whole mountain knows you are coming.";
        }

        private string MeetSeer(int choice)
        {
            if (choice == 0)
            {
                if (Rng.Next() < .6) return "\"A long line,\" she says. " + Give("crit", .06, "Critical chance +6%");
                return "She scratches your skin with a finger and laughs at the color of your blood. " + Give("hp", -8, "Health -8");
            }
            if (choice == 1)
            {
                if (Gold < 25) return "Your purse is empty. \"Then I'll tell you for free,\" she says, \"you will be cold up there.\"";
                Gold -= 25;
                return "She opens her eyes. Both are made of gold. " + Give("dmg", .07, "Damage +7%");
            }
            if (Rng.Next() < .5) return GiveSouls(6, "She bursts out laughing. \"No one has said that in forty years.\" She gives you 6 souls.");
            NextPenalty = "poor";
            return "She does not smile. Your purse suddenly feels lighter: 25% less gold at the next stop.";
        }

        private string MeetBloodStone(int choice)
        {
            if (choice == 0)
            {
                Bless("hp", -10);
                return "The stone drinks, then gives back. " + Give("dmg", .11, "Health -10, Damage +11%");
            }
            if (choice == 2) return "A sound came from behind you, as if disappointed. Stones don't make sounds.";
            if (Rng.Next() < .5) return "The stone cracked. It was hollow. " + FindItem(2);
            return SetAmbush("wraith", 4, "The stone screamed. The black spirits heard it and are gathering at the next stop.");
        }

        private string MeetCamp(int choice)
        {
            if (choice == 0)
            {
                if (Rng.Next() < .65) return "For the first time in a long while you do not dream. " + Give("hp", 12, "Health +12");
                return SetAmbush("wolf", 6, "When you woke up there were only two spoons. The wolves have your scent, and their rings are set at the next stop.");
            }
            if (choice == 2) return GiveSouls(4, "A child of a village that fled a fire does not leave one burning. You gained 4 souls.");
            if (Rng.Next() < .5) return FindItem(1);
            var found = 25 + 4 * Round;
            Gold += found;
            return $"You found {found} gold and a badly written love letter.";
        }

        private string MeetSingingSword(int choice)
        {
            if (choice == 1) return "You hear the last verse for the first time. " + Give("rate", .05, "Attack speed +5%");
            if (choice == 2) return GiveSouls(5, "The two voices found each other, then one fell silent. You gained 5 souls.");
            if (Rng.Next() < .55 && Loadout.WeaponRarity < 3)
            {
                Loadout.WeaponRarity++;
                Loadout.Rebuild();
                return $"The sword turned to dust and its song passed into your weapon. Your weapon is now {Loadout.WeaponRarityDef.Name.En.ToLowerInvariant()}.";
            }
            Bless("rate", -.05);
            return "The sword stayed. Your shoulder came out. " + Give("dmg", .04, "Attack speed -5%, Damage +4%");
        }

        private string MeetGambler(int choice)
        {
            if (choice == 0)
            {
                if (Gold < 30) return "He looks at your purse and feels sorry for you. \"I don't lend. Mother never taught me.\"";
                if (Rng.Next() < .5)
                {
                    Gold += 50;
                    return "Even! Grinding his teeth, the goblin counts out 80 gold.";
                }
                Gold -= 30;
                return "Odd. The goblin makes a show of being sorry. Your 30 gold is gone.";
            }
            if (choice == 1)
            {
                if (Rng.Next() >= .6) return SetAmbush("goblin", 10, "The goblin whistles. It turns out he has a large family. You will meet them at the next stop.");
                Gold += 45;
                return "The goblin quietly hands you 45 gold. \"Let's keep it between us.\"";
            }
            if (Gold < 15) return "You don't have enough.";
            Gold -= 15;
            return "The loaded dice are yours now. " + Give("luck", 1, "Twice the chance of epic and legendary cards");
        }

        private string MeetWolfPup(int choice)
        {
            if (choice == 0)
            {
                if (Gold < 10) return "You have nothing to give. It still followed you for a while.";
                Gold -= 10;
                return "At night it curls up against you. " + Give("regen", .4, "Health per second +0.4");
            }
            if (choice == 2) return GiveSouls(5, "Two eyes came out of the dark, took the pup and let you go. You gained 5 souls.");
            if (Rng.Next() < .55) return "It does not scream. Your heart slows down. " + Give("hp", 14, "Health +14");
            return SetAmbush("wolf", 7, "Its mother was right behind you. The whole pack is at the next stop.");
        }

        private string MeetMessenger(int choice)
        {
            if (choice == 0)
            {
                Bless("hp", 10);
                return "Bread, cheese and an old charm. " + Give("armor", 1, "Health +10, Armor +1");
            }
            if (choice == 1) return GiveSouls(7, "\"What is up there is only a dream. The sleeper is below.\" Under it are the names of the people of the village who still live. You gained 7 souls.");
            NextPenalty = "hurt";
            TreatIsComing = true;
            return "You walked all night. You are tired and start the next stop at 75% health. Her father set aside one of his hidden things for you at half price.";
        }

        private string MeetFrozenClimber(int choice)
        {
            if (choice == 1) return GiveSouls(8, "It took a long time. As you buried him you understood that his hand was not pointing up but waving to someone. You gained 8 souls.");
            if (choice == 2) return "There are old notches in the rock to hold on to. " + Give("speed", .05, "Walking speed +5%");
            if (Rng.Next() < .6) return FindItem(2);
            var id = DrawRisk();
            TakeRisk(id);
            Loadout.Rebuild();
            var risk = Rules.Risks[id];
            return $"There was only one thing in the bag, and now it is yours. {risk.Name.En}: {risk.GiftText.En}. Its curse: {risk.CurseText.En}.";
        }

        private string Give(string mod, double amount, string words)
        {
            Bless(mod, amount);
            return words + ".";
        }

        private string GiveSouls(int count, string story)
        {
            Souls += count;
            return story;
        }

        private string SetAmbush(string kind, int count, string story)
        {
            Ambush = Enumerable.Repeat(kind, count).ToList();
            return story;
        }

        /// <summary>Something to wear for a slot that is still empty. If none is, gold.</summary>
        private string FindItem(int rarity)
        {
            var items = Rules.Items.Where(item =>
                item.FixedRarity == null
                && item.CanBeWornBy(Loadout.HeroId, Loadout.Hero)
                && !(item.Slot == "off" && Loadout.Weapon.TwoHanded)
                && item.Places.Any(place => !Loadout.Gear.Has(place))).ToList();
            if (items.Count == 0)
            {
                var gold = 30 * (rarity + 1);
                Gold += gold;
                return $"You found {gold} gold, your slots were already full.";
            }
            var found = items[Rng.Below(items.Count)];
            Loadout.Gear[found.Places.First(place => !Loadout.Gear.Has(place))] = new GearPiece(found.Id, rarity, null, found.Price);
            Loadout.Rebuild();
            return $"You put on: {Rules.Rarities[rarity].Name.En} {found.Name.En}.";
        }
    }
}
