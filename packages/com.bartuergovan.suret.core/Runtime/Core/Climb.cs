using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Suret.Tests")]

namespace Suret.Core
{
    /// <summary>One way up from a stop: where it leads, what is asked there and what it pays.</summary>
    public sealed class RoadChoice
    {
        public string Place { get; set; } = "village";
        public string Task { get; set; } = "survive";
        /// <summary>gold, souls, card, smith or hp. Null: nothing is promised.</summary>
        public string? Gift { get; set; }
        /// <summary>Which of the painted maps of the place. Null only at the very first stop, where the fight draws it.</summary>
        public int? Variant { get; set; }
    }

    public enum ClimbPhase { Fighting, Resting, Won, Lost }

    /// <summary>
    /// A whole run up the mountain: rounds, the rests between them and everything the hero carries from one to the next.
    /// All chance comes from one <see cref="Rng"/>, so a seed and the choices of the player are enough to play it again.
    /// </summary>
    public sealed partial class Climb
    {
        /// <summary>Half way up stands a gate, and somebody holds it.</summary>
        public const int GateStop = 5;
        /// <summary>The summit. One fight without a crowd, against somebody who waited for this hero.</summary>
        public const int LastStop = 10;
        private const double GoldScale = 1.2;

        private readonly List<RoadChoice> _roads = new List<RoadChoice>();
        private double _looseGold;
        private readonly List<string> _talkedTo = new List<string>();
        private readonly HashSet<string> _felled = new HashSet<string>();

        /// <param name="encountersAt">Before which stops somebody waits on the road. Null: chance decides.</param>
        /// <param name="gateBoss">Who holds the gate. Null: chance decides, with a die of its own, so the rest of the climb does not depend on it.</param>
        /// <param name="summitBoss">Who waits at the top. Null: chance decides in the same way.</param>
        public Climb(Rules rules, Loadout loadout, int seed, IReadOnlyList<int>? encountersAt = null, string? gateBoss = null, string? summitBoss = null)
        {
            Rules = rules;
            Loadout = loadout;
            Rng = new Rng(seed);
            Road = new RoadChoice();
            Hero = new HeroBody();
            Gold = loadout.Mods["startGold"];
            if (loadout.Mods.Has("startRar")) loadout.WeaponRarity = Math.Max(loadout.WeaponRarity, (int)loadout.Mods["startRar"]);
            Hero.Hp = Stats.Of(loadout, new Condition()).MaxHp;
            GateBoss = gateBoss ?? OneOf(rules.GateBosses, seed ^ 0x5EED);
            // Until the keepers of the others are here, those of the knight wait for everybody.
            SummitBoss = summitBoss ?? OneOf(rules.SummitBosses.TryGetValue(loadout.HeroId, out var own) ? own : rules.SummitBosses["knight"], seed ^ 0x70B);
            EncountersAt = encountersAt ?? PlanEncounters();
        }

        private static string OneOf(IReadOnlyList<string> bosses, int seed) => bosses[new Rng(seed).Below(bosses.Count)];

        public Rules Rules { get; }
        public Loadout Loadout { get; }
        public Rng Rng { get; }
        public HeroBody Hero { get; }
        public ClimbPhase Phase { get; internal set; }
        public int Round { get; private set; } = 1;
        public double RoundLength => Rules.RoundLengths[Round - 1];
        public double Gold { get; set; }
        /// <summary>Souls given on the road. Those for rounds and bosses are counted in <see cref="SoulsEarned"/>.</summary>
        public int Souls { get; internal set; }
        public int Kills { get; internal set; }
        public RoadChoice Road { get; private set; }
        /// <summary>Where the hero can go from here.</summary>
        public IReadOnlyList<RoadChoice> Roads => _roads;
        /// <summary>fast, poor or hurt: what a missed task costs in this round. Null: nothing.</summary>
        public string? Penalty { get; private set; }
        public string? NextPenalty { get; internal set; }
        /// <summary>The task of the last finished round was done.</summary>
        public bool GoalDone { get; private set; }
        /// <summary>Foes that lie in wait at the next stop because of something the hero did on the road.</summary>
        internal List<string>? Ambush { get; set; }
        public string GateBoss { get; }
        public string SummitBoss { get; }
        /// <summary>Who holds this stop. Null: nobody does.</summary>
        public string? BossAt(int stop) => stop == GateStop ? GateBoss : stop == LastStop ? SummitBoss : null;
        /// <summary>Before which stops somebody waits.</summary>
        internal IReadOnlyList<int> EncountersAt { get; }
        internal bool SmithIsComing { get; set; }
        internal bool TreatIsComing { get; set; }

        /// <summary>Starts the fight of this round. The same climb gives each round once.</summary>
        public Fight StartFight() => new Fight(this);

        /// <summary>Coins are whole. What is left over waits for the next foe, so nothing is lost.</summary>
        internal int WholeCoins(double gold)
        {
            _looseGold += gold;
            var whole = (int)Math.Floor(_looseGold + 1e-9);
            _looseGold -= whole;
            return whole;
        }

        internal void Fell(string boss) => _felled.Add(boss);

        internal double GoldFrom(int coin) => coin * GoldScale * (Penalty == "poor" ? .75 : 1);

        /// <summary>The fight is over and the hero stands. What follows is rest: the shop, somebody on the road, the next choice.</summary>
        internal void Rest(Fight fight)
        {
            var goal = fight.Goal;
            if (!goal.Done && (goal.Task == "guard" && goal.Hp > 0 || goal.Task == "curse")) fight.FinishGoal();
            NextPenalty = !goal.Done && goal.Task != "survive" ? new[] { "fast", "poor", "hurt" }[Rng.Below(3)] : null;
            GoalDone = goal.Done;
            foreach (var coin in fight.Coins) Gold += GoldFrom(coin.Value);   // nobody has to run for the last coins
            if (Round >= LastStop)
            {
                Phase = ClimbPhase.Won;
                return;
            }
            Gold = Math.Floor(Gold + Loadout.Mods["purse"]);
            Phase = ClimbPhase.Resting;

            CallTheSmith();
            LookUp(Round + 1);
            Encounter = MeetSomebody();
            OpenShop();
        }

        /// <summary>Walks on to the next stop.</summary>
        public void Go(RoadChoice road)
        {
            if (Phase == ClimbPhase.Resting) Climbs(road, Round + 1);
        }

        /// <summary>Tests start in the middle of the mountain with this.</summary>
        internal void Climbs(RoadChoice road, int round)
        {
            Round = round;
            Road = road;
            Penalty = NextPenalty;
            NextPenalty = null;
            Phase = ClimbPhase.Fighting;
            Hero.StartRound();
            Hero.Hp = Stats.Of(Loadout, new Condition()).MaxHp * (Penalty == "hurt" ? .75 : 1);
        }

        private void LookUp(int stop)
        {
            _roads.Clear();
            if (BossAt(stop) != null)
            {
                _roads.Add(new RoadChoice { Place = Rules.Roads[stop - 1][0], Variant = 0 });
                return;
            }
            var places = new List<string>(Rules.Roads[stop - 1]);
            var tasks = new List<string> { "hunt", "stones", "guard", "totems", "curse" };
            var gifts = new List<string> { "gold", "souls", "card", "smith", "hp" };
            for (var i = 0; i < 2; i++)
            {
                var road = new RoadChoice { Place = places.Count > 1 ? TakeOne(places) : places[0], Task = TakeOne(tasks) };
                if (road.Task != "curse") road.Gift = TakeOne(gifts);   // the cursed road pays with double gold instead
                road.Variant = Rng.Below(Rules.Arenas[road.Place].Count);
                _roads.Add(road);
            }
        }

        internal T TakeOne<T>(List<T> list)
        {
            var place = Rng.Below(list.Count);
            var taken = list[place];
            list.RemoveAt(place);
            return taken;
        }

        /// <summary>What a finished task pays.</summary>
        internal void GiveGift()
        {
            switch (Road.Gift)
            {
                case "gold": Gold += 20 + 9 * Round; break;
                case "souls": Souls += 4 + Round / 2; break;
                case "card": TreatIsComing = true; break;
                case "smith": SmithIsComing = true; break;
                case "hp": Bless("hp", 14); break;
            }
        }

        internal void Bless(string mod, double amount)
        {
            Loadout.Blessings.Add(mod, amount);
            Loadout.Rebuild();
        }
    }
}
