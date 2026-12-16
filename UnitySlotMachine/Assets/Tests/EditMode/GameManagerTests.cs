using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;

namespace UnitySlotMachine.Tests.EditMode
{
    public sealed class GameManagerTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        private GameManager CreateGameManager()
        {
            var go = new GameObject("TestGameManager");
            _createdObjects.Add(go);
            return go.AddComponent<GameManager>();
        }

        private SlotConfigSO CreateValidConfig(int startingBalance = 1000, int[] bets = null, int uniformWeight = 0)
        {
            SymbolDataSO red7 = ScriptableObject.CreateInstance<SymbolDataSO>();
            red7.Configure("red_7", "Red 7", uniformWeight > 0 ? uniformWeight : 1, 10);

            SymbolDataSO bell = ScriptableObject.CreateInstance<SymbolDataSO>();
            bell.Configure("bell", "Bell", uniformWeight > 0 ? uniformWeight : 2, 5);

            SymbolDataSO bar = ScriptableObject.CreateInstance<SymbolDataSO>();
            bar.Configure("bar", "BAR", uniformWeight > 0 ? uniformWeight : 3, 3);

            SymbolDataSO cherries = ScriptableObject.CreateInstance<SymbolDataSO>();
            cherries.Configure("cherries", "Cherries", uniformWeight > 0 ? uniformWeight : 4, 2);

            SlotConfigSO config = ScriptableObject.CreateInstance<SlotConfigSO>();
            config.Configure(
                new List<SymbolDataSO> { red7, bell, bar, cherries },
                startingBalance,
                bets ?? new[] { 10, 25, 50, 100 });

            _createdObjects.Add(red7);
            _createdObjects.Add(bell);
            _createdObjects.Add(bar);
            _createdObjects.Add(cherries);
            _createdObjects.Add(config);
            return config;
        }

        [Test]
        public void Initialize_InvalidConfig_ReturnsFalseAndLeavesUninitialized()
        {
            GameManager gm = CreateGameManager();

            Assert.IsFalse(gm.Initialize(null, requireSprites: false));
            Assert.IsFalse(gm.IsInitialized);

            SlotConfigSO badBalanceConfig = CreateValidConfig(startingBalance: 0);
            Assert.IsFalse(gm.Initialize(badBalanceConfig, requireSprites: false));
            Assert.IsFalse(gm.IsInitialized);

            SlotConfigSO duplicateBetConfig = CreateValidConfig(bets: new[] { 10, 10 });
            Assert.IsFalse(gm.Initialize(duplicateBetConfig, requireSprites: false));
            Assert.IsFalse(gm.IsInitialized);
        }

        [Test]
        public void SpinLifecycle_SingleBetDeduction_WaitForThreeReels_SingleSettlement()
        {
            GameManager gm = CreateGameManager();
            SlotConfigSO config = CreateValidConfig(startingBalance: 1000, bets: new[] { 10, 25, 50, 100 });
            Assert.IsTrue(gm.Initialize(config, requireSprites: false, testSeed: 777));

            Assert.AreEqual(GameState.Idle, gm.CurrentState);
            Assert.AreEqual(1000, gm.CurrentBalance);
            Assert.AreEqual(10, gm.CurrentBet);

            // Increase bet to 25
            Assert.IsTrue(gm.TryIncreaseBet(out _));
            Assert.AreEqual(25, gm.CurrentBet);

            // Start spin -> predetermined symbols generated immediately, bet deducted exactly once
            Assert.IsTrue(gm.TryStartSpin(out IReadOnlyList<SymbolDataSO> predetermined, out string startErr), startErr);
            Assert.AreEqual(3, predetermined.Count);
            Assert.AreEqual(GameState.Spinning, gm.CurrentState);
            Assert.AreEqual(975, gm.CurrentBalance);

            // Duplicate spin while Spinning must be rejected without touching balance
            Assert.IsFalse(gm.TryStartSpin(out _, out _));
            Assert.AreEqual(975, gm.CurrentBalance);

            // Settlement before all 3 reels stop must be rejected
            Assert.IsFalse(gm.TrySettleActiveSpin(out _, out _));

            // Stop reels 0 and 1 -> remains Spinning
            Assert.IsTrue(gm.NotifyReelStopped(0, out _));
            Assert.AreEqual(GameState.Spinning, gm.CurrentState);
            Assert.IsFalse(gm.NotifyReelStopped(0, out _)); // duplicate reel index ignored

            Assert.IsTrue(gm.NotifyReelStopped(1, out _));
            Assert.AreEqual(GameState.Spinning, gm.CurrentState);
            Assert.AreEqual(2, gm.StoppedReelCount);

            // Stop reel 2 -> triggers Evaluating -> Settlement -> Idle
            Assert.IsTrue(gm.NotifyReelStopped(2, out string stopErr), stopErr);
            Assert.AreEqual(GameState.Idle, gm.CurrentState);
            Assert.NotNull(gm.LastOutcome);
            Assert.AreEqual(1000, gm.LastOutcome.BalanceBefore);
            Assert.AreEqual(25, gm.LastOutcome.Bet);
            Assert.AreEqual(gm.LastOutcome.BalanceAfter, gm.CurrentBalance);

            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(predetermined[i].SymbolId, gm.LastOutcome.ReelResults[i].SymbolId);
            }

            // Calling settlement again without an active spin must be rejected
            int balanceAfterSettle = gm.CurrentBalance;
            Assert.IsFalse(gm.TrySettleActiveSpin(out _, out _));
            Assert.AreEqual(balanceAfterSettle, gm.CurrentBalance);
        }

        [Test]
        public void TryStartSpin_PreparationFailure_RollsBackBalanceAndResetsToIdle()
        {
            GameManager gm = CreateGameManager();
            SlotConfigSO config = CreateValidConfig(startingBalance: 500, bets: new[] { 50 });

            // Hook simulates failure AFTER bet deduction during PreparingSpin
            Assert.IsTrue(gm.Initialize(
                config,
                requireSprites: false,
                testSeed: 99,
                prepareValidationHook: (symbols, bet) => false));

            Assert.IsFalse(gm.TryStartSpin(out IReadOnlyList<SymbolDataSO> symbolsOut, out string error));
            Assert.IsNull(symbolsOut);
            Assert.IsNotEmpty(error);
            Assert.AreEqual(500, gm.CurrentBalance); // Rolled back cleanly
            Assert.AreEqual(GameState.Idle, gm.CurrentState);
        }

        [Test]
        public void InsufficientBalance_RejectsSpinAndNeverAutoLowersBet()
        {
            GameManager gm = CreateGameManager();
            SlotConfigSO config = CreateValidConfig(startingBalance: 40, bets: new[] { 10, 50 });
            Assert.IsTrue(gm.Initialize(config, requireSprites: false, testSeed: 123));

            Assert.IsTrue(gm.TryIncreaseBet(out _));
            Assert.AreEqual(50, gm.CurrentBet);

            Assert.IsFalse(gm.TryStartSpin(out _, out string reason));
            Assert.IsNotEmpty(reason);
            Assert.AreEqual(40, gm.CurrentBalance);
            Assert.AreEqual(50, gm.CurrentBet); // Selected bet must NOT be lowered automatically
            Assert.AreEqual(GameState.Idle, gm.CurrentState);
        }

        [Test]
        public void PreservesSelectedBetAcrossCompletedSpins()
        {
            GameManager gm = CreateGameManager();
            SlotConfigSO config = CreateValidConfig(startingBalance: 1000, bets: new[] { 10, 100 });
            Assert.IsTrue(gm.Initialize(config, requireSprites: false, testSeed: 55));

            Assert.IsTrue(gm.TryIncreaseBet(out _));
            Assert.AreEqual(100, gm.CurrentBet);

            Assert.IsTrue(gm.TryStartSpin(out _, out _));
            Assert.IsTrue(gm.NotifyReelStopped(0, out _));
            Assert.IsTrue(gm.NotifyReelStopped(1, out _));
            Assert.IsTrue(gm.NotifyReelStopped(2, out _));

            Assert.AreEqual(GameState.Idle, gm.CurrentState);
            Assert.AreEqual(100, gm.CurrentBet);
        }
    }
}
