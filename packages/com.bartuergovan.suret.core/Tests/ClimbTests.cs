using System;
using System.Linq;
using NUnit.Framework;
using Suret.Core;
using Suret.Data;

namespace Suret.Tests
{
    /// <summary>
    /// A bot climbed the mountain of the web game 60 times: up to five rounds each, the last one with a boss, with the shops, the roads and the strangers
    /// between them. The same hands in C# must live through the same climbs, down to the dice.
    /// </summary>
    public class ClimbTests
    {
        private readonly Rules _rules = Golden.ReadRules();

        // sin and cos may differ in the last digit between JavaScript, .NET and Mono, and a climb adds up 10000 steps of that.
        private const double HeroTolerance = 1e-3;
        private const double Tolerance = 1e-6;
        // At the gate 90 seconds pass in one fight, with a crowd that pushes each other all the time.
        private const double LongFightTolerance = 1e-4;
        // Sixty foes and more, and what is compared is the sum of all their places. The real mistakes this test has found were a thousand times bigger.
        private const double ThickCrowdTolerance = 1e-3;

        [Test]
        public void Every_climb_goes_as_in_the_web_game()
        {
            foreach (var expected in Golden.Read<ClimbCase>("climbs.json")) Replay(expected);
        }

        [Test]
        public void The_upper_half_of_the_mountain_goes_as_in_the_web_game()
        {
            foreach (var expected in Golden.Read<ClimbCase>("heights.json")) Replay(expected);
        }

        [Test]
        public void Every_place_above_the_gate_fights_as_in_the_web_game()
        {
            foreach (var expected in Golden.Read<SlopeCase>("slopes.json"))
            {
                var knight = new Loadout(_rules, "knight") { WeaponId = expected.Weapon };
                knight.Blessings.Add("hp", 2500);
                knight.Blessings.Add("dmg", expected.Damage);
                knight.Rebuild();
                var climb = new Climb(_rules, knight, expected.Seed, Array.Empty<int>(), "troll", "bell");
                climb.Climbs(expected.Road, expected.Start);
                Fight(climb, expected.Round, "slope " + expected.Seed + " (" + expected.Way + ", " + expected.Weapon + ") round " + expected.Start + " in " + expected.Road.Place + ", " + expected.Road.Task + ": ", ThickCrowdTolerance);
            }
        }

        [Test]
        public void Every_keeper_of_the_summit_fights_as_in_the_web_game()
        {
            foreach (var expected in Golden.Read<GateCase>("summits.json"))
            {
                var knight = new Loadout(_rules, "knight") { WeaponId = expected.Weapon };
                knight.Blessings.Add("hp", 2500);
                knight.Blessings.Add("dmg", expected.Damage);
                if (expected.Leech > 0) knight.Blessings.Add("leech", expected.Leech);
                knight.Rebuild();
                var climb = new Climb(_rules, knight, expected.Seed, Array.Empty<int>(), "troll", expected.Boss);
                climb.Climbs(new RoadChoice { Place = "summit", Variant = 0 }, Climb.LastStop);
                Fight(climb, expected.Round, expected.Boss + " " + expected.Seed + ": ", LongFightTolerance);
                Assert.That(climb.Phase, Is.EqualTo(expected.Won ? ClimbPhase.Won : ClimbPhase.Lost), expected.Boss + " " + expected.Seed);
            }
        }

        [Test]
        public void Every_hero_meets_his_own_keepers_as_in_the_web_game()
        {
            var wrong = new System.Collections.Generic.List<string>();
            foreach (var expected in Golden.Read<KeeperCase>("keepers.json"))
            {
                var saves = new Saves();
                saves.Of(expected.Hero).Ranks = expected.Tree;
                var loadout = saves.Equip(_rules, expected.Hero);
                loadout.WeaponId = expected.Weapon;
                loadout.Blessings.Add("hp", expected.Health);
                loadout.Blessings.Add("dmg", expected.Damage);
                loadout.Rebuild();
                var climb = new Climb(_rules, loadout, expected.Seed, Array.Empty<int>(), "troll", expected.Boss);
                climb.Climbs(new RoadChoice { Place = "summit", Variant = 0 }, Climb.LastStop);
                try { Fight(climb, expected.Round, expected.Boss + " " + expected.Seed + ": ", HeroTolerance); }
                catch (AssertionException first) { wrong.Add(first.Message.Trim()); }
            }
            Assert.That(wrong, Is.Empty, wrong.Count + " fights went another way");
        }

        [Test]
        public void Every_boss_at_the_gate_fights_as_in_the_web_game()
        {
            foreach (var expected in Golden.Read<GateCase>("gates.json"))
            {
                var knight = new Loadout(_rules, "knight") { WeaponId = expected.Weapon };
                knight.Blessings.Add("hp", 900);
                knight.Blessings.Add("dmg", expected.Damage);
                if (expected.Leech > 0) knight.Blessings.Add("leech", expected.Leech);
                knight.Rebuild();
                var climb = new Climb(_rules, knight, expected.Seed, Array.Empty<int>(), expected.Boss);
                climb.Climbs(new RoadChoice { Place = "pass", Variant = 0 }, Climb.GateStop);
                Fight(climb, expected.Round, expected.Boss + " " + expected.Seed + ": ", LongFightTolerance);
            }
        }

        [Test]
        public void Every_road_of_the_tree_fights_as_in_the_web_game()
        {
            foreach (var expected in Golden.Read<PowerCase>("powers.json"))
            {
                var saves = new Saves { Rune = expected.Rune };
                saves.Of("knight").Ranks = expected.Tree;
                if (expected.Rune != null) saves.Runes.Add(expected.Rune, expected.RuneRarity);
                var knight = saves.Equip(_rules, "knight");
                knight.WeaponId = expected.Weapon;
                knight.Blessings.Add("hp", expected.Health);
                knight.Rebuild();
                var name = "powers " + expected.Seed + ": ";
                var climb = new Climb(_rules, knight, expected.Seed, Array.Empty<int>(), "troll");
                Assert.That(climb.Gold, Is.EqualTo(expected.Gold), name + "gold at the start");
                Assert.That(climb.Loadout.WeaponRarity, Is.EqualTo(expected.Rarity), name + "weapon at the start");
                if (expected.Place != null) climb.Climbs(new RoadChoice { Place = expected.Place, Variant = 0 }, expected.Start);
                Fight(climb, expected.Round, name);
                Assert.That(climb.Hero.CameBack, Is.EqualTo(expected.Revived), name + "came back");
                Assert.That(climb.SoulsEarned, Is.EqualTo(expected.Souls), name + "souls");
            }
        }

        [Test]
        public void Every_hero_fights_as_in_the_web_game()
        {
            var wrong = new System.Collections.Generic.List<string>();
            var cases = Golden.Read<HeroCase>("heroes.json");
            foreach (var expected in cases)
            {
                var saves = new Saves();
                saves.Of(expected.Hero).Ranks = expected.Tree;
                var hero = saves.Equip(_rules, expected.Hero);
                hero.WeaponId = expected.Weapon;
                hero.WeaponRarity = expected.Rarity;
                hero.Blessings.Add("hp", expected.Health);
                foreach (var worn in expected.Gear) hero.Gear.Add(worn.Slot, new GearPiece(worn.Id, worn.Rarity, worn.Element));
                hero.Rebuild();
                var climb = new Climb(_rules, hero, expected.Seed, Array.Empty<int>(), "troll", "bell");
                if (expected.Place != null) climb.Climbs(new RoadChoice { Place = expected.Place, Variant = 0 }, expected.Start);
                try { Fight(climb, expected.Round, expected.Hero + " " + expected.Seed + " (" + expected.Way + ", " + expected.Weapon + ", road " + hero.Path + "): ", HeroTolerance); }
                catch (AssertionException first) { wrong.Add(first.Message.Trim()); }
            }
            Assert.That(wrong, Is.Empty, wrong.Count + " of " + cases.Count + " rounds went another way");
        }

        [Test]
        public void Nothing_of_a_hero_is_lost_when_a_climb_is_left()
        {
            foreach (var id in _rules.Heroes.Keys)
            {
                var climb = new Climb(_rules, new Loadout(_rules, id), 11);
                var fight = climb.StartFight();
                for (var i = 0; i < 1500 && fight.Phase == FightPhase.Fighting; i++) fight.Step(new FightInput { X = Math.Sin(i * .02), Y = Math.Cos(i * .03), Skill = i % 90 == 0, Hold = i % 90 < 40, Dash = i % 130 == 0 });
                var body = climb.Write().Body;
                Assert.That(LeaveAndComeBack(climb).Write().Body, Is.EqualTo(body), id);
            }
        }

        private void Replay(ClimbCase expected)
        {
            var knight = new Loadout(_rules, "knight") { WeaponId = expected.Weapon };
            knight.Blessings.Add("hp", expected.ExtraHealth);
            if (expected.ExtraDamage > 0) knight.Blessings.Add("dmg", expected.ExtraDamage);
            knight.Rebuild();
            var climb = new Climb(_rules, knight, expected.Seed, expected.TalkAt, expected.Boss, expected.Summit);
            if (expected.Road != null) climb.Climbs(expected.Road, expected.Start);
            foreach (var round in expected.Rounds)
            {
                var name = "climb " + expected.Seed + " (" + expected.Way + ", " + expected.Weapon + ") round " + round.Round + " in " + climb.Road.Place + ", " + climb.Road.Task + ": ";
                Assert.That(climb.Round, Is.EqualTo(round.Round), name);
                Fight(climb, round, name, expected.Road != null ? LongFightTolerance : Tolerance);
                if (round.After == null)
                {
                    Assert.That(climb.Phase, Is.EqualTo(expected.Won ? ClimbPhase.Won : ClimbPhase.Lost), name);
                    if (expected.Souls is int souls) Assert.That(climb.SoulsEarned, Is.EqualTo(souls), name + "souls");
                    return;
                }
                Assert.That(climb.Phase, Is.EqualTo(ClimbPhase.Resting), name);
                CompareRest(round.After, climb, name + "shop opens ");
                climb.Gold += round.Gift;
                foreach (var action in round.Actions.Where(a => a[0] != "go")) Do(climb, action);
                CompareRest(round.End!, climb, name + "shop closes ");
                CompareHero(round.End!, climb, name + "shop closes ");
                var go = round.Actions.Find(a => a[0] == "go");
                climb = LeaveAndComeBack(climb);   // a saved climb must go on as if nobody had left
                if (go != null) climb.Go(climb.Roads[int.Parse(go[1])]);
                climb = LeaveAndComeBack(climb);
            }
        }

        private Climb LeaveAndComeBack(Climb climb) => Climb.Read(_rules, SavesJson.Read(SavesJson.Write(new Saves { Run = climb.Write() })).Run!);

        private static void Fight(Climb climb, ClimbRound round, string name, double tolerance = Tolerance)
        {
            var fight = climb.StartFight();
            var frames = round.Frames.ToDictionary(f => f.Step);
            for (var step = 0; fight.Phase == FightPhase.Fighting && step / ClimbRound.StepsPerInput < round.Inputs.Count; step++)
            {
                var hands = round.Inputs[step / ClimbRound.StepsPerInput];
                var pressed = step % ClimbRound.StepsPerInput == 0;   // buttons are pressed once, walking goes on
                fight.Step(new FightInput { X = hands[0]!.Value, Y = hands[1]!.Value, Aim = hands[2], Skill = pressed && hands[3] == 1, Second = pressed && hands.Count > 5 && hands[5] == 1, Dash = pressed && hands[4] == 1, Hold = hands.Count > 6 && hands[6] == 1, AimAt = hands.Count > 7 ? hands[7] : null });
                if (frames.TryGetValue(step + 1, out var frame)) CompareFight(frame, fight, name + "step " + frame.Step + " ", tolerance);
            }
        }

        private static void Do(Climb climb, System.Collections.Generic.List<string> action)
        {
            switch (action[0])
            {
                case "buy": climb.Buy(int.Parse(action[1])); break;
                case "sell": climb.Sell(action[1]); break;
                case "lock": climb.Shop[int.Parse(action[1])]!.Locked ^= true; break;
                case "forge": climb.Forge(action[1], action[2]); break;
                case "reroll": climb.Reroll(); break;
                case "answer": Assert.That(climb.Answer(int.Parse(action[1])), Is.Not.Empty); break;
                default: throw new ArgumentException(action[0]);
            }
        }

        private static void CompareFight(ClimbFrame expected, Fight fight, string when, double tolerance)
        {
            var hero = fight.Hero;
            Assert.That(fight.Climb.Kills, Is.EqualTo(expected.Kills), when + "kills");
            Assert.That(fight.Foes.Count, Is.EqualTo(expected.Foes), when + "foes");
            Assert.That(fight.Goal.Have, Is.EqualTo(expected.Have), when + "goal");
            Assert.That(hero.Face, Is.EqualTo(expected.Face), when + "face");
            Same(expected.X, hero.X, when + "x", tolerance);
            Same(expected.Y, hero.Y, when + "y", tolerance);
            Same(expected.Hp, hero.Hp, when + "health", tolerance);
            Same(expected.Sin, fight.SinNow, when + "sin", tolerance);
            Same(expected.Shell, hero.Shell, when + "shell", tolerance);
            Same(expected.FoeX, fight.Foes.Sum(f => f.X), when + "where the foes are", tolerance);
            Same(expected.FoeHp, fight.Foes.Sum(f => f.Hp), when + "health of the foes", tolerance);
            Assert.That(fight.Coins.Count, Is.EqualTo(expected.Coins), when + "coins");
            Assert.That(fight.Shots.Count + fight.FoeShots.Count, Is.EqualTo(expected.Shots), when + "shots");
            if (fight.Phase != FightPhase.Fighting) return;   // the last frame is taken after the round was paid out
            Same(expected.Gold, fight.Climb.Gold, when + "gold", tolerance);
            Assert.That(fight.Goal.Done, Is.EqualTo(expected.Done), when + "goal done");
        }

        private static void CompareRest(ClimbRest expected, Climb climb, string when)
        {
            Same(expected.Gold, climb.Gold, when + "gold");
            Assert.That(climb.NextPenalty, Is.EqualTo(expected.Penalty), when + "penalty");
            Assert.That(climb.Encounter?.Id, Is.EqualTo(expected.Talk), when + "encounter");
            Assert.That(climb.Smith?.Offer, Is.EqualTo(expected.Smith), when + "blacksmith");
            Assert.That(climb.Roads.Select(Words), Is.EqualTo(expected.Roads.Select(Words)), when + "roads");
            for (var i = 0; i < expected.Shop.Count; i++)
            {
                var card = expected.Shop[i];
                var mine = climb.Shop[i];
                Assert.That(mine?.Key, Is.EqualTo(card?.Key), when + "card " + i);
                if (card == null || mine == null) continue;
                Assert.That(mine.Rarity, Is.EqualTo(card.Rarity), when + card.Key + " rarity");
                Assert.That(mine.Element, Is.EqualTo(card.Element), when + card.Key + " element");
                Assert.That(mine.Price, Is.EqualTo(card.Price), when + card.Key + " price");
                Assert.That(climb.CostOf(mine), Is.EqualTo(card.Cost), when + card.Key + " cost");
            }
        }

        private static string Words(RoadChoice road) => road.Place + road.Variant + " " + road.Task + " " + road.Gift;

        private static void CompareHero(ClimbRest expected, Climb climb, string when)
        {
            var hero = climb.Loadout;
            Assert.That(hero.WeaponId, Is.EqualTo(expected.Weapon), when + "weapon");
            Assert.That(hero.WeaponRarity, Is.EqualTo(expected.WeaponRarity), when + "weapon rarity");
            Assert.That(hero.WeaponElement, Is.EqualTo(expected.Element), when + "weapon element");
            Assert.That(hero.WeaponWork, Is.EquivalentTo(expected.Work), when + "work");
            Assert.That(
                hero.Gear.Select(g => g.Key + " " + g.Value.Id + g.Value.Rarity + g.Value.Element + g.Value.Paid),
                Is.EqualTo(expected.Gear.Select(g => g.Slot + " " + g.Id + g.Rarity + g.Element + g.Paid)), when + "gear");
            Assert.That(hero.Elements, Is.EqualTo(expected.Elements), when + "elements");
            Assert.That(climb.Risks, Is.EqualTo(expected.Risks), when + "risks");
            Same(expected.MaxHp, Stats.MaxHpOf(hero), when + "full health");
            Assert.That(climb.Souls, Is.EqualTo(expected.Souls), when + "souls");
        }

        private static void Same(double expected, double actual, string what, double tolerance = Tolerance) =>
            Assert.That(actual, Is.EqualTo(expected).Within(tolerance), what);

        [Test]
        public void The_same_seed_plays_the_same_fight_twice()
        {
            double Play()
            {
                var fight = new Climb(_rules, new Loadout(_rules, "knight"), 5).StartFight();
                while (fight.Phase == FightPhase.Fighting) fight.Step(new FightInput { X = Math.Cos(fight.Time), Y = Math.Sin(fight.Time), Dash = true });
                return fight.Hero.X + fight.Hero.Hp + fight.Climb.Kills;
            }
            Assert.That(Play(), Is.EqualTo(Play()));
        }

        [Test]
        public void A_finished_fight_does_not_move()
        {
            var fight = new Climb(_rules, new Loadout(_rules, "knight"), 3).StartFight();
            while (fight.Phase == FightPhase.Fighting) fight.Step(new FightInput());
            var time = fight.Time;
            fight.Step(new FightInput { X = 1 });
            Assert.That(fight.Time, Is.EqualTo(time));
            Assert.That(fight.Happenings, Is.Empty);
        }

        [Test]
        public void A_stunned_goblin_does_not_learn_to_shoot()
        {
            // The web game had this mistake. It was found while the rules were moved here, and fixed in both.
            var knight = new Loadout(_rules, "knight") { WeaponId = "hammer" };
            var fight = new Climb(_rules, knight, 2).StartFight();
            while (fight.Phase == FightPhase.Fighting)
            {
                fight.Step(new FightInput());
                Assert.That(fight.FoeShots, Is.Empty);
            }
        }
    }
}
