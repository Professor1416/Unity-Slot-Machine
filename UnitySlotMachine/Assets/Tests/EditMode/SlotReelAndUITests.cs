using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;
using UnitySlotMachine.Editor;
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

        private List<SymbolDataSO> CreateTestSymbols(bool singleSymbolOnly = false)
        {
            var definitions = singleSymbolOnly
                ? new[] { ("red_7", "Red 7", 1, 10) }
                : new[]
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

        private void CreateUiHarness(
            SlotConfigSO config,
            int seed,
            out GameManager gm,
            out UIManager ui,
            out SlotReel[] reels,
            out TMP_Text balanceText,
            out TMP_Text betText,
            out TMP_Text grossText,
            out TMP_Text netText,
            out TMP_Text resultText,
            out Button spinBtn,
            out Button betIncBtn,
            out Button betDecBtn)
        {
            var gmGo = new GameObject("TestGameManager", typeof(GameManager));
            _createdObjects.Add(gmGo);
            gm = gmGo.GetComponent<GameManager>();
            Assert.IsTrue(gm.Initialize(config, requireSprites: true, testSeed: seed));

            reels = new[]
            {
                CreateTestReel(0, out _),
                CreateTestReel(1, out _),
                CreateTestReel(2, out _)
            };

            balanceText = CreateTmpLabel("Balance");
            betText = CreateTmpLabel("Bet");
            grossText = CreateTmpLabel("Gross");
            netText = CreateTmpLabel("Net");
            resultText = CreateTmpLabel("Result");
            spinBtn = CreateTestButton("Spin");
            betIncBtn = CreateTestButton("BetInc");
            betDecBtn = CreateTestButton("BetDec");

            var uiGo = new GameObject("TestUIManager", typeof(UIManager));
            _createdObjects.Add(uiGo);
            ui = uiGo.GetComponent<UIManager>();
            ui.ConfigureReferences(gm, reels, balanceText, betText, grossText, netText, resultText, spinBtn, betIncBtn, betDecBtn);
            ui.InitializeUI();
        }

        [Test]
        public void SlotReel_CreateSpinRoutine_DisplaysPredeterminedSymbolAndFiresCallbackOnce()
        {
            List<SymbolDataSO> symbols = CreateTestSymbols();
            SlotReel reel = CreateTestReel(0, out Image[] cells);

            SymbolDataSO target = symbols[2]; // BAR
            int callbackCount = 0;
            int callbackSpinId = -1;
            int callbackIndex = -1;

            IEnumerator routine = reel.CreateSpinRoutine(
                spinId: 7,
                targetSymbol: target,
                visualSymbolPool: symbols,
                startDelay: 0.02f,
                spinDuration: 0.08f,
                onCompleted: (sid, completedIndex) =>
                {
                    callbackCount++;
                    callbackSpinId = sid;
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
            Assert.AreEqual(7, callbackSpinId);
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

            IEnumerator routine = reel.CreateSpinRoutine(1, symbols[0], symbols, 0f, 0.1f, (_, __) => { });
            Assert.IsTrue(routine.MoveNext());
            Assert.IsTrue(reel.IsSpinning);

            bool secondStarted = reel.SpinTo(2, symbols[1], symbols, 0f, 0.1f, (_, __) => { });
            Assert.IsFalse(secondStarted);
        }

        [Test]
        public void SlotReel_CancelSpinMidAnimation_SnapsCellsAndNeverInvokesCallback()
        {
            List<SymbolDataSO> symbols = CreateTestSymbols();
            SlotReel reel = CreateTestReel(0, out Image[] cells);
            reel.SetDisplaySymbol(symbols[0], symbols);

            int callbackCount = 0;
            IEnumerator routine = reel.CreateSpinRoutine(3, symbols[2], symbols, 0f, 0.2f, (_, __) => callbackCount++);

            Assert.IsTrue(routine.MoveNext());
            Assert.IsTrue(routine.MoveNext());
            Assert.IsTrue(reel.IsSpinning);

            reel.CancelSpin();

            // Stepping further after cancel must exit immediately without firing callback.
            Assert.IsFalse(routine.MoveNext());
            Assert.IsFalse(reel.IsSpinning);
            Assert.AreEqual(0, callbackCount);
            Assert.AreSame(symbols[0].Sprite, cells[1].sprite);
            Assert.AreEqual(new Vector2(0f, 100f), cells[0].rectTransform.anchoredPosition);
            Assert.AreEqual(Vector2.zero, cells[1].rectTransform.anchoredPosition);
            Assert.AreEqual(new Vector2(0f, -100f), cells[2].rectTransform.anchoredPosition);
        }

        [Test]
        public void SlotReel_DisabledWhileSpinning_AbortsGameManagerToIdleAndPreventsCallback()
        {
            List<SymbolDataSO> symbols = CreateTestSymbols();
            SlotConfigSO config = ScriptableObject.CreateInstance<SlotConfigSO>();
            config.Configure(symbols, initialBalance: 1000, bets: new[] { 50 });
            _createdObjects.Add(config);

            CreateUiHarness(
                config,
                seed: 42,
                out GameManager gm,
                out UIManager ui,
                out SlotReel[] reels,
                out _,
                out _,
                out _,
                out _,
                out _,
                out Button spinBtn,
                out _,
                out _);

            spinBtn.onClick.Invoke();
            Assert.AreEqual(GameState.Spinning, gm.CurrentState);
            Assert.AreEqual(950, gm.CurrentBalance);
            Assert.IsTrue(reels[1].IsSpinning);

            // Disabling a spinning reel must notify UIManager and roll back GameManager safely
            reels[1].gameObject.SetActive(false);

            Assert.AreEqual(GameState.Idle, gm.CurrentState);
            Assert.AreEqual(1000, gm.CurrentBalance);
            Assert.IsFalse(reels[0].IsSpinning);
            Assert.IsFalse(reels[1].IsSpinning);
            Assert.IsFalse(reels[2].IsSpinning);
            Assert.AreEqual(0, ui.ActiveSpinId);
            Assert.IsTrue(spinBtn.interactable);
        }

        [Test]
        public void UIManager_PartialReelFailure_PreValidatesAndLeavesBalanceAndReelsClean()
        {
            List<SymbolDataSO> symbols = CreateTestSymbols();
            SlotConfigSO config = ScriptableObject.CreateInstance<SlotConfigSO>();
            config.Configure(symbols, initialBalance: 1000, bets: new[] { 50 });
            _createdObjects.Add(config);

            CreateUiHarness(
                config,
                seed: 42,
                out GameManager gm,
                out UIManager ui,
                out SlotReel[] reels,
                out TMP_Text balanceText,
                out _,
                out _,
                out _,
                out TMP_Text resultText,
                out Button spinBtn,
                out _,
                out _);

            // Break reel 2 right before click (simulates misconfigured or inactive third reel)
            reels[2].gameObject.SetActive(false);

            spinBtn.onClick.Invoke();

            // Bet must never remain deducted, GameManager must remain Idle, and no reel may be left spinning
            Assert.AreEqual(GameState.Idle, gm.CurrentState);
            Assert.AreEqual(1000, gm.CurrentBalance);
            Assert.AreEqual("BALANCE: 1000", balanceText.text);
            Assert.AreEqual(0, ui.ActiveSpinId);
            Assert.IsFalse(reels[0].IsSpinning);
            Assert.IsFalse(reels[1].IsSpinning);
            Assert.IsFalse(reels[2].IsSpinning);
            Assert.IsTrue(resultText.text.Contains("inactive"));
        }

        [Test]
        public void UIManager_ButtonClicks_BindOnceLockControlsAndUpdateWinAndLossDisplays()
        {
            // 1. Test WIN flow via real button clicks (single-symbol guaranteed 10x win)
            List<SymbolDataSO> winSymbols = CreateTestSymbols(singleSymbolOnly: true);
            SlotConfigSO winConfig = ScriptableObject.CreateInstance<SlotConfigSO>();
            winConfig.Configure(winSymbols, initialBalance: 1000, bets: new[] { 10, 50 });
            _createdObjects.Add(winConfig);

            CreateUiHarness(
                winConfig,
                seed: 7,
                out GameManager gmWin,
                out UIManager uiWin,
                out SlotReel[] winReels,
                out TMP_Text winBalance,
                out TMP_Text winBet,
                out TMP_Text winGross,
                out TMP_Text winNet,
                out TMP_Text winResult,
                out Button winSpinBtn,
                out Button winBetIncBtn,
                out Button winBetDecBtn);

            // Calling InitializeUI twice must NOT duplicate listeners
            uiWin.InitializeUI();

            // Clicking BetIncrease once should move 10 -> 50 (not 10 -> 50 twice)
            winBetIncBtn.onClick.Invoke();
            Assert.AreEqual(50, gmWin.CurrentBet);
            Assert.AreEqual("BET: 50", winBet.text);

            // Click SPIN -> locks all controls immediately and deducts bet once
            winSpinBtn.onClick.Invoke();
            Assert.AreEqual(GameState.Spinning, gmWin.CurrentState);
            Assert.AreEqual(950, gmWin.CurrentBalance);
            Assert.AreEqual("BALANCE: 950", winBalance.text);
            Assert.IsFalse(winSpinBtn.interactable);
            Assert.IsFalse(winBetIncBtn.interactable);
            Assert.IsFalse(winBetDecBtn.interactable);

            // Second spin click while active is ignored
            int spinId = gmWin.CurrentSpinId;
            winSpinBtn.onClick.Invoke();
            Assert.AreEqual(spinId, gmWin.CurrentSpinId);
            Assert.AreEqual(950, gmWin.CurrentBalance);

            // Cancel Unity coroutine and step deterministic completion with active spinId
            for (int i = 0; i < 3; i++)
            {
                winReels[i].CancelSpin();
                IEnumerator routine = winReels[i].CreateSpinRoutine(
                    spinId,
                    winSymbols[0],
                    winSymbols,
                    0f,
                    0.05f,
                    (sid, idx) => gmWin.NotifyReelStopped(sid, idx, out _));
                while (routine.MoveNext()) { }
            }

            Assert.AreEqual(GameState.Idle, gmWin.CurrentState);
            Assert.AreEqual(1450, gmWin.CurrentBalance); // 1000 - 50 + 500
            Assert.AreEqual("BALANCE: 1450", winBalance.text);
            Assert.AreEqual("GROSS PAYOUT: 500", winGross.text);
            Assert.AreEqual("NET PROFIT: +450", winNet.text);
            Assert.IsTrue(winResult.text.StartsWith("WIN!"));
            Assert.AreEqual("BET: 50", winBet.text);
            Assert.IsTrue(winSpinBtn.interactable);

            // 2. Test LOSS flow (4-symbol deterministic seed 42 produces non-match)
            List<SymbolDataSO> lossSymbols = CreateTestSymbols();
            SlotConfigSO lossConfig = ScriptableObject.CreateInstance<SlotConfigSO>();
            lossConfig.Configure(lossSymbols, initialBalance: 200, bets: new[] { 25 });
            _createdObjects.Add(lossConfig);

            CreateUiHarness(
                lossConfig,
                seed: 42,
                out GameManager gmLoss,
                out _,
                out SlotReel[] lossReels,
                out TMP_Text lossBalance,
                out _,
                out TMP_Text lossGross,
                out TMP_Text lossNet,
                out TMP_Text lossResult,
                out Button lossSpinBtn,
                out _,
                out _);

            Assert.IsTrue(gmLoss.TryStartSpin(out IReadOnlyList<SymbolDataSO> targets, out _));
            int lossSpinId = gmLoss.CurrentSpinId;
            for (int i = 0; i < 3; i++)
            {
                IEnumerator routine = lossReels[i].CreateSpinRoutine(
                    lossSpinId,
                    targets[i],
                    lossSymbols,
                    0f,
                    0.05f,
                    (sid, idx) => gmLoss.NotifyReelStopped(sid, idx, out _));
                while (routine.MoveNext()) { }
            }

            Assert.IsFalse(gmLoss.LastOutcome.IsWin);
            Assert.AreEqual(175, gmLoss.CurrentBalance);
            Assert.AreEqual("BALANCE: 175", lossBalance.text);
            Assert.AreEqual("GROSS PAYOUT: 0", lossGross.text);
            Assert.AreEqual("NET PROFIT: -25", lossNet.text);
            Assert.IsTrue(lossResult.text.Contains("No match"));
            Assert.IsTrue(lossSpinBtn.interactable);
        }

        [Test]
        public void SlotMachineProjectBuilder_MissingAssetCheck_DetectsMissingFile()
        {
            bool exists = SlotMachineProjectBuilder.VerifyRequiredAssetsExist(
                new[] { "Assets/Art/DoesNotExist_MissingSprite.png" },
                out string missingReport);

            Assert.IsFalse(exists);
            Assert.IsTrue(missingReport.Contains("DoesNotExist_MissingSprite.png"));
        }

        [Test]
        public void SlotMachineProjectBuilder_RepeatedExecution_ProducesNoDuplicates()
        {
            Assert.IsTrue(SlotMachineProjectBuilder.BuildCompleteProjectWithResult());
            Assert.IsTrue(SlotMachineProjectBuilder.BuildCompleteProjectWithResult());

            Assert.AreEqual(1, UnityEngine.Object.FindObjectsOfType<GameManager>(true).Length);
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsOfType<EventSystem>(true).Length);
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsOfType<Canvas>(true).Count(c => c.gameObject.name == "MainCanvas"));
            Assert.AreEqual(3, UnityEngine.Object.FindObjectsOfType<SlotReel>(true).Length);
            Assert.AreEqual(1, EditorBuildSettings.scenes.Count(s => s.path == "Assets/Scenes/MainGame.unity" && s.enabled));
        }
    }
}
