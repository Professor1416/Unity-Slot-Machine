using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnitySlotMachine.Data
{
    /// <summary>
    /// Central ScriptableObject holding symbol definitions, economy defaults, and reel timing.
    /// Default economy and payout values are configurable placeholders, not official specs.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotConfig", menuName = "Unity Slot Machine/Slot Config")]
    public sealed class SlotConfigSO : ScriptableObject
    {
        public const int ExpectedReelCount = 3;

        [Header("Symbols")]
        [SerializeField] private List<SymbolDataSO> symbols = new List<SymbolDataSO>();

        [Header("Configurable Economy Placeholders (Not Official Specs)")]
        [Min(1)]
        [SerializeField] private int startingBalance = 1000;

        [SerializeField] private int[] availableBets = new int[] { 10, 25, 50, 100 };

        [Header("Reel Settings")]
        [SerializeField] private int reelCount = ExpectedReelCount;

        [Min(0f)]
        [SerializeField] private float reelStartStagger = 0.12f;

        [Min(0.1f)]
        [SerializeField] private float spinDuration = 1.5f;

        [Min(0f)]
        [SerializeField] private float reelStopStagger = 0.4f;

        /// <summary>Configured list of symbols available for selection.</summary>
        public IReadOnlyList<SymbolDataSO> Symbols => symbols;

        /// <summary>Initial balance assigned at session start.</summary>
        public int StartingBalance => startingBalance;

        /// <summary>Selectable positive unique bet amounts.</summary>
        public IReadOnlyList<int> AvailableBets => availableBets;

        /// <summary>Configured number of reels (must equal 3).</summary>
        public int ReelCount => reelCount;

        /// <summary>Delay in seconds between consecutive reel spin starts.</summary>
        public float ReelStartStagger => reelStartStagger;

        /// <summary>Base reel spin duration in seconds.</summary>
        public float SpinDuration => spinDuration;

        /// <summary>Delay in seconds between consecutive reel stops.</summary>
        public float ReelStopStagger => reelStopStagger;

        /// <summary>
        /// Validates symbol entries, unique IDs, positive weights/multipliers,
        /// total-weight overflow safety, starting balance, and unique positive bets.
        /// </summary>
        public bool Validate(out string error, bool requireSprites = true)
        {
            if (reelCount != ExpectedReelCount)
            {
                error = $"ReelCount must be {ExpectedReelCount} (found {reelCount}).";
                return false;
            }

            if (startingBalance <= 0)
            {
                error = $"StartingBalance must be positive (found {startingBalance}).";
                return false;
            }

            if (reelStartStagger < 0f)
            {
                error = $"ReelStartStagger cannot be negative (found {reelStartStagger}).";
                return false;
            }

            if (spinDuration <= 0f)
            {
                error = $"SpinDuration must be positive (found {spinDuration}).";
                return false;
            }

            if (reelStopStagger < 0f)
            {
                error = $"ReelStopStagger cannot be negative (found {reelStopStagger}).";
                return false;
            }

            if (symbols == null || symbols.Count == 0)
            {
                error = "Symbols list must not be null or empty.";
                return false;
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            long totalWeight = 0;

            for (int i = 0; i < symbols.Count; i++)
            {
                SymbolDataSO symbol = symbols[i];
                if (symbol == null)
                {
                    error = $"Symbols list contains a null entry at index {i}.";
                    return false;
                }

                if (!symbol.IsValid(out string symbolError, requireSprites))
                {
                    error = symbolError;
                    return false;
                }

                if (!seenIds.Add(symbol.SymbolId))
                {
                    error = $"Duplicate symbolId '{symbol.SymbolId}' found in SlotConfigSO.";
                    return false;
                }

                totalWeight += symbol.SelectionWeight;
                if (totalWeight > int.MaxValue)
                {
                    error = "Total symbol selection weight exceeds Int32.MaxValue.";
                    return false;
                }
            }

            if (availableBets == null || availableBets.Length == 0)
            {
                error = "AvailableBets must contain at least one positive bet value.";
                return false;
            }

            var seenBets = new HashSet<int>();
            for (int i = 0; i < availableBets.Length; i++)
            {
                int bet = availableBets[i];
                if (bet <= 0)
                {
                    error = $"AvailableBets contains a non-positive bet ({bet}) at index {i}.";
                    return false;
                }

                if (!seenBets.Add(bet))
                {
                    error = $"AvailableBets contains duplicate bet value {bet}.";
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }

        /// <summary>
        /// Programmatic initializer for EditMode unit tests and Editor automation.
        /// </summary>
        public void Configure(
            List<SymbolDataSO> configuredSymbols,
            int initialBalance,
            int[] bets,
            int reels = ExpectedReelCount,
            float duration = 1.5f,
            float stagger = 0.4f,
            float startStagger = 0.12f)
        {
            symbols = configuredSymbols ?? throw new ArgumentNullException(nameof(configuredSymbols));
            startingBalance = initialBalance;
            availableBets = bets ?? throw new ArgumentNullException(nameof(bets));
            reelCount = reels;
            spinDuration = duration;
            reelStopStagger = stagger;
            reelStartStagger = startStagger;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (reelCount != ExpectedReelCount)
            {
                reelCount = ExpectedReelCount;
            }

            if (startingBalance < 1)
            {
                startingBalance = 1;
            }

            if (reelStartStagger < 0f)
            {
                reelStartStagger = 0f;
            }

            if (spinDuration < 0.1f)
            {
                spinDuration = 0.1f;
            }

            if (reelStopStagger < 0f)
            {
                reelStopStagger = 0f;
            }
        }
#endif
    }
}
