using NUnit.Framework;
using Suret.Core;

namespace Suret.Tests
{
    /// <summary>Hands that grab at anything in the trees of all heroes. What opens, what it costs and what comes back must match the web game.</summary>
    public class TreeTests
    {
        private readonly Rules _rules = Golden.ReadRules();

        [Test]
        public void Every_tree_opens_as_in_the_web_game()
        {
            foreach (var expected in Golden.Read<TreeCase>("trees.json"))
            {
                Assert.That(new SoulTree(_rules, expected.Hero, new HeroRecord()).Most, Is.EqualTo(expected.Most), expected.Hero + " can hold");
                foreach (var walk in expected.Walks) Follow(expected.Hero, walk);

                var broken = new HeroRecord { Souls = 3 };
                broken.Ranks.Add(_rules.Trees[expected.Hero][_rules.Trees[expected.Hero].Count - 1].Id, 1);
                broken.Ranks.Add("hp", 2);
                new SoulTree(_rules, expected.Hero, broken).Settle();
                Assert.That(broken.Souls, Is.EqualTo(expected.Settled), expected.Hero + " is paid back");
                Assert.That(broken.Ranks, Is.Empty, expected.Hero + " stands on nothing");
            }
        }

        private void Follow(string hero, TreeWalk walk)
        {
            var record = new HeroRecord();
            var tree = new SoulTree(_rules, hero, record);
            for (var i = 0; i < walk.Steps.Count; i++)
            {
                var step = walk.Steps[i];
                var when = hero + " " + i + " " + step[0] + " " + step[1] + ": ";
                switch (step[0])
                {
                    case "gain": Assert.That(tree.Gain(int.Parse(step[1])), Is.EqualTo(int.Parse(step[2])), when); break;
                    case "forget": tree.Forget(); break;
                    default:
                        Assert.That(Word(tree.StateOf(tree.Step(step[1]))), Is.EqualTo(step[2]), when);
                        Assert.That(tree.Learn(step[1]), Is.EqualTo(step[2] == "yes"), when);
                        break;
                }
                Assert.That(record.Souls, Is.EqualTo(int.Parse(step[3])), when + "souls");
            }
            Assert.That(record.Ranks, Is.EquivalentTo(walk.Ranks), hero + " ends with");
            Assert.That(tree.Held, Is.EqualTo(walk.Held), hero + " holds");
        }

        private static string Word(StepState state) =>
            state == StepState.Open ? "yes" : state == StepState.TooDear ? "poor" : state == StepState.Full ? "full" : state == StepState.Closed ? "closed" : "locked";
    }
}
