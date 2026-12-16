# Final Verification Checklist — `UnitySlotMachine` (`Unity 2022.3.50f1`)

Follow these 16 steps locally before pushing your final submission to `https://github.com/Professor1416/Unity-Slot-Machine`.

---

### 1. Install Unity `2022.3.50f1`
- Open **Unity Hub** $\rightarrow$ **Installs** $\rightarrow$ **Install Editor**.
- Install exact version **`2022.3.50f1`** (matching `UnitySlotMachine/ProjectSettings/ProjectVersion.txt`).

### 2. Install WebGL Build Support
- When installing **`2022.3.50f1`** (or via **Installs $\rightarrow$ Gear icon $\rightarrow$ Add modules**), check **WebGL Build Support** and finish installing.

### 3. Open `UnitySlotMachine` Through Unity Hub
- In **Unity Hub**, go to **Projects** $\rightarrow$ **Add** $\rightarrow$ **Add project from disk**.
- Select the **`UnitySlotMachine/`** folder inside your cloned `Unity-Slot-Machine` repository (do **not** select the outer repo root).
- Click the project to launch Unity Editor `2022.3.50f1`.

### 4. Wait for Asset Import and Script Compilation
- Allow Unity to finish importing `Packages/manifest.json`, `Assets/Art/`, and compiling all C# assemblies (`UnitySlotMachine.Runtime`, `UnitySlotMachine.Editor`, `UnitySlotMachine.Tests.EditMode`).

### 5. Check the Console
- Open **Window > General > Console**.
- Click **Clear** and confirm **0 red compiler or import errors**.

### 6. Import TextMeshPro Essential Resources (If Prompted)
- If a **TMP Importer** window appears (or via menu **Window > TextMeshPro > Import TMP Essential Resources**), click **Import TMP Essentials**.
- Wait for compilation/import to finish.

### 7. Run the Project Builder (And Verify Idempotency)
- From the top menu bar, click **`Tools > Unity Slot Machine > Build Complete Project`**.
- Verify in **Project** window that these assets were created:
  - `Assets/ScriptableObjects/Symbol_Red7.asset`, `Symbol_Bell.asset`, `Symbol_BAR.asset`, `Symbol_Cherries.asset`
  - `Assets/ScriptableObjects/SlotConfig.asset`
  - `Assets/Prefabs/SlotReel.prefab`
  - `Assets/Scenes/MainGame.unity`
- Check **File > Build Settings** and verify `Assets/Scenes/MainGame.unity` appears once and is checked.
- *(Optional idempotency check)* Run **`Tools > Unity Slot Machine > Build Complete Project`** a second time and verify the Hierarchy contains only **1 `GameManager`**, **1 `MainCanvas`**, **1 `EventSystem`**, **3 `SlotReel`s**, and no duplicate scenes in Build Settings.

### 8. Open `MainGame.unity`
- Double-click **`Assets/Scenes/MainGame.unity`** to ensure it is the active scene.
- Confirm the purple gradient fills the background, the cabinet and 3 cyan reel windows align cleanly behind the bezel (`slot-machine4.png`), the lever sits in the upright position, and the right-hand HUD displays Balance (`1000`), Bet (`10`), Result (`Select your bet and press SPIN!`), Gross Payout (`0`), Net Profit (`0`), and **SPIN**.

### 9. Play the Game
- Press the **Play** button in Unity Editor.
- Verify Game View shows no clipped text or overlapping buttons across **`16:9`**, **`16:10`**, and **`4:3`** aspect ratios.

### 10. Test Bet Controls
- Click **`>`** (`BetIncreaseBtn`) and **`<`** (`BetDecreaseBtn`) while `Idle`.
- Verify Bet cycles cleanly through `10`, `25`, `50`, `100`, and that buttons disable cleanly at min/max limits.
- Verify Bet buttons lock (`non-interactable`) as soon as **SPIN** starts.

### 11. Test Winning and Losing Spins
- Press **SPIN** multiple times (or temporarily adjust weights in `SlotConfig.asset` / `Symbol_*.asset` during QA, then restore `1, 2, 3, 4` before final export).
- Confirm:
  - Bet is deducted once when spin starts (`Balance = BalanceBefore - Bet`).
  - Lever toggles down during spin and returns up on settlement.
  - Reels stop left-to-right on exact centered symbols.
  - On 3 matching symbols: `GrossPayout = Bet * Multiplier`, `NetProfit = GrossPayout - Bet`, `BalanceAfter = BalanceBefore - Bet + GrossPayout`.
  - On non-match: `GrossPayout = 0`, `NetProfit = -Bet`, `BalanceAfter = BalanceBefore - Bet`.
  - Selected Bet stays preserved after each spin (and if `Balance < Bet`, SPIN is disabled with an insufficient-balance message without auto-lowering Bet).

### 12. Test Repeated Spins
- Rapidly double-click **SPIN** during an active spin and confirm no second bet deduction or overlapping spin occurs.
- Play at least 5 consecutive spins and confirm smooth recovery back to `Idle` every time.

### 13. Test Cancellation and Interruption
- Start a spin in **Play** mode and disable one `SlotReel_1` GameObject in the Inspector mid-spin:
  - Confirm `UIManager.HandleReelInterrupted()` cancels all remaining reels, rolls back the deducted bet cleanly once, switches the lever back up, unlocks controls, and returns `GameManager` to `Idle` (never stuck in `Spinning`).
- Re-enable `SlotReel_1` and press **SPIN** again to verify normal recovery.

### 14. Run All EditMode Tests
- Open **Window > General > Test Runner**.
- Select the **EditMode** tab and click **Run All**.
- Confirm all **28 tests** pass with green checkmarks:
  - `RandomResultGeneratorTests` (5)
  - `PayoutManagerTests` (6)
  - `GameManagerTests` (9)
  - `SlotReelAndUITests` (8)

### 15. Build WebGL
- Open **File > Build Settings**, select **WebGL**, and click **Switch Platform**.
- Verify `Assets/Scenes/MainGame.unity` is checked in **Scenes In Build**.
- Click **Player Settings...** $\rightarrow$ **Publishing Settings**:
  - Set **Compression Format** to **Disabled** (or check **Decompression Fallback**) so static HTTP servers / GitHub Pages can load the build cleanly.
- Click **Build**, choose the repository's **`Build/WebGL/`** folder, and wait for the export to complete.
- Confirm `Build/WebGL/` contains real Unity output (`index.html`, `Build/*.data`, `Build/*.framework.js`, `Build/*.wasm`).

### 16. Test the WebGL Output Locally
- Serve `Build/WebGL/` over a local HTTP server (do not open `index.html` via `file://`):
  ```bash
  python -m http.server --directory Build/WebGL 8080
  ```
- Open `http://localhost:8080` in a desktop browser, play multiple spins, confirm zero browser Console errors, then commit `UnitySlotMachine/Assets/`, `UnitySlotMachine/Packages/`, `UnitySlotMachine/ProjectSettings/`, `README.md`, and `Build/WebGL/` to GitHub.
