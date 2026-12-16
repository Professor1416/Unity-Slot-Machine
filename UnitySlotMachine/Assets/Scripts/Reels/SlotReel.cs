using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnitySlotMachine.Data;

namespace UnitySlotMachine.Reels
{
    /// <summary>
    /// Animates a single vertical UI reel strip inside a RectMask2D viewport.
    /// Never generates RNG outcomes; strictly displays the predetermined SymbolDataSO
    /// assigned by GameManager and snaps cleanly to exact center alignment.
    /// Supports deterministic cancellation and lifecycle-safe cleanup on disable/destroy.
    /// </summary>
    [RequireComponent(typeof(RectMask2D))]
    public sealed class SlotReel : MonoBehaviour
    {
        [Header("Reel Identity & Cells")]
        [SerializeField] private int reelIndex;

        [Tooltip("Three vertically pooled symbol Image cells (Top, Center, Bottom).")]
        [SerializeField] private Image[] symbolCells = new Image[3];

        [Header("Animation Settings")]
        [SerializeField] private float cellSpacing = 100f;
        [SerializeField] private float spinSpeed = 1400f;
        [SerializeField] private float settleDuration = 0.28f;
        [SerializeField] private float settleOvershoot = 8f;

        private Coroutine _activeRoutine;
        private IReadOnlyList<SymbolDataSO> _activeSymbolPool;
        private int _activeSpinId;
        private bool _isSpinning;
        private bool _isCancelled;
        private bool _completionInvoked;
        private int _fillerCursor;

        /// <summary>Invoked with (spinId, reelIndex) if a spinning reel is unexpectedly disabled or destroyed.</summary>
        public event Action<int, int> OnSpinInterrupted;

        /// <summary>Zero-based reel index (0..2).</summary>
        public int ReelIndex => reelIndex;

        /// <summary>Spin session identifier associated with the active spin (0 when idle).</summary>
        public int ActiveSpinId => _activeSpinId;

        /// <summary>True while this reel is actively animating.</summary>
        public bool IsSpinning => _isSpinning;

        /// <summary>The predetermined symbol currently displayed on the center payline.</summary>
        public SymbolDataSO DisplayedCenterSymbol { get; private set; }

        /// <summary>Assigns reel index and cell references (used by Editor builder and tests).</summary>
        public void Configure(int index, Image[] cells, float spacing = 100f)
        {
            reelIndex = index;
            symbolCells = cells ?? throw new ArgumentNullException(nameof(cells));
            cellSpacing = spacing;
        }

        private void OnDisable()
        {
            if (!_isSpinning)
            {
                return;
            }

            int interruptedSpinId = _activeSpinId;
            CancelSpinInternal(restoreVisuals: true);

            if (interruptedSpinId > 0)
            {
                OnSpinInterrupted?.Invoke(interruptedSpinId, reelIndex);
            }
        }

        /// <summary>
        /// Validates whether this reel can safely start a spin coroutine without mutating state.
        /// </summary>
        public bool CanSpin(SymbolDataSO targetSymbol, IReadOnlyList<SymbolDataSO> visualSymbolPool, out string reason)
        {
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
            {
                reason = $"Reel {reelIndex} is inactive or disabled.";
                return false;
            }

            if (_isSpinning)
            {
                reason = $"Reel {reelIndex} is already spinning.";
                return false;
            }

            if (targetSymbol == null || targetSymbol.Sprite == null)
            {
                reason = $"Reel {reelIndex} target symbol or sprite is null.";
                return false;
            }

            if (!HasValidCells())
            {
                reason = $"Reel {reelIndex} symbol cells are not properly configured.";
                return false;
            }

            if (!HasValidVisualPool(visualSymbolPool))
            {
                reason = $"Reel {reelIndex} visual symbol pool is empty or contains no valid sprites.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// Sets the idle center symbol and surrounding visual neighbors immediately without spinning.
        /// </summary>
        public void SetDisplaySymbol(SymbolDataSO centerSymbol, IReadOnlyList<SymbolDataSO> allSymbols)
        {
            if (!HasValidCells() || centerSymbol == null)
            {
                return;
            }

            _activeSymbolPool = allSymbols;
            Sprite topSprite = GetNeighborSprite(allSymbols, centerSymbol, -1);
            Sprite bottomSprite = GetNeighborSprite(allSymbols, centerSymbol, +1);

            SnapCellsToRest(topSprite, centerSymbol.Sprite, bottomSprite);
            DisplayedCenterSymbol = centerSymbol;
        }

        /// <summary>
        /// Starts a smooth vertical spin coroutine ending cleanly on targetSymbol (backward-compatible overload).
        /// </summary>
        public bool SpinTo(
            SymbolDataSO targetSymbol,
            IReadOnlyList<SymbolDataSO> visualSymbolPool,
            float startDelay,
            float spinDuration,
            Action<int> onCompleted)
        {
            return SpinTo(
                spinId: 1,
                targetSymbol,
                visualSymbolPool,
                startDelay,
                spinDuration,
                (_, idx) => onCompleted?.Invoke(idx));
        }

        /// <summary>
        /// Starts a smooth vertical spin coroutine bound to spinId, ending cleanly on targetSymbol.
        /// Rejects invalid inputs, inactive GameObjects, and concurrent calls while already spinning.
        /// </summary>
        public bool SpinTo(
            int spinId,
            SymbolDataSO targetSymbol,
            IReadOnlyList<SymbolDataSO> visualSymbolPool,
            float startDelay,
            float spinDuration,
            Action<int, int> onCompleted)
        {
            if (spinId <= 0)
            {
                Debug.LogError($"[SlotReel {reelIndex}] SpinTo rejected invalid spinId {spinId}.", this);
                return false;
            }

            if (!CanSpin(targetSymbol, visualSymbolPool, out string reason))
            {
                Debug.LogWarning($"[SlotReel {reelIndex}] SpinTo rejected: {reason}", this);
                return false;
            }

            _activeSymbolPool = visualSymbolPool;
            _activeSpinId = spinId;
            _isCancelled = false;
            _completionInvoked = false;
            _isSpinning = true;

            _activeRoutine = StartCoroutine(
                CreateSpinRoutine(spinId, targetSymbol, visualSymbolPool, startDelay, spinDuration, onCompleted));

            if (_activeRoutine == null)
            {
                _isSpinning = false;
                _activeSpinId = 0;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Safely cancels any active reel animation, prevents any completion callback from firing,
        /// clears spinning state, and snaps cells cleanly to canonical rest coordinates.
        /// </summary>
        public void CancelSpin()
        {
            CancelSpinInternal(restoreVisuals: true);
        }

        /// <summary>
        /// Coroutine implementation (backward-compatible overload for EditMode stepping tests).
        /// </summary>
        public IEnumerator CreateSpinRoutine(
            SymbolDataSO targetSymbol,
            IReadOnlyList<SymbolDataSO> visualSymbolPool,
            float startDelay,
            float spinDuration,
            Action<int> onCompleted)
        {
            return CreateSpinRoutine(
                spinId: 1,
                targetSymbol,
                visualSymbolPool,
                startDelay,
                spinDuration,
                (_, idx) => onCompleted?.Invoke(idx));
        }

        /// <summary>
        /// Coroutine implementation exposed for deterministic EditMode stepping tests as well as runtime playback.
        /// </summary>
        public IEnumerator CreateSpinRoutine(
            int spinId,
            SymbolDataSO targetSymbol,
            IReadOnlyList<SymbolDataSO> visualSymbolPool,
            float startDelay,
            float spinDuration,
            Action<int, int> onCompleted)
        {
            if (targetSymbol == null || targetSymbol.Sprite == null || !HasValidCells() || !HasValidVisualPool(visualSymbolPool))
            {
                _isSpinning = false;
                _activeSpinId = 0;
                yield break;
            }

            _activeSymbolPool = visualSymbolPool;
            _activeSpinId = spinId;
            _isCancelled = false;
            _completionInvoked = false;
            _isSpinning = true;
            _fillerCursor = Math.Abs(reelIndex) % visualSymbolPool.Count;

            // Phase 1: Optional staggered start delay
            if (startDelay > 0f)
            {
                float delayElapsed = 0f;
                while (delayElapsed < startDelay)
                {
                    if (_isCancelled)
                    {
                        yield break;
                    }

                    delayElapsed += GetSafeDeltaTime();
                    yield return null;
                }
            }

            if (_isCancelled)
            {
                yield break;
            }

            // Phase 2: Continuous vertical reel scrolling for spinDuration
            float[] yPositions =
            {
                symbolCells[0].rectTransform.anchoredPosition.y,
                symbolCells[1].rectTransform.anchoredPosition.y,
                symbolCells[2].rectTransform.anchoredPosition.y
            };

            float wrapThreshold = -1.5f * cellSpacing;
            float totalStripHeight = 3f * cellSpacing;

            float spinElapsed = 0f;
            float safeSpinDuration = Mathf.Max(0.05f, spinDuration);

            while (spinElapsed < safeSpinDuration)
            {
                if (_isCancelled)
                {
                    yield break;
                }

                float dt = GetSafeDeltaTime();
                spinElapsed += dt;
                float step = spinSpeed * dt;

                for (int i = 0; i < 3; i++)
                {
                    yPositions[i] -= step;
                    if (yPositions[i] <= wrapThreshold)
                    {
                        yPositions[i] += totalStripHeight;
                        symbolCells[i].sprite = NextFillerSprite(visualSymbolPool, targetSymbol.Sprite);
                    }

                    symbolCells[i].rectTransform.anchoredPosition = new Vector2(0f, yPositions[i]);
                }

                yield return null;
            }

            // Advance briefly until the highest cell is cleanly above center [0.6 * spacing, 1.5 * spacing]
            int targetCellIndex = FindHighestCellIndex(yPositions);
            int guardSteps = 0;
            while (yPositions[targetCellIndex] < 0.6f * cellSpacing && guardSteps < 30)
            {
                if (_isCancelled)
                {
                    yield break;
                }

                guardSteps++;
                float dt = GetSafeDeltaTime();
                float step = spinSpeed * dt;
                for (int i = 0; i < 3; i++)
                {
                    yPositions[i] -= step;
                    if (yPositions[i] <= wrapThreshold)
                    {
                        yPositions[i] += totalStripHeight;
                        symbolCells[i].sprite = NextFillerSprite(visualSymbolPool, targetSymbol.Sprite);
                    }

                    symbolCells[i].rectTransform.anchoredPosition = new Vector2(0f, yPositions[i]);
                }

                targetCellIndex = FindHighestCellIndex(yPositions);
                yield return null;
            }

            if (_isCancelled)
            {
                yield break;
            }

            // Phase 3: Inject predetermined target symbol into incoming top cell and ease smoothly to center (y = 0)
            OrderNeighborsAroundTarget(yPositions, targetCellIndex, out int aboveIndex, out int belowIndex);

            symbolCells[targetCellIndex].sprite = targetSymbol.Sprite;
            float startY = yPositions[targetCellIndex];
            float safeSettleDuration = Mathf.Max(0.05f, settleDuration);
            float settleElapsed = 0f;

            while (settleElapsed < safeSettleDuration)
            {
                if (_isCancelled)
                {
                    yield break;
                }

                settleElapsed += GetSafeDeltaTime();
                float t = Mathf.Clamp01(settleElapsed / safeSettleDuration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                float overshoot = Mathf.Sin(t * Mathf.PI) * settleOvershoot * (1f - t);

                float currentTargetY = Mathf.Lerp(startY, 0f, easeOut) - overshoot;

                symbolCells[targetCellIndex].rectTransform.anchoredPosition = new Vector2(0f, currentTargetY);
                symbolCells[aboveIndex].rectTransform.anchoredPosition = new Vector2(0f, currentTargetY + cellSpacing);
                symbolCells[belowIndex].rectTransform.anchoredPosition = new Vector2(0f, currentTargetY - cellSpacing);

                yield return null;
            }

            if (_isCancelled)
            {
                yield break;
            }

            // Phase 4: Hard-snap canonical cells to exact integer grid alignment
            Sprite topSprite = symbolCells[aboveIndex].sprite;
            Sprite bottomSprite = symbolCells[belowIndex].sprite;
            SnapCellsToRest(topSprite, targetSymbol.Sprite, bottomSprite);

            DisplayedCenterSymbol = targetSymbol;
            _activeRoutine = null;
            _isSpinning = false;
            _activeSpinId = 0;

            if (!_isCancelled && !_completionInvoked)
            {
                _completionInvoked = true;
                onCompleted?.Invoke(spinId, reelIndex);
            }
        }

        private void CancelSpinInternal(bool restoreVisuals)
        {
            _isCancelled = true;
            _completionInvoked = true;

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            _isSpinning = false;
            _activeSpinId = 0;

            if (restoreVisuals && HasValidCells())
            {
                if (DisplayedCenterSymbol != null && DisplayedCenterSymbol.Sprite != null)
                {
                    Sprite top = GetNeighborSprite(_activeSymbolPool, DisplayedCenterSymbol, -1);
                    Sprite bottom = GetNeighborSprite(_activeSymbolPool, DisplayedCenterSymbol, +1);
                    SnapCellsToRest(top, DisplayedCenterSymbol.Sprite, bottom);
                }
                else
                {
                    SnapCellsToRest(symbolCells[0].sprite, symbolCells[1].sprite, symbolCells[2].sprite);
                }
            }
        }

        private void SnapCellsToRest(Sprite topSprite, Sprite centerSprite, Sprite bottomSprite)
        {
            if (topSprite != null) symbolCells[0].sprite = topSprite;
            if (centerSprite != null) symbolCells[1].sprite = centerSprite;
            if (bottomSprite != null) symbolCells[2].sprite = bottomSprite;

            symbolCells[0].rectTransform.anchoredPosition = new Vector2(0f, cellSpacing);
            symbolCells[1].rectTransform.anchoredPosition = Vector2.zero;
            symbolCells[2].rectTransform.anchoredPosition = new Vector2(0f, -cellSpacing);
        }

        private Sprite NextFillerSprite(IReadOnlyList<SymbolDataSO> pool, Sprite fallbackSprite)
        {
            for (int attempts = 0; attempts < pool.Count; attempts++)
            {
                SymbolDataSO candidate = pool[_fillerCursor];
                _fillerCursor = (_fillerCursor + 1) % pool.Count;
                if (candidate != null && candidate.Sprite != null)
                {
                    return candidate.Sprite;
                }
            }

            return fallbackSprite != null ? fallbackSprite : DisplayedCenterSymbol?.Sprite;
        }

        private static Sprite GetNeighborSprite(IReadOnlyList<SymbolDataSO> pool, SymbolDataSO fallback, int offset)
        {
            if (pool == null || pool.Count == 0)
            {
                return fallback != null ? fallback.Sprite : null;
            }

            int centerIndex = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] != null && fallback != null && pool[i].SymbolId == fallback.SymbolId)
                {
                    centerIndex = i;
                    break;
                }
            }

            int idx = ((centerIndex + offset) % pool.Count + pool.Count) % pool.Count;
            return pool[idx] != null && pool[idx].Sprite != null ? pool[idx].Sprite : fallback?.Sprite;
        }

        private static int FindHighestCellIndex(float[] yPositions)
        {
            int bestIndex = 0;
            for (int i = 1; i < yPositions.Length; i++)
            {
                if (yPositions[i] > yPositions[bestIndex])
                {
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static void OrderNeighborsAroundTarget(float[] yPositions, int targetIndex, out int aboveIndex, out int belowIndex)
        {
            int a = (targetIndex + 1) % 3;
            int b = (targetIndex + 2) % 3;

            if (yPositions[a] >= yPositions[b])
            {
                belowIndex = a;
                aboveIndex = b;
            }
            else
            {
                belowIndex = b;
                aboveIndex = a;
            }
        }

        private bool HasValidCells()
        {
            if (symbolCells == null || symbolCells.Length != 3)
            {
                return false;
            }

            for (int i = 0; i < 3; i++)
            {
                if (symbolCells[i] == null || symbolCells[i].rectTransform == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HasValidVisualPool(IReadOnlyList<SymbolDataSO> pool)
        {
            if (pool == null || pool.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] != null && pool[i].Sprite != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static float GetSafeDeltaTime()
        {
            return Time.deltaTime > 0f ? Time.deltaTime : (1f / 60f);
        }
    }
}
