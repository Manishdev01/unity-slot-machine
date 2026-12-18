using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>Special behaviour attached to a symbol when three of it land on the payline.</summary>
    public enum SymbolBonus
    {
        None,
        FreeSpins,
        Jackpot
    }

    /// <summary>
    /// Data for one reel symbol: its art, how often it appears (weight) and what it pays.
    /// Kept as a ScriptableObject so designers can tune odds and payouts without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Slot Game/Symbol Definition", fileName = "Symbol")]
    public sealed class SymbolDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Symbol";
        [SerializeField] private Sprite sprite;

        [Tooltip("Relative chance of this symbol stopping on the payline. Higher = more common.")]
        [SerializeField, Min(1)] private int weight = 10;

        [Tooltip("Bet multiplier paid when every reel shows this symbol.")]
        [SerializeField, Min(0)] private int payoutMultiplier = 5;

        [SerializeField] private SymbolBonus bonus = SymbolBonus.None;

        [Tooltip("Free spins awarded on a win (only used when Bonus = FreeSpins).")]
        [SerializeField, Min(0)] private int freeSpinsAwarded;

        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public int Weight => weight;
        public int PayoutMultiplier => payoutMultiplier;
        public SymbolBonus Bonus => bonus;
        public int FreeSpinsAwarded => bonus == SymbolBonus.FreeSpins ? freeSpinsAwarded : 0;

        /// <summary>Used by the editor setup tool and unit tests to create symbols from code.</summary>
        public void Configure(string symbolName, Sprite art, int symbolWeight, int multiplier,
            SymbolBonus symbolBonus = SymbolBonus.None, int freeSpins = 0)
        {
            displayName = symbolName;
            sprite = art;
            weight = Mathf.Max(1, symbolWeight);
            payoutMultiplier = Mathf.Max(0, multiplier);
            bonus = symbolBonus;
            freeSpinsAwarded = Mathf.Max(0, freeSpins);
        }
    }
}
