using System;

namespace SlotGame.Core
{
    /// <summary>Player credit balance. Raises <see cref="Changed"/> whenever the balance moves.</summary>
    public sealed class Wallet
    {
        public int Credits { get; private set; }
        public event Action<int> Changed;

        public Wallet(int startingCredits)
        {
            Credits = Math.Max(0, startingCredits);
        }

        public bool CanAfford(int amount) => amount >= 0 && Credits >= amount;

        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount)) return false;
            Credits -= amount;
            Changed?.Invoke(Credits);
            return true;
        }

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Credits += amount;
            Changed?.Invoke(Credits);
        }
    }
}
