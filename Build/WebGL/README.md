# `Build/WebGL/` — Unity WebGL Export Destination (Not Yet Exported)

> **Status:** This directory does **not** yet contain an exported Unity WebGL build (`index.html`, `Build/*.data`, `Build/*.framework.js`, `Build/*.wasm`) because Unity Editor (`2022.3.50f1`) is not installed in this container.

## Local Unity Editor WebGL Export Steps

1. Open `UnitySlotMachine/` in **Unity Hub** using **Unity `2022.3.50f1`** (with **WebGL Build Support** installed).
2. Import TextMeshPro essentials when prompted: **Window > TextMeshPro > Import TMP Essential Resources**.
3. Run **`Tools > Unity Slot Machine > Build Complete Project`** to generate `SlotConfig.asset`, `Symbol_*.asset`, `SlotReel.prefab`, `Assets/Scenes/MainGame.unity`, and register `MainGame.unity` in **Build Settings**.
4. Open **Window > General > Test Runner** -> **EditMode** -> **Run All** and confirm all 28 tests pass.
5. Open `Assets/Scenes/MainGame.unity`, press **Play**, and verify controls, reel alignment, lever toggle, win/loss payouts, and repeated spins.
6. Open **File > Build Settings**, select **WebGL**, click **Switch Platform**, set **Compression Format** to **Disabled** (or enable **Decompression Fallback**) under Publishing Settings, and export into `Build/WebGL/`.
7. Test locally over HTTP (`python -m http.server --directory Build/WebGL`).
