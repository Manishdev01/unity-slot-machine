using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>Immutable result of one spin, decided before the reels start moving.</summary>
    public sealed class SpinOutcome
    {
        public IReadOnlyList<SymbolDefinition> Symbols { get; }
        public int Bet { get; }
        public bool IsWin { get; }
        public SymbolDefinition WinningSymbol { get; }

        /// <summary>Line payout (bet x multiplier). The progressive jackpot is paid on top by the machine.</summary>
        public int Payout { get; }
        public int FreeSpinsAwarded { get; }
        public bool IsJackpot { get; }

        public SpinOutcome(IReadOnlyList<SymbolDefinition> symbols, int bet, SymbolDefinition winningSymbol)
        {
            Symbols = symbols;
            Bet = bet;
            WinningSymbol = winningSymbol;
            IsWin = winningSymbol != null;
            Payout = IsWin ? bet * winningSymbol.PayoutMultiplier : 0;
            FreeSpinsAwarded = IsWin ? winningSymbol.FreeSpinsAwarded : 0;
            IsJackpot = IsWin && winningSymbol.Bonus == SymbolBonus.Jackpot;
        }
    }
}
