using System;
using UnityEngine;

namespace UnitySlotMachine.Data
{
    /// <summary>
    /// ScriptableObject defining a single slot symbol, its sprite, selection weight,
    /// and gross payout multiplier for three matching symbols on the center payline.
    /// </summary>
    [CreateAssetMenu(fileName = "Symbol_New", menuName = "Unity Slot Machine/Symbol Data")]
    public sealed class SymbolDataSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique symbol ID (e.g., red_7, bell, bar, cherries).")]
        [SerializeField] private string symbolId = string.Empty;

        [Tooltip("Human-readable symbol label.")]
        [SerializeField] private string displayName = string.Empty;

        [Header("Visuals")]
        [SerializeField] private Sprite sprite;

        [Header("Configurable Balancing (Provisional Placeholders)")]
        [Tooltip("Positive integer selection weight for unbiased weighted RNG.")]
        [Min(1)]
        [SerializeField] private int selectionWeight = 1;

        [Tooltip("Positive gross payout multiplier applied to the bet when 3 symbols match.")]
        [Min(1)]
        [SerializeField] private int payoutMultiplier = 2;

        /// <summary>Unique symbol identifier.</summary>
        public string SymbolId => symbolId;

        /// <summary>Human-readable display name.</summary>
        public string DisplayName => displayName;

        /// <summary>Assigned sprite rendered on the slot reels.</summary>
        public Sprite Sprite => sprite;

        /// <summary>Positive integer selection weight used by RandomResultGenerator.</summary>
        public int SelectionWeight => selectionWeight;

        /// <summary>Positive gross payout multiplier used by PayoutManager.</summary>
        public int PayoutMultiplier => payoutMultiplier;

        /// <summary>
        /// Validates symbol identity, positive weight/multiplier, and optional sprite presence.
        /// </summary>
        public bool IsValid(out string error, bool requireSprite = true)
        {
            if (string.IsNullOrWhiteSpace(symbolId))
            {
                error = $"Symbol '{name}' has an empty symbolId.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                error = $"Symbol '{name}' ({symbolId}) has an empty displayName.";
                return false;
            }

            if (requireSprite && sprite == null)
            {
                error = $"Symbol '{name}' ({symbolId}) is missing a Sprite reference.";
                return false;
            }

            if (selectionWeight <= 0)
            {
                error = $"Symbol '{name}' ({symbolId}) must have a positive selectionWeight (found {selectionWeight}).";
                return false;
            }

            if (payoutMultiplier <= 0)
            {
                error = $"Symbol '{name}' ({symbolId}) must have a positive payoutMultiplier (found {payoutMultiplier}).";
                return false;
            }

            error = string.Empty;
            return true;
        }

        /// <summary>
        /// Configures symbol fields programmatically for EditMode tests and Editor builders.
        /// </summary>
        public void Configure(
            string id,
            string label,
            int weight,
            int multiplier,
            Sprite symbolSprite = null)
        {
            symbolId = id ?? throw new ArgumentNullException(nameof(id));
            displayName = label ?? throw new ArgumentNullException(nameof(label));
            selectionWeight = weight;
            payoutMultiplier = multiplier;
            sprite = symbolSprite;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!string.IsNullOrEmpty(symbolId))
            {
                symbolId = symbolId.Trim();
            }

            if (!string.IsNullOrEmpty(displayName))
            {
                displayName = displayName.Trim();
            }

            if (selectionWeight < 1)
            {
                selectionWeight = 1;
            }

            if (payoutMultiplier < 1)
            {
                payoutMultiplier = 1;
            }
        }
#endif
    }
}
