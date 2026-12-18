using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>Win rule: the player wins only when every reel shows the same symbol on the payline.</summary>
    public static class PaytableEvaluator
    {
        public static SpinOutcome Evaluate(IReadOnlyList<SymbolDefinition> symbols, int bet)
        {
            if (symbols == null || symbols.Count == 0) throw new ArgumentException("No symbols to evaluate.", nameof(symbols));
            if (bet < 0) throw new ArgumentOutOfRangeException(nameof(bet));

            SymbolDefinition first = symbols[0];
            for (int i = 1; i < symbols.Count; i++)
            {
                if (symbols[i] != first) return new SpinOutcome(symbols, bet, null);
            }
            return new SpinOutcome(symbols, bet, first);
        }
    }
}
