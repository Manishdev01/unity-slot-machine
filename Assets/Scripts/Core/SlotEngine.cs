using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Pure game logic (no MonoBehaviour): rolls one independent weighted stop per reel and evaluates it.
    /// The visual reels are told where to land afterwards, so animation can never change the result.
    /// </summary>
    public sealed class SlotEngine
    {
        private readonly WeightedSymbolPicker picker;
        private readonly int reelCount;

        public WeightedSymbolPicker Picker => picker;
        public int ReelCount => reelCount;

        public SlotEngine(WeightedSymbolPicker picker, int reelCount)
        {
            this.picker = picker ?? throw new ArgumentNullException(nameof(picker));
            if (reelCount < 1) throw new ArgumentOutOfRangeException(nameof(reelCount));
            this.reelCount = reelCount;
        }

        public SpinOutcome Spin(int bet)
        {
            var stops = new SymbolDefinition[reelCount];
            for (int i = 0; i < reelCount; i++) stops[i] = picker.Pick();
            return PaytableEvaluator.Evaluate(stops, bet);
        }
    }
}
