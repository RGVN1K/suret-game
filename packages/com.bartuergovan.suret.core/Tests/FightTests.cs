using System;
using System.Linq;
using NUnit.Framework;
using Suret.Core;

namespace Suret.Tests
{
    /// <summary>A bot played 24 whole rounds in the web game. The same hands in C# must play the same rounds.</summary>
    public class FightTests
    {
        private readonly Rules _rules = Golden.ReadRules();

        // sin and cos may differ in the last digit between JavaScript, .NET and Mono, and a fight adds up 1800 steps of that.
        private const double Tolerance = 1e-6;

        [Test]
        public void A_whole_round_plays_out_like_in_the_web_game()
        {
            foreach (var expected in Golden.Read<FightCase>("fights.json"))
            {
                var knight = new Loadout(_rules, "knight") { WeaponId = expected.Weapon };
                knight.Mods.Add("foeHp", expected.Tough);
                var fight = new Fight(_rules, knight, expected.Seed);
                var name = "fight " + expected.Seed + " (" + expected.Way + ") ";
                Assert.That(fight.Variant, Is.EqualTo(expected.Variant), name + "map");
                var frames = expected.Frames.ToDictionary(f => f.Step);
                for (var step = 0; fight.Phase == FightPhase.Fighting; step++)
                {
                    fight.Step(Hands(expected, step));
                    if (frames.TryGetValue(step + 1, out var frame)) Compare(frame, fight, name + "step " + frame.Step + " ");
                }
                Assert.That(fight.Phase, Is.EqualTo(expected.Won ? FightPhase.Won : FightPhase.Lost), name);
            }
        }

        private static FightInput Hands(FightCase fight, int step)
        {
            var hands = fight.Inputs[step / FightCase.StepsPerInput];
            var pressed = step % FightCase.StepsPerInput == 0;   // buttons are pressed once, walking goes on
            return new FightInput { X = hands.X, Y = hands.Y, Aim = hands.Aim, Skill = pressed && hands.Skill, Dash = pressed && hands.Dash };
        }

        private static void Compare(FightFrame expected, Fight fight, string when)
        {
            Assert.That(fight.Kills, Is.EqualTo(expected.Kills), when + "kills");
            Assert.That(fight.Foes.Count, Is.EqualTo(expected.Foes), when + "foes");
            Assert.That(fight.Coins.Count, Is.EqualTo(expected.Coins), when + "coins");
            Assert.That(fight.Hero.Face, Is.EqualTo(expected.Face), when + "face");
            Same(expected.X, fight.Hero.X, when + "x");
            Same(expected.Y, fight.Hero.Y, when + "y");
            Same(expected.Hp, fight.Hero.Hp, when + "health");
            Same(expected.Vigil, fight.Hero.Vigil, when + "watch");
            Same(expected.Gold, fight.Gold, when + "gold");
            Same(expected.FoeX, fight.Foes.Sum(f => f.X), when + "where the foes are");
            Same(expected.FoeHp, fight.Foes.Sum(f => f.Hp), when + "health of the foes");
        }

        private static void Same(double expected, double actual, string what) => Assert.That(actual, Is.EqualTo(expected).Within(Tolerance), what);

        [Test]
        public void The_same_seed_plays_the_same_fight_twice()
        {
            double Play()
            {
                var fight = new Fight(_rules, new Loadout(_rules, "knight"), 5);
                while (fight.Phase == FightPhase.Fighting) fight.Step(new FightInput { X = Math.Cos(fight.Time), Y = Math.Sin(fight.Time), Dash = true });
                return fight.Hero.X + fight.Hero.Hp + fight.Kills;
            }
            Assert.That(Play(), Is.EqualTo(Play()));
        }

        [Test]
        public void A_finished_fight_does_not_move()
        {
            var fight = new Fight(_rules, new Loadout(_rules, "knight"), 3);
            while (fight.Phase == FightPhase.Fighting) fight.Step(new FightInput());
            var time = fight.Time;
            fight.Step(new FightInput { X = 1 });
            Assert.That(fight.Time, Is.EqualTo(time));
            Assert.That(fight.Happenings, Is.Empty);
        }
    }
}
