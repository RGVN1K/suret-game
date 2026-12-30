using System.Linq;
using NUnit.Framework;
using Suret.Core;

namespace Suret.Tests
{
    /// <summary>Rules a designer would say out loud, each written down as one small test.</summary>
    public class LoadoutTests
    {
        private static Loadout Knight() => new Loadout(Golden.Rules, "knight");

        [Test]
        public void A_hero_starts_with_the_first_weapon_on_the_list()
        {
            foreach (var hero in Golden.Rules.Heroes)
                Assert.That(new Loadout(Golden.Rules, hero.Key).WeaponId, Is.EqualTo(hero.Value.Weapons[0]));
        }

        [Test]
        public void Taking_an_item_off_leaves_nothing_behind()
        {
            var knight = Knight();
            var before = Stats.Of(knight, new Condition());
            knight.Gear["head"] = new GearPiece("helm", 3);
            knight.Rebuild();
            Assert.That(Stats.Of(knight, new Condition()).MaxHp, Is.GreaterThan(before.MaxHp));

            knight.Gear.Remove("head");
            knight.Rebuild();
            Assert.That(Stats.Of(knight, new Condition()).MaxHp, Is.EqualTo(before.MaxHp));
            Assert.That(knight.Mods.All, Is.Empty);
        }

        [Test]
        public void A_rarer_copy_of_an_item_is_stronger()
        {
            var last = 0.0;
            for (var rarity = 0; rarity < 4; rarity++)
            {
                var knight = Knight();
                knight.Gear["head"] = new GearPiece("helm", rarity);
                knight.Rebuild();
                Assert.That(knight.Mods["armor"], Is.GreaterThan(last));
                last = knight.Mods["armor"];
            }
        }

        [Test]
        public void An_item_with_a_fixed_rarity_is_not_scaled()
        {
            var item = Golden.Rules.Items.First(i => i.FixedRarity == 3 && i.Hero == null && i.Family == null && i.Set == null);
            var knight = Knight();
            knight.Gear[item.Slot] = new GearPiece(item.Id, 3);
            knight.Rebuild();
            foreach (var mod in item.Mods) Assert.That(knight.Mods[mod.Key], Is.EqualTo(mod.Value), item.Id + " " + mod.Key);
        }

        [Test]
        public void An_element_never_goes_above_level_three()
        {
            var knight = Knight();
            foreach (var slot in new[] { "head", "chest", "legs", "feet", "neck" })
                knight.Gear[slot] = new GearPiece(Golden.Rules.Items.First(i => i.Slot == slot && i.CanBeWornBy("knight", knight.Hero)).Id, 0, "fire");
            knight.Rebuild();
            Assert.That(knight.Elements["fire"], Is.EqualTo(3));
        }

        [Test]
        public void The_second_copy_of_a_switch_becomes_damage()
        {
            var one = Knight();
            var two = Knight();
            one.TreeRanks["p0k"] = 1;                                                      // "Shield bash" from the tree
            two.TreeRanks["p0k"] = 1;
            foreach (var piece in Golden.Rules.Items.Where(i => i.Set == "knight").Take(4))  // and again from four Lion pieces
                two.Gear[piece.Slot] = new GearPiece(piece.Id, 0);
            one.Rebuild();
            two.Rebuild();
            var fromItems = two.Gear.Values.Sum(g => Golden.Rules.Item(g.Id).Mods.TryGetValue("dmg", out var v) ? v : 0);
            Assert.That(two.Mods["blockBlast"], Is.EqualTo(2));
            Assert.That(two.Mods["dmg"] - fromItems - one.Mods["dmg"], Is.EqualTo(.12).Within(1e-9));
        }
    }

    public class RulesTests
    {
        [Test]
        public void The_tables_point_only_to_things_that_exist()
        {
            var rules = Golden.Rules;
            Assert.That(rules.Heroes.Count, Is.EqualTo(12));
            foreach (var hero in rules.Heroes)
            {
                Assert.That(hero.Value.Weapons, Is.Not.Empty.And.All.Matches<string>(w => rules.Weapons.ContainsKey(w)), hero.Key);
                Assert.That(rules.Trees.ContainsKey(hero.Key) && rules.Sets.ContainsKey(hero.Key), hero.Key);
                var ids = rules.Trees[hero.Key].Select(n => n.Id).ToList();
                foreach (var node in rules.Trees[hero.Key])
                    Assert.That(node.Needs.Concat(node.Excludes == null ? new string[0] : new[] { node.Excludes }), Is.SubsetOf(ids), hero.Key + " " + node.Id);
            }
            var slots = rules.Slots.Select(s => s.TrimEnd('1', '2')).ToList();
            foreach (var item in rules.Items)
            {
                Assert.That(slots, Does.Contain(item.Slot), item.Id);
                Assert.That(item.Hero == null || rules.Heroes.ContainsKey(item.Hero), item.Id);
                Assert.That(item.Set == null || rules.Sets.ContainsKey(item.Set), item.Id);
                Assert.That(item.Name.En, Is.Not.Empty, item.Id);
                Assert.That(item.Name.Tr, Is.Not.Empty, item.Id);
            }
        }

        [Test]
        public void Every_hero_has_something_to_wear_in_every_slot()
        {
            foreach (var hero in Golden.Rules.Heroes)
                foreach (var slot in Golden.Rules.Slots.Where(s => s != "main"))   // the main hand holds the weapon
                    Assert.That(Golden.Rules.Items.Any(i => i.Slot == slot.TrimEnd('1', '2') && i.CanBeWornBy(hero.Key, hero.Value)), hero.Key + " " + slot);
        }
    }
}
