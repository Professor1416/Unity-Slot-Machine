using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;
using UnitySlotMachine.Logic;

namespace UnitySlotMachine.Tests.EditMode
{
    public sealed class PayoutManagerTests
    {
        private readonly List<SymbolDataSO> _createdSymbols = new List<SymbolDataSO>();
        private PayoutManager _payoutManager;

        [SetUp]
        public void SetUp()
        {
            _payoutManager = new PayoutManager();
        }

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
        public void EvaluateSpin_ThreeMatchingSymbols_CalculatesGrossNetAndBalance()
        {
            SymbolDataSO red7 = CreateSymbol("red_7", "Red 7", 1, 10);
            SpinOutcome red7Win = _payoutManager.EvaluateSpin(new[] { red7, red7, red7 }, bet: 50, balanceBefore: 1000);

            Assert.IsTrue(red7Win.IsWin);
            Assert.AreEqual(50, red7Win.Bet);
            Assert.AreEqual(500, red7Win.GrossPayout);
            Assert.AreEqual(450, red7Win.NetProfit);
            Assert.AreEqual(1000, red7Win.BalanceBefore);
            Assert.AreEqual(1450, red7Win.BalanceAfter);

            SymbolDataSO cherries = CreateSymbol("cherries", "Cherries", 4, 2);
            SpinOutcome cherryWin = _payoutManager.EvaluateSpin(new[] { cherries, cherries, cherries }, bet: 25, balanceBefore: 200);

            Assert.IsTrue(cherryWin.IsWin);
            Assert.AreEqual(50, cherryWin.GrossPayout);
            Assert.AreEqual(25, cherryWin.NetProfit);
            Assert.AreEqual(225, cherryWin.BalanceAfter);
        }

        [Test]
        public void EvaluateSpin_NonMatchingSymbols_ReturnsLossWithZeroGrossPayout()
        {
            SymbolDataSO red7 = CreateSymbol("red_7", "Red 7", 1, 10);
            SymbolDataSO bell = CreateSymbol("bell", "Bell", 2, 5);
            SymbolDataSO cherries = CreateSymbol("cherries", "Cherries", 4, 2);

            SpinOutcome twoMatch = _payoutManager.EvaluateSpin(new[] { red7, red7, cherries }, bet: 10, balanceBefore: 100);
            Assert.IsFalse(twoMatch.IsWin);
            Assert.AreEqual(0, twoMatch.GrossPayout);
            Assert.AreEqual(-10, twoMatch.NetProfit);
            Assert.AreEqual(90, twoMatch.BalanceAfter);

            SpinOutcome allDifferent = _payoutManager.EvaluateSpin(new[] { red7, bell, cherries }, bet: 10, balanceBefore: 100);
            Assert.IsFalse(allDifferent.IsWin);
            Assert.AreEqual(0, allDifferent.GrossPayout);
            Assert.AreEqual(-10, allDifferent.NetProfit);
            Assert.AreEqual(90, allDifferent.BalanceAfter);
        }

        [Test]
        public void EvaluateSpin_ImmutableReelResults_CannotBeModifiedByCaller()
        {
            SymbolDataSO bell = CreateSymbol("bell", "Bell", 2, 5);
            SymbolDataSO bar = CreateSymbol("bar", "BAR", 3, 3);
            var sourceBuffer = new[] { bell, bell, bell };

            SpinOutcome outcome = _payoutManager.EvaluateSpin(sourceBuffer, bet: 10, balanceBefore: 100);

            // Mutating original input array must not affect outcome.
            sourceBuffer[0] = bar;
            Assert.AreEqual("bell", outcome.ReelResults[0].SymbolId);

            // Casting ReadOnlyCollection to IList and attempting mutation must throw.
            var asList = outcome.ReelResults as IList<SymbolDataSO>;
            Assert.NotNull(asList);
            Assert.Throws<NotSupportedException>(() => asList[0] = bar);
        }

        [Test]
        public void EvaluateSpin_InsufficientBalanceOrInvalidBets_ThrowExceptions()
        {
            SymbolDataSO cherries = CreateSymbol("cherries", "Cherries", 4, 2);
            var reels = new[] { cherries, cherries, cherries };

            Assert.Throws<InvalidOperationException>(() =>
                _payoutManager.EvaluateSpin(reels, bet: 100, balanceBefore: 50));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _payoutManager.EvaluateSpin(reels, bet: 0, balanceBefore: 100));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _payoutManager.EvaluateSpin(reels, bet: -25, balanceBefore: 100));
        }

        [Test]
        public void EvaluateSpin_OverflowScenarios_ThrowOverflowException()
        {
            SymbolDataSO red7 = CreateSymbol("red_7", "Red 7", 1, 3);
            var reels = new[] { red7, red7, red7 };

            int overflowBet = (int.MaxValue / 2) + 10;
            Assert.Throws<OverflowException>(() =>
                _payoutManager.EvaluateSpin(reels, bet: overflowBet, balanceBefore: int.MaxValue));

            SymbolDataSO highMultiplier = CreateSymbol("high", "High", 1, 20);
            Assert.Throws<OverflowException>(() =>
                _payoutManager.EvaluateSpin(new[] { highMultiplier, highMultiplier, highMultiplier }, bet: 100, balanceBefore: int.MaxValue));
        }

        [Test]
        public void EvaluateSpin_InvalidSymbolList_ThrowsArgumentException()
        {
            SymbolDataSO red7 = CreateSymbol("red_7", "Red 7", 1, 10);

            Assert.Throws<ArgumentException>(() => _payoutManager.EvaluateSpin(null, 10, 100));
            Assert.Throws<ArgumentException>(() => _payoutManager.EvaluateSpin(new[] { red7, red7 }, 10, 100));
            Assert.Throws<ArgumentException>(() => _payoutManager.EvaluateSpin(new[] { red7, null, red7 }, 10, 100));
        }
    }
}
