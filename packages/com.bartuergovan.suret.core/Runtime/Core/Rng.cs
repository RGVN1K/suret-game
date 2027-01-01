namespace Suret.Core
{
    /// <summary>
    /// The game's only source of chance. The same seed always gives the same numbers,
    /// so a whole climb can be played again exactly, by a test or by a player.
    /// The algorithm is mulberry32, the same one the web version uses. System.Random is avoided
    /// on purpose: its sequence would differ from the web game and may differ between .NET versions.
    /// </summary>
    public sealed class Rng
    {
        private uint _state;

        public Rng(int seed) => _state = unchecked((uint)seed);

        /// <summary>Written into a saved climb, so the dice fall the same way after it is read again.</summary>
        internal uint State { get => _state; set => _state = value; }

        /// <summary>A number from 0 (included) to 1 (not included).</summary>
        public double Next()
        {
            unchecked
            {
                _state += 0x6D2B79F5u;
                uint t = (_state ^ (_state >> 15)) * (1u | _state);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        /// <summary>A whole number from 0 to <paramref name="count"/> - 1.</summary>
        public int Below(int count) => (int)(Next() * count);
    }
}
