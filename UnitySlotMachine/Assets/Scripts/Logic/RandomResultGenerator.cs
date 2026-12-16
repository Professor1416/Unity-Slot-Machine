using System;
using System.Collections.Generic;
using UnitySlotMachine.Data;

namespace UnitySlotMachine.Logic
{
    /// <summary>
    /// Generates unbiased weighted random symbol outcomes for all reels before animation starts.
    /// Uses one persistent System.Random instance for the active session.
    /// </summary>
    public sealed class RandomResultGenerator
    {
        private readonly SymbolDataSO[] _symbols;
        private readonly int[] _cumulativeWeights;
        private readonly int _totalWeight;
        private readonly System.Random _random;

        /// <summary>Total sum of all validated symbol weights.</summary>
        public int TotalWeight => _totalWeight;

        /// <summary>
        /// Initializes a runtime generator with a single persistent System.Random instance.
        /// </summary>
        public RandomResultGenerator(IReadOnlyList<SymbolDataSO> symbols)
            : this(symbols, new System.Random())
        {
        }

        /// <summary>
        /// Initializes a deterministic generator with a fixed seed for repeatable tests.
        /// </summary>
        public RandomResultGenerator(IReadOnlyList<SymbolDataSO> symbols, int seed)
            : this(symbols, new System.Random(seed))
        {
        }

        private RandomResultGenerator(IReadOnlyList<SymbolDataSO> symbols, System.Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));

            if (symbols == null || symbols.Count == 0)
            {
                throw new ArgumentException("Symbol configuration must not be null or empty.", nameof(symbols));
            }

            int count = symbols.Count;
            _symbols = new SymbolDataSO[count];
            _cumulativeWeights = new int[count];

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            long runningWeight = 0;

            for (int i = 0; i < count; i++)
            {
                SymbolDataSO symbol = symbols[i];
                if (symbol == null)
                {
                    throw new ArgumentException($"Symbol at index {i} cannot be null.", nameof(symbols));
                }

                if (string.IsNullOrWhiteSpace(symbol.SymbolId))
                {
                    throw new ArgumentException($"Symbol at index {i} has an empty SymbolId.", nameof(symbols));
                }

                if (!seenIds.Add(symbol.SymbolId))
                {
                    throw new ArgumentException($"Duplicate SymbolId '{symbol.SymbolId}' found.", nameof(symbols));
                }

                if (symbol.SelectionWeight <= 0)
                {
                    throw new ArgumentException(
                        $"Symbol '{symbol.SymbolId}' must have a positive selection weight (found {symbol.SelectionWeight}).",
                        nameof(symbols));
                }

                runningWeight += symbol.SelectionWeight;
                if (runningWeight > int.MaxValue)
                {
                    throw new OverflowException("Total symbol selection weight exceeds Int32.MaxValue.");
                }

                _symbols[i] = symbol;
                _cumulativeWeights[i] = (int)runningWeight;
            }

            if (runningWeight <= 0)
            {
                throw new ArgumentException("Total selection weight must be greater than zero.", nameof(symbols));
            }

            _totalWeight = (int)runningWeight;
        }

        /// <summary>
        /// Writes independent weighted random results for every reel into destinationBuffer.
        /// </summary>
        public void GenerateResults(SymbolDataSO[] destinationBuffer)
        {
            if (destinationBuffer == null)
            {
                throw new ArgumentNullException(nameof(destinationBuffer));
            }

            if (destinationBuffer.Length == 0)
            {
                throw new ArgumentException("Destination buffer must contain at least one reel slot.", nameof(destinationBuffer));
            }

            for (int i = 0; i < destinationBuffer.Length; i++)
            {
                destinationBuffer[i] = SelectWeightedSymbol();
            }
        }

        /// <summary>
        /// Generates and returns a new array of weighted random results for the requested reel count.
        /// </summary>
        public SymbolDataSO[] GenerateResults(int reelCount = SlotConfigSO.ExpectedReelCount)
        {
            if (reelCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reelCount), "Reel count must be greater than zero.");
            }

            var results = new SymbolDataSO[reelCount];
            GenerateResults(results);
            return results;
        }

        /// <summary>
        /// Selects one symbol using cumulative weight intervals:
        /// - Roll r uniformly in [0, _totalWeight - 1] via the persistent System.Random instance.
        /// - Return the first symbol whose cumulative weight strictly exceeds r.
        /// </summary>
        private SymbolDataSO SelectWeightedSymbol()
        {
            int roll = _random.Next(0, _totalWeight);

            for (int i = 0; i < _cumulativeWeights.Length; i++)
            {
                if (roll < _cumulativeWeights[i])
                {
                    return _symbols[i];
                }
            }

            return _symbols[_symbols.Length - 1];
        }
    }
}
