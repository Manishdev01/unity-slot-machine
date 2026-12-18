using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>All tunable rules of the machine in one asset: symbols, reels, bets and economy.</summary>
    [CreateAssetMenu(menuName = "Slot Game/Slot Config", fileName = "SlotConfig")]
    public sealed class SlotConfig : ScriptableObject
    {
        [SerializeField] private List<SymbolDefinition> symbols = new List<SymbolDefinition>();
        [SerializeField, Range(3, 5)] private int reelCount = 3;

        [Header("Economy")]
        [SerializeField, Min(1)] private int startingCredits = 1000;
        [SerializeField, Min(1)] private int refillCredits = 1000;
        [SerializeField] private int[] betOptions = { 10, 50, 100 };

        [Header("Progressive Jackpot")]
        [SerializeField, Min(0)] private int jackpotSeed = 1000;
        [Tooltip("Share of every paid bet that is added to the progressive jackpot.")]
        [SerializeField, Range(0f, 0.25f)] private float jackpotContribution = 0.05f;

        public IReadOnlyList<SymbolDefinition> Symbols => symbols;
        public int ReelCount => reelCount;
        public int StartingCredits => startingCredits;
        public int RefillCredits => refillCredits;
        public IReadOnlyList<int> BetOptions => betOptions;
        public int JackpotSeed => jackpotSeed;
        public float JackpotContribution => jackpotContribution;

        public void Configure(List<SymbolDefinition> symbolList, int reels, int credits, int[] bets)
        {
            symbols = symbolList;
            reelCount = reels;
            startingCredits = credits;
            refillCredits = credits;
            betOptions = bets;
        }
    }
}
