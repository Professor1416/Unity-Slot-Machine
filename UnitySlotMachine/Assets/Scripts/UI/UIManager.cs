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
    /// Guarantees transactional reel startup, safe cancellation rollback on partial failure
    /// or reel interruption, duplicate-listener prevention, and single-source-of-truth UI updates.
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
        private bool _isStartingSpin;
        private int _activeSpinId;

        /// <summary>Spin session ID currently tracked by UIManager (0 when idle).</summary>
        public int ActiveSpinId => _activeSpinId;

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
            UnbindListeners();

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

            if (isActiveAndEnabled)
            {
                BindListeners();
            }
        }

        private void OnEnable()
        {
            BindListeners();
        }

        private void Start()
        {
            InitializeUI();
        }

        /// <summary>Binds UI listeners idempotently, sets idle reel visuals, and refreshes initial HUD readouts.</summary>
        public void InitializeUI()
        {
            BindListeners();
            InitializeIdleReelDisplays();
            SetLeverPulled(false);
            RefreshInitialUI();
        }

        private void OnDisable()
        {
            if (_activeSpinId > 0 && gameManager != null && gameManager.CurrentState == GameState.Spinning)
            {
                int interruptedSpinId = _activeSpinId;
                _activeSpinId = 0;
                CancelAllReels();
                gameManager.AbortActiveSpin(interruptedSpinId, "Spin cancelled because UI was disabled.");
            }

            UnbindListeners();
        }

        /// <summary>
        /// Pre-validates all reels before deducting bet, starts all three reels transactionally,
        /// and rolls back cleanly if any reel fails to start.
        /// </summary>
        public void OnSpinButtonClicked()
        {
            if (gameManager == null || _isStartingSpin)
            {
                return;
            }

            _isStartingSpin = true;
            try
            {
                if (!gameManager.CanStartSpin(out string precheckReason))
                {
                    if (resultMessageText != null)
                    {
                        resultMessageText.text = precheckReason;
                    }

                    RefreshControlsAndReadouts();
                    return;
                }

                SlotConfigSO config = gameManager.Config;
                if (!ValidateReelsReadyForSpin(config, out string reelCheckError))
                {
                    if (resultMessageText != null)
                    {
                        resultMessageText.text = reelCheckError;
                    }

                    RefreshControlsAndReadouts();
                    return;
                }

                // Deduct bet once and generate predetermined RNG symbols.
                if (!gameManager.TryStartSpin(out IReadOnlyList<SymbolDataSO> targetSymbols, out string startFailure))
                {
                    if (resultMessageText != null)
                    {
                        resultMessageText.text = startFailure;
                    }

                    RefreshControlsAndReadouts();
                    return;
                }

                int spinId = gameManager.CurrentSpinId;
                if (targetSymbols == null || targetSymbols.Count != SlotConfigSO.ExpectedReelCount)
                {
                    AbortStartedSpin(spinId, null, "Invalid spin result count.");
                    return;
                }

                // Validate each reel against its assigned predetermined target symbol before launching coroutines.
                for (int i = 0; i < SlotConfigSO.ExpectedReelCount; i++)
                {
                    if (!reels[i].CanSpin(targetSymbols[i], config.Symbols, out string targetError))
                    {
                        AbortStartedSpin(spinId, null, targetError);
                        return;
                    }
                }

                _activeSpinId = spinId;
                SetLeverPulled(true);
                RefreshControlsAndReadouts();

                if (grossPayoutText != null) grossPayoutText.text = "GROSS PAYOUT: -";
                if (netProfitText != null) netProfitText.text = "NET PROFIT: -";
                if (resultMessageText != null) resultMessageText.text = "Spinning...";

                var startedReels = new List<SlotReel>(SlotConfigSO.ExpectedReelCount);
                for (int i = 0; i < SlotConfigSO.ExpectedReelCount; i++)
                {
                    float startDelay = i * config.ReelStartStagger;
                    float spinDuration = config.SpinDuration + (i * config.ReelStopStagger);

                    bool started = reels[i].SpinTo(
                        spinId,
                        targetSymbols[i],
                        config.Symbols,
                        startDelay,
                        spinDuration,
                        HandleSingleReelStopped);

                    if (!started)
                    {
                        AbortStartedSpin(spinId, startedReels, $"Failed to start animation on reel {i}.");
                        return;
                    }

                    startedReels.Add(reels[i]);
                }
            }
            finally
            {
                _isStartingSpin = false;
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

        private bool ValidateReelsReadyForSpin(SlotConfigSO config, out string error)
        {
            if (config == null || config.Symbols == null || config.Symbols.Count == 0)
            {
                error = "Slot configuration or symbol pool is missing.";
                return false;
            }

            SymbolDataSO probeSymbol = config.Symbols[0];
            if (reels == null || reels.Length != SlotConfigSO.ExpectedReelCount)
            {
                error = "Reels are not properly configured.";
                return false;
            }

            for (int i = 0; i < SlotConfigSO.ExpectedReelCount; i++)
            {
                SlotReel reel = reels[i];
                if (reel == null)
                {
                    error = $"Missing SlotReel reference at index {i}.";
                    return false;
                }

                if (!reel.CanSpin(probeSymbol, config.Symbols, out error))
                {
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }

        private void AbortStartedSpin(int spinId, List<SlotReel> startedReels, string reason)
        {
            if (startedReels != null)
            {
                for (int i = 0; i < startedReels.Count; i++)
                {
                    if (startedReels[i] != null)
                    {
                        startedReels[i].CancelSpin();
                    }
                }
            }
            else
            {
                CancelAllReels();
            }

            if (_activeSpinId == spinId)
            {
                _activeSpinId = 0;
            }

            gameManager.AbortActiveSpin(spinId, reason);
            SetLeverPulled(false);
            if (resultMessageText != null)
            {
                resultMessageText.text = reason;
            }

            RefreshControlsAndReadouts();
        }

        private void CancelAllReels()
        {
            if (reels == null)
            {
                return;
            }

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null && reels[i].IsSpinning)
                {
                    reels[i].CancelSpin();
                }
            }
        }

        private void RefreshInitialUI()
        {
            if (grossPayoutText != null) grossPayoutText.text = "GROSS PAYOUT: 0";
            if (netProfitText != null) netProfitText.text = "NET PROFIT: 0";
            if (resultMessageText != null) resultMessageText.text = "Select your bet and press SPIN!";
            RefreshControlsAndReadouts();
        }

        private void HandleSingleReelStopped(int spinId, int reelIndex)
        {
            if (gameManager == null || spinId <= 0 || spinId != _activeSpinId || spinId != gameManager.CurrentSpinId)
            {
                return;
            }

            if (!gameManager.NotifyReelStopped(spinId, reelIndex, out string failureReason) &&
                !string.IsNullOrEmpty(failureReason) &&
                resultMessageText != null)
            {
                resultMessageText.text = failureReason;
            }
        }

        private void HandleReelInterrupted(int spinId, int reelIndex)
        {
            if (gameManager == null || spinId <= 0 || spinId != _activeSpinId)
            {
                return;
            }

            _activeSpinId = 0;
            CancelAllReels();

            string abortMessage = $"Spin cancelled because reel {reelIndex} became inactive.";
            gameManager.AbortActiveSpin(spinId, abortMessage);
            SetLeverPulled(false);

            if (resultMessageText != null)
            {
                resultMessageText.text = abortMessage;
            }

            RefreshControlsAndReadouts();
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Idle)
            {
                _activeSpinId = 0;
                SetLeverPulled(false);
            }

            RefreshControlsAndReadouts();
        }

        private void HandleSpinSettled(SpinOutcome outcome)
        {
            _activeSpinId = 0;
            SetLeverPulled(false);
            ApplyOutcomeDisplay(outcome);
            RefreshControlsAndReadouts(preserveOutcomeMessage: true);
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

        private void RefreshControlsAndReadouts(bool preserveOutcomeMessage = false)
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

            // Show insufficient-balance guidance when Idle player cannot cover selected bet
            if (!preserveOutcomeMessage &&
                gameManager.CurrentState == GameState.Idle &&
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
                UnbindListeners();
            }

            if (spinButton != null) spinButton.onClick.AddListener(OnSpinButtonClicked);
            if (betIncreaseButton != null) betIncreaseButton.onClick.AddListener(OnBetIncreaseClicked);
            if (betDecreaseButton != null) betDecreaseButton.onClick.AddListener(OnBetDecreaseClicked);

            if (gameManager != null)
            {
                gameManager.OnGameStateChanged += HandleGameStateChanged;
                gameManager.OnSpinSettled += HandleSpinSettled;
            }

            if (reels != null)
            {
                for (int i = 0; i < reels.Length; i++)
                {
                    if (reels[i] != null)
                    {
                        reels[i].OnSpinInterrupted += HandleReelInterrupted;
                    }
                }
            }

            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (spinButton != null) spinButton.onClick.RemoveListener(OnSpinButtonClicked);
            if (betIncreaseButton != null) betIncreaseButton.onClick.RemoveListener(OnBetIncreaseClicked);
            if (betDecreaseButton != null) betDecreaseButton.onClick.RemoveListener(OnBetDecreaseClicked);

            if (gameManager != null)
            {
                gameManager.OnGameStateChanged -= HandleGameStateChanged;
                gameManager.OnSpinSettled -= HandleSpinSettled;
            }

            if (reels != null)
            {
                for (int i = 0; i < reels.Length; i++)
                {
                    if (reels[i] != null)
                    {
                        reels[i].OnSpinInterrupted -= HandleReelInterrupted;
                    }
                }
            }

            _listenersBound = false;
        }
    }
}
