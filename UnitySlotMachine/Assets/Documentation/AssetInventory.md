# UnitySlotMachine — Supplied Asset Inventory & Layout Reference

## 1. Supplied Artwork (17 Files)

### Symbols (`Assets/Art/Symbols/`)
| File | Dimensions & Format | Subject | Import Settings |
|---|---|---|---|
| `slot-symbol1.png` | `96 x 96`, PNG RGBA | Red `7` | Sprite (Single), Point filter, Compression: None |
| `slot-symbol2.png` | `96 x 96`, PNG RGBA | Cherries | Sprite (Single), Point filter, Compression: None |
| `slot-symbol3.png` | `96 x 96`, PNG RGBA | Golden Bell | Sprite (Single), Point filter, Compression: None |
| `slot-symbol4.png` | `96 x 96`, PNG RGBA | Triple `BAR` | Sprite (Single), Point filter, Compression: None |

### Machine Cabinet Layers (`Assets/Art/Machine/`)
All 5 layers share exact `816 x 624` registration:
| File | Dimensions & Format | Layer Role | Import Settings |
|---|---|---|---|
| `slot-machine1.png` | `816 x 624`, PNG RGBA | Full composite cabinet (reference only) | Sprite (Single), Point filter, Compression: None |
| `slot-machine2.png` | `816 x 624`, PNG RGBA | Lever Up (`x=673..764, y=296..565`) — behind `slot-machine4` | Sprite (Single), Point filter, Compression: None |
| `slot-machine3.png` | `816 x 624`, PNG RGBA | Lever Pulled Down (`x=673..764, y=564..623`) — in front of `slot-machine4` | Sprite (Single), Point filter, Compression: None |
| `slot-machine4.png` | `816 x 624`, PNG RGBA | Foreground bezel with 3 transparent reel window cutouts | Sprite (Single), Point filter, Compression: None |
| `slot-machine5.png` | `816 x 624`, PNG RGBA | 3 cyan reel backing drums behind symbols | Sprite (Single), Point filter, Compression: None |

**Measured Reel Window Rectangles (`816 x 624`, top-left origin):**
- Reel 1: `x=229..336` (`108 px` wide) × `y=246..455` (`210 px` tall)
- Reel 2: `x=359..466` (`108 px` wide) × `y=246..455` (`210 px` tall)
- Reel 3: `x=489..596` (`108 px` wide) × `y=246..455` (`210 px` tall)

### Background, Buttons & UI (`Assets/Art/Backgrounds/`, `Buttons/`, `UI/`)
| File | Dimensions & Format | Role & Slicing |
|---|---|---|
| `Backgrounds/bg_gradient.png` | `1920 x 1080`, PNG RGB | Full-screen backdrop (Single, Bilinear, Normal compression) |
| `Buttons/slot_machine_buttons-02.png` | `256 x 1024`, PNG RGBA | Close `X` button sheet (Multiple: `256x256` grid, 4 vertical states) |
| `Buttons/slot_machine_buttons-03.png` | `256 x 1024`, PNG RGBA | Right Arrow `>` button sheet (Multiple: `256x256` grid, 4 vertical states) |
| `Buttons/slot_machine_buttons-04.png` | `256 x 1024`, PNG RGBA | Left Arrow `<` button sheet (Multiple: `256x256` grid, 4 vertical states) |
| `Buttons/Yes_No_Btn.png` | `990 x 690`, PNG RGBA | Gold YES/NO sheet (Multiple: `495x230` grid, 2 cols × 3 rows) |
| `UI/slot_machine_Middle_box.png` | `658 x 277`, PNG RGBA | HUD & SPIN button plate (Single, 9-slice borders `80,80,65,65`) |
| `UI/popup.png` | `1730 x 873`, PNG RGBA | Modal popup panel (Single, 9-slice borders `130,130,120,120`) |

### Documentation Reference (`Assets/Documentation/`)
| File | Dimensions & Format | Notes |
|---|---|---|
| `4tXlXs.gif` | `813 x 620`, GIF89a (85 frames, `7220 ms`) | Visual gameplay reference only; not used as a runtime Unity texture |
