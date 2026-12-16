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
        private bool _isSpinning;
        private bool _completionInvoked;
        private int _fillerCursor;

        /// <summary>Zero-based reel index (0..2).</summary>
        public int ReelIndex => reelIndex;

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

        /// <summary>
        /// Sets the idle center symbol and surrounding visual neighbors immediately without spinning.
        /// </summary>
        public void SetDisplaySymbol(SymbolDataSO centerSymbol, IReadOnlyList<SymbolDataSO> allSymbols)
        {
            if (!HasValidCells() || centerSymbol == null)
            {
                return;
            }

            Sprite topSprite = GetNeighborSprite(allSymbols, centerSymbol, -1);
            Sprite bottomSprite = GetNeighborSprite(allSymbols, centerSymbol, +1);

            SnapCellsToRest(topSprite, centerSymbol.Sprite, bottomSprite);
            DisplayedCenterSymbol = centerSymbol;
        }

        /// <summary>
        /// Starts a smooth vertical spin coroutine ending cleanly on targetSymbol.
        /// Rejects concurrent calls while already spinning.
        /// </summary>
        public bool SpinTo(
            SymbolDataSO targetSymbol,
            IReadOnlyList<SymbolDataSO> visualSymbolPool,
            float startDelay,
            float spinDuration,
            Action<int> onCompleted)
        {
            if (_isSpinning)
            {
                Debug.LogWarning($"[SlotReel {reelIndex}] SpinTo rejected because reel is already spinning.", this);
                return false;
            }

            if (targetSymbol == null || targetSymbol.Sprite == null)
            {
                Debug.LogError($"[SlotReel {reelIndex}] Target symbol or sprite is null.", this);
                return false;
            }

            if (!HasValidCells())
            {
                Debug.LogError($"[SlotReel {reelIndex}] Symbol cells are not properly configured.", this);
                return false;
            }

            if (visualSymbolPool == null || visualSymbolPool.Count == 0)
            {
                Debug.LogError($"[SlotReel {reelIndex}] Visual symbol pool cannot be null or empty.", this);
                return false;
            }

            _isSpinning = true;
            _completionInvoked = false;
            _activeRoutine = StartCoroutine(CreateSpinRoutine(targetSymbol, visualSymbolPool, startDelay, spinDuration, onCompleted));
            return true;
        }

        /// <summary>
        /// Coroutine implementation exposed for deterministic EditMode stepping tests as well as runtime playback.
        /// </summary>
        public IEnumerator CreateSpinRoutine(
            SymbolDataSO targetSymbol,
            IReadOnlyList<SymbolDataSO> visualSymbolPool,
            float startDelay,
            float spinDuration,
            Action<int> onCompleted)
        {
            _isSpinning = true;
            _completionInvoked = false;
            _fillerCursor = reelIndex % visualSymbolPool.Count;

            // Phase 1: Optional staggered start delay
            if (startDelay > 0f)
            {
                float delayElapsed = 0f;
                while (delayElapsed < startDelay)
                {
                    delayElapsed += GetSafeDeltaTime();
                    yield return null;
                }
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
                float dt = GetSafeDeltaTime();
                spinElapsed += dt;
                float step = spinSpeed * dt;

                for (int i = 0; i < 3; i++)
                {
                    yPositions[i] -= step;
                    if (yPositions[i] <= wrapThreshold)
                    {
                        yPositions[i] += totalStripHeight;
                        symbolCells[i].sprite = NextFillerSprite(visualSymbolPool);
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
                guardSteps++;
                float dt = GetSafeDeltaTime();
                float step = spinSpeed * dt;
                for (int i = 0; i < 3; i++)
                {
                    yPositions[i] -= step;
                    if (yPositions[i] <= wrapThreshold)
                    {
                        yPositions[i] += totalStripHeight;
                        symbolCells[i].sprite = NextFillerSprite(visualSymbolPool);
                    }

                    symbolCells[i].rectTransform.anchoredPosition = new Vector2(0f, yPositions[i]);
                }

                targetCellIndex = FindHighestCellIndex(yPositions);
                yield return null;
            }

            // Phase 3: Inject predetermined target symbol into the incoming top cell and ease smoothly to center (y = 0)
            int aboveIndex = (targetCellIndex + 2) % 3;
            int belowIndex = (targetCellIndex + 1) % 3;

            // Ensure consistent neighbor ordering based on yPositions
            OrderNeighborsAroundTarget(yPositions, targetCellIndex, out aboveIndex, out belowIndex);

            symbolCells[targetCellIndex].sprite = targetSymbol.Sprite;
            float startY = yPositions[targetCellIndex];
            float safeSettleDuration = Mathf.Max(0.05f, settleDuration);
            float settleElapsed = 0f;

            while (settleElapsed < safeSettleDuration)
            {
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

            // Phase 4: Hard-snap canonical cells to exact integer grid alignment
            Sprite topSprite = symbolCells[aboveIndex].sprite;
            Sprite bottomSprite = symbolCells[belowIndex].sprite;
            SnapCellsToRest(topSprite, targetSymbol.Sprite, bottomSprite);

            DisplayedCenterSymbol = targetSymbol;
            _activeRoutine = null;
            _isSpinning = false;

            if (!_completionInvoked)
            {
                _completionInvoked = true;
                onCompleted?.Invoke(reelIndex);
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

        private Sprite NextFillerSprite(IReadOnlyList<SymbolDataSO> pool)
        {
            Sprite sprite = pool[_fillerCursor].Sprite;
            _fillerCursor = (_fillerCursor + 1) % pool.Count;
            return sprite != null ? sprite : DisplayedCenterSymbol?.Sprite;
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

            int idx = (centerIndex + offset + pool.Count) % pool.Count;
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
                if (symbolCells[i] == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static float GetSafeDeltaTime()
        {
            return Time.deltaTime > 0f ? Time.deltaTime : (1f / 60f);
        }
    }
}
