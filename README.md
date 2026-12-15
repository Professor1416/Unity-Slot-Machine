# Unity Slot Machine (`Unity-Slot-Machine`)

A native **Unity 2D** 3-reel, single-payline slot machine built in C# for WebGL deployment.

## Repository Layout

- `UnitySlotMachine/` — Native Unity 2D project (Built-in Render Pipeline)
  - `Assets/Art/` — Company-supplied pixel-art cabinet, symbols, backgrounds, buttons, and UI chrome
  - `Assets/Audio/` — Optional sound effects
  - `Assets/Documentation/` — Asset inventory and reference gameplay GIF (`4tXlXs.gif`)
  - `Assets/Editor/` — Unity Editor automation tools (sprite import/slicing, ScriptableObject & scene builder, WebGL export helper)
  - `Assets/Prefabs/` — Reusable UI prefabs (`SlotReel.prefab`)
  - `Assets/Scenes/` — `MainGame.unity`
  - `Assets/ScriptableObjects/` — `SlotConfig.asset` and `Symbol_*.asset` definitions
  - `Assets/Scripts/` — Modular C# scripts (`Core/`, `Data/`, `Logic/`, `Reels/`, `UI/`)
  - `Assets/Tests/EditMode/` — NUnit EditMode tests for RNG, payouts, and game invariants
- `Build/WebGL/` — Exported WebGL build for browser evaluation

## Requirements

- **Unity Editor:** Unity `2022.3 LTS` (Built-in 2D Render Pipeline) with **WebGL Build Support** module installed.

## Opening in Unity Hub

1. Clone or extract this repository (`Unity-Slot-Machine`).
2. Open **Unity Hub** $\rightarrow$ **Add** $\rightarrow$ **Add project from disk** and select the `UnitySlotMachine/` folder.
3. Open the project in Unity `2022.3 LTS` (Unity will generate local `Library/` and default `ProjectSettings/` assets on first launch).
4. Follow the setup and verification instructions for each build phase.
