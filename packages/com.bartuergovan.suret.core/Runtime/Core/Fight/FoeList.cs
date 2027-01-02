using System.Collections.Generic;

namespace Suret.Core
{
    /// <summary>
    /// A list that may grow while somebody walks through it. Some keepers fall apart when they are hit, and what falls off stands up in the same moment,
    /// in the middle of a blow that is still counting whom it touched. The newcomers stand at the end of the line and are reached last.
    /// </summary>
    internal sealed class FoeList : List<FoeBody>
    {
        public new Walk GetEnumerator() => new Walk(this);

        internal struct Walk
        {
            private readonly FoeList _foes;
            private int _at;

            internal Walk(FoeList foes)
            {
                _foes = foes;
                _at = -1;
            }

            public FoeBody Current => _foes[_at];
            public bool MoveNext() => ++_at < _foes.Count;
        }
    }
}
