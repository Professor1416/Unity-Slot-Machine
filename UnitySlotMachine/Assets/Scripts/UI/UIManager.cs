using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;
using UnitySlotMachine.Reels;

namespace UnitySlotMachine.UI
{
    /// <summary>
    /// Connects player controls, reel presentation, and HUD readouts to GameManager.
    /// Never generates RNG outcomes or computes payouts independently.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private SlotReel[] reels = new SlotReel[SlotConfigSO.ExpectedReelCount];

        [Header("HUD Text (TextMeshPro)")]
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text betText;
        [SerializeField] private TMP_Text grossPayoutText;
        [SerializeField] private TMP_Text netProfitText;
        [SerializeField] private TMP_Text resultMessageText;

        [Header("Controls")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betIncreaseButton;
        [SerializeField] private Button betDecreaseButton;

        [Header("Cabinet Visuals")]
        [SerializeField] private GameObject leverUpVisual;
        [SerializeField] private GameObject leverDownVisual;

        private bool _listenersBound;

        /// <summary>Programmatic reference wiring for Editor builder and unit tests.</summary>
        public void ConfigureReferences(
            GameManager manager,
            SlotReel[] slotReels,
            TMP_Text balanceLabel,
            TMP_Text betLabel,
            TMP_Text grossPayoutLabel,
            TMP_Text netProfitLabel,
            TMP_Text resultMessageLabel,
            Button spinBtn,
            Button betIncBtn,
            Button betDecBtn,
            GameObject leverUp = null,
            GameObject leverDown = null)
        {
            gameManager = manager;
            reels = slotReels;
            balanceText = balanceLabel;
            betText = betLabel;
            grossPayoutText = grossPayoutLabel;
            netProfitText = netProfitLabel;
            resultMessageText = resultMessageLabel;
            spinButton = spinBtn;
            betIncreaseButton = betIncBtn;
            betDecreaseButton = betDecBtn;
            leverUpVisual = leverUp;
            leverDownVisual = leverDown;
        }

        private void OnEnable()
        {
            BindListeners();
        }

        private void Start()
        {
            InitializeUI();
        }

        /// <summary>Binds UI listeners, sets idle reel visuals, and refreshes initial HUD readouts.</summary>
        public void InitializeUI()
        {
            BindListeners();
            InitializeIdleReelDisplays();
            SetLeverPulled(false);
            RefreshInitialUI();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        /// <summary>Triggers a spin through GameManager and animates all three reels to the predetermined result.</summary>
        public void OnSpinButtonClicked()
        {
            if (gameManager == null)
            {
                return;
            }

            if (!gameManager.TryStartSpin(out IReadOnlyList<SymbolDataSO> targetSymbols, out string failureReason))
            {
                if (resultMessageText != null)
                {
                    resultMessageText.text = failureReason;
                }

                RefreshControlsAndReadouts();
                return;
            }

            // Bet has been deducted and predetermined results are ready.
            SetLeverPulled(true);
            RefreshControlsAndReadouts();

            if (grossPayoutText != null) grossPayoutText.text = "GROSS PAYOUT: -";
            if (netProfitText != null) netProfitText.text = "NET PROFIT: -";
            if (resultMessageText != null) resultMessageText.text = "Spinning...";

            SlotConfigSO config = gameManager.Config;
            if (config == null || reels == null || reels.Length != SlotConfigSO.ExpectedReelCount)
            {
                gameManager.AbortActiveSpin("Reels are not properly configured.");
                SetLeverPulled(false);
                RefreshControlsAndReadouts();
                return;
            }

            for (int i = 0; i < SlotConfigSO.ExpectedReelCount; i++)
            {
                SlotReel reel = reels[i];
                if (reel == null)
                {
                    gameManager.AbortActiveSpin($"Missing SlotReel reference at index {i}.");
                    SetLeverPulled(false);
                    RefreshControlsAndReadouts();
                    return;
                }

                float startDelay = i * config.ReelStartStagger;
                float spinDuration = config.SpinDuration + (i * config.ReelStopStagger);

                bool started = reel.SpinTo(
                    targetSymbols[i],
                    config.Symbols,
                    startDelay,
                    spinDuration,
                    HandleSingleReelStopped);

                if (!started)
                {
                    gameManager.AbortActiveSpin($"Failed to start animation on reel {i}.");
                    SetLeverPulled(false);
                    RefreshControlsAndReadouts();
                    return;
                }
            }
        }

        /// <summary>Increases selected bet while Idle.</summary>
        public void OnBetIncreaseClicked()
        {
            if (gameManager == null)
            {
                return;
            }

            if (gameManager.TryIncreaseBet(out string reason))
            {
                if (resultMessageText != null && gameManager.CanStartSpin(out _))
                {
                    resultMessageText.text = $"Bet set to {gameManager.CurrentBet}. Press SPIN!";
                }
            }
            else if (resultMessageText != null && !string.IsNullOrEmpty(reason))
            {
                resultMessageText.text = reason;
            }

            RefreshControlsAndReadouts();
        }

        /// <summary>Decreases selected bet while Idle.</summary>
        public void OnBetDecreaseClicked()
        {
            if (gameManager == null)
            {
                return;
            }

            if (gameManager.TryDecreaseBet(out string reason))
            {
                if (resultMessageText != null && gameManager.CanStartSpin(out _))
                {
                    resultMessageText.text = $"Bet set to {gameManager.CurrentBet}. Press SPIN!";
                }
            }
            else if (resultMessageText != null && !string.IsNullOrEmpty(reason))
            {
                resultMessageText.text = reason;
            }

            RefreshControlsAndReadouts();
        }

        /// <summary>Updates all HUD text fields and button interactability from GameManager state.</summary>
        public void RefreshUI()
        {
            RefreshControlsAndReadouts();

            if (gameManager != null && gameManager.LastOutcome != null)
            {
                ApplyOutcomeDisplay(gameManager.LastOutcome);
            }
        }

        private void RefreshInitialUI()
        {
            if (grossPayoutText != null) grossPayoutText.text = "GROSS PAYOUT: 0";
            if (netProfitText != null) netProfitText.text = "NET PROFIT: 0";
            if (resultMessageText != null) resultMessageText.text = "Select your bet and press SPIN!";
            RefreshControlsAndReadouts();
        }

        private void HandleSingleReelStopped(int reelIndex)
        {
            if (gameManager == null)
            {
                return;
            }

            if (!gameManager.NotifyReelStopped(reelIndex, out string failureReason) &&
                !string.IsNullOrEmpty(failureReason) &&
                resultMessageText != null)
            {
                resultMessageText.text = failureReason;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Idle)
            {
                SetLeverPulled(false);
            }

            RefreshControlsAndReadouts();
        }

        private void HandleSpinSettled(SpinOutcome outcome)
        {
            SetLeverPulled(false);
            ApplyOutcomeDisplay(outcome);
            RefreshControlsAndReadouts();
        }

        private void ApplyOutcomeDisplay(SpinOutcome outcome)
        {
            if (outcome == null)
            {
                return;
            }

            if (grossPayoutText != null)
            {
                grossPayoutText.text = $"GROSS PAYOUT: {outcome.GrossPayout}";
            }

            if (netProfitText != null)
            {
                string sign = outcome.NetProfit > 0 ? "+" : string.Empty;
                netProfitText.text = $"NET PROFIT: {sign}{outcome.NetProfit}";
            }

            if (resultMessageText != null)
            {
                if (outcome.IsWin)
                {
                    resultMessageText.text = $"WIN! {outcome.ReelResults[0].DisplayName} x3 (+{outcome.GrossPayout})";
                }
                else if (gameManager != null && !gameManager.CanStartSpin(out string blockReason))
                {
                    resultMessageText.text = $"No match. {blockReason}";
                }
                else
                {
                    resultMessageText.text = "No match. Try again!";
                }
            }
        }

        private void RefreshControlsAndReadouts()
        {
            if (gameManager == null)
            {
                return;
            }

            if (balanceText != null)
            {
                balanceText.text = $"BALANCE: {gameManager.CurrentBalance}";
            }

            if (betText != null)
            {
                betText.text = $"BET: {gameManager.CurrentBet}";
            }

            bool canSpin = gameManager.CanStartSpin(out string blockReason);

            if (spinButton != null)
            {
                spinButton.interactable = canSpin;
            }

            if (betIncreaseButton != null)
            {
                betIncreaseButton.interactable = gameManager.CanIncreaseBet;
            }

            if (betDecreaseButton != null)
            {
                betDecreaseButton.interactable = gameManager.CanDecreaseBet;
            }

            // Show clear insufficient-balance message whenever Idle player cannot cover selected bet
            if (gameManager.CurrentState == GameState.Idle &&
                !canSpin &&
                !string.IsNullOrEmpty(blockReason) &&
                resultMessageText != null &&
                (gameManager.LastOutcome == null || !gameManager.LastOutcome.IsWin))
            {
                resultMessageText.text = blockReason;
            }
        }

        private void InitializeIdleReelDisplays()
        {
            if (gameManager == null || !gameManager.IsInitialized || gameManager.Config == null || reels == null)
            {
                return;
            }

            IReadOnlyList<SymbolDataSO> symbols = gameManager.Config.Symbols;
            if (symbols == null || symbols.Count == 0)
            {
                return;
            }

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null)
                {
                    reels[i].SetDisplaySymbol(symbols[i % symbols.Count], symbols);
                }
            }
        }

        private void SetLeverPulled(bool pulled)
        {
            if (leverUpVisual != null) leverUpVisual.SetActive(!pulled);
            if (leverDownVisual != null) leverDownVisual.SetActive(pulled);
        }

        private void BindListeners()
        {
            if (_listenersBound)
            {
                return;
            }

            if (spinButton != null) spinButton.onClick.AddListener(OnSpinButtonClicked);
            if (betIncreaseButton != null) betIncreaseButton.onClick.AddListener(OnBetIncreaseClicked);
            if (betDecreaseButton != null) betDecreaseButton.onClick.AddListener(OnBetDecreaseClicked);

            if (gameManager != null)
            {
                gameManager.OnGameStateChanged += HandleGameStateChanged;
                gameManager.OnSpinSettled += HandleSpinSettled;
            }

            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }

            if (spinButton != null) spinButton.onClick.RemoveListener(OnSpinButtonClicked);
            if (betIncreaseButton != null) betIncreaseButton.onClick.RemoveListener(OnBetIncreaseClicked);
            if (betDecreaseButton != null) betDecreaseButton.onClick.RemoveListener(OnBetDecreaseClicked);

            if (gameManager != null)
            {
                gameManager.OnGameStateChanged -= HandleGameStateChanged;
                gameManager.OnSpinSettled -= HandleSpinSettled;
            }

            _listenersBound = false;
        }
    }
}
