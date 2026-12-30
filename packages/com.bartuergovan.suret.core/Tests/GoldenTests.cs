using System.Linq;
using NUnit.Framework;
using Suret.Core;

namespace Suret.Tests
{
    /// <summary>The web game answered these questions first. The C# rules must give the same answers.</summary>
    public class GoldenTests
    {
        private readonly Rules _rules = Golden.ReadRules();
        // Both sides use 64-bit floats, but may add in another order. One part in a billion is far below anything a player can feel.
        private const double Tolerance = 1e-9;

        private static void Same(double expected, double actual, string what) =>
            Assert.That(actual, Is.EqualTo(expected).Within(Tolerance * System.Math.Max(1, System.Math.Abs(expected))), what);

        [Test]
        public void Rng_gives_the_same_numbers_as_the_web_game()
        {
            foreach (var expected in Golden.Read<RngCase>("rng.json"))
            {
                var rng = new Rng(expected.Seed);
                foreach (var draw in expected.Draws) Assert.That(rng.Next(), Is.EqualTo(draw), "seed " + expected.Seed);
            }
        }

        [Test]
        public void Weapons_do_as_well_against_each_crowd()
        {
            foreach (var expected in Golden.Read<EffectCase>("effects.json"))
                Same(expected.Effect, Armor.EffectAt(_rules, expected.Place, expected.Round, expected.Blow), expected.Blow + " in " + expected.Place + " " + expected.Round);
        }

        [Test]
        public void Powers_add_up_to_the_same_totals()
        {
            var number = 0;
            foreach (var expected in Golden.Read<StatsCase>("stats.json"))
            {
                var name = "case " + number++ + " (" + expected.Hero + ")";
                var loadout = expected.Build(_rules);
                foreach (var key in expected.Mods.Keys.Union(loadout.Mods.All.Keys))
                    Same(expected.Mods.TryGetValue(key, out var value) ? value : 0, loadout.Mods[key], name + " mod " + key);
                Assert.That(loadout.Elements, Is.EquivalentTo(expected.Elements), name + " elements");
                Assert.That(loadout.Sets, Is.EquivalentTo(expected.Sets), name + " sets");
                Assert.That(loadout.CountOf(Road.Tank), Is.EqualTo(expected.Roads["tank"]), name + " tank");
                Assert.That(loadout.CountOf(Road.Fighter), Is.EqualTo(expected.Roads["fighter"]), name + " fighter");
                Assert.That(loadout.CountOf(Road.Caster), Is.EqualTo(expected.Roads["caster"]), name + " caster");
                Assert.That(loadout.Lead?.ToString().ToLowerInvariant(), Is.EqualTo(expected.Lead), name + " lead");
            }
        }

        [Test]
        public void Stats_are_the_same_in_calm_and_in_the_middle_of_a_fight()
        {
            var number = 0;
            foreach (var expected in Golden.Read<StatsCase>("stats.json"))
            {
                var name = "case " + number++ + " (" + expected.Hero + ") ";
                var stats = Stats.Of(expected.Build(_rules), expected.Condition);
                Same(expected.Stats.MaxHp, stats.MaxHp, name + "health");
                Same(expected.Stats.Speed, stats.Speed, name + "speed");
                Same(expected.Stats.Damage, stats.Damage, name + "damage");
                Same(expected.Stats.Cooldown, stats.Cooldown, name + "cooldown");
                Same(expected.Stats.Area, stats.Area, name + "area");
                Same(expected.Stats.Critical, stats.Critical, name + "critical");
                Same(expected.Stats.SkillCooldown, stats.SkillCooldown, name + "skill cooldown");
                Same(expected.Stats.Magnet, stats.Magnet, name + "magnet");
            }
        }
    }
}
