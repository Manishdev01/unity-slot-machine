using System.Collections.Generic;
using System.Text;
using SlotGame.Core;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Verifies the maths: compares the exact (theoretical) return-to-player with a Monte-Carlo run of
    /// the real <see cref="SlotEngine"/>, including free spins and the progressive jackpot.
    /// </summary>
    public static class RtpSimulator
    {
        private const int Spins = 1000000;
        private const int Seed = 12345;

        [MenuItem("Slot Game/Simulate RTP (1,000,000 spins)", priority = 40)]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<SlotConfig>(SlotGameSetup.ConfigPath);
            if (config == null)
            {
                EditorUtility.DisplayDialog("RTP Simulator", "Run 'Slot Game > Setup Project' first.", "OK");
                return;
            }

            int bet = config.BetOptions[0];
            var picker = new WeightedSymbolPicker(config.Symbols, new SystemRandomProvider(Seed));
            var engine = new SlotEngine(picker, config.ReelCount);
            var jackpot = new JackpotPool(config.JackpotSeed, config.JackpotContribution);

            long wagered = 0, linePaid = 0, freeSpinPaid = 0, jackpotPaid = 0;
            int wins = 0, freeSpinsPlayed = 0, jackpots = 0, pendingFree = 0;
            var hitsBySymbol = new Dictionary<SymbolDefinition, int>();

            for (int i = 0; i < Spins || pendingFree > 0; i++)
            {
                bool free = pendingFree > 0;
                if (free)
                {
                    pendingFree--;
                    freeSpinsPlayed++;
                }
                else
                {
                    wagered += bet;
                    jackpot.Contribute(bet);
                }

                SpinOutcome outcome = engine.Spin(bet);
                if (!outcome.IsWin) continue;

                wins++;
                hitsBySymbol.TryGetValue(outcome.WinningSymbol, out int hits);
                hitsBySymbol[outcome.WinningSymbol] = hits + 1;
                if (free) freeSpinPaid += outcome.Payout;
                else linePaid += outcome.Payout;
                pendingFree += outcome.FreeSpinsAwarded;
                if (outcome.IsJackpot)
                {
                    jackpots++;
                    jackpotPaid += jackpot.Claim();
                }
            }

            double theoreticalLine = 0d;
            var sb = new StringBuilder();
            sb.AppendLine($"[SlotGame] RTP simulation - {Spins:N0} paid spins at bet {bet}, seed {Seed}");
            foreach (SymbolDefinition s in config.Symbols)
            {
                double p = System.Math.Pow(picker.ProbabilityOf(s), config.ReelCount);
                theoreticalLine += p * s.PayoutMultiplier;
                hitsBySymbol.TryGetValue(s, out int h);
                sb.AppendLine($"  {s.DisplayName,-7} weight {s.Weight,3}  x{s.PayoutMultiplier,-4} P(win)={p:P3}  simulated hits={h:N0}");
            }

            double total = linePaid + freeSpinPaid + jackpotPaid;
            sb.AppendLine($"  Hit frequency     : {(double)wins / (Spins + freeSpinsPlayed):P2}");
            sb.AppendLine($"  Line RTP (exact)  : {theoreticalLine:P2}");
            sb.AppendLine($"  Line RTP (sim)    : {(double)linePaid / wagered:P2}");
            sb.AppendLine($"  Free spins RTP    : {(double)freeSpinPaid / wagered:P2}  ({freeSpinsPlayed:N0} free spins)");
            sb.AppendLine($"  Jackpot RTP       : {(double)jackpotPaid / wagered:P2}  ({jackpots:N0} jackpots)");
            sb.AppendLine($"  TOTAL RTP         : {total / wagered:P2}");
            Debug.Log(sb.ToString());
        }
    }
}
