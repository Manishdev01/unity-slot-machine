using System;

namespace SlotGame.Core
{
    /// <summary>Progressive jackpot: grows by a share of every paid bet and resets to its seed when won.</summary>
    public sealed class JackpotPool
    {
        private readonly int seed;
        private readonly float contributionRate;
        private double value;

        public int Value => (int)Math.Floor(value);
        public event Action<int> Changed;

        public JackpotPool(int seed, float contributionRate, double startValue = -1)
        {
            this.seed = Math.Max(0, seed);
            this.contributionRate = Math.Max(0f, contributionRate);
            value = startValue >= this.seed ? startValue : this.seed;
        }

        public void Contribute(int bet)
        {
            if (bet <= 0 || contributionRate <= 0f) return;
            value += bet * (double)contributionRate;
            Changed?.Invoke(Value);
        }

        /// <summary>Pays out the whole pool and re-seeds it.</summary>
        public int Claim()
        {
            int won = Value;
            value = seed;
            Changed?.Invoke(Value);
            return won;
        }
    }
}
