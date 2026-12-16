# Unity Slot Machine (`Unity-Slot-Machine`)

A native **Unity 2D** 3-reel, single-payline slot machine built in C# for WebGL deployment.

## Current Implementation Status

- **Completed (Workspace Source):**
  - Unity 2D project layout targeting `Unity 2022.3.50f1` (Built-in Render Pipeline).
  - Supplied company artwork organized under `UnitySlotMachine/Assets/Art/` (`4` symbols, `5` cabinet layers, `1` background, `6` UI/button sheets) plus reference GIF under `Assets/Documentation/`.
  - Core C# data & game logic under `UnitySlotMachine/Assets/Scripts/`:
    - `Data/`: `SymbolDataSO.cs`, `SlotConfigSO.cs`
    - `Core/`: `GameState.cs`, `SpinOutcome.cs`, `GameManager.cs`
    - `Logic/`: `RandomResultGenerator.cs`, `PayoutManager.cs`
  - EditMode unit test suite under `UnitySlotMachine/Assets/Tests/EditMode/`:
    - `RandomResultGeneratorTests.cs`, `PayoutManagerTests.cs`, `GameManagerTests.cs`
  - Unity Editor automation under `UnitySlotMachine/Assets/Editor/`:
    - `SlotMachineProjectBuilder.cs` (`Tools > Unity Slot Machine > Build Complete Project`)
- **Pending (Local Unity Verification & Next Phase):**
  - Local Unity compilation, EditMode Test Runner verification, and ScriptableObject/Scene generation via Unity Editor.
  - Reel animation (`SlotReel`) and playable UI (`UIManager`) implementation (next phase).
  - Final WebGL build under `Build/WebGL/`.

## Provisional Balancing Configuration

Because no official paytable specification accompanied the supplied artwork, the following configurable placeholder values are set in `SlotConfig.asset`:

| Symbol | Weight | Gross Payout Multiplier |
|---|---|---|
| Red 7 | 1 | 10x |
| Bell | 2 | 5x |
| BAR | 3 | 3x |
| Cherries | 4 | 2x |

- **Starting Balance:** `1000`
- **Bet Options:** `10`, `25`, `50`, `100`
- **Payout Equations:** `GrossPayout = Bet * PayoutMultiplier` (on 3-of-a-kind center match), `NetProfit = GrossPayout - Bet`, `BalanceAfter = BalanceBefore - Bet + GrossPayout`.

## Opening & Setting Up in Unity Hub

1. Clone or download this repository (`Unity-Slot-Machine`).
2. Open **Unity Hub** $\rightarrow$ **Add** $\rightarrow$ **Add project from disk** $\rightarrow$ select `UnitySlotMachine/`.
3. Open with **Unity 2022.3.50f1** (or `2022.3 LTS`) with **WebGL Build Support** installed.
4. Once compilation finishes with zero Console errors, run **Tools > Unity Slot Machine > Build Complete Project** to configure/slice sprites, generate `Symbol_*.asset` + `SlotConfig.asset`, and create `MainGame.unity`.
5. Open **Window > General > Test Runner** $\rightarrow$ **EditMode** $\rightarrow$ **Run All** to verify unit tests.
