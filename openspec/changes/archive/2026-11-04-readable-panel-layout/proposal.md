# Proposal

## Why

The panel is a pixel copy of the AIDA64 SensorPanel. On the 7.9" 1280×400 bar screen (Windows reports it as 400×1280; the panel is turned to fit it) most text is 9–13 px tall, so it can't be read from where the user sits (1 m or more).

A first redesign kept every value and raised text to 13–21 px. The user found it still too small. At the size needed from 1 m (labels ~24 px, main values ~40 px), the ~60 values of the original don't fit at once. The user chose one page with fewer values over pages that alternate.

## What Changes

- **BREAKING (design):**
  - the panel no longer copies `docs/reference-panel.png` pixel for pixel;
  - **removed values:**
    - Tctl, board and VRM temperatures;
    - drive used %, free GB and temperature, and later (third feedback round) the read/write rates: the storage card is removed;
    - the LM Studio model line, and the AI INFORMATION card;
    - static texts: the SYSTEM MONITOR title, the card subtitles, "Total … MB · DDR5/GDDR7".
- **Kept (user's choice):**
  - **Header:** uptime, network down/up, date, clock.
  - **CPU:** load, temperature, package power, RAM used.
  - **Each GPU:** load, GPU and VRAM temperatures, board power, power-limit %, VRAM used.
  - **Fans:** the 7 fan RPMs.
- **Sizes:** labels and units 24 px, secondary values 28 px, main values 40 px, all in Bahnschrift SemiCondensed so big digits fit. After more feedback ("gauges and stats still too small", then "remove the storage card and make the load gauge bigger"), the CPU and GPU cards use 206 px gauges with 72 px values, and 44 px temperatures, power and limit %. RAM/VRAM values carry their unit in the label ("VRAM MB"). Power is shown in whole watts ("62 W") so it fits.
- **Grid:**
  - header 48 px;
  - cards from y 52 to 298: CPU 416 px, GPU 1 414 px, GPU 2 414 px;
  - fan cards 92 px tall, with the name, a 40 px RPM and a bar.
- **Unchanged:** colours, gauge and bar threshold rules, and peak marks. Gauges show "LOAD" under the value instead of "%".
- **Notices:** a notice (e.g. sensor service not running) covers the network values in the header while it is shown.
- **Removed debug tool:** the F12 reference overlay and `--render --overlay`. `--render out.png` stays.
- **New test:** a layout test renders the panel with mock, missing and worst-case values. It checks the sizes, overlaps, clipping, bar thickness and empty space.

Assumptions (minor, recorded here):
- The canvas stays 1280×400 logical px, so `fit-panel-to-monitor` is unchanged.
- The worst-case power used for layout is 250 W per GPU and 300 W for the CPU. The real maximums are ~180 W and ~230 W.
- `docs/reference-panel.png` stays in `docs/` as a record of the original design, but is no longer embedded in the app.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `sensor-panel-display`:
  - **Removed:** "Reference layout fidelity" and "AI card contents".
  - **Added:** "Readable layout".
  - **Modified:** "Panel structure", "System card contents" (now the CPU card), "GPU card contents", "Continuous ring gauges" ("LOAD" label), "Bar threshold colours" (RAM and VRAM only) and "Unavailable value rendering" (scenario).
- `lm-studio-status`: no longer displayed. Its "Loaded model display" requirement can't be met while the model isn't on the panel. See the follow-up in tasks.md.

## Impact

- `src/PcStatDisplay/PanelView.xaml`: new header, CPU card and fan row. The AI card, the storage card and the overlay are removed.
- `src/PcStatDisplay/Controls/GpuCard.xaml`: new layout, 414×246.
- `src/PcStatDisplay/Controls/FanCard.cs`: 92 px card with a 40 px RPM.
- `src/PcStatDisplay/Controls/RingGauge.cs`, `Text.cs`: "LOAD" label in condensed text, value + label centred as one block.
- `src/PcStatDisplay/Theme/Fonts.xaml`: `Lbl`, `Title`, `Val`, `Val2` and `UnitRun` styles; sizes Pt18, Pt21, Pt24, Pt30.
- `src/PcStatDisplay/ViewModels/MainViewModel.cs`: GPU card titles "GPU n · …".
- Overlay removal: `PanelView.xaml.cs`, `MainWindow.xaml.cs`, `PanelRenderer.cs`, `App.xaml.cs`, `PcStatDisplay.csproj`.
- `tests/PcStatDisplay.Tests/PanelLayoutRenderTests.cs` (new), `ControlRenderTests.cs` (fan bar position).
- `README.md`, `docs/panel.png`.
- No change to the sensor service, the protocol, the installer or window placement.
