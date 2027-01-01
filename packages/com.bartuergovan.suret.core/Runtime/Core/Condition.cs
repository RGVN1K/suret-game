namespace Suret.Core
{
    /// <summary>What a hero can be busy with. Most of these slow the walk while they last.</summary>
    public enum Act { None, Gust, Sleep, Grace, Parry, Draw, Whirl, Wall, Drain, Dome }

    /// <summary>
    /// The passing state of a hero in a fight: how hurt, how angry, how long standing still.
    /// Kept apart from <see cref="Loadout"/> because this changes every frame and that only in the shop.
    /// </summary>
    public sealed class Condition
    {
        /// <summary>Health right now. Null means full.</summary>
        public double? Hp { get; set; }
        public int Level { get; set; } = 1;
        public Act Act { get; set; }

        public double KillRushTime { get; set; }
        public int KillRush { get; set; }
        public double FrenzyTime { get; set; }
        public double StillFor { get; set; }
        public double WalkingFor { get; set; }
        public double Purse { get; set; }
        /// <summary>0 to 1: deep in water or lava.</summary>
        public double Wading { get; set; }
        /// <summary>0 to 1: turning to gold under the giant's breath.</summary>
        public double Gilded { get; set; }

        // One sin for each hero. A power of his own that pulls him into danger.
        public double WildTime { get; set; }   // barbarian: in a frenzy
        public double Fury { get; set; }       // barbarian: 0 to 100
        public double Debt { get; set; }       // warlock: damage not paid yet
        public double PactTime { get; set; }   // warlock
        public double Vigil { get; set; }      // knight: 0 to 1
        public int Chain { get; set; }         // assassin: 0 to 8
        public int Guilty { get; set; }        // paladin: marked foes
        public int Faith { get; set; }         // priest: 0 to 6
        public double Pack { get; set; }       // dwarf: gold picked up this round
        public double Brew { get; set; }       // mage: how big the spell in his hand is
        public double FlowTime { get; set; }   // battlemage: just changed form
    }
}
