using System;
using System.Collections.Generic;
using UnityEngine;
using UnitySlotMachine.Data;
using UnitySlotMachine.Logic;

namespace UnitySlotMachine.Core
{
    /// <summary>
    /// Coordinates the slot machine lifecycle:
    /// Idle -> PreparingSpin -> Spinning -> Evaluating -> Settlement -> Idle.
    /// Ensures single bet deduction, pre-animation RNG generation, reel-stop gating,
    /// single payout settlement, rollback on failed preparation, and bet preservation.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private SlotConfigSO slotConfig;

        private RandomResultGenerator _resultGenerator;
        private PayoutManager _payoutManager;
        private Func<IReadOnlyList<SymbolDataSO>, int, bool> _prepareValidationHook;

        private readonly SymbolDataSO[] _spinResultBuffer = new SymbolDataSO[SlotConfigSO.ExpectedReelCount];
        private readonly bool[] _reelsStopped = new bool[SlotConfigSO.ExpectedReelCount];

        private int _currentBetIndex;
        private int _stoppedReelCount;
        private int _activeBalanceBeforeSpin;
        private int _activeBet;
        private bool _hasActiveSpin;
        private bool _hasSettledActiveSpin;

        /// <summary>Current lifecycle state.</summary>
        public GameState CurrentState { get; private set; } = GameState.Idle;

        /// <summary>Current player balance.</summary>
        public int CurrentBalance { get; private set; }

        /// <summary>Currently selected bet. Never reduced automatically after a spin.</summary>
        public int CurrentBet { get; private set; }

        /// <summary>Most recent settled SpinOutcome, or null if none yet.</summary>
        public SpinOutcome LastOutcome { get; private set; }

        /// <summary>Latest user-facing status or validation message.</summary>
        public string LastStatusMessage { get; private set; } = string.Empty;

        /// <summary>True after valid configuration initialization.</summary>
        public bool IsInitialized { get; private set; }

        /// <summary>Number of reels that have reported stopped during the active spin.</summary>
        public int StoppedReelCount => _stoppedReelCount;

        private void Awake()
        {
            if (slotConfig != null)
            {
                Initialize(slotConfig, requireSprites: true);
            }
            else
            {
                LastStatusMessage = "SlotConfigSO is not assigned on GameManager.";
                Debug.LogError(LastStatusMessage, this);
            }
        }

        /// <summary>
        /// Initializes runtime balance, initial bet selection, persistent RNG generator, and payout manager.
        /// Optional testSeed and prepareValidationHook support deterministic unit tests.
        /// </summary>
        public bool Initialize(
            SlotConfigSO config,
            bool requireSprites = true,
            int? testSeed = null,
            Func<IReadOnlyList<SymbolDataSO>, int, bool> prepareValidationHook = null)
        {
            IsInitialized = false;
            CurrentState = GameState.Idle;
            LastOutcome = null;
            ResetActiveSpinTracking();

            if (config == null)
            {
                LastStatusMessage = "Cannot initialize GameManager: SlotConfigSO is null.";
                return false;
            }

            if (!config.Validate(out string validationError, requireSprites))
            {
                LastStatusMessage = $"Invalid SlotConfigSO: {validationError}";
                Debug.LogError(LastStatusMessage, this);
                return false;
            }

            slotConfig = config;
            _resultGenerator = testSeed.HasValue
                ? new RandomResultGenerator(config.Symbols, testSeed.Value)
                : new RandomResultGenerator(config.Symbols);
            _payoutManager = new PayoutManager();
            _prepareValidationHook = prepareValidationHook;

            CurrentBalance = config.StartingBalance;
            _currentBetIndex = 0;
            CurrentBet = config.AvailableBets[_currentBetIndex];
            LastStatusMessage = string.Empty;
            IsInitialized = true;

            return true;
        }

        /// <summary>
        /// Checks whether a new spin is allowed without mutating state.
        /// </summary>
        public bool CanStartSpin(out string reason)
        {
            if (!IsInitialized)
            {
                reason = "GameManager is not initialized.";
                return false;
            }

            if (CurrentState != GameState.Idle || _hasActiveSpin)
            {
                reason = "A spin is already in progress.";
                return false;
            }

            if (CurrentBet <= 0)
            {
                reason = "Selected bet must be greater than zero.";
                return false;
            }

            if (CurrentBalance < CurrentBet)
            {
                reason = $"Insufficient balance ({CurrentBalance}) for selected bet ({CurrentBet}).";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// Transitions Idle -> PreparingSpin -> Spinning.
        /// Generates all three predetermined results before visual animation begins and deducts bet once.
        /// Rolls back balance and state cleanly if preparation fails.
        /// </summary>
        public bool TryStartSpin(out IReadOnlyList<SymbolDataSO> targetSymbols, out string failureReason)
        {
            targetSymbols = null;

            if (!CanStartSpin(out failureReason))
            {
                LastStatusMessage = failureReason;
                return false;
            }

            CurrentState = GameState.PreparingSpin;
            int balanceBefore = CurrentBalance;
            int betToWager = CurrentBet;
            bool betDeducted = false;

            try
            {
                // 1. Generate all three final reel results BEFORE visual spinning begins.
                _resultGenerator.GenerateResults(_spinResultBuffer);

                for (int i = 0; i < _spinResultBuffer.Length; i++)
                {
                    if (_spinResultBuffer[i] == null)
                    {
                        throw new InvalidOperationException($"Generated null symbol at reel {i}.");
                    }
                }

                // 2. Deduct bet exactly once.
                CurrentBalance = balanceBefore - betToWager;
                betDeducted = true;

                // 3. Verify optional preparation invariant (or test rollback hook) before entering Spinning.
                if (_prepareValidationHook != null &&
                    !_prepareValidationHook(Array.AsReadOnly(_spinResultBuffer), betToWager))
                {
                    throw new InvalidOperationException("Spin preparation validation failed.");
                }

                // 4. Commit active spin tracking and enter Spinning.
                _activeBalanceBeforeSpin = balanceBefore;
                _activeBet = betToWager;
                _hasActiveSpin = true;
                _hasSettledActiveSpin = false;
                _stoppedReelCount = 0;
                Array.Clear(_reelsStopped, 0, _reelsStopped.Length);

                var resultCopy = new SymbolDataSO[SlotConfigSO.ExpectedReelCount];
                Array.Copy(_spinResultBuffer, resultCopy, SlotConfigSO.ExpectedReelCount);
                targetSymbols = Array.AsReadOnly(resultCopy);

                CurrentState = GameState.Spinning;
                LastStatusMessage = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                if (betDeducted)
                {
                    CurrentBalance = balanceBefore;
                }

                ResetActiveSpinTracking();
                CurrentState = GameState.Idle;
                failureReason = $"Spin preparation failed: {ex.Message}";
                LastStatusMessage = failureReason;
                return false;
            }
        }

        /// <summary>
        /// Records completion of an individual reel animation (index 0..2).
        /// Keeps state in Spinning until all three distinct reels have stopped,
        /// then triggers Evaluating -> Settlement -> Idle automatically.
        /// </summary>
        public bool NotifyReelStopped(int reelIndex, out string failureReason)
        {
            if (CurrentState != GameState.Spinning || !_hasActiveSpin)
            {
                failureReason = "Cannot notify reel stop without an active spin.";
                return false;
            }

            if (reelIndex < 0 || reelIndex >= SlotConfigSO.ExpectedReelCount)
            {
                failureReason = $"Invalid reel index {reelIndex}.";
                return false;
            }

            if (_reelsStopped[reelIndex])
            {
                failureReason = $"Reel {reelIndex} has already stopped for the active spin.";
                return false;
            }

            _reelsStopped[reelIndex] = true;
            _stoppedReelCount++;

            if (_stoppedReelCount < SlotConfigSO.ExpectedReelCount)
            {
                failureReason = string.Empty;
                return true;
            }

            return TrySettleActiveSpin(out _, out failureReason);
        }

        /// <summary>
        /// Settles the active spin only after all three reels have stopped.
        /// Evaluates payout, credits gross payout once, records SpinOutcome, and returns to Idle.
        /// Rejects settlement if no spin is active, if already settled, or if reels are still spinning.
        /// </summary>
        public bool TrySettleActiveSpin(out SpinOutcome outcome, out string failureReason)
        {
            outcome = null;

            if (CurrentState != GameState.Spinning || !_hasActiveSpin || _hasSettledActiveSpin)
            {
                failureReason = "No active unsettled spin to settle.";
                return false;
            }

            if (_stoppedReelCount < SlotConfigSO.ExpectedReelCount)
            {
                failureReason = "Cannot settle before all three reels have finished spinning.";
                return false;
            }

            int balanceBeforeSpin = _activeBalanceBeforeSpin;

            try
            {
                CurrentState = GameState.Evaluating;
                outcome = _payoutManager.EvaluateSpin(_spinResultBuffer, _activeBet, balanceBeforeSpin);

                CurrentState = GameState.Settlement;
                _hasSettledActiveSpin = true;
                _hasActiveSpin = false;

                // Credit gross payout exactly once (bet was already deducted in PreparingSpin).
                CurrentBalance += outcome.GrossPayout;

                LastOutcome = outcome;
                LastStatusMessage = outcome.IsWin
                    ? $"Win! Gross payout: {outcome.GrossPayout} (Net: +{outcome.NetProfit})"
                    : "No match. Try again.";

                failureReason = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                // Restore pre-spin balance safely if settlement evaluation overflows or fails.
                CurrentBalance = balanceBeforeSpin;
                ResetActiveSpinTracking();
                failureReason = $"Spin settlement failed: {ex.Message}";
                LastStatusMessage = failureReason;
                Debug.LogError(failureReason, this);
                return false;
            }
            finally
            {
                // Always return to Idle; CurrentBet is preserved without automatic lowering.
                CurrentState = GameState.Idle;
            }
        }

        /// <summary>Increases selected bet to the next tier while Idle.</summary>
        public bool TryIncreaseBet(out string reason)
        {
            return TrySelectBetIndex(_currentBetIndex + 1, out reason);
        }

        /// <summary>Decreases selected bet to the previous tier while Idle.</summary>
        public bool TryDecreaseBet(out string reason)
        {
            return TrySelectBetIndex(_currentBetIndex - 1, out reason);
        }

        /// <summary>Selects a bet tier by index while Idle.</summary>
        public bool TrySelectBetIndex(int index, out string reason)
        {
            if (!IsInitialized)
            {
                reason = "GameManager is not initialized.";
                LastStatusMessage = reason;
                return false;
            }

            if (CurrentState != GameState.Idle || _hasActiveSpin)
            {
                reason = "Cannot change bet while a spin is in progress.";
                LastStatusMessage = reason;
                return false;
            }

            if (index < 0 || index >= slotConfig.AvailableBets.Count)
            {
                reason = "Bet tier is already at its limit.";
                return false;
            }

            _currentBetIndex = index;
            CurrentBet = slotConfig.AvailableBets[_currentBetIndex];
            reason = string.Empty;
            LastStatusMessage = string.Empty;
            return true;
        }

        private void ResetActiveSpinTracking()
        {
            _hasActiveSpin = false;
            _hasSettledActiveSpin = false;
            _stoppedReelCount = 0;
            _activeBalanceBeforeSpin = 0;
            _activeBet = 0;
            Array.Clear(_reelsStopped, 0, _reelsStopped.Length);
        }
    }
}
