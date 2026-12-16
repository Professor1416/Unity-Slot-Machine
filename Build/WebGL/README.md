# `Build/WebGL/` — Unity WebGL Output Directory

> **Status:** Not yet exported. This directory does not yet contain a Unity-generated WebGL build (`index.html`, `Build/*.data`, `Build/*.framework.js`, `Build/*.wasm`).

## Export Instructions (`Unity 2022.3.50f1`)

1. Open `UnitySlotMachine/` in **Unity Hub** using **Unity `2022.3.50f1`** (with **WebGL Build Support** installed).
2. Import **Window > TextMeshPro > Import TMP Essential Resources** if prompted, and confirm zero Console errors.
3. Run **`Tools > Unity Slot Machine > Build Complete Project`** to generate the ScriptableObject assets, `SlotReel.prefab`, `Assets/Scenes/MainGame.unity`, and Build Settings registration.
4. Run **Window > General > Test Runner > EditMode > Run All** (28 tests) and verify gameplay in Play mode.
5. Open **File > Build Settings**, select **WebGL**, click **Switch Platform**, configure **Player Settings > Publishing Settings** (set **Compression Format** to **Disabled** or enable **Decompression Fallback**), and click **Build** targeting **`Build/WebGL/`**.
6. Serve the exported directory over HTTP locally (for example, `python -m http.server --directory Build/WebGL 8080`) and verify playback in a browser.
