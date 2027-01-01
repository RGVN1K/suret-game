using System;
using System.Collections.Generic;
using System.Linq;

namespace Suret.Core
{
    /// <summary>What one hero keeps from climb to climb.</summary>
    public sealed class HeroRecord
    {
        public int Souls { get; set; }
        /// <summary>Id of a step in the tree, and how often it was paid for.</summary>
        public Dictionary<string, int> Ranks { get; set; } = new Dictionary<string, int>();
    }

    public enum StepState
    {
        /// <summary>Something before it is not finished.</summary>
        Locked,
        /// <summary>Another road, or the other of two gifts, was taken.</summary>
        Closed,
        /// <summary>Open, but it costs more souls than there are.</summary>
        TooDear,
        Open,
        Full,
    }

    /// <summary>
    /// A trunk for everybody, then three roads. The first step of a road closes the other two; inside it one of two gifts is taken.
    /// A step opens only when the one before it is complete, so nothing can be skipped.
    /// </summary>
    public sealed class SoulTree
    {
        private readonly List<TreeNode> _steps;
        private readonly HeroRecord _record;

        public SoulTree(Rules rules, string heroId, HeroRecord record)
        {
            _steps = rules.Trees[heroId];
            _record = record;
        }

        public IReadOnlyList<TreeNode> Steps => _steps;
        public TreeNode Step(string id) => _steps.Find(step => step.Id == id) ?? throw new KeyNotFoundException(id);
        public int RankOf(string id) => _record.Ranks.TryGetValue(id, out var rank) ? rank : 0;
        public bool IsComplete(string id) => RankOf(id) >= Step(id).Cost.Count;
        /// <summary>0, 1 or 2. Null: no road was chosen yet.</summary>
        public int? Road => _steps.Find(step => step.Opens != null && RankOf(step.Id) > 0)?.Opens;

        public StepState StateOf(TreeNode step)
        {
            var rank = RankOf(step.Id);
            if (rank >= step.Cost.Count) return StepState.Full;
            if (step.Excludes != null && RankOf(step.Excludes) > 0 || step.Opens != null && Road != null && Road != step.Opens) return StepState.Closed;
            if (!IsReached(step)) return StepState.Locked;
            return _record.Souls >= step.Cost[rank] ? StepState.Open : StepState.TooDear;
        }

        private bool IsReached(TreeNode step) => step.Needs.Count == 0 || step.Needs.Any(IsComplete);

        public bool Learn(string id)
        {
            var step = Step(id);
            if (StateOf(step) != StepState.Open) return false;
            _record.Souls -= step.Cost[RankOf(id)];
            _record.Ranks[id] = RankOf(id) + 1;
            return true;
        }

        public int Spent => _steps.Sum(SpentOn);
        private int SpentOn(TreeNode step) => step.Cost.Take(RankOf(step.Id)).Sum();

        /// <summary>Forgetting is free, so nobody has to be afraid of a wrong step.</summary>
        public void Forget()
        {
            _record.Souls += Spent;
            _record.Ranks.Clear();
        }

        /// <summary>Gives back every step that does not stand on a finished one. An old save may hold some.</summary>
        public void Settle()
        {
            for (var again = true; again;)
            {
                again = false;
                foreach (var step in _steps)
                {
                    if (RankOf(step.Id) == 0 || IsReached(step)) continue;
                    _record.Souls += SpentOn(step);
                    _record.Ranks.Remove(step.Id);
                    again = true;
                }
            }
        }

        /// <summary>A hero can never hold more souls than the trunk and the dearest road cost.</summary>
        public int Most
        {
            get
            {
                int Price(TreeNode step) => step.Cost.Sum();
                var trunk = _steps.Where(step => step.Branch == "root").Sum(Price);
                var roads = _steps.Where(step => step.Branch != "root" && (step.Excludes == null || string.CompareOrdinal(step.Excludes, step.Id) > 0))
                    .GroupBy(step => step.Branch).Max(road => road.Sum(Price));
                return trunk + roads;
            }
        }

        public int Held => _record.Souls + Spent;

        /// <summary>Returns how many he could take.</summary>
        public int Gain(int souls)
        {
            var taken = Math.Max(0, Math.Min(souls, Most - Held));
            _record.Souls += taken;
            return taken;
        }
    }
}
