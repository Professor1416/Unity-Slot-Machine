using System;
using System.Collections.Generic;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;

namespace UnitySlotMachine.Logic
{
    /// <summary>
    /// Evaluates three-reel center-payline outcomes and computes gross payout,
    /// net profit, and post-spin balance with arithmetic overflow protection.
    /// </summary>
    public sealed class PayoutManager
    {
        /// <summary>
        /// Evaluates a 3-reel result against the wager and pre-spin balance.
        /// Formulas:
        ///   GrossPayout  = IsWin ? (Bet * Symbol.PayoutMultiplier) : 0
        ///   NetProfit    = GrossPayout - Bet
        ///   BalanceAfter = BalanceBefore - Bet + GrossPayout
        /// </summary>
        public SpinOutcome EvaluateSpin(
            IReadOnlyList<SymbolDataSO> reelResults,
            int bet,
            int balanceBefore)
        {
            if (reelResults == null || reelResults.Count != SlotConfigSO.ExpectedReelCount)
            {
                throw new ArgumentException(
                    $"Payout evaluation requires exactly {SlotConfigSO.ExpectedReelCount} reel symbols.",
                    nameof(reelResults));
            }

            for (int i = 0; i < reelResults.Count; i++)
            {
                SymbolDataSO symbol = reelResults[i];
                if (symbol == null)
                {
                    throw new ArgumentException($"Reel symbol at index {i} cannot be null.", nameof(reelResults));
                }

                if (string.IsNullOrWhiteSpace(symbol.SymbolId))
                {
                    throw new ArgumentException($"Reel symbol at index {i} has an empty SymbolId.", nameof(reelResults));
                }

                if (symbol.PayoutMultiplier <= 0)
                {
                    throw new ArgumentException(
                        $"Symbol '{symbol.SymbolId}' must have a positive payout multiplier.",
                        nameof(reelResults));
                }
            }

            if (bet <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bet), "Bet must be greater than zero.");
            }

            if (balanceBefore < bet)
            {
                throw new InvalidOperationException(
                    $"Insufficient balance ({balanceBefore}) for bet ({bet}).");
            }

            bool isWin =
                string.Equals(reelResults[0].SymbolId, reelResults[1].SymbolId, StringComparison.Ordinal) &&
                string.Equals(reelResults[1].SymbolId, reelResults[2].SymbolId, StringComparison.Ordinal);

            int grossPayout = 0;
            if (isWin)
            {
                long grossLong = (long)bet * reelResults[0].PayoutMultiplier;
                if (grossLong > int.MaxValue)
                {
                    throw new OverflowException("Gross payout exceeded Int32.MaxValue.");
                }

                grossPayout = (int)grossLong;
            }

            int balanceAfterBet = balanceBefore - bet;
            long balanceAfterLong = (long)balanceAfterBet + grossPayout;
            if (balanceAfterLong > int.MaxValue)
            {
                throw new OverflowException("Post-spin balance exceeded Int32.MaxValue.");
            }

            int balanceAfter = (int)balanceAfterLong;
            long netProfitLong = (long)grossPayout - bet;
            if (netProfitLong < int.MinValue || netProfitLong > int.MaxValue)
            {
                throw new OverflowException("Net profit exceeded Int32 bounds.");
            }

            int netProfit = (int)netProfitLong;

            return new SpinOutcome(
                reelResults,
                isWin,
                bet,
                grossPayout,
                netProfit,
                balanceBefore,
                balanceAfter);
        }
    }
}
