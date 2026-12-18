using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Picks symbols proportionally to their weight using a cumulative-weight table:
    /// roll r in [0, totalWeight) and return the first symbol whose cumulative weight exceeds r.
    /// </summary>
    public sealed class WeightedSymbolPicker
    {
        private readonly IReadOnlyList<SymbolDefinition> symbols;
        private readonly int[] cumulativeWeights;
        private readonly IRandomProvider random;

        public int TotalWeight { get; }
        public IReadOnlyList<SymbolDefinition> Symbols => symbols;

        public WeightedSymbolPicker(IReadOnlyList<SymbolDefinition> symbols, IRandomProvider random)
        {
            if (symbols == null || symbols.Count == 0)
                throw new ArgumentException("At least one symbol is required.", nameof(symbols));

            this.symbols = symbols;
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            cumulativeWeights = new int[symbols.Count];

            int running = 0;
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i] == null) throw new ArgumentException($"Symbol at index {i} is null.", nameof(symbols));
                running += Math.Max(1, symbols[i].Weight);
                cumulativeWeights[i] = running;
            }
            TotalWeight = running;
        }

        public SymbolDefinition Pick()
        {
            int roll = random.Next(TotalWeight);
            for (int i = 0; i < cumulativeWeights.Length; i++)
            {
                if (roll < cumulativeWeights[i]) return symbols[i];
            }
            return symbols[symbols.Count - 1]; // unreachable with a correct random provider
        }

        public double ProbabilityOf(SymbolDefinition symbol)
        {
            return symbol == null ? 0d : (double)Math.Max(1, symbol.Weight) / TotalWeight;
        }
    }
}
