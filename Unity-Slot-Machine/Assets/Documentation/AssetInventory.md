# Unity-Slot-Machine — Company Asset Inventory & Scene Layout

## 1. Supplied Asset Specifications

All dimensions, color modes, transparency channels, and frame timings were measured directly from the company-supplied files.

### A. Slot Symbols (`Assets/Art/Symbols/`)
| Organized File | Original File | Format | Dimensions | Color & Alpha | Visual Subject | Unity Import Setting |
|---|---|---|---|---|---|---|
| `slot-symbol1.png` | `slot-symbol1_c9b88395.png` | PNG | `96 x 96` | 8-bit RGBA (Alpha) | Red `7` | Sprite (Single), Point Filter, Compression: None |
| `slot-symbol2.png` | `slot-symbol2_739f2d16.png` | PNG | `96 x 96` | 8-bit RGBA (Alpha) | Cherries | Sprite (Single), Point Filter, Compression: None |
| `slot-symbol3.png` | `slot-symbol3_626e0ecb.png` | PNG | `96 x 96` | 8-bit RGBA (Alpha) | Golden Bell | Sprite (Single), Point Filter, Compression: None |
| `slot-symbol4.png` | `slot-symbol4_09156c69.png` | PNG | `96 x 96` | 8-bit RGBA (Alpha) | Triple `BAR` | Sprite (Single), Point Filter, Compression: None |

### B. Slot Machine Cabinet Layers (`Assets/Art/Machine/`)
All 5 machine sprites share exact `816 x 624` registration so they align pixel-for-pixel when stacked in Unity UI.

| Organized File | Original File | Format | Dimensions | Color & Alpha | Purpose / Layer Role | Unity Import Setting |
|---|---|---|---|---|---|---|
| `slot-machine1.png` | `slot-machine1_398b3251.png` | PNG | `816 x 624` | 8-bit RGBA (Alpha) | Composite cabinet (backing baked in; reference/fallback only) | Sprite (Single), Point Filter, Compression: None |
| `slot-machine2.png` | `slot-machine2_c3db1c21.png` | PNG | `816 x 624` | 8-bit RGBA (Alpha) | Lever **Up** state (`x=673..764, y=296..565`) | Sprite (Single), Point Filter, Compression: None |
| `slot-machine3.png` | `slot-machine3_080d78f2.png` | PNG | `816 x 624` | 8-bit RGBA (Alpha) | Lever **Pulled Down** state (`x=673..764, y=564..623`) | Sprite (Single), Point Filter, Compression: None |
| `slot-machine4.png` | `slot-machine4_d87f7e0e.png` | PNG | `816 x 624` | 8-bit RGBA (Alpha) | Cabinet **Foreground Bezel** with 3 transparent reel window cutouts | Sprite (Single), Point Filter, Compression: None |
| `slot-machine5.png` | `slot-machine5_3956b473.png` | PNG | `816 x 624` | 8-bit RGBA (Alpha) | 3 cyan **Reel Backing Drums** sitting behind the spinning symbols | Sprite (Single), Point Filter, Compression: None |

**Measured Reel Window Coordinates (inside `816 x 624` space, top-left origin):**
- **Reel 1:** `x = 229..336` (`108 px` wide), `y = 246..455` (`210 px` tall)
- **Reel 2:** `x = 359..466` (`108 px` wide), `y = 246..455` (`210 px` tall)
- **Reel 3:** `x = 489..596` (`108 px` wide), `y = 246..455` (`210 px` tall)
- **Horizontal Pitch:** `130 px` center-to-center (`22 px` gap between windows)

### C. Background & UI Chrome (`Assets/Art/Backgrounds/` & `Assets/Art/UI/`)
| Organized File | Original File | Format | Dimensions | Color & Alpha | Purpose | Unity Import Setting |
|---|---|---|---|---|---|---|
| `Backgrounds/bg_gradient.png` | `bg_gradient_ade66706.png` | PNG | `1920 x 1080` | 8-bit RGB (Opaque) | Full-screen dark purple halftone backdrop | Sprite (Single), Bilinear |
| `UI/slot_machine_Middle_box.png` | `slot_machine_Middle_box_8379a1fd.png` | PNG | `658 x 277` | 8-bit RGBA (Alpha) | Glossy gold/dark-red banner plate (HUD plaques, Spin button) | Sprite (Single), Bilinear, 9-Slice |
| `UI/popup.png` | `popup_126d3c4c.png` | PNG | `1730 x 873` | 8-bit RGBA (Alpha) | Rounded dark navy modal panel (Win / Info popup) | Sprite (Single), Bilinear, 9-Slice |
| `UI/slot_machine_buttons-02.png` | `slot_machine_buttons-02_caa4c1ab.png` | PNG | `256 x 1024` | 8-bit RGBA (Alpha) | Close (`X`) circular button sheet (4 vertical `256x256` states) | Sprite (Multiple: 1x4 grid), Bilinear |
| `UI/slot_machine_buttons-03.png` | `slot_machine_buttons-03_04144f0b.png` | PNG | `256 x 1024` | 8-bit RGBA (Alpha) | Right Arrow (`>`) button sheet (4 vertical `256x256` states) | Sprite (Multiple: 1x4 grid), Bilinear |
| `UI/slot_machine_buttons-04.png` | `slot_machine_buttons-04_98cec169.png` | PNG | `256 x 1024` | 8-bit RGBA (Alpha) | Left Arrow (`<`) button sheet (4 vertical `256x256` states) | Sprite (Multiple: 1x4 grid), Bilinear |
| `UI/Yes_No_Btn.png` | `Yes_No_Btn_c2f0e5ec.png` | PNG | `990 x 690` | 8-bit RGBA (Alpha) | Gold `YES` / `NO` button sheet (2 columns x 3 state rows) | Sprite (Multiple: 2x3 grid), Bilinear |

### D. Reference Animation (`Assets/Documentation/Reference/`)
| Organized File | Original File | Format | Dimensions | Frames & Duration | Purpose |
|---|---|---|---|---|---|
| `4tXlXs.gif` | `4tXlXs_d0a2916b.gif` | GIF89a | `813 x 620` | `85 frames`, `7220 ms` total | Gameplay visual reference: shows bet selection, lever pull down/up, vertical 3-reel spin inside the `108x210` windows, and staggered left-to-right stopping. Kept in `Documentation/Reference/` so Unity does not treat it as a runtime sprite. |

---

## 2. Proposed Unity Scene Layout (`MainSlotScene.unity`)

- **Canvas (`1920 x 1080`, Scale With Screen Size, Match `0.5`):**
  - `BackgroundImage` (`bg_gradient.png`, stretch full screen)
  - `MachineRig` (centered `816 x 624` container, uniformly scaled ~`1.35x` to fit comfortably in 1080p height with HUD room around it)
    - `ReelBacking` (`slot-machine5.png`)
    - `ReelsContainer` (3 `SlotReel` objects positioned at exact measured reel window rects `108 x 210`, each with `RectMask2D` and centered `96 x 96` symbol strip)
    - `LeverUp` (`slot-machine2.png` — visible in `Idle`, sits behind `CabinetFrame`)
    - `CabinetFrame` (`slot-machine4.png` — masks reel edges & lever mount)
    - `LeverDown` (`slot-machine3.png` — active momentarily on spin start, sits in front of `CabinetFrame`)
  - `HUDPanel` (right or bottom panel using `slot_machine_Middle_box.png` plaques & `buttons-03`/`04` arrows):
    - Balance display (`TMP_Text`)
    - Bet selector (`<` `slot_machine_buttons-04`, Bet amount `TMP_Text`, `>` `slot_machine_buttons-03`)
    - `SpinButton` (`slot_machine_Middle_box.png` + `"SPIN"` `TMP_Text`, plus clickable lever option)
    - `StatusBanner` (`TMP_Text` for Win/Loss/Insufficient Balance messages)
  - `WinPopup` *(Phase 6 Optional)*: `popup.png` + `slot_machine_buttons-02` (`X` close button).
