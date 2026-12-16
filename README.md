# Unity Slot Machine (`Unity-Slot-Machine`)

A native **Unity 2D** 3-reel, single-payline slot machine built in C# (`Unity 2022.3.50f1`, Built-in Render Pipeline) targeting WebGL deployment.

## Implemented Gameplay & Controls

- **3 Animated Reels:** Independent staggered start and stop coroutines (`SlotReel.cs`) inside `RectMask2D` reel viewports with smooth ease-out deceleration and exact center snapping.
- **4 Supplied Symbols:** Red 7 (`slot-symbol1.png`), Cherries (`slot-symbol2.png`), Bell (`slot-symbol3.png`), and Triple BAR (`slot-symbol4.png`).
- **Single Center Payline:** Three identical symbols across the center row produce a win.
- **Controls:**
  - **Bet `<` / `>` Buttons:** Step between configured wager tiers (`10`, `25`, `50`, `100`) while `Idle`.
  - **SPIN Button:** Starts a spin when `Idle` and `Balance >= Bet`; disabled during active spins and when balance is insufficient (selected bet is preserved and never auto-lowered).
- **HUD Displays:** Current Balance, Selected Bet, Gross Payout, Net Profit, and Win / Loss / Insufficient-Balance feedback.

## Game Rules & Payout Formula

1. On **SPIN**, `GameManager.TryStartSpin()` validates state and balance, generates all 3 predetermined outcomes via `RandomResultGenerator` (one persistent `System.Random` instance, unbiased weighted selection) **before** visual animation begins, and deducts `Bet` once.
2. Reels spin visually to the predetermined symbols and report completion individually via `NotifyReelStopped(reelIndex)`.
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
- `UnitySlotMachine/Assets/Tests/EditMode/` — `RandomResultGeneratorTests.cs`, `PayoutManagerTests.cs`, `GameManagerTests.cs`, `SlotReelAndUITests.cs`

## How to Open, Build Scene & Play in Unity Editor

1. Open **Unity Hub** $\rightarrow$ **Add** $\rightarrow$ **Add project from disk** $\rightarrow$ select `UnitySlotMachine/`.
2. Launch with **Unity `2022.3.50f1`** (with **WebGL Build Support** installed).
3. Import TextMeshPro essentials if prompted: **Window > TextMeshPro > Import TMP Essential Resources**.
4. Run **`Tools > Unity Slot Machine > Build Complete Project`** from the top menu.
   - Configures/slices all 16 sprites, creates `Symbol_*.asset` & `SlotConfig.asset`, builds `Assets/Prefabs/SlotReel.prefab`, constructs `Assets/Scenes/MainGame.unity` with all UI & component references wired, and adds `MainGame.unity` to Build Settings.
5. Open `Assets/Scenes/MainGame.unity` and press **Play**.

## How to Run EditMode Tests

1. Open **Window > General > Test Runner**.
2. Switch to the **EditMode** tab and click **Run All**.

## WebGL Export Instructions

1. Open **File > Build Settings**, select **WebGL**, and click **Switch Platform**.
2. Open **Player Settings > Publishing Settings** and set **Compression Format** to **Disabled** (or enable **Decompression Fallback**) for clean GitHub Pages / static HTTP playback.
3. Click **Build** and select the root `Build/WebGL/` directory.
4. Test locally over HTTP (e.g., `npx serve Build/WebGL` or `python -m http.server --directory Build/WebGL`).

## Honest Verification Status

- **Completed in Workspace:** All runtime C# scripts, EditMode tests, and Editor scene/prefab/asset automation scripts are written and audited for Unity `2022.3.50f1`.
- **Pending Local Unity Execution:** Compilation, EditMode Test Runner execution, running `Tools > Unity Slot Machine > Build Complete Project` to generate `.asset`/`.prefab`/`.unity` files, PlayMode testing, and exporting `Build/WebGL/` have **not** yet been executed inside Unity Editor.
