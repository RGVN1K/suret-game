using System.Linq;
using NUnit.Framework;
using Suret.Core;

namespace Suret.Tests
{
    /// <summary>Every stranger on the road, every answer, twelve throws of the dice each: the words and what they bring.</summary>
    public class EncounterTests
    {
        private readonly Rules _rules = Golden.ReadRules();
        private readonly EncounterCases _cases = Golden.ReadOne<EncounterCases>("encounters.json");

        [Test]
        public void Strangers_wait_before_the_same_stops()
        {
            foreach (var plan in _cases.Plans)
                Assert.That(new Climb(_rules, new Loadout(_rules, "knight"), plan.Seed).EncountersAt, Is.EqualTo(plan.At), "seed " + plan.Seed);
        }

        [Test]
        public void Every_answer_brings_the_same()
        {
            foreach (var expected in _cases.Meetings)
            {
                var name = expected.Talk + " answer " + expected.Choice + " seed " + expected.Seed + ": ";
                var knight = new Loadout(_rules, "knight") { WeaponId = expected.Weapon, WeaponRarity = expected.Rarity };
                knight.Rebuild();
                var climb = new Climb(_rules, knight, expected.Seed * 131, new int[0]) { Gold = expected.Start };
                climb.Encounter = _rules.Talks.Find(talk => talk.Id == expected.Talk);

                Assert.That(climb.Answer(expected.Choice), Is.EqualTo(expected.Says), name + "words");
                Assert.That(climb.Encounter, Is.Null, name + "is over");
                Assert.That(climb.Gold, Is.EqualTo(expected.Gold), name + "gold");
                Assert.That(climb.Souls, Is.EqualTo(expected.Souls), name + "souls");
                Assert.That(climb.NextPenalty, Is.EqualTo(expected.Penalty), name + "penalty");
                Assert.That(climb.SmithIsComing, Is.EqualTo(expected.Smith), name + "smith");
                Assert.That(climb.TreatIsComing, Is.EqualTo(expected.Treat), name + "treat");
                Assert.That(climb.Ambush, Is.EqualTo(expected.Ambush), name + "ambush");
                Assert.That(knight.WeaponRarity, Is.EqualTo(expected.WeaponRarity), name + "weapon");
                foreach (var mod in new[] { "crit", "hp", "dmg", "rate", "luck", "regen", "armor", "speed" })
                    Assert.That(knight.Blessings[mod], Is.EqualTo(expected.Blessings.TryGetValue(mod, out var amount) ? amount : 0).Within(1e-12), name + mod);
                Assert.That(knight.Gear.Select(piece => piece.Key + " " + piece.Value.Id + " " + piece.Value.Rarity), Is.EqualTo(expected.Gear), name + "gear");
                Assert.That(climb.Risks, Is.EqualTo(expected.Risks), name + "risks");
                Assert.That(climb.Rng.Next(), Is.EqualTo(expected.Next), name + "dice");
            }
        }
    }
}
