using System.Collections.Generic;
using NUnit.Framework;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Tests
{
    public sealed class SlotMathTests
    {
        /// <summary>Returns a fixed sequence of rolls so outcomes are deterministic.</summary>
        private sealed class ScriptedRandom : IRandomProvider
        {
            private readonly Queue<int> rolls;
            public ScriptedRandom(params int[] values) { rolls = new Queue<int>(values); }
            public int Next(int maxExclusive) => rolls.Dequeue() % maxExclusive;
        }

        private SymbolDefinition cherry, bell, bar, seven;
        private List<SymbolDefinition> all;

        [SetUp]
        public void SetUp()
        {
            cherry = Make("Cherry", 45, 5);
            bell = Make("Bell", 30, 10);
            bar = Make("BAR", 15, 30, SymbolBonus.FreeSpins, 5);
            seven = Make("Seven", 10, 50, SymbolBonus.Jackpot);
            all = new List<SymbolDefinition> { cherry, bell, bar, seven };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (SymbolDefinition s in all) Object.DestroyImmediate(s);
        }

        private static SymbolDefinition Make(string name, int weight, int pay, SymbolBonus bonus = SymbolBonus.None, int free = 0)
        {
            var s = ScriptableObject.CreateInstance<SymbolDefinition>();
            s.Configure(name, null, weight, pay, bonus, free);
            return s;
        }

        [Test]
        public void ThreeOfAKind_PaysBetTimesMultiplier()
        {
            SpinOutcome o = PaytableEvaluator.Evaluate(new[] { bell, bell, bell }, 10);
            Assert.IsTrue(o.IsWin);
            Assert.AreEqual(bell, o.WinningSymbol);
            Assert.AreEqual(100, o.Payout);
            Assert.IsFalse(o.IsJackpot);
        }

        [Test]
        public void MixedSymbols_DoNotWin()
        {
            SpinOutcome o = PaytableEvaluator.Evaluate(new[] { cherry, cherry, bell }, 10);
            Assert.IsFalse(o.IsWin);
            Assert.AreEqual(0, o.Payout);
            Assert.AreEqual(0, o.FreeSpinsAwarded);
        }

        [Test]
        public void ThreeBars_AwardFreeSpins()
        {
            SpinOutcome o = PaytableEvaluator.Evaluate(new[] { bar, bar, bar }, 50);
            Assert.AreEqual(1500, o.Payout);
            Assert.AreEqual(5, o.FreeSpinsAwarded);
        }

        [Test]
        public void ThreeSevens_AreJackpot()
        {
            SpinOutcome o = PaytableEvaluator.Evaluate(new[] { seven, seven, seven }, 10);
            Assert.IsTrue(o.IsJackpot);
            Assert.AreEqual(500, o.Payout);
        }

        [Test]
        public void WeightedPicker_MapsRollsToCumulativeWeights()
        {
            // Cumulative weights: Cherry 0-44, Bell 45-74, BAR 75-89, Seven 90-99.
            var picker = new WeightedSymbolPicker(all, new ScriptedRandom(0, 44, 45, 74, 75, 89, 90, 99));
            SymbolDefinition[] expected = { cherry, cherry, bell, bell, bar, bar, seven, seven };
            foreach (SymbolDefinition e in expected) Assert.AreEqual(e, picker.Pick());
            Assert.AreEqual(100, picker.TotalWeight);
            Assert.AreEqual(0.45d, picker.ProbabilityOf(cherry), 1e-9);
        }

        [Test]
        public void WeightedPicker_DistributionMatchesWeights()
        {
            var picker = new WeightedSymbolPicker(all, new SystemRandomProvider(42));
            var counts = new Dictionary<SymbolDefinition, int>();
            const int n = 200000;
            for (int i = 0; i < n; i++)
            {
                SymbolDefinition s = picker.Pick();
                counts.TryGetValue(s, out int c);
                counts[s] = c + 1;
            }
            foreach (SymbolDefinition s in all)
            {
                Assert.AreEqual(picker.ProbabilityOf(s), (double)counts[s] / n, 0.01, s.DisplayName);
            }
        }

        [Test]
        public void Engine_UsesOneRollPerReel()
        {
            var engine = new SlotEngine(new WeightedSymbolPicker(all, new ScriptedRandom(95, 92, 99)), 3);
            SpinOutcome o = engine.Spin(10);
            CollectionAssert.AreEqual(new[] { seven, seven, seven }, o.Symbols);
            Assert.IsTrue(o.IsJackpot);
        }

        [Test]
        public void Wallet_RejectsSpendBeyondBalance()
        {
            var wallet = new Wallet(30);
            Assert.IsTrue(wallet.TrySpend(10));
            Assert.IsFalse(wallet.TrySpend(50));
            Assert.AreEqual(20, wallet.Credits);
            wallet.Add(100);
            Assert.AreEqual(120, wallet.Credits);
        }

        [Test]
        public void BetSelector_ClampsAtEnds()
        {
            var bets = new BetSelector(new[] { 10, 50, 100 });
            bets.Decrease();
            Assert.AreEqual(10, bets.Current);
            bets.Increase();
            bets.Increase();
            bets.Increase();
            Assert.AreEqual(100, bets.Current);
            Assert.IsFalse(bets.CanIncrease);
        }

        [Test]
        public void Jackpot_GrowsAndResetsToSeed()
        {
            var pool = new JackpotPool(500, 0.05f);
            for (int i = 0; i < 100; i++) pool.Contribute(100);
            Assert.AreEqual(1000, pool.Value);
            Assert.AreEqual(1000, pool.Claim());
            Assert.AreEqual(500, pool.Value);
        }
    }
}
