# Unity Slot Machine (`Unity-Slot-Machine`)

A native **Unity 2D** 3-reel, single-payline slot machine built in C# (**Unity `2022.3.50f1`**, Built-in 2D Render Pipeline) targeting WebGL deployment.

## Implemented Gameplay & Controls

- **3 Animated Reels:** Independent staggered start and stop coroutines (`SlotReel.cs`) inside `RectMask2D` reel viewports with smooth ease-out deceleration, exact center snapping, spin-session cancellation, and disable/interrupt cleanup.
- **4 Supplied Symbols:** Red 7 (`slot-symbol1.png`), Cherries (`slot-symbol2.png`), Bell (`slot-symbol3.png`), and Triple BAR (`slot-symbol4.png`).
- **Single Center Payline:** Three identical symbols across the center row produce a win.
- **Controls:**
  - **Bet `<` / `>` Buttons:** Step between configured wager tiers (`10`, `25`, `50`, `100`) while `Idle`.
  - **SPIN Button:** Starts a spin transactionally when `Idle` and `Balance >= Bet`; disabled during active spins and when balance is insufficient (selected bet is preserved and never auto-lowered).
- **HUD Displays:** Current Balance, Selected Bet, Gross Payout, Net Profit, and Win / Loss / Insufficient-Balance feedback.

## Game Rules & Payout Formula

1. On **SPIN**, `UIManager.OnSpinButtonClicked()` pre-validates all three `SlotReel` instances, then `GameManager.TryStartSpin()` generates all 3 predetermined outcomes via `RandomResultGenerator` (one persistent `System.Random` instance, unbiased weighted selection) **before** visual animation begins, assigns a monotonic `CurrentSpinId`, and deducts `Bet` once.
2. Reels spin visually using `CurrentSpinId` and report completion individually via `NotifyReelStopped(spinId, reelIndex)` (stale callbacks from aborted/earlier spins are rejected). If any reel fails to start or becomes inactive mid-spin, all active reels are cancelled cleanly and the deducted bet is rolled back once.
3. After all 3 distinct reels stop, `PayoutManager.EvaluateSpin()` settles once:
   - `Win = (Reel[0].SymbolId == Reel[1].SymbolId) && (Reel[1].SymbolId == Reel[2].SymbolId)`
   - `GrossPayout = Win ? (Bet * Symbol.PayoutMultiplier) : 0`
   - `NetProfit = GrossPayout - Bet`
   - `BalanceAfter = BalanceBefore - Bet + GrossPayout`

### Provisional Balancing Configuration (`SlotConfig.asset`)

*(Configurable placeholders because no official paytable document accompanied the artwork.)*

| Symbol | Selection Weight | Gross Payout Multiplier |
|---|---:|---:|
| Red 7 | 1 | 10x |
| Bell | 2 | 5x |
| BAR | 3 | 3x |
| Cherries | 4 | 2x |

- **Starting Balance:** `1000`
- **Bet Options:** `10`, `25`, `50`, `100`

## Project Architecture

- `UnitySlotMachine/Assets/Scripts/Data/` — `SymbolDataSO.cs`, `SlotConfigSO.cs`
- `UnitySlotMachine/Assets/Scripts/Logic/` — `RandomResultGenerator.cs`, `PayoutManager.cs`
- `UnitySlotMachine/Assets/Scripts/Core/` — `GameState.cs`, `SpinOutcome.cs`, `GameManager.cs`
- `UnitySlotMachine/Assets/Scripts/Reels/` — `SlotReel.cs`
- `UnitySlotMachine/Assets/Scripts/UI/` — `UIManager.cs`
- `UnitySlotMachine/Assets/Editor/` — `SlotMachineProjectBuilder.cs` (idempotent asset config, sprite slicing, ScriptableObjects, `SlotReel.prefab`, `MainGame.unity`, Build Settings)
- `UnitySlotMachine/Assets/Tests/EditMode/` — `RandomResultGeneratorTests.cs`, `PayoutManagerTests.cs`, `GameManagerTests.cs`, `SlotReelAndUITests.cs` (28 tests total)

## Local Unity `2022.3.50f1` Verification Checklist

1. Open **Unity Hub** $\rightarrow$ **Add project from disk** $\rightarrow$ select `UnitySlotMachine/` with **Unity `2022.3.50f1`** (with WebGL Build Support installed).
2. Wait for asset import & script compilation; import TMP essentials if prompted (**Window > TextMeshPro > Import TMP Essential Resources**).
3. Confirm zero Console errors.
4. Run **`Tools > Unity Slot Machine > Build Complete Project`**.
5. Open `Assets/Scenes/MainGame.unity` and press **Play**.
6. Test bet increase/decrease (`<` / `>`), winning and losing spins, reel alignment to predetermined symbols, balance/payout math, and repeated spins.
7. Run all EditMode tests: **Window > General > Test Runner > EditMode > Run All** (28 tests).
8. Test Game view aspect ratios (`16:9`, `16:10`, `4:3`).
9. Export WebGL to `Build/WebGL/` (see `Build/WebGL/README.md`) and test locally over HTTP.

## Honest Verification Status

- **Completed in Workspace:** All runtime C# scripts (`GameManager`, `SlotReel`, `UIManager`, `RandomResultGenerator`, `PayoutManager`, `SymbolDataSO`, `SlotConfigSO`, `GameState`, `SpinOutcome`), assembly definitions, idempotent Editor scene/prefab/asset builder (`SlotMachineProjectBuilder`), and 28 EditMode tests have been audited and updated.
- **Not Yet Executed (Container Limitation):** Neither Unity `2022.3.50f1` nor a `.git` repository is present in this Linux container. Script compilation in Unity, EditMode Test Runner execution, `Tools > Unity Slot Machine > Build Complete Project` scene/prefab generation, PlayMode testing, WebGL export to `Build/WebGL/`, and `git commit`/`push` must be run locally.
