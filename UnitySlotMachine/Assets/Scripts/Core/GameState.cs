namespace UnitySlotMachine.Core
{
    /// <summary>
    /// Explicit spin lifecycle states:
    /// Idle -> PreparingSpin -> Spinning -> Evaluating -> Settlement -> Idle.
    /// </summary>
    public enum GameState
    {
        /// <summary>Waiting for player input; spin and bet changes are allowed.</summary>
        Idle = 0,

        /// <summary>Validating spin preconditions, generating RNG results, and deducting the bet.</summary>
        PreparingSpin = 1,

        /// <summary>Reels are spinning visually until all three reels report stopped.</summary>
        Spinning = 2,

        /// <summary>All reels have stopped; evaluating matching combinations and payout.</summary>
        Evaluating = 3,

        /// <summary>Crediting gross payout once and finalizing SpinOutcome.</summary>
        Settlement = 4
    }
}
