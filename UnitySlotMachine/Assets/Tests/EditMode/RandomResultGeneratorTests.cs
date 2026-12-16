using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnitySlotMachine.Data;
using UnitySlotMachine.Logic;

namespace UnitySlotMachine.Tests.EditMode
{
    public sealed class RandomResultGeneratorTests
    {
        private readonly List<SymbolDataSO> _createdSymbols = new List<SymbolDataSO>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdSymbols.Count; i++)
            {
                if (_createdSymbols[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdSymbols[i]);
                }
            }

            _createdSymbols.Clear();
        }

        private SymbolDataSO CreateSymbol(string id, string displayName, int weight, int multiplier)
        {
            SymbolDataSO symbol = ScriptableObject.CreateInstance<SymbolDataSO>();
            symbol.Configure(id, displayName, weight, multiplier);
            _createdSymbols.Add(symbol);
            return symbol;
        }

        [Test]
        public void GenerateResults_EqualWeights_SelectsAllConfiguredSymbols()
        {
            var symbols = new List<SymbolDataSO>
            {
                CreateSymbol("red_7", "Red 7", 1, 10),
                CreateSymbol("bell", "Bell", 1, 5),
                CreateSymbol("bar", "BAR", 1, 3),
                CreateSymbol("cherries", "Cherries", 1, 2)
            };

            var generator = new RandomResultGenerator(symbols, seed: 42);
            var counts = new Dictionary<string, int>();

            const int spinCount = 400; // 1,200 draws
            for (int i = 0; i < spinCount; i++)
            {
                SymbolDataSO[] results = generator.GenerateResults(3);
                Assert.AreEqual(3, results.Length);

                for (int r = 0; r < results.Length; r++)
                {
                    string id = results[r].SymbolId;
                    counts[id] = counts.TryGetValue(id, out int existing) ? existing + 1 : 1;
                }
            }

            foreach (SymbolDataSO symbol in symbols)
            {
                Assert.IsTrue(counts.ContainsKey(symbol.SymbolId), $"Symbol '{symbol.SymbolId}' was never selected.");
                Assert.Greater(counts[symbol.SymbolId], 0);
            }
        }

        [Test]
        public void GenerateResults_WeightedSelection_MatchesExpectedRatiosWithinTolerance()
        {
            // Total weight = 1 + 2 + 3 + 4 = 10 -> 10%, 20%, 30%, 40%
            var symbols = new List<SymbolDataSO>
            {
                CreateSymbol("red_7", "Red 7", 1, 10),
                CreateSymbol("bell", "Bell", 2, 5),
                CreateSymbol("bar", "BAR", 3, 3),
                CreateSymbol("cherries", "Cherries", 4, 2)
            };

            var generator = new RandomResultGenerator(symbols, seed: 2026);
            var counts = new Dictionary<string, int>
            {
                { "red_7", 0 },
                { "bell", 0 },
                { "bar", 0 },
                { "cherries", 0 }
            };

            const int spinCount = 4000; // 12,000 draws
            const int totalDraws = spinCount * 3;
            var buffer = new SymbolDataSO[3];

            for (int i = 0; i < spinCount; i++)
            {
                generator.GenerateResults(buffer);
                for (int r = 0; r < buffer.Length; r++)
                {
                    counts[buffer[r].SymbolId]++;
                }
            }

            const double tolerance = 0.03;
            Assert.AreEqual(0.10, (double)counts["red_7"] / totalDraws, tolerance);
            Assert.AreEqual(0.20, (double)counts["bell"] / totalDraws, tolerance);
            Assert.AreEqual(0.30, (double)counts["bar"] / totalDraws, tolerance);
            Assert.AreEqual(0.40, (double)counts["cherries"] / totalDraws, tolerance);
        }

        [Test]
        public void GenerateResults_DeterministicSeed_ProducesIdenticalSequence()
        {
            var symbols = new List<SymbolDataSO>
            {
                CreateSymbol("red_7", "Red 7", 1, 10),
                CreateSymbol("bell", "Bell", 2, 5),
                CreateSymbol("bar", "BAR", 3, 3),
                CreateSymbol("cherries", "Cherries", 4, 2)
            };

            var generatorA = new RandomResultGenerator(symbols, seed: 1337);
            var generatorB = new RandomResultGenerator(symbols, seed: 1337);

            for (int spin = 0; spin < 50; spin++)
            {
                SymbolDataSO[] a = generatorA.GenerateResults(3);
                SymbolDataSO[] b = generatorB.GenerateResults(3);

                for (int r = 0; r < 3; r++)
                {
                    Assert.AreEqual(a[r].SymbolId, b[r].SymbolId);
                }
            }
        }

        [Test]
        public void Constructor_InvalidConfigurations_ThrowExpectedExceptions()
        {
            Assert.Throws<ArgumentException>(() => new RandomResultGenerator(null));
            Assert.Throws<ArgumentException>(() => new RandomResultGenerator(new List<SymbolDataSO>()));

            var nullEntry = new List<SymbolDataSO> { CreateSymbol("red_7", "Red 7", 1, 10), null };
            Assert.Throws<ArgumentException>(() => new RandomResultGenerator(nullEntry));

            var zeroWeight = new List<SymbolDataSO> { CreateSymbol("red_7", "Red 7", 0, 10) };
            Assert.Throws<ArgumentException>(() => new RandomResultGenerator(zeroWeight));

            var negativeWeight = new List<SymbolDataSO> { CreateSymbol("cherries", "Cherries", -3, 2) };
            Assert.Throws<ArgumentException>(() => new RandomResultGenerator(negativeWeight));

            var duplicateId = new List<SymbolDataSO>
            {
                CreateSymbol("red_7", "Red 7", 1, 10),
                CreateSymbol("red_7", "Red 7 Duplicate", 2, 5)
            };
            Assert.Throws<ArgumentException>(() => new RandomResultGenerator(duplicateId));
        }

        [Test]
        public void Constructor_TotalWeightOverflow_ThrowsOverflowException()
        {
            var overflowSymbols = new List<SymbolDataSO>
            {
                CreateSymbol("red_7", "Red 7", int.MaxValue, 10),
                CreateSymbol("cherries", "Cherries", 1, 2)
            };

            Assert.Throws<OverflowException>(() => new RandomResultGenerator(overflowSymbols));
        }
    }
}
