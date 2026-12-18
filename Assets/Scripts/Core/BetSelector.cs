using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>Steps through the configured bet sizes (e.g. 10 / 50 / 100).</summary>
    public sealed class BetSelector
    {
        private readonly IReadOnlyList<int> options;

        public int Index { get; private set; }
        public int Current => options[Index];
        public int Minimum => options[0];
        public bool CanIncrease => Index < options.Count - 1;
        public bool CanDecrease => Index > 0;
        public event Action<int> Changed;

        public BetSelector(IReadOnlyList<int> options, int startIndex = 0)
        {
            if (options == null || options.Count == 0) throw new ArgumentException("At least one bet option is required.", nameof(options));
            this.options = options;
            Index = Math.Max(0, Math.Min(startIndex, options.Count - 1));
        }

        public void Increase() => SetIndex(Index + 1);
        public void Decrease() => SetIndex(Index - 1);

        private void SetIndex(int index)
        {
            int clamped = Math.Max(0, Math.Min(index, options.Count - 1));
            if (clamped == Index) return;
            Index = clamped;
            Changed?.Invoke(Current);
        }
    }
}
