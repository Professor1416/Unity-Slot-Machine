using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;
using UnitySlotMachine.Reels;
using UnitySlotMachine.UI;

namespace UnitySlotMachine.Tests.EditMode
{
    public sealed class SlotReelAndUITests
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

        private Sprite CreateTestSprite(string name)
        {
            var tex = new Texture2D(4, 4);
            _createdObjects.Add(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            sprite.name = name;
            _createdObjects.Add(sprite);
            return sprite;
        }

        private List<SymbolDataSO> CreateTestSymbols()
        {
            var definitions = new[]
            {
                ("red_7", "Red 7", 1, 10),
                ("bell", "Bell", 2, 5),
                ("bar", "BAR", 3, 3),
                ("cherries", "Cherries", 4, 2)
            };

            var list = new List<SymbolDataSO>(definitions.Length);
            foreach (var (id, label, weight, mult) in definitions)
            {
                SymbolDataSO sym = ScriptableObject.CreateInstance<SymbolDataSO>();
                sym.Configure(id, label, weight, mult, CreateTestSprite(id));
                _createdObjects.Add(sym);
                list.Add(sym);
            }

            return list;
        }

        private SlotReel CreateTestReel(int index, out Image[] cells)
        {
            var reelGo = new GameObject($"TestReel_{index}", typeof(RectTransform), typeof(RectMask2D), typeof(SlotReel));
            _createdObjects.Add(reelGo);

            cells = new Image[3];
            float[] y = { 100f, 0f, -100f };
            for (int i = 0; i < 3; i++)
            {
                var cellGo = new GameObject($"Cell_{i}", typeof(RectTransform), typeof(Image));
                cellGo.transform.SetParent(reelGo.transform, false);
                var rect = cellGo.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(0f, y[i]);
                cells[i] = cellGo.GetComponent<Image>();
            }

            SlotReel reel = reelGo.GetComponent<SlotReel>();
            reel.Configure(index, cells, 100f);
            return reel;
        }

        private TMP_Text CreateTmpLabel(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            _createdObjects.Add(go);
            return go.GetComponent<TextMeshProUGUI>();
        }

        private Button CreateTestButton(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            _createdObjects.Add(go);
            return go.GetComponent<Button>();
        }

        [Test]
        public void SlotReel_CreateSpinRoutine_DisplaysPredeterminedSymbolAndFiresCallbackOnce()
        {
            List<SymbolDataSO> symbols = CreateTestSymbols();
            SlotReel reel = CreateTestReel(0, out Image[] cells);

            SymbolDataSO target = symbols[2]; // BAR
            int callbackCount = 0;
            int callbackIndex = -1;

            IEnumerator routine = reel.CreateSpinRoutine(
                target,
                symbols,
                startDelay: 0.02f,
                spinDuration: 0.08f,
                completedIndex =>
                {
                    callbackCount++;
                    callbackIndex = completedIndex;
                });

            int safetySteps = 0;
            while (routine.MoveNext())
            {
                safetySteps++;
                Assert.Less(safetySteps, 10000, "Spin routine exceeded maximum expected frame iterations.");
            }

            Assert.IsFalse(reel.IsSpinning);
            Assert.AreEqual(1, callbackCount);
            Assert.AreEqual(0, callbackIndex);
            Assert.AreSame(target, reel.DisplayedCenterSymbol);
            Assert.AreSame(target.Sprite, cells[1].sprite);
            Assert.AreEqual(Vector2.zero, cells[1].rectTransform.anchoredPosition);
            Assert.AreEqual(new Vector2(0f, 100f), cells[0].rectTransform.anchoredPosition);
            Assert.AreEqual(new Vector2(0f, -100f), cells[2].rectTransform.anchoredPosition);
        }

        [Test]
        public void SlotReel_SecondSpinDuringAnimation_IsBlocked()
        {
            List<SymbolDataSO> symbols = CreateTestSymbols();
            SlotReel reel = CreateTestReel(1, out _);

            IEnumerator routine = reel.CreateSpinRoutine(symbols[0], symbols, 0f, 0.1f, _ => { });
            Assert.IsTrue(routine.MoveNext());
            Assert.IsTrue(reel.IsSpinning);

            bool secondStarted = reel.SpinTo(symbols[1], symbols, 0f, 0.1f, _ => { });
            Assert.IsFalse(secondStarted);
        }

        [Test]
        public void UIManager_FullSpinSettlement_UpdatesReadoutsLockControlsAndPreservesBet()
        {
            List<SymbolDataSO> symbols = CreateTestSymbols();
            SlotConfigSO config = ScriptableObject.CreateInstance<SlotConfigSO>();
            config.Configure(symbols, initialBalance: 1000, bets: new[] { 10, 50 });
            _createdObjects.Add(config);

            var gmGo = new GameObject("TestGameManager", typeof(GameManager));
            _createdObjects.Add(gmGo);
            GameManager gm = gmGo.GetComponent<GameManager>();
            Assert.IsTrue(gm.Initialize(config, requireSprites: true, testSeed: 42));

            var reels = new[]
            {
                CreateTestReel(0, out _),
                CreateTestReel(1, out _),
                CreateTestReel(2, out _)
            };

            TMP_Text balanceText = CreateTmpLabel("Balance");
            TMP_Text betText = CreateTmpLabel("Bet");
            TMP_Text grossText = CreateTmpLabel("Gross");
            TMP_Text netText = CreateTmpLabel("Net");
            TMP_Text resultText = CreateTmpLabel("Result");
            Button spinBtn = CreateTestButton("Spin");
            Button betIncBtn = CreateTestButton("BetInc");
            Button betDecBtn = CreateTestButton("BetDec");

            var uiGo = new GameObject("TestUIManager", typeof(UIManager));
            _createdObjects.Add(uiGo);
            UIManager ui = uiGo.GetComponent<UIManager>();
            ui.ConfigureReferences(gm, reels, balanceText, betText, grossText, netText, resultText, spinBtn, betIncBtn, betDecBtn);
            ui.InitializeUI();

            Assert.AreEqual("BALANCE: 1000", balanceText.text);
            Assert.AreEqual("BET: 10", betText.text);
            Assert.IsTrue(spinBtn.interactable);

            // Raise bet to 50
            ui.OnBetIncreaseClicked();
            Assert.AreEqual("BET: 50", betText.text);

            // Start spin via GameManager and verify UI locks controls while Spinning
            Assert.IsTrue(gm.TryStartSpin(out IReadOnlyList<SymbolDataSO> targets, out _));
            ui.RefreshUI();

            Assert.AreEqual("BALANCE: 950", balanceText.text);
            Assert.IsFalse(spinBtn.interactable);
            Assert.IsFalse(betIncBtn.interactable);
            Assert.IsFalse(betDecBtn.interactable);

            // Run all 3 reel coroutines to completion and notify GameManager
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                IEnumerator routine = reels[idx].CreateSpinRoutine(
                    targets[idx],
                    symbols,
                    0f,
                    0.05f,
                    completedIdx => gm.NotifyReelStopped(completedIdx, out _));
                while (routine.MoveNext()) { }
            }

            // Settlement should have fired once and updated all UI labels + kept bet at 50
            Assert.AreEqual(GameState.Idle, gm.CurrentState);
            Assert.AreEqual(50, gm.CurrentBet);
            Assert.AreEqual("BET: 50", betText.text);
            Assert.AreEqual($"BALANCE: {gm.LastOutcome.BalanceAfter}", balanceText.text);
            Assert.AreEqual($"GROSS PAYOUT: {gm.LastOutcome.GrossPayout}", grossText.text);
            Assert.IsTrue(spinBtn.interactable);
            Assert.IsTrue(betDecBtn.interactable);
        }
    }
}
