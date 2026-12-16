using System;
using System.Collections.Generic;
using UnitySlotMachine.Data;

namespace UnitySlotMachine.Core
{
    /// <summary>
    /// Immutable record of a completed spin's predetermined reel symbols,
    /// win state, gross/net payout values, and before/after balances.
    /// </summary>
    public sealed class SpinOutcome
    {
        private readonly SymbolDataSO[] _reelResults;

        /// <summary>Immutable read-only view of the three landed symbols (left to right).</summary>
        public IReadOnlyList<SymbolDataSO> ReelResults { get; }

        /// <summary>True when all three center-payline symbols share the same SymbolId.</summary>
        public bool IsWin { get; }

        /// <summary>Wager deducted for this spin.</summary>
        public int Bet { get; }

        /// <summary>Gross amount credited back after the spin (0 on loss, Bet * Multiplier on win).</summary>
        public int GrossPayout { get; }

        /// <summary>Net profit or loss from this spin (GrossPayout - Bet).</summary>
        public int NetProfit { get; }

        /// <summary>Balance immediately before deducting Bet.</summary>
        public int BalanceBefore { get; }

        /// <summary>Balance after deducting Bet and crediting GrossPayout.</summary>
        public int BalanceAfter { get; }

        public SpinOutcome(
            IReadOnlyList<SymbolDataSO> reelResults,
            bool isWin,
            int bet,
            int grossPayout,
            int netProfit,
            int balanceBefore,
            int balanceAfter)
        {
            if (reelResults == null || reelResults.Count != SlotConfigSO.ExpectedReelCount)
            {
                throw new ArgumentException(
                    $"SpinOutcome requires exactly {SlotConfigSO.ExpectedReelCount} reel symbols.",
                    nameof(reelResults));
            }

            _reelResults = new SymbolDataSO[reelResults.Count];
            for (int i = 0; i < reelResults.Count; i++)
            {
                _reelResults[i] = reelResults[i] ?? throw new ArgumentNullException(
                    nameof(reelResults),
                    $"Reel result at index {i} cannot be null.");
            }

            // Wrap in ReadOnlyCollection so callers cannot cast back to SymbolDataSO[] and mutate it.
            ReelResults = Array.AsReadOnly(_reelResults);
            IsWin = isWin;
            Bet = bet;
            GrossPayout = grossPayout;
            NetProfit = netProfit;
            BalanceBefore = balanceBefore;
            BalanceAfter = balanceAfter;
        }
    }
}
